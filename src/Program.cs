using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PdfPageRemover
{
    static class Program
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FreeConsole();

        private const int ATTACH_PARENT_PROCESS = -1;

        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            // Initialize embedded assembly resolver first!
            AssemblyResolver.Hook();

            if (args.Length > 0)
            {
                // CLI Mode
                RunCli(args);
            }
            else
            {
                // GUI Mode
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }

        private static void RunCli(string[] args)
        {
            // Attach to the parent console to print output
            AttachConsole(ATTACH_PARENT_PROCESS);

            Console.WriteLine(); // Start on a new line after the prompt
            Console.WriteLine("---------------------------------------------");
            Console.WriteLine("PDF Page Remover CLI - Started");
            Console.WriteLine("---------------------------------------------");

            string file = null;
            string dir = null;
            string pages = null;
            bool recursive = false;
            bool help = false;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i].ToLower();
                if (arg == "-f" || arg == "--file")
                {
                    if (i + 1 < args.Length) file = args[++i];
                }
                else if (arg == "-d" || arg == "--dir")
                {
                    if (i + 1 < args.Length) dir = args[++i];
                }
                else if (arg == "-p" || arg == "--pages")
                {
                    if (i + 1 < args.Length) pages = args[++i];
                }
                else if (arg == "-r" || arg == "--recursive")
                {
                    recursive = true;
                }
                else if (arg == "-h" || arg == "--help" || arg == "/?")
                {
                    help = true;
                }
            }

            if (help || (string.IsNullOrEmpty(file) && string.IsNullOrEmpty(dir)) || string.IsNullOrEmpty(pages))
            {
                PrintUsage();
                FreeConsole();
                return;
            }

            try
            {
                if (!string.IsNullOrEmpty(file))
                {
                    // Single Mode
                    string fullPath = Path.GetFullPath(file);
                    Console.WriteLine("Processing file: " + fullPath);
                    Console.WriteLine("Removing pages: " + pages);
                    
                    string summary = PdfProcessor.RemovePages(fullPath, pages, (msg) => Console.WriteLine("  [Log] " + msg));
                    Console.WriteLine("Success: " + summary);
                }
                else if (!string.IsNullOrEmpty(dir))
                {
                    // Batch Mode
                    string fullPath = Path.GetFullPath(dir);
                    Console.WriteLine(string.Format("Processing directory: {0} (Recursive: {1})", fullPath, recursive));
                    Console.WriteLine("Removing pages: " + pages);

                    if (!Directory.Exists(fullPath))
                    {
                        throw new DirectoryNotFoundException(string.Format("Directory '{0}' does not exist.", fullPath));
                    }

                    SearchOption opt = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                    var pdfFiles = Directory.GetFiles(fullPath, "*.pdf", opt);

                    if (pdfFiles.Length == 0)
                    {
                        Console.WriteLine("No PDF files found to process.");
                        FreeConsole();
                        return;
                    }

                    Console.WriteLine("Found " + pdfFiles.Length + " PDF files. Starting batch processing...");
                    int success = 0;
                    int failed = 0;

                    foreach (var pdf in pdfFiles)
                    {
                        try
                        {
                            Console.WriteLine("Processing: " + Path.GetFileName(pdf));
                            PdfProcessor.RemovePages(pdf, pages, (msg) => Console.WriteLine("  - " + msg));
                            success++;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(string.Format("  [Error] Failed to process {0}: {1}", Path.GetFileName(pdf), ex.Message));
                            failed++;
                        }
                    }

                    Console.WriteLine("---------------------------------------------");
                    Console.WriteLine(string.Format("Batch Completed: {0} successful, {1} failed.", success, failed));
                    Console.WriteLine("---------------------------------------------");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Critical Error: " + ex.Message);
            }

            // Free the attached console
            FreeConsole();
        }

        private static void PrintUsage()
        {
            Console.WriteLine("Usage:");
            Console.WriteLine("  Single File: PdfPageRemover.exe -f <path-to-pdf> -p <pages-to-remove>");
            Console.WriteLine("  Batch Folder: PdfPageRemover.exe -d <path-to-folder> -p <pages-to-remove> [-r]");
            Console.WriteLine();
            Console.WriteLine("Options:");
            Console.WriteLine("  -f, --file       Path to a single PDF file.");
            Console.WriteLine("  -d, --dir        Path to a directory containing PDF files.");
            Console.WriteLine("  -p, --pages      Page selection to remove. Comma-separated or ranges.");
            Console.WriteLine("                   Example: \"1,3-5,last\"");
            Console.WriteLine("  -r, --recursive  Include subdirectories during batch mode.");
            Console.WriteLine("  -h, --help       Show this help message.");
            Console.WriteLine();
            Console.WriteLine("Examples:");
            Console.WriteLine("  PdfPageRemover.exe -f \"document.pdf\" -p \"1, 3-5\"");
            Console.WriteLine("  PdfPageRemover.exe -d \"C:\\MyPDFs\" -p \"last\" -r");
            Console.WriteLine("---------------------------------------------");
        }
    }
}
