using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

internal sealed class TinySettings
{
    internal string Language = "uz";
    internal string Script = "latin1995";
    private static string Folder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TinyUz"); } }
    private static string FilePath { get { return Path.Combine(Folder, "settings.txt"); } }

    internal static TinySettings Load()
    {
        var settings = new TinySettings();
        try
        {
            string[] lines = File.ReadAllLines(FilePath);
            if (lines.Length > 0 && (lines[0] == "auto" || LanguagePacks.Find(lines[0]) != null)) settings.Language = lines[0];
            if (lines.Length > 1 && (lines[1] == "latin1995" || lines[1] == "latin1993" || lines[1] == "cyrillic")) settings.Script = lines[1];
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return settings;
    }

    internal void Save()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllLines(FilePath, new string[] { Language, Script });
    }
}

internal sealed class SettingsWindow : Form
{
    private sealed class Choice
    {
        internal string Code;
        internal Choice(string code) { Code = code; }
        public override string ToString() { return LanguagePacks.Name(Code); }
    }
    private readonly ComboBox language = new ComboBox();
    private readonly ComboBox script = new ComboBox();
    private readonly Label preview = new Label();
    private readonly Label hint = new Label();
    internal TinySettings Result { get; private set; }

    internal SettingsWindow(TinySettings current)
    {
        Text = "ST — Sozlamalar";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = true;
        ClientSize = new Size(460, 318);
        BackColor = Color.FromArgb(246, 249, 253);
        Font = new Font("Segoe UI", 10F);
        AutoScaleMode = AutoScaleMode.Font;

        var title = new Label { Text = "Diktovka sozlamalari", Location = new Point(22, 16), AutoSize = true,
            Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = Color.FromArgb(28, 64, 115) };
        Controls.Add(title);
        Controls.Add(new Label { Text = "Ovoz tili", Location = new Point(24, 62), AutoSize = true });
        language.Location = new Point(24, 85);
        language.Size = new Size(194, 28);
        language.DropDownStyle = ComboBoxStyle.DropDownList;
        Controls.Add(language);
        Controls.Add(new Label { Text = "O‘zbekcha yozuv", Location = new Point(237, 62), AutoSize = true });
        script.Location = new Point(237, 85);
        script.Size = new Size(199, 28);
        script.DropDownStyle = ComboBoxStyle.DropDownList;
        script.Items.AddRange(new object[] { "Odatiy lotin", "Yangi lotin", "Kirill" });
        script.SelectedIndex = current.Script == "latin1993" ? 1 : current.Script == "cyrillic" ? 2 : 0;
        Controls.Add(script);
        hint.Location = new Point(24, 122); hint.Size = new Size(412, 38); hint.ForeColor = Color.FromArgb(65, 85, 110);
        Controls.Add(hint);
        preview.Location = new Point(24, 160); preview.Size = new Size(412, 38);
        preview.BackColor = Color.White; preview.ForeColor = Color.FromArgb(28, 64, 115); preview.TextAlign = ContentAlignment.MiddleCenter;
        Controls.Add(preview);
        var packs = new Button { Text = "Til modellarini yuklash…", Location = new Point(24, 207), Size = new Size(200, 33),
            BackColor = Color.FromArgb(218, 234, 255), ForeColor = Color.FromArgb(28, 64, 115), FlatStyle = FlatStyle.Flat };
        Controls.Add(packs);
        var save = new Button { Text = "Saqlash", Location = new Point(247, 265), Size = new Size(90, 34),
            BackColor = Color.FromArgb(34, 105, 215), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var cancel = new Button { Text = "Bekor", Location = new Point(346, 265), Size = new Size(90, 34), DialogResult = DialogResult.Cancel };
        Controls.Add(save); Controls.Add(cancel);
        AcceptButton = save; CancelButton = cancel;
        language.SelectedIndexChanged += delegate { RefreshPreview(); };
        script.SelectedIndexChanged += delegate { RefreshPreview(); };
        FillLanguages(current.Language);
        packs.Click += delegate {
            string selected = SelectedLanguage;
            using (var window = new LanguagePacksWindow()) {
                window.Icon = Icon;
                window.ShowDialog(this);
            }
            FillLanguages(selected);
        };
        save.Click += delegate {
            Result = new TinySettings { Language = SelectedLanguage,
                Script = script.SelectedIndex == 1 ? "latin1993" : script.SelectedIndex == 2 ? "cyrillic" : "latin1995" };
            try { Result.Save(); DialogResult = DialogResult.OK; Close(); }
            catch (Exception error) { MessageBox.Show(this, error.Message, "Sozlamalarni saqlab bo‘lmadi"); }
        };
        RefreshPreview();
    }
    private string SelectedLanguage
    {
        get { var choice = language.SelectedItem as Choice; return choice == null ? "uz" : choice.Code; }
    }
    private void FillLanguages(string selected)
    {
        language.Items.Clear();
        foreach (string code in LanguagePacks.Available()) language.Items.Add(new Choice(code));
        int index = 0;
        for (int i = 0; i < language.Items.Count; i++)
            if (((Choice)language.Items[i]).Code == selected) { index = i; break; }
        language.SelectedIndex = index;
    }
    private void RefreshPreview()
    {
        string code = SelectedLanguage;
        bool automatic = code == "auto", uz = code == "uz" || automatic;
        script.Enabled = uz;
        hint.Text = automatic ? "Avto aniqlash o‘zbek, rus va ingliz tillarini tekshiradi." :
            uz ? "Namuna tanlangan yozuvda ko‘rsatiladi." : "Matn tanlangan tilning yozuvida chiqadi.";
        if (!uz) preview.Text = LanguagePacks.Name(code);
        else if (script.SelectedIndex == 1) preview.Text = "Özbekiston, ğalaba, şahar, çoy";
        else if (script.SelectedIndex == 2) preview.Text = "Ўзбекистон, ғалаба, шаҳар, чой";
        else preview.Text = "O'zbekiston, g'alaba, shahar, choy";
    }
}
