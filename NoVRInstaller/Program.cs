using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace VRKanojoNoVR
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveAssembly;

            if (args != null && args.Length > 0)
            {
                Environment.ExitCode = RunCommandLine(args);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }

        private static int RunCommandLine(string[] args)
        {
            string command = args[0].TrimStart('-', '/').ToLowerInvariant();
            string gameDir = args.Length > 1 ? args[1] : InstallerCore.FindGameDir();
            string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "install.log");
            try { File.WriteAllText(logPath, ""); } catch { }
            var log = new Action<string>(s =>
            {
                try { File.AppendAllText(logPath, s + "\r\n"); } catch { }
                try { Console.WriteLine(s); } catch { }
            });

            try
            {
                if (command == "install")
                {
                    if (!InstallerCore.Validate(gameDir, log)) return 2;
                    InstallerCore.Install(gameDir, log);
                    return 0;
                }
                if (command == "uninstall")
                {
                    if (!InstallerCore.Validate(gameDir, log)) return 2;
                    InstallerCore.Uninstall(gameDir, log);
                    return 0;
                }
                if (command == "detect")
                {
                    Console.WriteLine(gameDir ?? "not found");
                    return gameDir == null ? 1 : 0;
                }

                Console.WriteLine("Usage: VRKanojoNoVR.exe [install|uninstall|detect] [game folder]");
                return 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERROR: " + ex.Message);
                return 3;
            }
        }

        private static Assembly ResolveAssembly(object sender, ResolveEventArgs args)
        {
            string simpleName;
            try { simpleName = new AssemblyName(args.Name).Name; }
            catch { return null; }

            if (string.Equals(simpleName, "Mono.Cecil", StringComparison.OrdinalIgnoreCase))
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Mono.Cecil.dll"))
                {
                    if (s == null) return null;
                    var buffer = new byte[s.Length];
                    int read = 0;
                    while (read < buffer.Length)
                    {
                        int n = s.Read(buffer, read, buffer.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    return Assembly.Load(buffer);
                }
            }
            return null;
        }
    }
}

