using System;
using System.Reflection;
using System.IO;

namespace PdfPageRemover
{
    public static class AssemblyResolver
    {
        private static bool _isHooked = false;

        public static void Hook()
        {
            if (_isHooked) return;
            
            AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
            {
                // The name of the assembly requested (e.g. "PdfSharp, Version=1.50.5147.0, Culture=neutral, PublicKeyToken=f94615aa0424f9eb")
                string assemblyName = new AssemblyName(args.Name).Name;
                
                // If it is PdfSharp, load it from resources
                if (assemblyName.Equals("PdfSharp", StringComparison.OrdinalIgnoreCase))
                {
                    string resourceName = "PdfSharp.dll";
                    
                    using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
                    {
                        if (stream == null)
                        {
                            return null;
                        }
                        
                        byte[] assemblyData = new byte[stream.Length];
                        stream.Read(assemblyData, 0, assemblyData.Length);
                        return Assembly.Load(assemblyData);
                    }
                }
                
                return null;
            };
            
            _isHooked = true;
        }
    }
}
