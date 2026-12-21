using System;
using System.Runtime.InteropServices;
using System.Security;

namespace AIO_PC_Doctor
{
    // Enables one Windows token privilege for the lifetime of the
    // object:  using (TokenPrivilegeHelper.Backup) { ... }
    // Dispose disables it again and never throws.
    sealed class TokenPrivilegeHelper : IDisposable
    {
        const uint PrivilegeDisabled = 0x0;
        const uint PrivilegeEnabled = 0x2;
        const int TokenQuery = 0x8;
        const int TokenAdjustPrivileges = 0x20;
        const int ErrorNotAllAssigned = 1300;

        public static TokenPrivilegeHelper Backup
        { get { return new TokenPrivilegeHelper("SeBackupPrivilege"); } }

        public static TokenPrivilegeHelper Restore
        { get { return new TokenPrivilegeHelper("SeRestorePrivilege"); } }

        public static TokenPrivilegeHelper TakeOwnership
        { get { return new TokenPrivilegeHelper("SeTakeOwnershipPrivilege"); } }

        readonly string _privilegeName;
        bool _disposed;

        TokenPrivilegeHelper(string privilegeName)
        {
            _privilegeName = privilegeName;
            Apply(PrivilegeEnabled);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { Apply(PrivilegeDisabled); }
            catch { /* best effort: the process keeps the privilege */ }
        }

        void Apply(uint attributes)
        {
            IntPtr token;
            if (!OpenProcessToken(GetCurrentProcess(),
                    TokenAdjustPrivileges | TokenQuery, out token))
                throw new SecurityException("Can't open process token for " + _privilegeName);
            try
            {
                Luid luid;
                if (!LookupPrivilegeValue(null, _privilegeName, out luid))
                    throw new SecurityException("Unknown privilege " + _privilegeName);

                TokenPrivileges state = new TokenPrivileges(luid, attributes);
                bool ok = AdjustTokenPrivileges(token, false, ref state, 0,
                    IntPtr.Zero, IntPtr.Zero);
                if (!ok || Marshal.GetLastWin32Error() == ErrorNotAllAssigned)
                    throw new SecurityException("Can't adjust token privilege " + _privilegeName);
            }
            finally
            {
                CloseHandle(token);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct TokenPrivileges
        {
            public TokenPrivileges(Luid luid, uint attributes)
            {
                Count = 1;
                Privileges = new[] { new LuidAndAttributes(luid, attributes) };
            }

            uint Count;

            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
            LuidAndAttributes[] Privileges;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct LuidAndAttributes
        {
            public LuidAndAttributes(Luid luid, uint attributes)
            {
                Luid = luid;
                Attributes = attributes;
            }

            readonly Luid Luid;
            readonly uint Attributes;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Luid
        {
            readonly uint LowPart;
            readonly int HighPart;
        }

        [DllImport("advapi32.dll", SetLastError = true)]
        static extern bool AdjustTokenPrivileges(IntPtr tokenHandle,
            bool disableAllPrivileges, ref TokenPrivileges newState,
            int bufferLength, IntPtr previousState, IntPtr returnLength);

        [DllImport("kernel32.dll")]
        static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr handle);

        [DllImport("advapi32.dll", SetLastError = true)]
        static extern bool OpenProcessToken(IntPtr processHandle,
            int desiredAccess, out IntPtr tokenHandle);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool LookupPrivilegeValue(string systemName,
            string privilegeName, out Luid privilegeLuid);
    }
}
