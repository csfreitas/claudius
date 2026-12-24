using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Linq;
using static System.IO.Path;
using static Words;

sealed class Editor : ScreenForm
{
    sealed class Row
    {
        public readonly XElement Xml;
        public readonly string Key;
        public string Translation { get { return Xml.Element("translation").Value; } }
        public string Source { get { return Xml.Element("source").Value; } }
        public Row(XElement row)
        {
            Xml = row;
            Key = String.Join("  /  ", new[] { (string)row.Attribute("scenario"), LabelFor((string)row.Attribute("kind")),
                (string)row.Attribute("id"), LabelFor((string)row.Attribute("key")) }.Where(s => !String.IsNullOrEmpty(s)));
        }
        static string LabelFor(string value)
        {
            switch (value)
            {
                case "campaign": return T("Campanha", "Campaign", "Campagne");
                case "mission": return T("Missão", "Mission", "Mission");
                case "scenario": return T("Cenário", "Scenario", "Scénario");
                case "message": return T("Mensagem", "Message", "Message");
                case "city": return T("Cidade", "City", "Ville");
                case "name": return T("Nome", "Name", "Nom");
                case "title": return T("Título", "Title", "Titre");
                case "subtitle": return T("Subtítulo", "Subtitle", "Sous-titre");
                case "description": return T("Descrição", "Description", "Description");
                case "text": return T("Texto", "Text", "Texte");
                default: return value;
            }
        }
        public override string ToString() { return (String.IsNullOrWhiteSpace(Translation) ? "○   " : "✓   ") + Key; }
    }

    readonly Row[] rows;
    readonly ListBox list;
    readonly TextBox source, translation, locale, search;
    readonly CheckBox pending;
    readonly Label status, voice, music;
    readonly Button[] media;
    readonly Packs.Project project;
    readonly Packs manager;
    bool dirty;
    string last;
    Row Current { get { return list.SelectedItem as Row; } }

    public Editor(Packs packs, Packs.Project document, string file, bool imported = false) :
        base(T("Traduzir campanha", "Translate campaign", "Traduire la campagne"), 960, 630)
    {
        project = document;
        manager = packs;
        last = file;
        dirty = imported;
        rows = document.Rows.Select(x => new Row(x)).ToArray();
        Banner("CLAUDIUS     /     " + packs.Campaign, 960);
        Caption(T("Idioma (ex. fr)", "Language (e.g. fr)", "Langue (ex. fr)"), 22, 67, 146, 28, true);
        locale = Place(new TextBox { Text = document.Language, MaxLength = 31 }, 169, 69, 94);
        Caption(T("Buscar", "Find", "Chercher"), 285, 67, 88);
        search = Place(new TextBox(), 371, 69, 300);
        pending = Place(new CheckBox { Text = T("Só pendências", "Untranslated only", "À traduire uniquement") }, 696, 66, 242);
        list = Place(new ListBox { HorizontalScrollbar = true, IntegralHeight = false }, 22, 112, 916, 158);
        Caption(T("Original", "Original", "D’origine"), 22, 278, 444, 26, true);
        Caption(T("Tradução", "Translation", "Traduction"), 489, 278, 444, 26, true);
        source = Place(new TextBox { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.FromArgb(240, 239, 236) }, 22, 307, 449, 154);
        translation = Place(new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 65535, AcceptsReturn = true }, 489, 307, 449, 154);
        status = Caption("", 22, 465, 916);
        voice = Caption("", 189, 498, 279, 34);
        music = Caption("", 656, 498, 282, 34);
        voice.AutoEllipsis = music.AutoEllipsis = true;
        media = new[] {
            ActionButton(T("Voz WAV", "Voice WAV", "Voix WAV"), 22, 497, 112, () => Attach("speech", true)),
            ActionButton("×", 140, 497, 36, () => Attach("speech", false)),
            ActionButton(T("Música WAV", "Music WAV", "Musique WAV"), 489, 497, 112, () => Attach("background_music", true)),
            ActionButton("×", 607, 497, 36, () => Attach("background_music", false))
        };
        Caption(T("Mantenha códigos como @L e @G[…]. Em branco, o jogo usa o original.",
            "Keep tags like @L and @G[…]. A blank field uses the original.",
            "Conservez les codes @L et @G[…]. Un champ vide utilise le texte d’origine."), 22, 536, 916);
        ActionButton(T("Próximo pendente", "Next untranslated", "Prochain à traduire"), 22, 577, 185, Next);
        ActionButton(T("Salvar ZIP", "Save ZIP", "Enregistrer le ZIP"), 537, 577, 178, () => SaveZip(false));
        ActionButton(T("Salvar e instalar", "Save and install", "Enregistrer et installer"), 726, 577, 212, () => SaveZip(true), true);
        pending.CheckedChanged += (s, e) => Filter();
        search.TextChanged += (s, e) => Filter();
        locale.TextChanged += (s, e) => dirty = true;
        list.SelectedIndexChanged += (s, e) => ShowRow();
        translation.TextChanged += (s, e) => {
            if (Current == null) return;
            string value = translation.Text.Replace("\r\n", "\n");
            if (value == Current.Translation) return;
            Current.Xml.Element("translation").Value = value;
            dirty = true;
            list.Refresh();
            Progress();
        };
        FormClosing += (s, e) => {
            if (dirty && !Confirm(T("Descartar alterações sem salvar?", "Discard unsaved changes?", "Abandonner les modifications ?"))) e.Cancel = true;
        };
        Filter();
    }

    void Progress()
    {
        status.Text = rows.Count(row => !String.IsNullOrWhiteSpace(row.Translation)) + " / " + rows.Length +
            T(" campos traduzidos", " fields translated", " champs traduits") + (dirty ? "   •   " + T("Não salvo", "Unsaved", "Non enregistré") : "");
    }

    void Filter()
    {
        list.BeginUpdate();
        var old = Current;
        list.Items.Clear();
        string term = search.Text.Trim();
        list.Items.AddRange(rows.Where(row => (!pending.Checked || String.IsNullOrWhiteSpace(row.Translation)) &&
            (term == "" || (row.Key + "\n" + row.Source + "\n" + row.Translation).IndexOf(term, StringComparison.CurrentCultureIgnoreCase) >= 0)).ToArray());
        if (list.Items.Count > 0) list.SelectedIndex = old == null ? 0 : Math.Max(0, list.Items.IndexOf(old));
        else ShowRow();
        list.EndUpdate();
    }

    void Next()
    {
        int start = Array.IndexOf(rows, Current);
        Filter();
        if (list.Items.Count == 0) return;
        var next = list.Items.Cast<Row>().Where(row => String.IsNullOrWhiteSpace(row.Translation)).ToList();
        if (next.Count == 0) return;
        var nextRow = rows.Skip(start + 1).FirstOrDefault(row => next.Contains(row)) ?? next.First();
        list.SelectedItem = nextRow;
        translation.Focus();
    }

    void ShowRow()
    {
        source.Text = Current == null ? "" : Current.Source.Replace("\n", "\r\n");
        translation.Enabled = Current != null;
        translation.Text = Current == null ? "" : Current.Translation.Replace("\n", "\r\n");
        bool message = Current != null && (string)Current.Xml.Attribute("kind") == "message";
        foreach (var b in media) b.Enabled = message;
        voice.Text = message ? GetFileName(project.Audio(Current.Xml, "speech")) : "";
        music.Text = message ? GetFileName(project.Audio(Current.Xml, "background_music")) : "";
        Progress();
    }

    void Attach(string channel, bool add)
    {
        string key = Packs.Project.Key(Current.Xml, channel);
        if (add)
        {
            var file = Pick("WAV|*.wav");
            if (file == null) return;
            project.Files[key] = file;
        }
        else project.Files.Remove(key);
        dirty = true;
        ShowRow();
    }

    void SaveZip(bool install)
    {
        project.Language = Packs.Locale(locale.Text.Trim());
        using (var dialog = new SaveFileDialog { Filter = ZipFilter, DefaultExt = "zip", AddExtension = true,
            FileName = last ?? manager.Campaign + "-" + project.Language + ".zip", RestoreDirectory = true })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            Packs.Require(GetExtension(dialog.FileName).Equals(".zip", StringComparison.OrdinalIgnoreCase),
                T("Use a extensão .zip.", "Save as a .zip file.", "Utilisez l’extension .zip."));
            project.Save(dialog.FileName);
            last = dialog.FileName;
        }
        dirty = false;
        Progress();
        status.Text += "   •   " + GetFileName(last);
        if (install && manager.Install(last, lang => !manager.Managed(lang) ||
            Confirm(T("Atualizar o pacote instalado?", "Update installed pack?", "Mettre à jour le pack installé ?"))) != null)
            DialogResult = DialogResult.OK;
    }
}
