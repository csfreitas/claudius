using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using static System.IO.Path;
using static Words;

class ScreenForm : Form
{
    static readonly Image Coin = Image.FromStream(typeof(ScreenForm).Assembly.GetManifestResourceStream("Claudius.Coin"));
    protected static readonly Color Wine = Color.FromArgb(109, 24, 34);
    protected static readonly Color Ink = Color.FromArgb(44, 46, 51);
    protected const string ZipFilter = "Claudius (*.zip)|*.zip";
    protected ScreenForm(string title, int width, int height)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        ForeColor = Ink;
        BackColor = Color.FromArgb(248, 246, 241);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        ClientSize = new Size(width, height);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    }

    protected TControl Place<TControl>(TControl control, int x, int y, int width, int height = 30) where TControl : Control
    {
        control.SetBounds(x, y, width, height);
        Controls.Add(control);
        return control;
    }

    protected Label Caption(string text, int x, int y, int width, int height = 28, bool bold = false)
    {
        return Place(new Label { Text = text, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false,
            Font = bold ? new Font(Font, FontStyle.Bold) : Font }, x, y, width, height);
    }

    protected Label Banner(string text, int width, int rightMargin = 25)
    {
        var banner = Caption("", 0, 0, width, 56);
        banner.BackColor = Wine;
        var emblem = new PictureBox { Image = Coin, SizeMode = PictureBoxSizeMode.Zoom, Parent = banner };
        emblem.SetBounds(22, 6, 44, 44);
        var name = Caption("CLAUDIUS", 78, 0, 162, 56);
        name.Font = new Font("Georgia", 18, FontStyle.Bold);
        name.ForeColor = Color.FromArgb(255, 219, 140);
        name.Parent = banner;
        var section = Caption(text, 245, 0, width - 245 - rightMargin, 56);
        section.Font = new Font("Segoe UI Semibold", 13);
        section.ForeColor = Color.White;
        section.AutoEllipsis = true;
        section.Parent = banner;
        return banner;
    }

    protected Button ActionButton(string text, int x, int y, int width, Action action, bool primary = false)
    {
        var button = Place(new Button { Text = text, FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Wine : Color.White, ForeColor = primary ? Color.White : Ink,
            UseMnemonic = false }, x, y, width, 35);
        button.FlatAppearance.BorderColor = primary ? Wine : Color.FromArgb(195, 190, 181);
        button.Click += (s, e) => Run(action);
        return button;
    }

    protected void Run(Action action)
    {
        try { UseWaitCursor = true; action(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Claudius", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        finally { UseWaitCursor = false; }
    }

    protected bool Confirm(string question)
    {
        return MessageBox.Show(this, question, "Claudius", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    protected string Pick(string filter)
    {
        using (var d = new OpenFileDialog { Filter = filter, RestoreDirectory = true })
            return d.ShowDialog(this) == DialogResult.OK ? d.FileName : null;
    }
}

sealed class About : ScreenForm
{
    public static string Title { get { return T("Sobre", "About", "À propos"); } }

    public About() : base(Title + " Claudius", 532, 237)
    {
        Banner(Title, 532);
        Caption("Claudius " + Installation.Version, 26, 70, 480, 28, true);
        Caption(T("Baseado em", "Based on", "Basé sur") + " Augustus " + Installation.BaseRevision +
            T(" e Julius", " and Julius", " et Julius"), 26, 99, 480);
        Caption(T("Desenvolvido com apoio do OpenAI Codex.", "Developed with help from OpenAI Codex.",
            "Développé avec l’aide d’OpenAI Codex."), 26, 128, 480);
        const string project = "https://github.com/csfreitas/claudius";
        ActionButton("GitHub", 26, 178, 118, () => Process.Start(project));
        ActionButton(T("Relatar problema", "Report a problem", "Signaler un problème"), 156, 178, 220,
            () => Process.Start(project + "/issues/new/choose"));
        CancelButton = ActionButton(T("Fechar", "Close", "Fermer"), 388, 178, 118, Close, true);
    }
}

sealed class Launcher : ScreenForm
{
    readonly ComboBox campaigns = new ComboBox();
    readonly ComboBox[] lists = { new ComboBox(), new ComboBox(), new ComboBox() };
    readonly Label note;
    readonly TextBox location;
    readonly Button install, remove, apply, create, edit, import, play;
    readonly string profile;
    string game;
    bool reloadLanguage;
    string currentCampaign;
    string[] codes;
    Packs manager;

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--check-installation")
        {
            var lines = new System.Collections.Generic.List<string>();
            Environment.ExitCode = Installation.CheckPackage(lines);
            Console.WriteLine(String.Join("\n", lines));
            return;
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            bool embedded = args.Length == 3 && args[0] == "--manage";
            string path = embedded ? args[1] : Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Claudius", "Profile");
            Language = ReadLanguage(path);
            string selected = embedded ? args[2] : null;
            while (true)
            {
                using (var form = new Launcher(path, embedded ? selected ?? "" : null))
                {
                    if (!embedded && selected != null) form.campaigns.SelectedItem = selected;
                    Application.Run(form);
                    if (!form.reloadLanguage) break;
                    selected = form.currentCampaign;
                }
            }
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Claudius", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    public Launcher(string path, string selected) : base("Claudius " + Installation.Version, 750, 552)
    {
        profile = GetFullPath(path);
        bool embedded = selected != null;
        game = embedded ? (Setup.FindData(Environment.CurrentDirectory) ?? Setup.Discover(profile)) : Setup.Discover(profile);
        if (!embedded && game != null) Setup.Prepare(profile, game);
        var banner = Banner(T("Campanhas", "Campaigns", "Campagnes"), 750, 220);
        var language = Place(new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList,
            AccessibleName = T("Idioma do gerenciador", "Launcher language", "Langue du lanceur") }, 540, 14, 184);
        string[] languages = { "en", "pt", "fr" };
        language.Items.AddRange(new[] { "English", "Português (Brasil)", "Français" });
        language.SelectedIndex = Array.IndexOf(languages, Language);
        language.Font = Font;
        language.Parent = banner;
        language.SelectionChangeCommitted += (s, e) => Run(() => {
            string code = languages[language.SelectedIndex];
            if (Language == code) return;
            SaveLanguage(profile, code);
            Language = code;
            currentCampaign = campaigns.SelectedItem as string;
            reloadLanguage = true;
            Close();
        });
        Caption("Caesar III", 26, 69, 260, 28, true);
        var about = Place(new LinkLabel { Text = About.Title, LinkColor = Wine,
            TextAlign = ContentAlignment.MiddleRight }, 572, 66, 152, 28);
        about.LinkClicked += (s, e) => { using (var dialog = new About()) dialog.ShowDialog(this); };
        location = Place(new TextBox { Text = game, ReadOnly = true, TabStop = false }, 26, 101, 534);
        ActionButton(T("Localizar jogo", "Locate game", "Choisir le jeu"), 572, 96, 152, Browse).Enabled = !embedded;
        Caption(T("Campanha personalizada", "Custom campaign", "Campagne personnalisée"), 26, 139, 404, 28, true);
        campaigns.DropDownStyle = ComboBoxStyle.DropDownList;
        Place(campaigns, 26, 172, 450);
        ActionButton(T("Adicionar campanha", "Add campaign", "Ajouter une campagne"), 488, 167, 236, AddCampaign).Enabled = !embedded;
        install = ActionButton(T("Instalar ou atualizar ZIP", "Install or update ZIP", "Installer ou mettre à jour"), 26, 216, 230, Install, true);
        remove = ActionButton(T("Remover pacote", "Remove pack", "Retirer le pack"), 267, 216, 230, Remove);
        apply = ActionButton(T("Aplicar idiomas", "Apply languages", "Appliquer les langues"), 508, 216, 216, SaveChoices);
        var names = new[] { T("Texto", "Text", "Texte"), T("Voz", "Voice", "Voix"), T("Música", "Music", "Musique") };
        for (int i = 0; i < 3; i++)
        {
            Caption(names[i], 26 + i * 237, 263, 218, 26, true);
            lists[i].DropDownStyle = ComboBoxStyle.DropDownList;
            Place(lists[i], 26 + i * 237, 294, 224);
        }
        note = Caption("", 26, 325, 698, 46);
        note.ForeColor = Wine;
        Caption(T("Para tradutores", "For translators", "Pour les traducteurs"), 26, 380, 460, 26, true);
        create = ActionButton(T("Nova tradução", "New translation", "Nouvelle traduction"), 26, 412, 230, () => Edit(false));
        edit = ActionButton(T("Continuar um ZIP", "Continue from ZIP", "Reprendre un ZIP"), 267, 412, 230, () => Edit(true));
        import = ActionButton(T("Importar textos XML", "Import XML text", "Importer le texte XML"), 508, 412, 216, ImportText);
        ActionButton(T("Abrir perfil", "Open profile", "Ouvrir le profil"), 205, 490, 150, () => {
            Directory.CreateDirectory(profile);
            Process.Start(new ProcessStartInfo(profile) { UseShellExecute = true });
        });
        if (!embedded) ActionButton(T("Criar atalho", "Desktop shortcut", "Créer un raccourci"), 26, 490, 168, () => {
            Setup.Shortcut();
            note.Text = T("Atalho criado na área de trabalho.", "Desktop shortcut created.", "Raccourci créé sur le bureau.");
        });
        ActionButton(Installation.CheckLabel, 366, 490, 186, () => Installation.Show(this, game, manager));
        play = ActionButton(embedded ? T("Voltar ao jogo", "Return to game", "Retour au jeu") : T("Jogar", "Play", "Jouer"),
            563, 490, 161, () => {
                if (apply.Enabled) SaveChoices();
                if (!embedded) new Packs(profile, "Original", game).Engine("").Dispose();
                Close();
            }, true);
        play.Enabled = embedded || game != null;
        lists[0].SelectedIndexChanged += (s, e) => remove.Enabled = manager != null && lists[0].SelectedIndex >= 2 && manager.Managed(Selected(0));
        campaigns.SelectedIndexChanged += (s, e) => Run(RefreshPacks);
        LoadCampaigns(selected);
    }

    void Browse()
    {
        using (var dialog = new FolderBrowserDialog { Description = T("Pasta do Caesar III ou C3", "Caesar III or C3 folder", "Dossier de Caesar III ou C3"), ShowNewFolderButton = false })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            string dir = Setup.FindData(dialog.SelectedPath);
            Setup.Prepare(profile, dir);
            location.Text = game = dir;
            play.Enabled = true;
            RefreshPacks();
        }
    }

    void AddCampaign()
    {
        string file = Pick("Settings.xml / *.campaign|Settings.xml;*.campaign");
        if (file == null) return;
        LoadCampaigns(Setup.Import(profile, file));
    }

    void LoadCampaigns(string selected)
    {
        campaigns.Items.Clear();
        campaigns.Items.AddRange(Setup.Campaigns(profile).ToArray());
        if (campaigns.Items.Count > 0)
            campaigns.SelectedIndex = Math.Max(0, campaigns.Items.IndexOf(selected ?? ""));
        else RefreshPacks();
    }

    string Selected(int index) { return codes[lists[index].SelectedIndex]; }

    void RefreshPacks()
    {
        string name = campaigns.SelectedItem as string;
        manager = null;
        install.Enabled = create.Enabled = edit.Enabled = import.Enabled = apply.Enabled = false;
        remove.Enabled = false;
        foreach (var box in lists) { box.Items.Clear(); box.Enabled = false; }
        if (name != null && game != null) manager = new Packs(profile, name, game);
        if (manager == null)
        {
            note.Text = game == null ? T("Localize a pasta que contém c3.eng.", "Locate the folder containing c3.eng.", "Sélectionnez le dossier contenant c3.eng.") :
                T("Para traduzir, adicione a campanha pelo Settings.xml ou arquivo .campaign. Para a campanha original, clique em Jogar.",
                "Add a Settings.xml or .campaign file for translations. Use Play for the original campaign.",
                "Ajoutez un fichier Settings.xml ou .campaign pour traduire. Jouer lance le jeu de base.");
            return;
        }
        var options = manager.Settings();
        codes = new[] { "*", "-" }.Concat(manager.Languages()).ToArray();
        for (int i = 0; i < 3; i++)
        {
            var box = lists[i];
            box.Enabled = true;
            box.Items.Add(i == 0 ? T("Idioma do jogo", "Game language", "Langue du jeu") : T("Seguir texto", "Follow text", "Comme le texte"));
            box.Items.Add(T("Original", "Original", "D’origine"));
            foreach (var lang in codes.Skip(2))
            {
                string label = lang;
                try { label = System.Globalization.CultureInfo.GetCultureInfo(lang).NativeName + "  (" + lang + ")"; }
                catch (System.Globalization.CultureNotFoundException) {}
                box.Items.Add(label);
            }
            box.SelectedIndex = Math.Max(0, Array.FindIndex(codes, code => String.Equals(code, options[i], StringComparison.OrdinalIgnoreCase)));
        }
        install.Enabled = create.Enabled = edit.Enabled = import.Enabled = apply.Enabled = true;
        note.Text = T("Se faltar uma tradução, o jogo usa o conteúdo original. Os idiomas valem só para esta campanha.",
            "Missing translations use the original content. Choices apply only to this campaign.",
            "Le contenu d’origine complète les traductions manquantes. Réglages propres à cette campagne.");
    }

    void SaveChoices()
    {
        manager.Choose(Selected(0), Selected(1), Selected(2));
        note.Text = T("Idiomas salvos.", "Languages saved.", "Langues enregistrées.");
    }

    void Install()
    {
        string file = Pick(ZipFilter);
        if (file == null) return;
        string lang = manager.Install(file, code => Confirm(manager.Campaign + "  /  " + code + "\n\n" +
            (manager.Managed(code) ? T("Atualizar o pacote? A versão anterior ficará no histórico.",
            "Update pack? The previous version will stay in history.", "Mettre à jour le pack et conserver l’ancienne version ?") :
            T("Instalar o pacote e selecionar este idioma para o texto?", "Install this pack and select its text language?",
            "Installer le pack et choisir cette langue pour les textes ?"))));
        if (lang == null) return;
        RefreshPacks();
        note.Text = T("Pacote instalado", "Pack installed", "Pack installé") + "  ·  " + lang;
    }

    void Remove()
    {
        var lang = Selected(0);
        if (!Confirm(lang + "  ·  " + T("Remover este pacote, incluindo vozes e música? Ele ficará no histórico.",
            "Remove this pack including voice and music? It will stay in history.",
            "Retirer tout le pack, voix et musique incluses ? Une copie sera conservée."))) return;
        manager.Remove(lang);
        RefreshPacks();
    }

    void ImportText()
    {
        var file = Pick("campaign.xml|campaign.xml");
        if (file == null) return;
        var project = new Packs.Project(manager.Template(), null);
        project.ImportText(file);
        UseWaitCursor = false;
        using (var editor = new Editor(manager, project, null, true))
        {
            if (editor.ShowDialog(this) == DialogResult.OK) RefreshPacks();
        }
    }

    void Edit(bool resume)
    {
        string zip = resume ? Pick(ZipFilter) : null;
        if (resume && zip == null) return;
        var model = manager.Template();
        var project = resume ? Packs.Project.Read(zip, model) :
            new Packs.Project(model, T("pt-BR", "en", "fr"));
        UseWaitCursor = false;
        using (var editor = new Editor(manager, project, zip))
        {
            if (editor.ShowDialog(this) == DialogResult.OK) RefreshPacks();
        }
    }
}
