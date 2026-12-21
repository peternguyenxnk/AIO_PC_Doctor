using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace AIO_PC_Doctor
{
    // Finds the processes that keep a file open, through the Windows
    // Restart Manager (rstrtmgr.dll). Returns null when the query
    // itself fails, an empty list when nothing locks the file.
    public static class FileHandleHelper
    {
        const int ErrorMoreData = 234;
        const int RmRebootReasonNone = 0;
        const int MaxAppName = 255;
        const int MaxServiceName = 63;

        public static List<Process> GetProcessesLockingFile(string path)
        {
            uint session;
            int result = RmStartSession(out session, 0, Guid.NewGuid().ToString());
            if (result != 0) return null;

            try
            {
                string[] resources = { path };
                result = RmRegisterResources(session, 1, resources, 0, null, 0, null);
                if (result != 0) return null;

                uint needed;
                uint count = 0;
                uint rebootReasons = RmRebootReasonNone;
                result = RmGetList(session, out needed, ref count, null, ref rebootReasons);
                if (result == ErrorMoreData)
                    return ReadProcesses(session, needed, rebootReasons);
                return result == 0 ? new List<Process>() : null;
            }
            finally
            {
                RmEndSession(session);
            }
        }

        static List<Process> ReadProcesses(uint session, uint needed, uint rebootReasons)
        {
            RM_PROCESS_INFO[] infos = new RM_PROCESS_INFO[needed];
            uint count = needed;
            uint stillNeeded;
            int result = RmGetList(session, out stillNeeded, ref count, infos, ref rebootReasons);
            if (result != 0) return null;

            List<Process> processes = new List<Process>();
            for (int i = 0; i < count; i++)
            {
                try { processes.Add(Process.GetProcessById(infos[i].Process.dwProcessId)); }
                catch { /* process exited between the two calls */ }
            }
            return processes;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RM_UNIQUE_PROCESS
        {
            public int dwProcessId;
            public FILETIME ProcessStartTime;
        }

        public enum RM_APP_TYPE
        {
            RmUnknownApp = 0,
            RmMainWindow = 1,
            RmOtherWindow = 2,
            RmService = 3,
            RmExplorer = 4,
            RmConsole = 5,
            RmCritical = 1000
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct RM_PROCESS_INFO
        {
            public RM_UNIQUE_PROCESS Process;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MaxAppName + 1)]
            public string strAppName;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MaxServiceName + 1)]
            public string strServiceShortName;

            public RM_APP_TYPE ApplicationType;
            public uint AppStatus;
            public uint TSSessionId;

            [MarshalAs(UnmanagedType.Bool)]
            public bool bRestartable;
        }

        [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
        static extern int RmRegisterResources(uint sessionHandle, uint fileCount,
            string[] fileNames, uint applicationCount,
            [In] RM_UNIQUE_PROCESS[] applications, uint serviceCount, string[] serviceNames);

        [DllImport("rstrtmgr.dll", CharSet = CharSet.Auto)]
        static extern int RmStartSession(out uint sessionHandle, int flags, string sessionKey);

        [DllImport("rstrtmgr.dll")]
        static extern int RmEndSession(uint sessionHandle);

        [DllImport("rstrtmgr.dll")]
        static extern int RmGetList(uint sessionHandle, out uint needed,
            ref uint count, [In, Out] RM_PROCESS_INFO[] affectedApps, ref uint rebootReasons);
    }
}
