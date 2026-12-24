using System;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Xml.Linq;
using static System.IO.Path;

static class PackTests
{
    static void Check(bool ok, string reason)
    {
        if (!ok) throw new Exception(reason);
        Console.WriteLine("OK " + reason);
    }

    static void Invalid(Action action, string reason)
    {
        try { action(); }
        catch (InvalidDataException) { Check(true, reason); return; }
        throw new Exception("Unexpected success: " + reason);
    }

    static void RoundTrip()
    {
        string root = Combine(GetTempPath(), "claudius-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var source = XElement.Parse("<project baseline='test'><row kind='campaign' key='name' scenario='' id=''>" +
                "<source>Colony</source><translation/></row><row kind='message' key='text' scenario='Ostia' id='intro'>" +
                "<source>Intro</source><translation/></row></project>");
            var project = new Packs.Project(source, "fr");
            string file = Combine(root, "sample.zip");
            project.Rows[0].Element("translation").Value = "La cité & le port";
            project.Save(file);
            var result = Packs.Project.Read(file, source);
            result.Render(root);
            Check(XElement.Load(Combine(root, "campaign.xml")).Element("name").Value == "La cité & le port", "accented metadata");
            Check(!Directory.Exists(Combine(root, "messages")), "fallback to original message");
            var fresh = new Packs.Project(source, "en");
            fresh.ImportText(Combine(root, "campaign.xml"));
            Check(fresh.Language == "fr" && fresh.Rows[0].Element("translation").Value == "La cité & le port", "legacy XML");
            using (var zip = ZipFile.Open(file, ZipArchiveMode.Update)) zip.CreateEntry("../bad");
            Invalid(() => Packs.Project.Read(file, source), "unrecognized entries");
            using (var zip = ZipFile.Open(Combine(root, "invalid.zip"), ZipArchiveMode.Create))
            using (var writer = new StreamWriter(zip.CreateEntry("pack.xml").Open()))
                writer.Write("<pack baseline='test' locale='fr' version='1'><row index='1'>A</row><row index='1'>B</row></pack>");
            Invalid(() => Packs.Project.Read(Combine(root, "invalid.zip"), source), "duplicate index");
            string folder = Combine(root, "Campaign");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Combine(folder, "Settings.xml"), "<campaign/>");
            string profile = Combine(root, "Profile");
            Check(Words.ReadLanguage(profile) == "en", "launcher defaults to English");
            Words.SaveLanguage(profile, "pt");
            Check(Words.ReadLanguage(profile) == "pt", "Portuguese launcher preference");
            Words.SaveLanguage(profile, "fr");
            Check(Words.ReadLanguage(profile) == "fr", "French launcher preference");
            Words.SaveLanguage(profile, "invalid");
            Check(Words.ReadLanguage(profile) == "en", "unknown launcher language");
            Setup.Import(profile, Combine(folder, "Settings.xml"));
            Invalid(() => Setup.Import(profile, Combine(folder, "Settings.xml")), "existing campaign preserved");
            Check(Setup.Campaigns(profile).Single() == "Campaign", "folder import");
            Invalid(() => Packs.Locale(".."), "unsafe locale");
            Invalid(() => Packs.Leaf("NUL.txt"), "reserved name");
        }
        finally { Directory.Delete(root, true); }
    }

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            RoundTrip();
            return;
        }
        // Use a fresh, disposable profile with an installed custom campaign.
        var manager = new Packs(args[0], args[1], args[2]);
        Check(!Directory.Exists(manager.Root), "isolated test profile");
        var model = manager.Template();
        var project = new Packs.Project(model, "fr");
        Console.WriteLine(project.Rows.Length + " fields " + project.Baseline);
        string file = Combine(manager.Profile, "test.zip");
        Invalid(() => project.Save(file), "empty pack");
        var intro = project.Rows.First(x => (string)x.Attribute("kind") == "message");
        var city = project.Rows.First(x => (string)x.Attribute("kind") == "city");
        var stem = (string)intro.Attribute("scenario");
        var name = project.Rows.First(x => (string)x.Attribute("kind") == "campaign");
        name.Element("translation").Value = "Histoire & cité";
        intro.Element("translation").Value = "Les colons";
        city.Element("translation").Value = "Ostie";
        if (args.Length > 3)
            project.Files[Packs.Project.Key(intro, "speech")] = GetFullPath(args[3]);
        project.Save(file);
        var fresh = manager.Template();
        var imported = Packs.Project.Read(file, fresh);
        Check(imported.Language == "fr" && imported.Rows.Count(r => r.Element("translation").Value != "") == 3, "round trip");
        using (var zip = ZipFile.OpenRead(file))
        {
            Check(zip.Entries.All(e => e.FullName == "pack.xml" || e.FullName.StartsWith("audio/")), "no base data");
        }
        Check(manager.Install(file, lang => false) == null && !manager.Managed("fr"), "cancel installation");
        manager.Install(file, lang => true);
        var dir = Combine(manager.Locales, "fr");
        string xml = Combine(dir, "campaign.xml");
        Check(manager.Managed("fr") && XElement.Load(xml).Element("name").Value == "Histoire & cité", "install");
        Check(XElement.Load(Combine(dir, "messages", stem + ".xml")).Descendants("message").Count() == 1, "partial translation");
        if (args.Length > 3)
            Check(Directory.GetFiles(Combine(dir, "audio")).Length == 1, "WAV attached");
        Check(File.ReadAllText(manager.Options).Trim() == "fr * *" && File.ReadAllBytes(manager.Options)[0] == 'f', "preferences");
        manager.Choose("-", "fr", "*");
        Check(manager.Settings()[1] == "fr", "override voice");
        imported.Rows.First(x => (string)x.Attribute("kind") == "campaign").Element("translation").Value = "Nouveau";
        imported.Save(file);
        manager.Install(file, lang => true);
        Check(XElement.Load(xml).Element("name").Value == "Nouveau" && Directory.GetDirectories(manager.Backup).Length == 1, "update and backup");
        var wrong = manager.Template();
        wrong.SetAttributeValue("baseline", "mismatch");
        Invalid(() => Packs.Project.Read(file, wrong), "version mismatch");
        using (var zip = ZipFile.Open(file, ZipArchiveMode.Update)) zip.CreateEntry("../unsafe");
        Invalid(() => manager.Install(file, lang => true), "unsafe entry");
        Check(!File.Exists(Combine(manager.Root, "unsafe")) && XElement.Load(xml).Element("name").Value == "Nouveau", "unchanged on error");
        Invalid(() => Packs.Locale(".."), "unsafe locale");
        Invalid(() => Packs.Leaf("NUL.txt"), "reserved name");
        manager.Remove("fr");
        Check(!Directory.Exists(dir) && Directory.GetDirectories(manager.Backup).Length == 2 && manager.Settings().All(x => x == "*"), "remove and reset");
        Directory.CreateDirectory(dir);
        Invalid(() => manager.Remove("fr"), "unmanaged files preserved");
    }
}
