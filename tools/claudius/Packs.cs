using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using static System.IO.Path;
using static Words;

static class Words
{
    public static string Language = "en";

    public static string ReadLanguage(string profile)
    {
        string file = Combine(profile, "launcher-language.txt");
        string code = File.Exists(file) ? File.ReadAllText(file).Trim() : "";
        return code == "pt" || code == "fr" ? code : "en";
    }

    public static void SaveLanguage(string profile, string code)
    {
        Packs.Atomic(Combine(profile, "launcher-language.txt"), file => File.WriteAllText(file, code, Packs.Utf8));
    }

    public static string T(string pt, string en, string fr) { return Language == "pt" ? pt : Language == "fr" ? fr : en; }
}

// Never extract a ZIP entry by its name. Only known rows from the local campaign
// can produce XML. Recordings have generated names and verified sizes and hashes.
sealed class Packs
{
    public readonly string Profile, Campaign, Root, Data;
    public static readonly string Home = AppDomain.CurrentDomain.BaseDirectory;
    public static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    public const string Manager = ".claudius-pack";
    static readonly string[] Channels = { "speech", "background_music" };
    public string Locales { get { return Combine(Root, "localization"); } }
    public string BaseCampaign { get { return Combine(Profile, "campaigns", Campaign); } }
    public string Backup { get { return Combine(Root, "history"); } }
    public string Options { get { return Combine(Root, "languages.txt"); } }

    public Packs(string profile, string campaign, string data)
    {
        Profile = GetFullPath(profile);
        Campaign = Leaf(campaign);
        Root = Combine(Profile, "config", "packs", Campaign);
        Data = data;
        CheckPath(Root);
    }

    public static void Require(bool ok, string reason = null)
    {
        if (!ok) throw new InvalidDataException(reason ?? T("Pacote inválido ou incompatível com a campanha selecionada.",
            "Invalid pack or wrong campaign version.", "Pack invalide ou version incompatible."));
    }

    public static string Leaf(string name)
    {
        Require(!String.IsNullOrWhiteSpace(name) && name.Length < 150 && name.IndexOfAny(GetInvalidFileNameChars()) < 0 &&
            name == name.Trim() && !name.EndsWith(".") && !name.StartsWith(".") &&
            !Regex.IsMatch(name, @"^(con|prn|aux|nul|com\d|lpt\d)(\.|$)", RegexOptions.IgnoreCase));
        return name;
    }

    public static string Locale(string language)
    {
        Require(Regex.IsMatch(language ?? "", @"\A[a-zA-Z]{2,3}(-[a-zA-Z0-9]{2,8}){0,3}\z") && language.Length < 32,
            T("Informe um idioma como fr ou pt-BR.", "Use a language code such as fr or pt-BR.", "Utilisez un code comme fr ou pt-BR."));
        return Leaf(language);
    }

    public static void CheckPath(string path)
    {
        string full = GetFullPath(path);
        Require(full.Length < 248 && Utf8.GetByteCount(full) < 292,
            T("Escolha uma pasta com caminho mais curto.", "Choose a shorter folder path.", "Choisissez un chemin plus court."));
        for (var item = full; item != null; item = GetDirectoryName(item))
        {
            try { Require((File.GetAttributes(item) & FileAttributes.ReparsePoint) == 0, "Link: " + item); }
            catch (FileNotFoundException) {}
            catch (DirectoryNotFoundException) {}
        }
    }

    public static void Atomic(string file, Action<string> write)
    {
        CheckPath(file);
        Directory.CreateDirectory(GetDirectoryName(file));
        string tmp = Combine(GetDirectoryName(file), Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            write(tmp);
            if (File.Exists(file)) File.Replace(tmp, file, null);
            else File.Move(tmp, file);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    public static XElement Xml(Stream stream)
    {
        using (var reader = XmlReader.Create(stream, new XmlReaderSettings {
            XmlResolver = null, DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 16000000 }))
            return XElement.Load(reader, LoadOptions.None);
    }

    public static string Hash(Stream input)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "").ToLowerInvariant();
    }

    public static string Quote(string path)
    {
        Require(!path.Contains("\"") && !path.EndsWith("\\"));
        return "\"" + path + "\"";
    }

    public Process Engine(string options)
    {
        CheckPath(Profile);
        Installation.RequireBinaries();
        Require(Directory.Exists(Combine(Home, "assets")), Installation.Repair);
        Require(ValidData(Data),
            T("Confira a pasta do Caesar III e os arquivos do Claudius.", "Check Caesar III and Claudius files.", "Vérifiez les fichiers de Caesar III et de Claudius."));
        return Process.Start(new ProcessStartInfo(Combine(Home, "augustus.exe"),
            "--profile " + Quote(Profile) + " " + options + " " + Quote(Data)) {
            UseShellExecute = false, WorkingDirectory = Home, CreateNoWindow = !String.IsNullOrEmpty(options)
        });
    }

    public static bool ValidData(string dir)
    {
        return Directory.Exists(dir) && new[] { "c3.eng", "c3_mm.eng", "c3.555", "mission1.pak" }.All(n => File.Exists(Combine(dir, n)));
    }

    public XElement Template()
    {
        CheckPath(BaseCampaign);
        string output = Combine(Profile, "source-" + Guid.NewGuid().ToString("N") + ".xml");
        try
        {
            using (var p = Engine("--campaign-template " + Quote(Campaign) + " " + Quote(output)))
            {
                if (!p.WaitForExit(90000)) { p.Kill(); throw new TimeoutException(); }
                Require(p.ExitCode == 0 && File.Exists(output), T("Falha ao ler a campanha. Confira os cenários.",
                    "Cannot read the campaign. Check the scenario files.", "Lecture impossible. Vérifiez les scénarios."));
            }
            XElement project;
            using (var stream = File.OpenRead(output)) project = Xml(stream);
            Require(project.Name == "project" && (string)project.Attribute("campaign") == Campaign && project.Elements("row").Any());
            // Omit the directory name so the same pack works inside a .campaign file.
            project.SetAttributeValue("campaign", null);
            using (var input = new MemoryStream(Utf8.GetBytes(project.ToString(SaveOptions.DisableFormatting))))
                project.SetAttributeValue("baseline", Hash(input));
            project.SetAttributeValue("campaign", Campaign);
            return project;
        }
        finally { if (File.Exists(output)) File.Delete(output); }
    }

    public sealed class Project
    {
        public readonly XElement[] Rows;
        public readonly string Baseline;
        public string Language;
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
        string archive;

        public Project(XElement source, string language)
        {
            Rows = source.Elements("row").Select(row => new XElement(row)).ToArray();
            Baseline = (string)source.Attribute("baseline");
            Require(!String.IsNullOrEmpty(Baseline));
            Language = language;
        }


        // Older translations are split across XML files. Import text only.
        // Never follow audio references or read paths supplied by a translation.
        public void ImportText(string file)
        {
            Require(GetFileName(file).Equals("campaign.xml", StringComparison.OrdinalIgnoreCase));
            string root = GetDirectoryName(file);
            var documents = new Dictionary<string, XElement>(StringComparer.OrdinalIgnoreCase);
            int count = 0;
            foreach (var row in Rows)
            {
                string kind = (string)row.Attribute("kind"), id = (string)row.Attribute("id");
                string stem = (string)row.Attribute("scenario"), key = (string)row.Attribute("key");
                string path = file;
                if (kind == "city" || kind == "message")
                    path = Combine(root, kind == "city" ? "empire" : "messages", Leaf(stem) + ".xml");
                XElement doc;
                if (!documents.TryGetValue(path, out doc))
                {
                    CheckPath(path);
                    if (!File.Exists(path)) continue;
                    using (var input = File.OpenRead(path)) doc = Xml(input);
                    documents.Add(path, doc);
                    if (path == file)
                    {
                        Require(doc.Name == "campaign_localization");
                        Language = Locale((string)doc.Attribute("language") ?? GetFileName(root));
                    }
                }
                XElement node = doc;
                if (kind == "city")
                    node = doc.Elements("city").FirstOrDefault(city => (string)city.Attribute("object-id") == id &&
                        (string)city.Attribute("source") == row.Element("source").Value);
                else if (kind == "message")
                    node = doc.Elements("message").FirstOrDefault(m => (string)m.Attribute("uid") == id);
                else if (kind != "campaign")
                    node = doc.Elements(kind).FirstOrDefault(x => (string)x.Attribute(kind == "mission" ? "first-scenario" : "file") == stem);
                if (node == null || node.Element(key) == null) continue;
                string value = node.Element(key).Value.Trim();
                if (value.Length == 0) continue;
                row.Element("translation").Value = value;
                count++;
            }
            Require(count > 0);
        }

        public static string Key(XElement row, string channel)
        {
            Require((string)row.Attribute("kind") == "message" && Channels.Contains(channel));
            return (string)row.Attribute("scenario") + "\n" + (string)row.Attribute("id") + "\n" + channel;
        }

        public string Audio(XElement row, string channel)
        {
            string value;
            return Files.TryGetValue(Key(row, channel), out value) ? value : null;
        }

        const long MaxAudio = 96 * 1024 * 1024;
        const long MaxPack = 1024L * 1024 * 1024;

        static void Transfer(Stream input, Stream output, long length)
        {
            byte[] block = new byte[65536];
            while (length > 0)
            {
                int n = input.Read(block, 0, (int)Math.Min(length, block.Length));
                Require(n > 0);
                output.Write(block, 0, n);
                length -= n;
            }
            Require(input.ReadByte() == -1);
        }

        static string Wav(Stream input, long length)
        {
            Require(length >= 44 && length <= MaxAudio);
            byte[] header = new byte[12];
            for (int i = 0; i < header.Length; i++) header[i] = (byte)input.ReadByte();
            Require(Encoding.ASCII.GetString(header, 0, 4) == "RIFF" &&
                Encoding.ASCII.GetString(header, 8, 4) == "WAVE", "WAV");
            input.Position = 0;
            return Hash(input) + ".wav";
        }

        static void ValidateText(XElement row, string value)
        {
            Require(value.Length <= 65535 && !value.Contains("]]>"));
            if ((string)row.Attribute("kind") == "city")
                Require(value.Length <= 49, T("Nome de cidade muito longo", "City name too long", "Nom de ville trop long") + " — " + value);
        }

        public void Save(string file)
        {
            var pack = new XElement("pack", new XAttribute("version", 1),
                new XAttribute("locale", Locale(Language)), new XAttribute("baseline", Baseline));
            Atomic(file, tmp => {
                using (var prior = archive == null || !Files.Values.Any(f => !IsPathRooted(f)) ? null : ZipFile.OpenRead(archive))
                using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
                {
                    var included = new HashSet<string>();
                    var messages = new HashSet<string>();
                    long total = 0;
                    for (int i = 0; i < Rows.Length; i++)
                    {
                        XElement row = Rows[i];
                        string value = row.Element("translation").Value;
                        if (!String.IsNullOrWhiteSpace(value))
                        {
                            ValidateText(row, value);
                            pack.Add(new XElement("row", new XAttribute("index", i), value));
                        }
                        if ((string)row.Attribute("kind") != "message") continue;
                        foreach (string channel in Channels)
                        {
                            string source = Audio(row, channel);
                            if (source == null || !messages.Add(Key(row, channel))) continue;
                            string name;
                            if (IsPathRooted(source))
                            {
                                using (var input = File.OpenRead(source))
                                {
                                    name = Wav(input, input.Length);
                                    if (included.Add(name))
                                    {
                                        Require((total += input.Length) <= MaxPack);
                                        input.Position = 0;
                                        using (var output = zip.CreateEntry("audio/" + name).Open())
                                            input.CopyTo(output);
                                    }
                                }
                            }
                            else
                            {
                                name = source;
                                if (included.Add(name))
                                {
                                    var old = prior.GetEntry("audio/" + name);
                                    Require(old != null && old.Length <= MaxAudio && (total += old.Length) <= MaxPack);
                                    using (var input = old.Open())
                                    using (var output = zip.CreateEntry("audio/" + name).Open())
                                        Transfer(input, output, old.Length);
                                }
                            }
                            pack.Add(new XElement("audio", new XAttribute("index", i),
                                new XAttribute("channel", channel), new XAttribute("file", name)));
                        }
                    }
                    Require(pack.HasElements, T("Traduza pelo menos um campo.", "Translate at least one field.", "Traduisez au moins un champ."));
                    byte[] bytes = Utf8.GetBytes(pack.ToString(SaveOptions.DisableFormatting));
                    Require(bytes.Length <= 16000000);
                    using (var manifest = zip.CreateEntry("pack.xml").Open()) manifest.Write(bytes, 0, bytes.Length);
                }
            });
            archive = file;
        }

        public static Project Read(string file, XElement source, string staging = null)
        {
            var project = new Project(source, null) { archive = file };
            using (var zip = ZipFile.OpenRead(file))
            {
                var manifest = zip.GetEntry("pack.xml");
                Require(manifest != null && manifest.Length <= 16000000 && zip.Entries.Count <= project.Rows.Length * 2 + 1);
                XElement pack;
                using (var stream = manifest.Open())
                using (var buffer = new MemoryStream())
                {
                    Transfer(stream, buffer, manifest.Length);
                    buffer.Position = 0;
                    pack = Xml(buffer);
                }
                Require(pack.Name == "pack" && (string)pack.Attribute("version") == "1" && pack.HasElements);
                Require((string)pack.Attribute("baseline") == project.Baseline,
                    T("A campanha ou versão é diferente da usada para criar este ZIP.",
                      "This ZIP is for another campaign or version.", "Ce ZIP concerne une autre campagne ou version."));
                project.Language = Locale((string)pack.Attribute("locale"));
                var names = new HashSet<string> { "pack.xml" };
                var indexes = new HashSet<int>();
                foreach (var item in pack.Elements())
                {
                    int index;
                    Require(Int32.TryParse((string)item.Attribute("index"), out index) &&
                        index >= 0 && index < project.Rows.Length && !item.HasElements);
                    var row = project.Rows[index];
                    if (item.Name == "row")
                    {
                        Require(indexes.Add(index) && !String.IsNullOrWhiteSpace(item.Value));
                        ValidateText(row, item.Value);
                        row.Element("translation").Value = item.Value;
                    }
                    else
                    {
                        string name = (string)item.Attribute("file");
                        Require(item.Name == "audio" && Regex.IsMatch(name ?? "", @"\A[a-f0-9]{64}\.wav\z"));
                        string key = Key(row, (string)item.Attribute("channel"));
                        Require(!project.Files.ContainsKey(key));
                        project.Files.Add(key, name);
                        names.Add("audio/" + name);
                    }
                }
                long total = 0;
                foreach (var entry in zip.Entries)
                {
                    Require(names.Remove(entry.FullName));
                    if (entry == manifest) continue;
                    Require(entry.Length <= MaxAudio && (total += entry.Length) <= MaxPack);
                    using (var input = entry.Open())
                    using (var bytes = new MemoryStream())
                    {
                        Transfer(input, bytes, entry.Length);
                        bytes.Position = 0;
                        string name = Wav(bytes, entry.Length);
                        Require("audio/" + name == entry.FullName);
                        if (staging != null)
                        {
                            string path = Combine(staging, "audio", name);
                            CheckPath(path);
                            Directory.CreateDirectory(GetDirectoryName(path));
                            using (var output = File.Create(path)) bytes.WriteTo(output);
                        }
                    }
                }
                Require(names.Count == 0);
            }
            return project;
        }

        static XElement Child(XElement parent, string type, string attribute, string id)
        {
            var child = parent.Elements(type).FirstOrDefault(x => (string)x.Attribute(attribute) == id);
            if (child == null)
            {
                child = new XElement(type, new XAttribute(attribute, id));
                parent.Add(child);
            }
            return child;
        }

        public void Render(string staging)
        {
            var documents = new Dictionary<string, XElement>(StringComparer.OrdinalIgnoreCase);
            Func<string, string, XElement> document = (path, root) => {
                XElement element;
                if (!documents.TryGetValue(path, out element))
                {
                    element = new XElement(root, new XAttribute("version", 1));
                    if (root != "empire_localization") element.Add(new XAttribute("language", Language));
                    documents.Add(path, element);
                }
                return element;
            };
            var media = new HashSet<string>();
            foreach (var row in Rows)
            {
                string kind = (string)row.Attribute("kind"), id = (string)row.Attribute("id");
                string stem = (string)row.Attribute("scenario"), key = (string)row.Attribute("key");
                string text = row.Element("translation").Value;
                if (kind != "campaign") Leaf(stem);
                if (kind == "message")
                {
                    foreach (string channel in Channels)
                    {
                        string name = Audio(row, channel);
                        if (name == null || !media.Add(Key(row, channel))) continue;
                        var parent = document("media/" + stem + ".xml", "media_localization");
                        Child(parent, "message", "uid", id).Add(new XElement(channel, new XAttribute("filename", Leaf(name))));
                        document("messages/" + stem + ".xml", "localization");
                    }
                }
                if (String.IsNullOrWhiteSpace(text)) continue;
                XElement node;
                if (kind == "message")
                {
                    node = Child(document("messages/" + stem + ".xml", "localization"), "message", "uid", id);
                }
                else if (kind == "city")
                {
                    node = Child(document("empire/" + stem + ".xml", "empire_localization"), "city", "object-id", id);
                    node.SetAttributeValue("source", row.Element("source").Value);
                }
                else
                {
                    node = document("campaign.xml", "campaign_localization");
                    if (kind == "mission") node = Child(node, kind, "first-scenario", stem);
                    else if (kind == "scenario") node = Child(node, kind, "file", stem);
                    else Require(kind == "campaign");
                }
                Require(node.Element(key) == null);
                node.Add(new XElement(key, new XCData(text)));
            }
            foreach (var pair in documents)
            {
                string file = Combine(staging, pair.Key);
                CheckPath(file);
                Directory.CreateDirectory(GetDirectoryName(file));
                using (var writer = XmlWriter.Create(file, new XmlWriterSettings { Encoding = Utf8, NewLineChars = "\n" }))
                    pair.Value.Save(writer);
            }
        }
    }

    public IEnumerable<string> Languages()
    {
        var all = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        if (Directory.Exists(Locales))
            foreach (string dir in Directory.GetDirectories(Locales)) all.Add(GetFileName(dir));
        string builtIn = Combine(BaseCampaign, "localization");
        if (Directory.Exists(builtIn))
            foreach (string dir in Directory.GetDirectories(builtIn)) all.Add(GetFileName(dir));
        else if (File.Exists(BaseCampaign))
        {
            using (var zip = ZipFile.OpenRead(BaseCampaign))
            foreach (var item in zip.Entries)
            {
                var parts = item.FullName.Split('/');
                if (parts.Length >= 3 && parts[0] == "localization") all.Add(parts[1]);
            }
        }
        return all.Where(x => Regex.IsMatch(x, @"\A[a-zA-Z0-9_-]{2,31}\z") &&
            !Regex.IsMatch(x, @"^(con|prn|aux|nul|com\d|lpt\d)$", RegexOptions.IgnoreCase));
    }

    public string[] Settings()
    {
        if (File.Exists(Options))
        {
            string[] parts = File.ReadAllText(Options, Utf8).Trim().Split(' ');
            if (parts.Length == 3 && parts.All(s => Regex.IsMatch(s, @"\A([*-]|[a-zA-Z0-9_-]{2,31})\z"))) return parts;
        }
        return new[] { "*", "*", "*" };
    }

    public void Choose(params string[] codes)
    {
        var allowed = Languages().Concat(new[] { "*", "-" }).ToList();
        Require(codes.Length == 3 && codes.All(c => allowed.Contains(c, StringComparer.OrdinalIgnoreCase)));
        Atomic(Options, tmp => File.WriteAllText(tmp, String.Join(" ", codes) + "\n", Utf8));
    }

    public bool Managed(string language)
    {
        return File.Exists(Combine(Locales, Leaf(language), Manager));
    }

    // Rotate only directories created by Claudius. Keep the previous version on disk.
    void Swap(string language, string staging)
    {
        string target = Combine(Locales, Locale(language));
        CheckPath(target);
        string previous = null;
        if (Directory.Exists(target))
        {
            Require(Managed(language));
            Directory.CreateDirectory(Backup);
            previous = Combine(Backup, language + "-" + Guid.NewGuid().ToString("N"));
            CheckPath(previous);
            Directory.Move(target, previous);
        }
        else Require(staging != null);
        try
        {
            string[] current = Settings();
            if (staging != null)
            {
                Directory.Move(staging, target);
                current[0] = language;
            }
            else
            {
                for (int i = 0; i < current.Length; i++)
                    if (String.Equals(current[i], language, StringComparison.OrdinalIgnoreCase)) current[i] = "*";
            }
            var available = Languages().ToList();
            for (int i = 0; i < current.Length; i++)
                if (current[i] != "-" && !available.Contains(current[i], StringComparer.OrdinalIgnoreCase)) current[i] = "*";
            Choose(current);
        }
        catch
        {
            if (staging != null && !Directory.Exists(staging) && Directory.Exists(target)) Directory.Move(target, staging);
            if (previous != null) Directory.Move(previous, target);
            throw;
        }
    }

    public void Remove(string language) { Swap(language, null); }

    public string Install(string file, Func<string, bool> confirm)
    {
        var source = Template();
        string stage = Combine(Root, "new-" + Guid.NewGuid().ToString("N").Substring(0, 12));
        CheckPath(stage);
        Directory.CreateDirectory(stage);
        try
        {
            var project = Project.Read(file, source, stage);
            if (!confirm(project.Language)) return null;
            project.Render(stage);
            File.WriteAllText(Combine(stage, Manager), project.Baseline, Utf8);
            CheckPath(Locales);
            Directory.CreateDirectory(Locales);
            Swap(project.Language, stage);
            return project.Language;
        }
        finally { if (Directory.Exists(stage)) Directory.Delete(stage, true); }
    }
}
