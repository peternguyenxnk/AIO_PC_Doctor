using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Management;

namespace AIO_PC_Doctor {
    public static class IndiciumHelper {
        public static List<Volume> Volumes = new List<Volume>();
        public static List<Volume> Opticals = new List<Volume>();
        public static List<Volume> Removables = new List<Volume>();

        public static List<NetworkDevice> PhysicalAdapters = new List<NetworkDevice>();
        public static List<NetworkDevice> VirtualAdapters = new List<NetworkDevice>();

        public static List<Keyboard> Keyboards = new List<Keyboard>();
        public static List<PointingDevice> PointingDevices = new List<PointingDevice>();

        public static List<CPU> GetCPUs()
        {
            List<CPU> CPUs = new List<CPU>();
            CPU cpu;

            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor");
                foreach (ManagementObject mo in searcher.Get())
                {
                    cpu = new CPU();

                    cpu.Name = Convert.ToString(WmiSafe.Prop(mo, "Name"));
                    cpu.L2CacheSize = ByteSize.FromKiloBytes(Convert.ToDouble(WmiSafe.Prop(mo, "L2CacheSize")));
                    cpu.L3CacheSize = ByteSize.FromKiloBytes(Convert.ToDouble(WmiSafe.Prop(mo, "L3CacheSize")));
                    cpu.Cores = Convert.ToUInt32(WmiSafe.Prop(mo, "NumberOfCores"));

                    // ThreadCount is for Windows 10+
                    //cpu.Threads = Convert.ToUInt32(WmiSafe.Prop(mo, "ThreadCount"));

                    cpu.LogicalCpus = Convert.ToUInt32(WmiSafe.Prop(mo, "NumberOfLogicalProcessors"));

                    if (Utilities.CurrentWindowsVersion != WindowsVersion.Windows7)
                    {
                        bool temp = Convert.ToBoolean(WmiSafe.Prop(mo, "VirtualizationFirmwareEnabled"));
                        cpu.Virtualization = (temp) ? "Yes" : "No";
                    }
                    else
                    {
                        cpu.Virtualization = "-";
                    }

                    cpu.Stepping = Convert.ToString(WmiSafe.Prop(mo, "Description"));
                    cpu.Revision = Convert.ToString(WmiSafe.Prop(mo, "Revision"));

                    try
                    {
                        ManagementObjectSearcher searcher2 = new ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem");
                        foreach (ManagementObject mo2 in searcher2.Get())
                        {
                            bool temp2 = Convert.ToBoolean(WmiSafe.Prop(mo2, "DataExecutionPrevention_Available"));
                            cpu.DataExecutionPrevention = (temp2) ? "Yes" : "No";
                        }
                    }
                    catch (Exception ex)
                    {
                        WmiSafe.LogOnce("IndiciumHelper.GetCPUs.DEP", "IndiciumHelper.GetCPUs",
                            "DEP check unavailable (" + ex.GetType().Name + "); showing -.");
                        cpu.DataExecutionPrevention = "-";
                    }

                    if (string.IsNullOrEmpty(cpu.Name)) cpu.Name = GetCPUNameAlternative();

                    CPUs.Add(cpu);
                }
            }
            catch (Exception ex)
            {
                WmiSafe.LogOnce("IndiciumHelper.GetCPUs", "IndiciumHelper.GetCPUs", ex.GetType().Name + ": " + ex.Message);
            }

            return CPUs;
        }

        private static string GetCPUNameAlternative()
        {
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0", false))
            {
                object value = key == null ? null : key.GetValue("ProcessorNameString");
                return value == null ? string.Empty : value.ToString();
            }
        }

        public static VirtualMemory GetVM()
        {
            VirtualMemory vm = new VirtualMemory();

            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem");
                foreach (ManagementObject mo in searcher.Get())
                {
                    vm.TotalVirtualMemory = ByteSize.FromKiloBytes(Convert.ToUInt64(WmiSafe.Prop(mo, "TotalVirtualMemorySize")));
                    vm.AvailableVirtualMemory = ByteSize.FromKiloBytes(Convert.ToUInt64(WmiSafe.Prop(mo, "FreeVirtualMemory")));
                    vm.UsedVirtualMemory = vm.TotalVirtualMemory.Subtract(vm.AvailableVirtualMemory);
                }
            }
            catch (Exception ex)
            {
                WmiSafe.LogOnce("IndiciumHelper.GetVM", "IndiciumHelper.GetVM", ex.GetType().Name + ": " + ex.Message);
            }

            return vm;
        }

        public static List<RAM> GetRAM()
        {
            List<RAM> modules = new List<RAM>();
            RAM module;

            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory");
                foreach (ManagementObject mo in searcher.Get())
                {
                    module = new RAM();

                    module.BankLabel = Convert.ToString(WmiSafe.Prop(mo, "BankLabel"));
                    module.DeviceLocator = Convert.ToString(WmiSafe.Prop(mo, "DeviceLocator"));
                    module.PartNumber = Convert.ToString(WmiSafe.Prop(mo, "PartNumber"));
                    module.Capacity = ByteSize.FromBytes(Convert.ToDouble(WmiSafe.Prop(mo, "Capacity")));
                    module.Manufacturer = Convert.ToString(WmiSafe.Prop(mo, "Manufacturer"));
                    module.Speed = Convert.ToUInt32(WmiSafe.Prop(mo, "Speed"));
                    UInt16 memorytype = Convert.ToUInt16(WmiSafe.Prop(mo, "MemoryType"));
                    UInt16 formfactor = Convert.ToUInt16(WmiSafe.Prop(mo, "FormFactor"));
                    module.MemoryType = SanitizeMemoryType(memorytype);
                    module.FormFactor = SanitizeFormFactor(formfactor);

                    modules.Add(module);
                }
            }
            catch (Exception ex)
            {
                WmiSafe.LogOnce("IndiciumHelper.GetRAM", "IndiciumHelper.GetRAM", ex.GetType().Name + ": " + ex.Message);
            }

            return modules;
        }

        public static List<Motherboard> GetMotherboards()
        {
            List<Motherboard> mobos = new List<Motherboard>();

            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_BaseBoard");
                foreach (ManagementObject mo in searcher.Get())
                {
                    Motherboard mobo = new Motherboard();

                    mobo.Model = Convert.ToString(WmiSafe.Prop(mo, "Model"));
                    mobo.Manufacturer = Convert.ToString(WmiSafe.Prop(mo, "Manufacturer"));
                    mobo.Product = Convert.ToString(WmiSafe.Prop(mo, "Product"));
                    mobo.Version = Convert.ToString(WmiSafe.Prop(mo, "Version"));

                    try
                    {
                        ManagementObjectSearcher searcher2 = new ManagementObjectSearcher("SELECT * FROM Win32_IDEController");
                        foreach (ManagementObject mo2 in searcher2.Get())
                        {
                            mobo.Chipset = Convert.ToString(WmiSafe.Prop(mo2, "Description"));
                        }
                    }
                    catch (Exception exCaught) { WmiSafe.LogOnce("IndiciumHelper.GetMotherboards.Chipset", "IndiciumHelper.GetMotherboards.Chipset", exCaught.GetType().Name + ": " + exCaught.Message); }

                    try
                    {
                        ManagementObjectSearcher searcher3 = new ManagementObjectSearcher("SELECT * FROM Win32_IDEController");
                        foreach (ManagementObject mo3 in searcher3.Get())
                        {
                            mobo.Revision = Convert.ToString(WmiSafe.Prop(mo3, "RevisionNumber"));
                        }
                    }
                    catch (Exception exCaught) { WmiSafe.LogOnce("IndiciumHelper.GetMotherboards.Revision", "IndiciumHelper.GetMotherboards.Revision", exCaught.GetType().Name + ": " + exCaught.Message); }

                    try
                    {
                        ManagementObjectSearcher searcher4 = new ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystem");
                        foreach (ManagementObject mo4 in searcher4.Get())
                        {
                            mobo.SystemModel = Convert.ToString(WmiSafe.Prop(mo4, "Model"));
                        }
                    }
                    catch (Exception exCaught) { WmiSafe.LogOnce("IndiciumHelper.GetMotherboards.SystemModel", "IndiciumHelper.GetMotherboards.SystemModel", exCaught.GetType().Name + ": " + exCaught.Message); }

                    ManagementObjectSearcher searcher5 = new ManagementObjectSearcher("SELECT * FROM Win32_BIOS");
                    foreach (ManagementObject mo5 in searcher5.Get())
                    {
                        mobo.BIOSName = Convert.ToString(WmiSafe.Prop(mo5, "Name"));
                        mobo.BIOSManufacturer = Convert.ToString(WmiSafe.Prop(mo5, "Manufacturer"));
                        mobo.BIOSVersion = Convert.ToString(WmiSafe.Prop(mo5, "Version"));
                        mobo.BIOSBuildNumber = Convert.ToString(WmiSafe.Prop(mo5, "BuildNumber"));
                        //ReleaseDate = DateTime.Parse(WmiSafe.Prop(mo, "ReleaseDate").ToString());
                    }

                    mobos.Add(mobo);
                }
            }
            catch (Exception ex)
            {
                WmiSafe.LogOnce("IndiciumHelper.GetMotherboards", "IndiciumHelper.GetMotherboards", ex.GetType().Name + ": " + ex.Message);
            }

            return mobos;
        }

        public static List<Disk> GetDisks()
        {
            List<Disk> disks = new List<Disk>();

            try
            {
                ManagementObjectSearcher searcher2 = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive");
                foreach (ManagementObject mo2 in searcher2.Get())
                {
                    Disk disk = new Disk();

                    disk.Model = Convert.ToString(WmiSafe.Prop(mo2, "Model"));
                    disk.BytesPerSector = Convert.ToUInt32(WmiSafe.Prop(mo2, "BytesPerSector"));
                    disk.FirmwareRevision = Convert.ToString(WmiSafe.Prop(mo2, "FirmwareRevision"));
                    disk.MediaType = Convert.ToString(WmiSafe.Prop(mo2, "MediaType"));
                    disk.SerialNumber = Convert.ToString(WmiSafe.Prop(mo2, "SerialNumber"));
                    disk.InterfaceType = Convert.ToString(WmiSafe.Prop(mo2, "InterfaceType"));
                    disk.Capacity = ByteSize.FromBytes(Convert.ToDouble(WmiSafe.Prop(mo2, "Size")));

                    disks.Add(disk);
                }
            }
            catch (Exception ex)
            {
                WmiSafe.LogOnce("IndiciumHelper.GetDisks", "IndiciumHelper.GetDisks", ex.GetType().Name + ": " + ex.Message);
            }

            return disks;
        }

        public static void GetVolumes()
        {
            // Static lists must be cleared per call: appending without clearing duplicated
            // every partition on each Hardware refresh (owner screenshot 2026-12-18).
            Volumes.Clear();
            Opticals.Clear();
            Removables.Clear();
            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Volume");
                foreach (ManagementObject mo in searcher.Get())
                {
                    Volume volume = new Volume();

                    volume.BlockSize = Convert.ToUInt64(WmiSafe.Prop(mo, "BlockSize"));
                    volume.Capacity = ByteSize.FromBytes(Convert.ToDouble(WmiSafe.Prop(mo, "Capacity")));
                    bool temp = Convert.ToBoolean(WmiSafe.Prop(mo, "Compressed"));
                    volume.Compressed = (temp) ? "Yes" : "No";
                    volume.DriveLetter = Convert.ToString(WmiSafe.Prop(mo, "DriveLetter"));
                    UInt32 i = Convert.ToUInt32(WmiSafe.Prop(mo, "DriveType"));
                    volume.DriveType = SanitizeDriveType(i);
                    volume.FileSystem = Convert.ToString(WmiSafe.Prop(mo, "FileSystem"));
                    volume.FreeSpace = ByteSize.FromBytes(Convert.ToDouble(WmiSafe.Prop(mo, "FreeSpace")));
                    volume.UsedSpace = volume.Capacity.Subtract(volume.FreeSpace);
                    bool temp2 = Convert.ToBoolean(WmiSafe.Prop(mo, "IndexingEnabled"));
                    volume.Indexing = (temp2) ? "Yes" : "No";
                    volume.Label = Convert.ToString(WmiSafe.Prop(mo, "Label"));
                    volume.DeviceId = Convert.ToString(WmiSafe.Prop(mo, "DeviceID"));

                    if (i == 2)
                    {
                        Removables.Add(volume);
                    }
                    else if (i == 5)
                    {
                        Opticals.Add(volume);
                    }
                    else
                    {
                        Volumes.Add(volume);
                    }
                }
            }
            catch (Exception ex)
            {
                WmiSafe.LogOnce("IndiciumHelper.GetVolumes", "IndiciumHelper.GetVolumes", ex.GetType().Name + ": " + ex.Message);
            }
        }

        public static void GetPeripherals()
        {
            Keyboards.Clear();
            PointingDevices.Clear();
            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Keyboard");
                foreach (ManagementObject mo in searcher.Get())
                {
                    Keyboard keyboard = new Keyboard();

                    keyboard.Name = Convert.ToString(WmiSafe.Prop(mo, "Description"));
                    keyboard.Layout = Convert.ToString(WmiSafe.Prop(mo, "Layout"));
                    keyboard.Status = Convert.ToString(WmiSafe.Prop(mo, "Status"));
                    keyboard.FunctionKeys = Convert.ToUInt16(WmiSafe.Prop(mo, "NumberOfFunctionKeys"));
                    bool temp = Convert.ToBoolean(WmiSafe.Prop(mo, "IsLocked"));
                    keyboard.Locked = (temp) ? "Yes" : "No";

                    Keyboards.Add(keyboard);
                }
            }
            catch (Exception ex)
            {
                WmiSafe.LogOnce("IndiciumHelper.GetKeyboards", "IndiciumHelper.GetKeyboards", ex.GetType().Name + ": " + ex.Message);
            }

            try
            {
                ManagementObjectSearcher searcher2 = new ManagementObjectSearcher("SELECT * FROM Win32_PointingDevice");
                foreach (ManagementObject mo2 in searcher2.Get())
                {
                    PointingDevice pointingDevice = new PointingDevice();

                    pointingDevice.Name = Convert.ToString(WmiSafe.Prop(mo2, "Description"));
                    pointingDevice.Manufacturer = Convert.ToString(WmiSafe.Prop(mo2, "Manufacturer"));
                    pointingDevice.Status = Convert.ToString(WmiSafe.Prop(mo2, "Status"));
                    pointingDevice.Buttons = Convert.ToUInt16(WmiSafe.Prop(mo2, "NumberOfButtons"));
                    bool temp = Convert.ToBoolean(WmiSafe.Prop(mo2, "IsLocked"));
                    pointingDevice.Locked = (temp) ? "Yes" : "No";
                    pointingDevice.HardwareType = Convert.ToString(WmiSafe.Prop(mo2, "HardwareType"));
                    UInt16 i = Convert.ToUInt16(WmiSafe.Prop(mo2, "PointingType"));
                    pointingDevice.PointingType = SanitizePointingType(i);
                    UInt16 i2 = Convert.ToUInt16(WmiSafe.Prop(mo2, "DeviceInterface"));
                    pointingDevice.DeviceInterface = SanitizeDeviceInterface(i2);

                    PointingDevices.Add(pointingDevice);
                }
            }
            catch (Exception ex)
            {
                WmiSafe.LogOnce("IndiciumHelper.GetPointingDevices", "IndiciumHelper.GetPointingDevices", ex.GetType().Name + ": " + ex.Message);
            }
        }

        public static List<GPU> GetGPUs()
        {
            List<GPU> GPUs = new List<GPU>();

            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController");
                foreach (ManagementObject mo in searcher.Get())
                {
                    GPU gpu = new GPU();

                    gpu.Name = Convert.ToString(WmiSafe.Prop(mo, "Name"));
                    gpu.Memory = ByteSize.FromBytes(Convert.ToDouble(WmiSafe.Prop(mo, "AdapterRAM")));
                    gpu.ResolutionX = Convert.ToUInt32(WmiSafe.Prop(mo, "CurrentHorizontalResolution"));
                    gpu.ResolutionY = Convert.ToUInt32(WmiSafe.Prop(mo, "CurrentVerticalResolution"));
                    gpu.RefreshRate = Convert.ToUInt32(WmiSafe.Prop(mo, "CurrentRefreshRate"));
                    gpu.DACType = Convert.ToString(WmiSafe.Prop(mo, "AdapterDACType"));
                    gpu.DriverVersion = Convert.ToString(WmiSafe.Prop(mo, "DriverVersion"));
                    gpu.DriverDate = Convert.ToString(WmiSafe.Prop(mo, "DriverDate"));
                    UInt16 vtype = Convert.ToUInt16(WmiSafe.Prop(mo, "VideoMemoryType"));
                    gpu.VideoMemoryType = SanitizeVideoMemoryType(vtype);

                    GPUs.Add(gpu);
                }
            }
            catch (Exception ex)
            {
                WmiSafe.LogOnce("IndiciumHelper.GetGPUs", "IndiciumHelper.GetGPUs", ex.GetType().Name + ": " + ex.Message);
            }

            return GPUs;
        }

        public static void GetNetworkAdapters()
        {
            PhysicalAdapters.Clear();
            VirtualAdapters.Clear();
            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapter");
                foreach (ManagementObject mo in searcher.Get())
                {
                    NetworkDevice adapter = new NetworkDevice();

                    adapter.AdapterType = Convert.ToString(WmiSafe.Prop(mo, "AdapterType"));
                    adapter.Manufacturer = Convert.ToString(WmiSafe.Prop(mo, "Manufacturer"));
                    adapter.ProductName = Convert.ToString(WmiSafe.Prop(mo, "ProductName"));
                    bool temp = Convert.ToBoolean(WmiSafe.Prop(mo, "PhysicalAdapter"));
                    adapter.PhysicalAdapter = (temp) ? "Yes" : "No";
                    adapter.MacAddress = Convert.ToString(WmiSafe.Prop(mo, "MacAddress"));
                    adapter.ServiceName = Convert.ToString(WmiSafe.Prop(mo, "ServiceName"));

                    if (temp)
                    {
                        PhysicalAdapters.Add(adapter);
                    }
                    else
                    {
                        VirtualAdapters.Add(adapter);
                    }
                }
            }
            catch (Exception ex)
            {
                WmiSafe.LogOnce("IndiciumHelper.GetNetworkAdapters", "IndiciumHelper.GetNetworkAdapters", ex.GetType().Name + ": " + ex.Message);
            }
        }

        public static List<AudioDevice> GetAudioDevices()
        {
            List<AudioDevice> audioDevices = new List<AudioDevice>();

            try
            {
                ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_SoundDevice");
                foreach (ManagementObject mo in searcher.Get())
                {
                    AudioDevice device = new AudioDevice();

                    device.ProductName = Convert.ToString(WmiSafe.Prop(mo, "ProductName"));
                    device.Manufacturer = Convert.ToString(WmiSafe.Prop(mo, "Manufacturer"));
                    device.Status = Convert.ToString(WmiSafe.Prop(mo, "Status"));

                    audioDevices.Add(device);
                }
            }
            catch (Exception ex)
            {
                WmiSafe.LogOnce("IndiciumHelper.GetAudioDevices", "IndiciumHelper.GetAudioDevices", ex.GetType().Name + ": " + ex.Message);
            }

            return audioDevices;
        }

        private static string SanitizeDriveType(UInt32 i)
        {
            string result = string.Empty;

            switch (i)
            {
                case 0:
                    result = "Unknown";
                    break;
                case 1:
                    result = "No Root Directory";
                    break;
                case 2:
                    result = "Removable Disk";
                    break;
                case 3:
                    result = "Local Disk";
                    break;
                case 4:
                    result = "Network Drive";
                    break;
                case 5:
                    result = "Compact Disk";
                    break;
                case 6:
                    result = "RAM Disk";
                    break;
            }

            return result;
        }

        private static string SanitizeVideoMemoryType(UInt16 i)
        {
            string result = string.Empty;

            switch (i)
            {
                case 1:
                    result = "Other";
                    break;
                case 2:
                    result = "Unknown";
                    break;
                case 3:
                    result = "VRAM";
                    break;
                case 4:
                    result = "DRAM";
                    break;
                case 5:
                    result = "SRAM";
                    break;
                case 6:
                    result = "WRAM";
                    break;
                case 7:
                    result = "EDO RAM";
                    break;
                case 8:
                    result = "Burst Synchronous DRAM";
                    break;
                case 9:
                    result = "Pipelined Burst SRAM";
                    break;
                case 10:
                    result = "CDRAM";
                    break;
                case 11:
                    result = "3DRAM";
                    break;
                case 12:
                    result = "SDRAM";
                    break;
                case 13:
                    result = "SGRAM";
                    break;
            }

            return result;
        }

        private static string SanitizeFormFactor(UInt16 i)
        {
            string result = string.Empty;

            switch (i)
            {
                case 0:
                    result = "Unknown";
                    break;
                case 1:
                    result = "Other";
                    break;
                case 2:
                    result = "SIP";
                    break;
                case 3:
                    result = "DIP";
                    break;
                case 4:
                    result = "ZIP";
                    break;
                case 5:
                    result = "SOJ";
                    break;
                case 6:
                    result = "Proprietary";
                    break;
                case 7:
                    result = "SIMM";
                    break;
                case 8:
                    result = "DIMM";
                    break;
                case 9:
                    result = "TSOP";
                    break;
                case 10:
                    result = "PGA";
                    break;
                case 11:
                    result = "RIMM";
                    break;
                case 12:
                    result = "SODIMM";
                    break;
                case 13:
                    result = "SRIMM";
                    break;
                case 14:
                    result = "SMD";
                    break;
                case 15:
                    result = "SSMP";
                    break;
                case 16:
                    result = "QFP";
                    break;
                case 17:
                    result = "TQFP";
                    break;
                case 18:
                    result = "SOIC";
                    break;
                case 19:
                    result = "LCC";
                    break;
                case 20:
                    result = "PLCC";
                    break;
                case 21:
                    result = "BGA";
                    break;
                case 22:
                    result = "FPBGA";
                    break;
                case 23:
                    result = "LGA";
                    break;
            }

            return result;
        }

        private static string SanitizeMemoryType(UInt16 i)
        {
            string result = string.Empty;

            switch (i)
            {
                case 0:
                    result = "Unknown";
                    break;
                case 1:
                    result = "Other";
                    break;
                case 2:
                    result = "DRAM";
                    break;
                case 3:
                    result = "Synchonous DRAM";
                    break;
                case 4:
                    result = "Cache DRAM";
                    break;
                case 5:
                    result = "EDO";
                    break;
                case 6:
                    result = "EDRAM";
                    break;
                case 7:
                    result = "VRAM";
                    break;
                case 8:
                    result = "SRAM";
                    break;
                case 9:
                    result = "RAM";
                    break;
                case 10:
                    result = "ROM";
                    break;
                case 11:
                    result = "Flash";
                    break;
                case 12:
                    result = "EEPROM";
                    break;
                case 13:
                    result = "FEPROM";
                    break;
                case 14:
                    result = "EPROM";
                    break;
                case 15:
                    result = "CDRAM";
                    break;
                case 16:
                    result = "3DRAM";
                    break;
                case 17:
                    result = "SDRAM";
                    break;
                case 18:
                    result = "SGRAM";
                    break;
                case 19:
                    result = "RDRAM";
                    break;
                case 20:
                    result = "DDR";
                    break;
                case 21:
                    result = "DDR2";
                    break;
                case 22:
                    result = "DDR2 FB-DIMM";
                    break;
                case 24:
                    result = "DDR3";
                    break;
                case 25:
                    result = "FBD2";
                    break;
            }

            return result;
        }

        private static string SanitizeDeviceInterface(UInt16 i)
        {
            string result = string.Empty;

            switch (i)
            {
                case 1:
                    result = "Other";
                    break;
                case 2:
                    result = "Unknown";
                    break;
                case 3:
                    result = "Serial";
                    break;
                case 4:
                    result = "PS/2";
                    break;
                case 5:
                    result = "Infrared";
                    break;
                case 6:
                    result = "HP-HIL";
                    break;
                case 7:
                    result = "Bus mouse";
                    break;
                case 8:
                    result = "ADB (Apple Desktop Bus)";
                    break;
                case 160:
                    result = "Bus mouse DB-9";
                    break;
                case 161:
                    result = "Bus mouse micro-DIN";
                    break;
                case 162:
                    result = "USB";
                    break;
            }

            return result;
        }

        private static string SanitizePointingType(UInt16 i)
        {
            string result = string.Empty;

            switch (i)
            {
                case 1:
                    result = "Other";
                    break;
                case 2:
                    result = "Unknown";
                    break;
                case 3:
                    result = "Mouse";
                    break;
                case 4:
                    result = "Track Ball";
                    break;
                case 5:
                    result = "Track Point";
                    break;
                case 6:
                    result = "Glide Point";
                    break;
                case 7:
                    result = "Touch Pad";
                    break;
                case 8:
                    result = "Touch Screen";
                    break;
                case 9:
                    result = "Mouse - Optical Sensor";
                    break;
            }

            return result;
        }
    }
}
