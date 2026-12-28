using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using static System.IO.Path;
using static Words;

[assembly: AssemblyTitle("Claudius")]
[assembly: AssemblyProduct("Claudius")]
[assembly: AssemblyVersion("0.1.0.1")]
[assembly: AssemblyFileVersion("0.1.0.1")]
[assembly: AssemblyInformationalVersion(Installation.Version)]

static class Installation
{
    public const string Version = "0.1.0-beta.1+dev";
    public const string BaseRevision = "0f898b2ec";
    public static string CheckLabel { get { return T("Verificar instalação", "Check installation", "Vérifier l’installation"); } }
    public static string Repair { get { return T(
        "Extraia o ZIP completo do Claudius em uma nova pasta. Mantenha seu perfil.",
        "Extract the full Claudius ZIP into a new folder. Keep your profile.",
        "Extrayez le ZIP complet de Claudius dans un nouveau dossier. Gardez votre profil."); } }

    public static void RequireBinaries()
    {
        using (var data = typeof(Installation).Assembly.GetManifestResourceStream("Claudius.Package"))
        {
            Packs.Require(data != null, Repair);
            using (var reader = new StreamReader(data))
            foreach (string file in new[] { "augustus.exe", "SDL2.dll", "SDL2_mixer.dll" })
            {
                string path = Combine(Packs.Home, file);
                string expected = reader.ReadLine();
                string reason = T("Arquivo ausente ou alterado", "Missing or changed file", "Fichier manquant ou modifié")
                    + " — " + file + "\n\n" + Repair;
                Packs.Require(File.Exists(path), reason);
                using (var input = File.OpenRead(path))
                    Packs.Require(Packs.Hash(input) == expected, reason);
            }
        }
    }

    public static int CheckPackage(List<string> lines)
    {
        try
        {
            RequireBinaries();
            var start = new ProcessStartInfo(Combine(Packs.Home, "augustus.exe"), "--check-assets") {
                UseShellExecute = false, WorkingDirectory = Packs.Home, CreateNoWindow = true,
                RedirectStandardOutput = true, StandardOutputEncoding = Packs.Utf8
            };
            using (var process = Process.Start(start))
            {
                var result = process.StandardOutput.ReadToEndAsync();
                if (!process.WaitForExit(60000)) { process.Kill(); throw new TimeoutException(); }
                int issues = 0;
                bool verified = false;
                foreach (string line in result.Result.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] parts = line.Split('\t');
                    if (parts.Length != 2) continue;
                    if (parts[0] == "OK")
                    {
                        lines.Insert(0, T("Motor", "Engine", "Moteur") + "  " + parts[1]);
                        verified = true;
                        continue;
                    }
                    if (++issues > 8) continue;
                    string label;
                    switch (parts[0])
                    {
                        case "optional": label = T("Opcional", "Optional", "Facultatif"); break;
                        case "unexpected": label = T("Arquivo extra", "Unexpected file", "Fichier en trop"); break;
                        case "changed": label = T("Alterado", "Changed", "Modifié"); break;
                        default: label = T("Ausente ou ilegível", "Missing or unreadable", "Absent ou illisible"); break;
                    }
                    lines.Add(label + " — " + (parts[1] == "assets" ? "" : "assets/") + parts[1]);
                }
                if (issues > 8) lines.Add("+ " + (issues - 8));
                if (process.ExitCode != 0 || !verified)
                {
                    if (issues != 0) lines.Add(Repair);
                    else lines.Add(T("O motor não iniciou. Confira o Visual C++ x64 e o pacote.",
                        "Engine check failed. Check the Visual C++ x64 runtime and the package.",
                        "Échec du contrôle. Vérifiez Visual C++ x64 et le paquet."));
                    return 2;
                }
                lines.Add(T("Gráficos e cursores conferidos.", "Graphics and cursors verified.", "Graphismes et curseurs vérifiés."));
                return issues == 0 ? 0 : 1;
            }
        }
        catch (Exception ex) { lines.Add(ex.GetBaseException().Message); return 2; }
    }

    public static void Show(IWin32Window owner, string game, Packs campaign)
    {
        var lines = new List<string>();
        int status = CheckPackage(lines);
        lines.Add("");
        bool found = Packs.ValidData(game);
        lines.Add(found ? "Caesar III — " + game :
            T("Use Localizar jogo e selecione a pasta com c3.eng.", "Use Locate game to select the folder containing c3.eng.",
            "Choisissez le dossier contenant c3.eng avec Choisir le jeu."));
        if (!found) status = 2;
        if (campaign != null && status < 2)
        {
            try
            {
                var source = campaign.Template();
                int missions = source.Elements("row").Select(r => (string)r.Attribute("scenario"))
                    .Where(x => !String.IsNullOrEmpty(x)).Distinct().Count();
                lines.Add(campaign.Campaign + " — " + missions + T(" cenários", " scenarios", " scénarios"));
                foreach (var code in campaign.Settings().Except(new[] { "*", "-" }, StringComparer.OrdinalIgnoreCase)
                    .Except(campaign.Languages(), StringComparer.OrdinalIgnoreCase))
                {
                    status = 1;
                    lines.Add(T("Idioma ausente", "Missing language", "Langue absente") + " — " + code);
                }
            }
            catch (Exception ex) { status = 1; lines.Add(campaign.Campaign + " — " + ex.GetBaseException().Message); }
        }
        lines.Add("");
        lines.Add("Claudius " + Version + "   •   Augustus " + BaseRevision + "   •   Julius");
        lines.Add(Packs.Home);
        string title = status == 0 ? T("Instalação conferida", "Installation verified", "Installation vérifiée")
            : status == 1 ? T("Confira os avisos", "Review warnings", "Consultez les avertissements") : CheckLabel;
        MessageBox.Show(owner, String.Join("\n", lines), title, MessageBoxButtons.OK,
            status == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }
}
