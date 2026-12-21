using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Management;

namespace AIO_PC_Doctor
{
    // Hardware inventory read from WMI (Win32_* classes). Every
    // query is best-effort: a failing class logs and yields whatever
    // was collected, so one broken provider cannot blank the screen.
    public static class IndiciumHelper
    {
        public static List<Volume> Volumes = new List<Volume>();
        public static List<Volume> Opticals = new List<Volume>();
        public static List<Volume> Removables = new List<Volume>();
        public static List<NetworkDevice> PhysicalAdapters = new List<NetworkDevice>();
        public static List<NetworkDevice> VirtualAdapters = new List<NetworkDevice>();
        public static List<Keyboard> Keyboards = new List<Keyboard>();
        public static List<PointingDevice> PointingDevices = new List<PointingDevice>();

        // ---- WMI plumbing -----------------------------------------

        static void Query(string className, string logName, Action<ManagementObject> read)
        {
            try
            {
                using (ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher("SELECT * FROM " + className))
                using (ManagementObjectCollection results = searcher.Get())
                {
                    foreach (ManagementObject item in results)
                    {
                        using (item) { read(item); }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(logName, ex.Message, ex.StackTrace);
            }
        }

        static object Value(ManagementObject item, string property)
        {
            PropertyData data = item.Properties[property];
            return data == null ? null : data.Value;
        }

        static string Text(ManagementObject item, string property)
        {
            return Convert.ToString(Value(item, property));
        }

        static string YesNo(ManagementObject item, string property)
        {
            return Convert.ToBoolean(Value(item, property)) ? "Yes" : "No";
        }

        static ByteSize KiloBytes(ManagementObject item, string property)
        {
            return ByteSize.FromKiloBytes(Convert.ToDouble(Value(item, property)));
        }

        static ByteSize Bytes(ManagementObject item, string property)
        {
            return ByteSize.FromBytes(Convert.ToDouble(Value(item, property)));
        }

        // ---- inventory --------------------------------------------

        public static List<CPU> GetCPUs()
        {
            List<CPU> cpus = new List<CPU>();
            Query("Win32_Processor", "IndiciumHelper.GetCPUs", delegate(ManagementObject mo)
            {
                CPU cpu = new CPU
                {
                    Name = Text(mo, "Name"),
                    L2CacheSize = KiloBytes(mo, "L2CacheSize"),
                    L3CacheSize = KiloBytes(mo, "L3CacheSize"),
                    Cores = Convert.ToUInt32(Value(mo, "NumberOfCores")),
                    LogicalCpus = Convert.ToUInt32(Value(mo, "NumberOfLogicalProcessors")),
                    Virtualization = Utilities.CurrentWindowsVersion == WindowsVersion.Windows7
                        ? "-" : YesNo(mo, "VirtualizationFirmwareEnabled"),
                    Stepping = Text(mo, "Description"),
                    Revision = Text(mo, "Revision"),
                    DataExecutionPrevention = "-"
                };

                Query("Win32_OperatingSystem", "IndiciumHelper.GetCPUs",
                    delegate(ManagementObject os)
                    {
                        cpu.DataExecutionPrevention =
                            YesNo(os, "DataExecutionPrevention_Available");
                    });

                if (string.IsNullOrEmpty(cpu.Name)) cpu.Name = CpuNameFromRegistry();
                cpus.Add(cpu);
            });
            return cpus;
        }

        static string CpuNameFromRegistry()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"HARDWARE\DESCRIPTION\System\CentralProcessor\0", false))
                {
                    object value = key == null ? null : key.GetValue("ProcessorNameString");
                    return value == null ? string.Empty : value.ToString();
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        public static VirtualMemory GetVM()
        {
            VirtualMemory vm = new VirtualMemory();
            Query("Win32_OperatingSystem", "IndiciumHelper.GetVM", delegate(ManagementObject mo)
            {
                vm.TotalVirtualMemory = ByteSize.FromKiloBytes(
                    Convert.ToUInt64(Value(mo, "TotalVirtualMemorySize")));
                vm.AvailableVirtualMemory = ByteSize.FromKiloBytes(
                    Convert.ToUInt64(Value(mo, "FreeVirtualMemory")));
                vm.UsedVirtualMemory = vm.TotalVirtualMemory.Subtract(vm.AvailableVirtualMemory);
            });
            return vm;
        }

        public static List<RAM> GetRAM()
        {
            List<RAM> modules = new List<RAM>();
            Query("Win32_PhysicalMemory", "IndiciumHelper.GetRAM", delegate(ManagementObject mo)
            {
                modules.Add(new RAM
                {
                    BankLabel = Text(mo, "BankLabel"),
                    DeviceLocator = Text(mo, "DeviceLocator"),
                    PartNumber = Text(mo, "PartNumber"),
                    Capacity = Bytes(mo, "Capacity"),
                    Manufacturer = Text(mo, "Manufacturer"),
                    Speed = Convert.ToUInt32(Value(mo, "Speed")),
                    MemoryType = MemoryTypeName(Convert.ToUInt16(Value(mo, "MemoryType"))),
                    FormFactor = FormFactorName(Convert.ToUInt16(Value(mo, "FormFactor")))
                });
            });
            return modules;
        }

        public static List<Motherboard> GetMotherboards()
        {
            List<Motherboard> boards = new List<Motherboard>();
            Query("Win32_BaseBoard", "IndiciumHelper.GetMotherboards", delegate(ManagementObject mo)
            {
                Motherboard board = new Motherboard
                {
                    Model = Text(mo, "Model"),
                    Manufacturer = Text(mo, "Manufacturer"),
                    Product = Text(mo, "Product"),
                    Version = Text(mo, "Version")
                };

                Query("Win32_IDEController", "IndiciumHelper.GetMotherboards",
                    delegate(ManagementObject ide)
                    {
                        board.Chipset = Text(ide, "Description");
                        board.Revision = Text(ide, "RevisionNumber");
                    });
                Query("Win32_ComputerSystem", "IndiciumHelper.GetMotherboards",
                    delegate(ManagementObject system)
                    {
                        board.SystemModel = Text(system, "Model");
                    });
                Query("Win32_BIOS", "IndiciumHelper.GetMotherboards",
                    delegate(ManagementObject bios)
                    {
                        board.BIOSName = Text(bios, "Name");
                        board.BIOSManufacturer = Text(bios, "Manufacturer");
                        board.BIOSVersion = Text(bios, "Version");
                        board.BIOSBuildNumber = Text(bios, "BuildNumber");
                    });

                boards.Add(board);
            });
            return boards;
        }

        public static List<Disk> GetDisks()
        {
            List<Disk> disks = new List<Disk>();
            Query("Win32_DiskDrive", "IndiciumHelper.GetDisks", delegate(ManagementObject mo)
            {
                disks.Add(new Disk
                {
                    Model = Text(mo, "Model"),
                    BytesPerSector = Convert.ToUInt32(Value(mo, "BytesPerSector")),
                    FirmwareRevision = Text(mo, "FirmwareRevision"),
                    MediaType = Text(mo, "MediaType"),
                    SerialNumber = Text(mo, "SerialNumber"),
                    InterfaceType = Text(mo, "InterfaceType"),
                    Capacity = Bytes(mo, "Size")
                });
            });
            return disks;
        }

        public static void GetVolumes()
        {
            // Cleared per call: appending duplicated every partition
            // on each Hardware refresh.
            Volumes.Clear();
            Opticals.Clear();
            Removables.Clear();

            Query("Win32_Volume", "IndiciumHelper.GetVolumes", delegate(ManagementObject mo)
            {
                uint driveType = Convert.ToUInt32(Value(mo, "DriveType"));
                Volume volume = new Volume
                {
                    BlockSize = Convert.ToUInt64(Value(mo, "BlockSize")),
                    Capacity = Bytes(mo, "Capacity"),
                    Compressed = YesNo(mo, "Compressed"),
                    DriveLetter = Text(mo, "DriveLetter"),
                    DriveType = DriveTypeName(driveType),
                    FileSystem = Text(mo, "FileSystem"),
                    FreeSpace = Bytes(mo, "FreeSpace"),
                    Indexing = YesNo(mo, "IndexingEnabled"),
                    Label = Text(mo, "Label"),
                    DeviceId = Text(mo, "DeviceID")
                };
                volume.UsedSpace = volume.Capacity.Subtract(volume.FreeSpace);

                if (driveType == 2) Removables.Add(volume);
                else if (driveType == 5) Opticals.Add(volume);
                else Volumes.Add(volume);
            });
        }

        public static void GetPeripherals()
        {
            Keyboards.Clear();
            PointingDevices.Clear();

            Query("Win32_Keyboard", "IndiciumHelper.GetKeyboards", delegate(ManagementObject mo)
            {
                Keyboards.Add(new Keyboard
                {
                    Name = Text(mo, "Description"),
                    Layout = Text(mo, "Layout"),
                    Status = Text(mo, "Status"),
                    FunctionKeys = Convert.ToUInt16(Value(mo, "NumberOfFunctionKeys")),
                    Locked = YesNo(mo, "IsLocked")
                });
            });

            Query("Win32_PointingDevice", "IndiciumHelper.GetPointingDevices",
                delegate(ManagementObject mo)
                {
                    PointingDevices.Add(new PointingDevice
                    {
                        Name = Text(mo, "Description"),
                        Manufacturer = Text(mo, "Manufacturer"),
                        Status = Text(mo, "Status"),
                        Buttons = Convert.ToUInt16(Value(mo, "NumberOfButtons")),
                        Locked = YesNo(mo, "IsLocked"),
                        HardwareType = Text(mo, "HardwareType"),
                        PointingType = PointingTypeName(
                            Convert.ToUInt16(Value(mo, "PointingType"))),
                        DeviceInterface = DeviceInterfaceName(
                            Convert.ToUInt16(Value(mo, "DeviceInterface")))
                    });
                });
        }

        public static List<GPU> GetGPUs()
        {
            List<GPU> gpus = new List<GPU>();
            Query("Win32_VideoController", "IndiciumHelper.GetGPUs", delegate(ManagementObject mo)
            {
                gpus.Add(new GPU
                {
                    Name = Text(mo, "Name"),
                    Memory = Bytes(mo, "AdapterRAM"),
                    ResolutionX = Convert.ToUInt32(Value(mo, "CurrentHorizontalResolution")),
                    ResolutionY = Convert.ToUInt32(Value(mo, "CurrentVerticalResolution")),
                    RefreshRate = Convert.ToUInt32(Value(mo, "CurrentRefreshRate")),
                    DACType = Text(mo, "AdapterDACType"),
                    DriverVersion = Text(mo, "DriverVersion"),
                    DriverDate = Text(mo, "DriverDate"),
                    VideoMemoryType = VideoMemoryTypeName(
                        Convert.ToUInt16(Value(mo, "VideoMemoryType")))
                });
            });
            return gpus;
        }

        public static void GetNetworkAdapters()
        {
            PhysicalAdapters.Clear();
            VirtualAdapters.Clear();

            Query("Win32_NetworkAdapter", "IndiciumHelper.GetNetworkAdapters",
                delegate(ManagementObject mo)
                {
                    bool physical = Convert.ToBoolean(Value(mo, "PhysicalAdapter"));
                    NetworkDevice adapter = new NetworkDevice
                    {
                        AdapterType = Text(mo, "AdapterType"),
                        Manufacturer = Text(mo, "Manufacturer"),
                        ProductName = Text(mo, "ProductName"),
                        PhysicalAdapter = physical ? "Yes" : "No",
                        MacAddress = Text(mo, "MacAddress"),
                        ServiceName = Text(mo, "ServiceName")
                    };
                    if (physical) PhysicalAdapters.Add(adapter);
                    else VirtualAdapters.Add(adapter);
                });
        }

        public static List<AudioDevice> GetAudioDevices()
        {
            List<AudioDevice> devices = new List<AudioDevice>();
            Query("Win32_SoundDevice", "IndiciumHelper.GetAudioDevices",
                delegate(ManagementObject mo)
                {
                    devices.Add(new AudioDevice
                    {
                        ProductName = Text(mo, "ProductName"),
                        Manufacturer = Text(mo, "Manufacturer"),
                        Status = Text(mo, "Status")
                    });
                });
            return devices;
        }

        // ---- WMI code tables (values from the Win32 class docs) ---

        static string Lookup(Dictionary<int, string> table, int code)
        {
            string name;
            return table.TryGetValue(code, out name) ? name : string.Empty;
        }

        static readonly Dictionary<int, string> DriveTypes = new Dictionary<int, string>
        {
            { 0, "Unknown" }, { 1, "No Root Directory" }, { 2, "Removable Disk" },
            { 3, "Local Disk" }, { 4, "Network Drive" }, { 5, "Compact Disk" },
            { 6, "RAM Disk" }
        };

        static readonly Dictionary<int, string> VideoMemoryTypes = new Dictionary<int, string>
        {
            { 1, "Other" }, { 2, "Unknown" }, { 3, "VRAM" }, { 4, "DRAM" },
            { 5, "SRAM" }, { 6, "WRAM" }, { 7, "EDO RAM" },
            { 8, "Burst Synchronous DRAM" }, { 9, "Pipelined Burst SRAM" },
            { 10, "CDRAM" }, { 11, "3DRAM" }, { 12, "SDRAM" }, { 13, "SGRAM" }
        };

        static readonly Dictionary<int, string> FormFactors = new Dictionary<int, string>
        {
            { 0, "Unknown" }, { 1, "Other" }, { 2, "SIP" }, { 3, "DIP" },
            { 4, "ZIP" }, { 5, "SOJ" }, { 6, "Proprietary" }, { 7, "SIMM" },
            { 8, "DIMM" }, { 9, "TSOP" }, { 10, "PGA" }, { 11, "RIMM" },
            { 12, "SODIMM" }, { 13, "SRIMM" }, { 14, "SMD" }, { 15, "SSMP" },
            { 16, "QFP" }, { 17, "TQFP" }, { 18, "SOIC" }, { 19, "LCC" },
            { 20, "PLCC" }, { 21, "BGA" }, { 22, "FPBGA" }, { 23, "LGA" }
        };

        static readonly Dictionary<int, string> MemoryTypes = new Dictionary<int, string>
        {
            { 0, "Unknown" }, { 1, "Other" }, { 2, "DRAM" },
            { 3, "Synchonous DRAM" }, { 4, "Cache DRAM" }, { 5, "EDO" },
            { 6, "EDRAM" }, { 7, "VRAM" }, { 8, "SRAM" }, { 9, "RAM" },
            { 10, "ROM" }, { 11, "Flash" }, { 12, "EEPROM" }, { 13, "FEPROM" },
            { 14, "EPROM" }, { 15, "CDRAM" }, { 16, "3DRAM" }, { 17, "SDRAM" },
            { 18, "SGRAM" }, { 19, "RDRAM" }, { 20, "DDR" }, { 21, "DDR2" },
            { 22, "DDR2 FB-DIMM" }, { 24, "DDR3" }, { 25, "FBD2" }
        };

        static readonly Dictionary<int, string> DeviceInterfaces = new Dictionary<int, string>
        {
            { 1, "Other" }, { 2, "Unknown" }, { 3, "Serial" }, { 4, "PS/2" },
            { 5, "Infrared" }, { 6, "HP-HIL" }, { 7, "Bus mouse" },
            { 8, "ADB (Apple Desktop Bus)" }, { 160, "Bus mouse DB-9" },
            { 161, "Bus mouse micro-DIN" }, { 162, "USB" }
        };

        static readonly Dictionary<int, string> PointingTypes = new Dictionary<int, string>
        {
            { 1, "Other" }, { 2, "Unknown" }, { 3, "Mouse" },
            { 4, "Track Ball" }, { 5, "Track Point" }, { 6, "Glide Point" },
            { 7, "Touch Pad" }, { 8, "Touch Screen" },
            { 9, "Mouse - Optical Sensor" }
        };

        static string DriveTypeName(uint code) { return Lookup(DriveTypes, (int)code); }
        static string VideoMemoryTypeName(ushort code) { return Lookup(VideoMemoryTypes, code); }
        static string FormFactorName(ushort code) { return Lookup(FormFactors, code); }
        static string MemoryTypeName(ushort code) { return Lookup(MemoryTypes, code); }
        static string DeviceInterfaceName(ushort code) { return Lookup(DeviceInterfaces, code); }
        static string PointingTypeName(ushort code) { return Lookup(PointingTypes, code); }
    }
}
