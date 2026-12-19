using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GXCleanerFiveM
{
    internal sealed class Entry
    {
        internal readonly string Path;
        internal readonly bool Folder;
        internal readonly DateTime Written;
        internal readonly long Size;

        internal Entry(FileSystemInfo info)
        {
            Path = info.FullName;
            Folder = info is DirectoryInfo;
            Written = info.LastWriteTimeUtc;
            Size = Folder ? 0 : ((FileInfo)info).Length;
        }
    }

    internal sealed class CleanTarget
    {
        internal string Game, Root, Display, Error;
        internal bool Selected, Done;
        internal readonly List<Entry> Entries = new List<Entry>();
        internal long Size { get { return Entries.Sum(e => e.Size); } }
        internal bool Folder { get { return Entries.Last().Folder; } }
        internal bool Citizen { get { return Game == "FiveM" && Display == "citizen"; } }
    }

    internal sealed class Scan
    {
        internal readonly List<CleanTarget> Items = new List<CleanTarget>();
        internal readonly List<string> Warnings = new List<string>();
    }

    internal static class Cleaner
    {
        internal static string RunningGame()
        {
            foreach (Process p in Process.GetProcesses())
            using (p)
            {
                try
                {
                    string name = p.ProcessName;
                    if (name.StartsWith("FiveM", StringComparison.OrdinalIgnoreCase)) return "FiveM";
                    if (Regex.IsMatch(name, @"^(GTA5(_Enhanced)?|PlayGTAV)$", RegexOptions.IgnoreCase)) return "GTA V";
                }
                catch (InvalidOperationException) { }
            }
            return null;
        }

        static IEnumerable<string> Shortcuts(DirectoryInfo dir, int depth)
        {
            if (depth > 5) yield break;
            FileSystemInfo[] entries;
            try
            {
                if ((dir.Attributes & FileAttributes.ReparsePoint) != 0) yield break;
                entries = dir.GetFileSystemInfos();
            }
            catch { yield break; }
            foreach (var item in entries)
            {
                if (item is DirectoryInfo)
                {
                    foreach (var link in Shortcuts((DirectoryInfo)item, depth + 1)) yield return link;
                }
                else if (item.Extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase)) yield return item.FullName;
            }
        }

        static bool ValidRoot(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !Regex.IsMatch(path, @"^[A-Za-z]:\\") || !Directory.Exists(path)) return false;
            if (new DriveInfo(path.Substring(0, 3)).DriveType == DriveType.Network) return false;
            if (new DirectoryInfo(path).Parent == null) return false;
            CheckPath(path);
            return true;
        }

        static void CheckPath(string path)
        {
            for (string current = path; current != null; current = Path.GetDirectoryName(current))
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Link ou junção de pastas. Escolha a pasta real.");
        }

        internal static string FindFiveMApp(string providedPath)
        {
            var candidates = new List<string>();
            AddFiveMPathCandidates(candidates, providedPath);

            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            AddLocalAppDataCandidates(candidates, local);

            try
            {
                foreach (var p in Process.GetProcesses())
                {
                    try
                    {
                        using (p) if (p.ProcessName.StartsWith("FiveM", StringComparison.OrdinalIgnoreCase))
                            AddFiveMPathCandidates(candidates, p.MainModule.FileName);
                    }
                    catch { }
                }
            }
            catch { }

            string known = candidates.FirstOrDefault(IsFiveMApp);
            if (known != null) return Path.GetFullPath(known);
            AddShortcutCandidates(candidates);
            AddRegistryCandidates(candidates);

            foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed))
            {
                AddFiveMPathCandidates(candidates, Path.Combine(drive.RootDirectory.FullName, "FiveM"));
                AddFiveMPathCandidates(candidates, Path.Combine(drive.RootDirectory.FullName, "Games", "FiveM"));
                AddFiveMPathCandidates(candidates, Path.Combine(drive.RootDirectory.FullName, "Jogos", "FiveM"));
            }

            foreach (var candidate in candidates.Where(s => !String.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (IsFiveMApp(candidate)) return Path.GetFullPath(candidate);
            }

            return null;
        }

        static void AddFiveMPathCandidates(List<string> list, string path)
        {
            if (String.IsNullOrWhiteSpace(path)) return;
            string clean = Environment.ExpandEnvironmentVariables(path.Trim().Trim('"'));
            list.Add(clean);

            if (clean.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                clean = Path.GetDirectoryName(clean);
                if (!String.IsNullOrWhiteSpace(clean)) list.Add(clean);
            }

            if (!String.IsNullOrWhiteSpace(clean))
            {
                list.Add(Path.Combine(clean, "FiveM.app"));
                list.Add(Path.Combine(clean, "FiveM", "FiveM.app"));
            }
        }

        static void AddLocalAppDataCandidates(List<string> list, string local)
        {
            AddFiveMPathCandidates(list, Path.Combine(local, "FiveM"));
            AddFiveMPathCandidates(list, Path.Combine(local, "FFiveM2", "FiveM"));
            AddFiveMPathCandidates(list, Path.Combine(local, "CitizenFX"));
        }

        static void AddShortcutCandidates(List<string> list)
        {
            try
            {
                var roots = new[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                    Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu)
                }.Where(Directory.Exists);

                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return;
                dynamic shell = Activator.CreateInstance(shellType);
                foreach (string root in roots)
                {
                    foreach (string link in Shortcuts(new DirectoryInfo(root), 0))
                    {
                        if (!Regex.IsMatch(Path.GetFileName(link), "FiveM|CitizenFX", RegexOptions.IgnoreCase)) continue;
                        try
                        {
                            dynamic shortcut = shell.CreateShortcut(link);
                            AddFiveMPathCandidates(list, shortcut.TargetPath);
                            AddFiveMPathCandidates(list, shortcut.WorkingDirectory);
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        static void AddRegistryCandidates(List<string> list)
        {
            string[] roots =
            {
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall",
                @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };

            foreach (var baseKey in new[] { Registry.CurrentUser, Registry.LocalMachine })
            {
                foreach (string root in roots)
                {
                    try
                    {
                        using (var key = baseKey.OpenSubKey(root))
                        {
                            if (key == null) continue;
                            foreach (string name in key.GetSubKeyNames())
                            {
                                using (var sub = key.OpenSubKey(name))
                                {
                                    if (sub == null) continue;
                                    string display = Convert.ToString(sub.GetValue("DisplayName"));
                                    string install = Convert.ToString(sub.GetValue("InstallLocation"));
                                    string icon = Convert.ToString(sub.GetValue("DisplayIcon"));
                                    string all = (display + " " + install + " " + icon);
                                    if (Regex.IsMatch(all, "FiveM|CitizenFX", RegexOptions.IgnoreCase))
                                    {
                                        AddFiveMPathCandidates(list, install);
                                        AddFiveMPathCandidates(list, icon);
                                    }
                                }
                            }
                        }
                    }
                    catch { }
                }
            }
        }

        internal static bool IsFiveMApp(string path)
        {
            try { return ValidRoot(path) && File.Exists(Path.Combine(path, "CitizenFX.ini")); }
            catch { return false; }
        }

        internal static bool IsGtaFolder(string path)
        {
            try
            {
                return ValidRoot(path) &&
                    (File.Exists(Path.Combine(path, "GTA5.exe")) ||
                     File.Exists(Path.Combine(path, "PlayGTAV.exe")) ||
                     File.Exists(Path.Combine(path, "GTA5_Enhanced.exe")));
            }
            catch { return false; }
        }

        internal static string FindGta(string fiveM)
        {
            string gta = String.IsNullOrEmpty(fiveM) ? null : GetGtaPathFromCitizenFxIni(Path.Combine(fiveM, "CitizenFX.ini"));
            if (IsGtaFolder(gta)) return gta;

            foreach (string keyPath in new[] { @"SOFTWARE\WOW6432Node\Rockstar Games\Grand Theft Auto V", @"SOFTWARE\Rockstar Games\Grand Theft Auto V" })
            {
                try
                {
                    using (var key = Registry.LocalMachine.OpenSubKey(keyPath))
                    {
                        if (key == null) continue;
                        foreach (string value in new[] { "InstallFolder", "InstallFolderSteam", "InstallFolderEpic" })
                        {
                            string path = Convert.ToString(key.GetValue(value)).Trim().Trim('"');
                            if (IsGtaFolder(path)) return Path.GetFullPath(path);
                        }
                    }
                }
                catch { }
            }

            foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed))
            {
                foreach (var parent in new[] { @"Program Files (x86)\Steam\steamapps\common", @"SteamLibrary\steamapps\common",
                    @"Program Files\Rockstar Games", @"Rockstar Games", "Games", "Jogos" })
                foreach (var folder in new[] { "Grand Theft Auto V", "Grand Theft Auto V Enhanced", "Grand Theft Auto V Legacy" })
                {
                    string path = Path.Combine(drive.RootDirectory.FullName, parent, folder);
                    if (IsGtaFolder(path)) return path;
                }
                foreach (var folder in new[] { @"Program Files\Epic Games\GTAV", @"Epic Games\GTAV" })
                {
                    string path = Path.Combine(drive.RootDirectory.FullName, folder);
                    if (IsGtaFolder(path)) return path;
                }
            }
            return null;
        }

        static string GetGtaPathFromCitizenFxIni(string iniPath)
        {
            try
            {
                foreach (string line in File.ReadAllLines(iniPath))
                {
                    var match = Regex.Match(line.Trim(), @"^(IVPath|GTAVPath|GTAPath)\s*=\s*(.+)$", RegexOptions.IgnoreCase);
                    if (match.Success)
                    {
                        string path = match.Groups[2].Value.Trim().Trim('"');
                        if (IsGtaFolder(path)) return Path.GetFullPath(path);
                    }
                }
            }
            catch { }
            return null;
        }

        static readonly string[] gtaItems =
            {
                "mods",
                "scripts",
                "plugins",
                "reshade-shaders",
                "enbseries",
                "shaderinput",
                "menyooStuff",
                "QuantV",
                "NVE",
                "NaturalVision Evolved",
                "d3d11.dll",
                "d3d12.dll",
                "dxgi.dll",
                "dinput8.dll",
                "ScriptHookV.dll",
                "ScriptHookVDotNet.asi",
                "ScriptHookVDotNet2.dll",
                "ScriptHookVDotNet3.dll",
                "NativeTrainer.asi",
                "Menyoo.asi",
                "OpenIV.asi",
                "openCameraV.asi",
                "HeapAdjuster.asi",
                "PackfileLimitAdjuster.asi",
                "Gameconfig.xml",
                "ReShade.ini",
                "ReShade.log",
                "ReShadePreset.ini",
                "enblocal.ini",
                "enbseries.ini",
                "enbfeeder.ini",
                "enbfeeder.asi",
                "enbseries.h",
                "enbadaptation.fx",
                "enbbloom.fx",
                "enbeffect.fx",
                "enbeffectpostpass.fx",
                "enbeffectprepass.fx",
                "enblens.fx",
                "enblightsprite.fx",
                "OpenIV.log",
                "openCameraV.log"
            };




        static readonly string[] fiveItems = {
            "mods", "plugins", "reshade-shaders", "ReShade", "ShaderCache", @"CitizenFX\cache\priv", "citizen"
        };

        internal static Scan Analyze(string five, string gta)
        {
            var scan = new Scan();
            if (five != null) Collect(scan, "FiveM", five, fiveItems);
            if (gta != null) Collect(scan, "GTA V", gta, gtaItems);
            return scan;
        }

        static void Collect(Scan scan, string game, string root, string[] names)
        {
            if (!(game == "FiveM" ? IsFiveMApp(root) : IsGtaFolder(root)))
            {
                scan.Warnings.Add(game + " • Pasta inválida ou indisponível. Selecione a instalação novamente.");
                return;
            }
            root = Path.GetFullPath(root).TrimEnd('\\');
            foreach (string name in names)
            {
                try
                {
                    string path = root;
                    foreach (string part in name.Split('\\'))
                    {
                        path = Path.Combine(path, part);
                        CheckPath(path);
                    }
                    bool folder = (File.GetAttributes(path) & FileAttributes.Directory) != 0;
                    if (folder != (game == "FiveM" || !Path.HasExtension(name)))
                        throw new IOException("Tipo de item inesperado.");
                    if (game == "FiveM" && (name == "mods" || name == "plugins"))
                    {
                        foreach (var entry in new DirectoryInfo(path).GetFileSystemInfos().OrderBy(e => e.Name))
                            Add(scan, game, root, entry);
                    }
                    else Add(scan, game, root, folder ? (FileSystemInfo)new DirectoryInfo(path) : new FileInfo(path));
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
                catch (Exception ex) { scan.Warnings.Add(game + " • " + name + " — " + ex.Message); }
            }
        }

        static void Add(Scan scan, string game, string root, FileSystemInfo info)
        {
            try
            {
                var target = new CleanTarget { Game = game, Root = root, Display = info.FullName.Substring(root.Length + 1) };
                Snapshot(info, target.Entries);
                target.Selected = !target.Citizen;
                scan.Items.Add(target);
            }
            catch (Exception ex) { scan.Warnings.Add(game + " • " + info.Name + " — " + ex.Message); }
        }

        // Os filhos vêm primeiro. Uma pasta só sai depois de ficar vazia.
        static void Snapshot(FileSystemInfo info, List<Entry> entries)
        {
            if ((info.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Link ou junção ignorado por segurança.");
            if (info is DirectoryInfo)
                foreach (var child in ((DirectoryInfo)info).GetFileSystemInfos().OrderBy(e => e.Name, StringComparer.Ordinal))
                    Snapshot(child, entries);
            entries.Add(new Entry(info));
        }

        internal static string Remove(CleanTarget target)
        {
            if (!target.Selected || target.Done) return "Item fora da seleção.";
            try
            {
                if (!(target.Game == "FiveM" ? IsFiveMApp(target.Root) : IsGtaFolder(target.Root)))
                    return "Instalação indisponível. Analise novamente.";
                string path = Path.GetFullPath(Path.Combine(target.Root, target.Display));
                if (!path.StartsWith(target.Root + "\\", StringComparison.OrdinalIgnoreCase) || path != target.Entries.Last().Path)
                    return "Caminho inválido.";
                CheckPath(path);
                var now = new List<Entry>();
                Snapshot(target.Folder ? (FileSystemInfo)new DirectoryInfo(path) : new FileInfo(path), now);
                if (target.Entries.Count != now.Count || !target.Entries.Zip(now, (a,b) =>
                    a.Path == b.Path && a.Folder == b.Folder && a.Size == b.Size && a.Written == b.Written).All(same => same))
                    return "O conteúdo mudou. Analise novamente.";

                foreach (var item in target.Entries)
                {
                    CheckPath(item.Path);
                    if (item.Folder) Directory.Delete(item.Path, false);
                    else
                    {
                        var file = new FileInfo(item.Path);
                        if (file.Length != item.Size || file.LastWriteTimeUtc != item.Written)
                            return "Arquivo alterado. Analise novamente.";
                        file.Delete();
                    }
                }
                return null;
            }
            catch (UnauthorizedAccessException) { return "Acesso negado. Verifique as permissões."; }
            catch (FileNotFoundException) { return "Arquivo não encontrado. Analise novamente."; }
            catch (DirectoryNotFoundException) { return "Pasta não encontrada. Analise novamente."; }
            catch (Exception ex) { return ex.Message; }
        }
    }
}
