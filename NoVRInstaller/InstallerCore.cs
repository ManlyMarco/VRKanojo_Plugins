using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace VRKanojoNoVR
{
    public static class InstallerCore
    {
        public const string AppId = "826480";
        public const string GameExe = "VRBenchMarkKanojo.exe";
        public const string DataFolder = "VRBenchMarkKanojo_Data";

        public static string FindGameDir()
        {
            try
            {
                string steamPath = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
                if (string.IsNullOrEmpty(steamPath) || !Directory.Exists(steamPath)) return null;

                var libraries = new List<string> { steamPath };
                string vdf = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdf))
                {
                    string text = File.ReadAllText(vdf);
                    foreach (Match m in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
                    {
                        string p = m.Groups[1].Value.Replace("\\\\", "\\");
                        if (Directory.Exists(p) && !libraries.Contains(p)) libraries.Add(p);
                    }
                }

                foreach (string lib in libraries)
                {
                    string acf = Path.Combine(lib, "steamapps", "appmanifest_" + AppId + ".acf");
                    if (!File.Exists(acf)) continue;
                    Match m = Regex.Match(File.ReadAllText(acf), "\"installdir\"\\s+\"([^\"]+)\"");
                    if (!m.Success) continue;
                    string dir = Path.Combine(lib, "steamapps", "common", m.Groups[1].Value);
                    if (File.Exists(Path.Combine(dir, GameExe))) return dir;
                }
            }
            catch { }
            return null;
        }

        public static bool Validate(string dir, Action<string> log)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                log("ERROR: folder does not exist: " + dir);
                return false;
            }
            if (!File.Exists(Path.Combine(dir, GameExe)))
            {
                log("ERROR: " + GameExe + " not found in " + dir);
                return false;
            }
            if (!Directory.Exists(Path.Combine(dir, DataFolder, "Managed")))
            {
                log("ERROR: " + DataFolder + "\\Managed not found");
                return false;
            }
            return true;
        }

        public static void Install(string gameDir, Action<string> log)
        {
            string managed = Path.Combine(gameDir, DataFolder, "Managed");
            string asmPath = Path.Combine(managed, "Assembly-CSharp.dll");
            string backup = asmPath + ".novr.bak";

            if (!File.Exists(backup))
            {
                File.Copy(asmPath, backup);
                log("Backup created: Assembly-CSharp.dll.novr.bak");
            }
            else log("Backup already exists, kept.");

            string helperPath = Path.Combine(managed, "VRKHelper.dll");
            ExtractHelper(helperPath);
            log("VRKHelper.dll written (" + new FileInfo(helperPath).Length + " bytes)");

            PatchAssembly(asmPath);
            log("Assembly-CSharp.dll patched successfully.");
        }

        public static void Uninstall(string gameDir, Action<string> log)
        {
            string managed = Path.Combine(gameDir, DataFolder, "Managed");
            string asmPath = Path.Combine(managed, "Assembly-CSharp.dll");
            string backup = asmPath + ".novr.bak";

            if (File.Exists(backup))
            {
                File.Copy(backup, asmPath, true);
                log("Original Assembly-CSharp.dll restored.");
            }
            else log("No backup found, nothing restored.");

            string helperPath = Path.Combine(managed, "VRKHelper.dll");
            if (File.Exists(helperPath))
            {
                File.Delete(helperPath);
                log("VRKHelper.dll removed.");
            }
        }

        public static void ExtractHelper(string targetPath)
        {
            using (Stream s = typeof(InstallerCore).Assembly.GetManifestResourceStream("VRKHelper.dll"))
            {
                if (s == null) throw new InvalidOperationException("VRKHelper.dll resource missing");
                using (var fs = File.Create(targetPath))
                    s.CopyTo(fs);
            }
        }

        public static void PatchAssembly(string asmPath)
        {
            var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Path.GetDirectoryName(asmPath));

            var reader = new ReaderParameters { InMemory = true, AssemblyResolver = resolver };
            var assembly = AssemblyDefinition.ReadAssembly(asmPath, reader);
            ModuleDefinition module = assembly.MainModule;

            TypeDefinition initScene2 = module.Types.FirstOrDefault(t => t.FullName == "InitScene2");
            if (initScene2 == null) throw new InvalidOperationException("InitScene2 not found");
            MethodDefinition checkHmd = initScene2.Methods.FirstOrDefault(m => m.Name == "CheckHMD");
            if (checkHmd == null) throw new InvalidOperationException("InitScene2.CheckHMD not found");

            checkHmd.Body.Instructions.Clear();
            checkHmd.Body.Variables.Clear();
            checkHmd.Body.ExceptionHandlers.Clear();
            checkHmd.Body.InitLocals = false;

            ILProcessor il = checkHmd.Body.GetILProcessor();
            il.Append(il.Create(OpCodes.Ldc_I4_1));
            il.Append(il.Create(OpCodes.Ret));

            var helperRef = new AssemblyNameReference("VRKHelper", new Version(0, 0, 0, 0));
            module.AssemblyReferences.Add(helperRef);
            var helperType = new TypeReference(string.Empty, "Helper", module, helperRef);
            var onLogoStart = new MethodReference("OnLogoStart", module.TypeSystem.Void, helperType) { HasThis = false };

            TypeDefinition logo = module.Types.FirstOrDefault(t => t.FullName == "LogoScene");
            if (logo == null) throw new InvalidOperationException("LogoScene not found");
            MethodDefinition start = logo.Methods.FirstOrDefault(m => m.Name == "Start");
            if (start == null) throw new InvalidOperationException("LogoScene.Start not found");

            ILProcessor il2 = start.Body.GetILProcessor();
            il2.InsertBefore(start.Body.Instructions[0], il2.Create(OpCodes.Call, onLogoStart));

            string temp = asmPath + ".novr.tmp";
            assembly.Write(temp);
            assembly.Dispose();

            using (var check = AssemblyDefinition.ReadAssembly(temp, new ReaderParameters { InMemory = true }))
                check.Dispose();

            File.Copy(temp, asmPath, true);
            File.Delete(temp);
        }
    }
}
