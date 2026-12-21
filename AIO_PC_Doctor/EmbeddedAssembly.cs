using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace AIO_PC_Doctor
{
    // Loads an assembly stored as an embedded resource and serves it
    // to the AssemblyResolve handler. A missing resource is not an
    // error: the runtime then falls back to the copy beside the exe
    // (that is how Newtonsoft.Json is resolved once the embedded DLL
    // is removed). Nothing is written to the temp folder any more.
    internal sealed class EmbeddedAssembly
    {
        static readonly Dictionary<string, Assembly> Loaded =
            new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);
        static readonly object Gate = new object();

        internal static void Load(string embeddedResource, string fileName)
        {
            try
            {
                Assembly self = Assembly.GetExecutingAssembly();
                using (Stream stream = self.GetManifestResourceStream(embeddedResource))
                {
                    if (stream == null) return;
                    byte[] bytes = new byte[stream.Length];
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int chunk = stream.Read(bytes, read, bytes.Length - read);
                        if (chunk <= 0) break;
                        read += chunk;
                    }
                    Assembly assembly = Assembly.Load(bytes);
                    lock (Gate) { Loaded[assembly.FullName] = assembly; }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("EmbeddedAssembly.Load", ex.Message, ex.StackTrace);
            }
        }

        internal static Assembly Get(string assemblyFullName)
        {
            if (string.IsNullOrEmpty(assemblyFullName)) return null;
            lock (Gate)
            {
                Assembly assembly;
                return Loaded.TryGetValue(assemblyFullName, out assembly) ? assembly : null;
            }
        }
    }
}
