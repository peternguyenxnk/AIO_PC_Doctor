using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// Assembly identity for AIO_PC_Doctor.
[assembly: AssemblyTitle("AIO_PC_Doctor")]
[assembly: AssemblyDescription("System Optimization & Privacy Tool for IT Administrators")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("AIO_PC_Doctor")]
[assembly: AssemblyProduct("AIO_PC_Doctor")]
[assembly: AssemblyCopyright("Copyright © 2025 AIO_PC_Doctor")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]

// Types stay private to this assembly unless a member opts into COM.
[assembly: ComVisible(false)]
[assembly: Guid("3AB193DB-EDFC-4589-8D52-C3DD88EA0F70")]

// Fixed four-part version, kept in step with version.txt.
[assembly: AssemblyVersion("1.0.2.0")]
[assembly: AssemblyFileVersion("1.0.2.0")]

// The core test harness exercises the internal helper classes.
[assembly: InternalsVisibleTo("AIO_PC_Doctor.CoreTests")]
