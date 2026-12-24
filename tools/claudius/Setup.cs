using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using static System.IO.Path;
using static Words;

static class Setup
{
    public static string FindData(string root)
    {
        if (String.IsNullOrWhiteSpace(root)) return null;
        return new[] { root, Combine(root, "C3") }.FirstOrDefault(Packs.ValidData);
    }

    public static string Discover(string profile)
    {
        string last = Combine(profile, "game-path.txt");
        if (File.Exists(last))
        {
            string saved = FindData(File.ReadAllText(last).Trim());
            if (saved != null) return saved;
        }
        var folders = new List<string> { Packs.Home, @"C:\GOG Games\Caesar 3", @"C:\GOG Games\Caesar III" };
        string programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        folders.Add(Combine(programs, @"GOG Galaxy\Games\Caesar 3"));
        var steam = new List<string> { Combine(programs, "Steam") };
        try
        {
            string registered = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (!String.IsNullOrWhiteSpace(registered)) steam.Add(registered);
            foreach (var baseDir in steam.ToArray())
            {
                string vdf = Combine(baseDir, @"steamapps\libraryfolders.vdf");
                if (!File.Exists(vdf)) continue;
                foreach (var line in File.ReadLines(vdf))
                {
                    var match = Regex.Match(line, "\"path\"\\s+\"([^\"]+)\"");
                    if (match.Success) steam.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
                }
            }
            foreach (var path in new[] { @"SOFTWARE\WOW6432Node\GOG.com\Games", @"SOFTWARE\GOG.com\Games" })
            using (var games = Registry.LocalMachine.OpenSubKey(path))
            {
                if (games == null) continue;
                foreach (var key in games.GetSubKeyNames())
                using (var game = games.OpenSubKey(key))
                {
                    if (game != null && Regex.IsMatch(Convert.ToString(game.GetValue("gameName")), "Caesar (III|3)", RegexOptions.IgnoreCase))
                        folders.Add(Convert.ToString(game.GetValue("path")));
                }
            }
        }
        catch (UnauthorizedAccessException) {}
        catch (IOException) {}
        catch (System.Security.SecurityException) {}
        foreach (var library in steam.Distinct(StringComparer.OrdinalIgnoreCase))
            folders.Add(Combine(library, @"steamapps\common\Caesar 3"));
        return folders.Select(FindData).FirstOrDefault(x => x != null);
    }

    public static void Prepare(string profile, string data)
    {
        Packs.Require(Packs.ValidData(data), T("Selecione a pasta do Caesar III.", "Select your Caesar III folder.", "Sélectionnez le dossier de Caesar III."));
        Packs.CheckPath(profile);
        string config = Combine(profile, "config", "augustus.ini");
        if (!File.Exists(config))
        {
            string dir = T("pt-br", "", "fr");
            string ini = "has_set_user_directories=1\n";
            if (dir != "" && File.Exists(Combine(data, dir, "c3.eng")) && File.Exists(Combine(data, dir, "c3_mm.eng")))
                ini += "ui_language_dir=" + dir + "\n";
            Packs.Atomic(config, file => File.WriteAllText(file, ini, Packs.Utf8));
        }
        string campaigns = Combine(profile, "campaigns");
        Packs.CheckPath(campaigns);
        Directory.CreateDirectory(campaigns);
        string current = Combine(profile, "game-path.txt");
        if (!File.Exists(current) || File.ReadAllText(current) != data)
            Packs.Atomic(current, file => File.WriteAllText(file, data, Packs.Utf8));
    }

    public static IEnumerable<string> Campaigns(string profile)
    {
        string root = Combine(profile, "campaigns");
        if (!Directory.Exists(root)) return new string[0];
        return Directory.GetDirectories(root).Where(p => File.Exists(Combine(p, "Settings.xml")))
            .Concat(Directory.GetFiles(root, "*.campaign")).Select(p => GetFileName(p)).OrderBy(s => s);
    }

    static void CopyFolder(string source, string dest)
    {
        Packs.CheckPath(source);
        Packs.CheckPath(dest);
        Directory.CreateDirectory(dest);
        foreach (var item in Directory.GetFiles(source))
        {
            Packs.CheckPath(item);
            if (GetFileName(item).StartsWith(".", StringComparison.Ordinal)) continue;
            string target = Combine(dest, Packs.Leaf(GetFileName(item)));
            Packs.CheckPath(target);
            File.Copy(item, target);
        }
        foreach (var dir in Directory.GetDirectories(source))
            if (!GetFileName(dir).StartsWith(".", StringComparison.Ordinal)) CopyFolder(dir, Combine(dest, Packs.Leaf(GetFileName(dir))));
    }

    public static string Import(string profile, string file)
    {
        Packs.CheckPath(file);
        bool archive = GetExtension(file).Equals(".campaign", StringComparison.OrdinalIgnoreCase);
        Packs.Require(archive || GetFileName(file).Equals("Settings.xml", StringComparison.OrdinalIgnoreCase));
        var original = archive ? file : GetDirectoryName(file);
        var name = Packs.Leaf(GetFileName(original));
        var target = Combine(profile, "campaigns", name);
        Packs.CheckPath(target);
        if (String.Equals(original, target, StringComparison.OrdinalIgnoreCase)) return name;
        Packs.Require(!File.Exists(target) && !Directory.Exists(target),
            T("Já existe uma campanha com este nome.", "Campaign already present.", "Campagne déjà présente."));
        Packs.Require(!GetFullPath(profile).StartsWith(original + DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
            !String.Equals(original, GetFullPath(profile), StringComparison.OrdinalIgnoreCase));
        Directory.CreateDirectory(Combine(profile, "campaigns"));
        if (archive)
        {
            using (var zip = ZipFile.OpenRead(file))
                Packs.Require(zip.Entries.Any(e => e.FullName.Equals("Settings.xml", StringComparison.OrdinalIgnoreCase)));
            Packs.Atomic(target, tmp => File.Copy(original, tmp));
        }
        else
        {
            string tmp = Combine(profile, "import-" + Guid.NewGuid().ToString("N").Substring(0, 12));
            try
            {
                CopyFolder(original, tmp);
                Directory.Move(tmp, target);
            }
            finally { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); }
        }
        return name;
    }

    public static void Shortcut()
    {
        var path = Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Claudius.lnk");
        Packs.Require(!File.Exists(path), T("O atalho já existe.", "Shortcut already exists.", "Ce raccourci existe déjà."));
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic shortcut = shell.CreateShortcut(path);
        shortcut.TargetPath = Combine(Packs.Home, "Claudius.exe");
        shortcut.WorkingDirectory = Packs.Home;
        shortcut.Save();
    }
}
