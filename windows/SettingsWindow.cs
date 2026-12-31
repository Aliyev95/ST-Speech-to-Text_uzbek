using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal static class STTheme
{
    internal static readonly Color Ink = Color.FromArgb(27, 49, 79);
    internal static readonly Color Muted = Color.FromArgb(77, 101, 129);
    internal static readonly Color Blue = Color.FromArgb(28, 105, 218);
    internal static readonly Color Pale = Color.FromArgb(224, 237, 255);
    internal static readonly Color Surface = Color.FromArgb(243, 248, 254);
    internal static readonly Color Line = Color.FromArgb(211, 224, 240);

    internal static GraphicsPath Round(Rectangle r, int radius)
    {
        int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var p = new GraphicsPath();
        if (d < 2) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    internal static Label Text(string text, float size, Color color, FontStyle style)
    {
        return new Label { Text = text, Font = new Font("Segoe UI", size, style), ForeColor = color,
            BackColor = Color.Transparent, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
    }

    internal static Button Action(string text, bool primary)
    {
        var b = new Button { Text = text, AutoSize = true, MinimumSize = new Size(88, 34),
            Padding = new Padding(10, 2, 10, 2), FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Blue : Pale, ForeColor = primary ? Color.White : Ink,
            UseVisualStyleBackColor = false, Cursor = Cursors.Hand };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    internal static void Glyph(Graphics g, string name, Rectangle r, Color color)
    {
        var state = g.Save();
        g.TranslateTransform(r.X, r.Y);
        g.ScaleTransform(r.Width / 24f, r.Height / 24f);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = new Pen(color, 1.7f))
        {
            p.StartCap = p.EndCap = LineCap.Round;
            p.LineJoin = LineJoin.Round;
            if (name == "general")
            {
                g.DrawLine(p, 3, 6, 21, 6); g.DrawLine(p, 3, 12, 21, 12); g.DrawLine(p, 3, 18, 21, 18);
                foreach (Point q in new Point[] { new Point(8, 6), new Point(16, 12), new Point(10, 18) })
                { using (var b = new SolidBrush(color)) g.FillEllipse(b, q.X - 2, q.Y - 2, 4, 4); }
            }
            else if (name == "language")
            { g.DrawEllipse(p, 3, 3, 18, 18); g.DrawEllipse(p, 8, 3, 8, 18); g.DrawLine(p, 3, 12, 21, 12); }
            else if (name == "models")
            {
                g.DrawLines(p, new Point[] { new Point(12, 3), new Point(3, 8), new Point(3, 16), new Point(12, 21), new Point(21, 16), new Point(21, 8), new Point(12, 3), new Point(3, 8) });
                g.DrawLines(p, new Point[] { new Point(3, 8), new Point(12, 13), new Point(21, 8) }); g.DrawLine(p, 12, 13, 12, 21);
            }
            else if (name == "mic")
            {
                using (var a = Round(new Rectangle(9, 3, 6, 12), 3)) g.DrawPath(p, a);
                g.DrawArc(p, 5, 7, 14, 12, 0, 180); g.DrawLine(p, 12, 19, 12, 22); g.DrawLine(p, 9, 22, 15, 22);
            }
            else
            { g.DrawEllipse(p, 3, 3, 18, 18); g.DrawLine(p, 12, 11, 12, 16); g.DrawLine(p, 12, 7, 12, 8); }
        }
        g.Restore(state);
    }
}

internal sealed class SoftCard : Panel
{
    internal SoftCard() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent == null ? STTheme.Surface : Parent.BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = STTheme.Round(new Rectangle(0, 0, Width - 1, Height - 1), 13))
        using (var b = new SolidBrush(Color.White))
        using (var line = new Pen(STTheme.Line))
        { e.Graphics.FillPath(b, p); e.Graphics.DrawPath(line, p); }
    }
}

internal sealed class SideButton : Button
{
    private readonly string glyph;
    internal bool Selected;
    internal SideButton(string text, string glyph)
    {
        Text = text; this.glyph = glyph; AccessibleName = text;
        FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
        Height = 43; Width = 166; Margin = new Padding(0, 2, 0, 2);
        Cursor = Cursors.Hand; SetStyle(ControlStyles.UserPaint, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent.BackColor);
        if (Selected || ClientRectangle.Contains(PointToClient(MousePosition)))
            using (var p = STTheme.Round(new Rectangle(0, 0, Width - 1, Height - 1), 10))
            using (var b = new SolidBrush(Selected ? STTheme.Pale : Color.FromArgb(235, 244, 255))) g.FillPath(b, p);
        Color color = Selected ? STTheme.Blue : STTheme.Ink;
        STTheme.Glyph(g, glyph, new Rectangle(13, 11, 21, 21), color);
        using (var font = new Font("Segoe UI", 10F, Selected ? FontStyle.Bold : FontStyle.Regular))
            TextRenderer.DrawText(g, Text, font, new Rectangle(45, 0, Width - 46, Height), color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, new Rectangle(3, 3, Width - 6, Height - 6));
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }
}

internal sealed class SoftSwitch : CheckBox
{
    internal SoftSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Cursor = Cursors.Hand; Appearance = Appearance.Normal;
        AccessibleName = "Avtomatik ishga tushirish";
        CheckedChanged += delegate { Invalidate(); };
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Color.White); g.SmoothingMode = SmoothingMode.AntiAlias;
        var track = new Rectangle(2, (Height - 24) / 2, Width - 4, 24);
        using (var p = STTheme.Round(track, 12))
        using (var b = new SolidBrush(Checked ? STTheme.Blue : Color.FromArgb(165, 182, 201))) g.FillPath(b, p);
        using (var b = new SolidBrush(Color.White))
            g.FillEllipse(b, Checked ? track.Right - 21 : track.Left + 3, track.Top + 3, 18, 18);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle);
    }
}

internal sealed class SettingsWindow : Form
{
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ShellIdentity.Window(Handle);
    }
    private sealed class LanguageChoice
    {
        internal string Code;
        internal LanguageChoice(string code) { Code = code; }
        public override string ToString() { return LanguagePacks.Name(Code); }
    }
    private readonly TinySettings draft;
    private readonly Func<TinySettings, bool, string> apply;
    private readonly List<SideButton> nav = new List<SideButton>();
    private readonly FlowLayoutPanel content = new FlowLayoutPanel();
    private readonly Label heading = STTheme.Text("", 22, STTheme.Ink, FontStyle.Bold);
    private readonly Label subtitle = STTheme.Text("", 10, STTheme.Muted, FontStyle.Regular);
    private readonly Label message = STTheme.Text("", 9, STTheme.Muted, FontStyle.Regular);
    private readonly ModelBrowser models = new ModelBrowser();
    private bool startup, capturing;
    private Button keyButton;
    private string page = "";
    private readonly string[] ids = { "general", "language", "models", "mic", "about" };
    private readonly string[] titles = { "Umumiy", "Tillar", "Modellar", "Mikrofon", "Haqida" };

    internal SettingsWindow(TinySettings current, Func<TinySettings, bool, string> applySettings)
    {
        draft = current.Copy(); apply = applySettings; startup = StartupSetting.Enabled();
        Text = "ST — Sozlamalar"; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen; MinimumSize = new Size(720, 490);
        ClientSize = new Size(870, 570); AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 10F); BackColor = STTheme.Surface; ShowInTaskbar = true;

        var side = new Panel { Dock = DockStyle.Left, Width = 202, BackColor = Color.FromArgb(232, 242, 255), Padding = new Padding(12) };
        var brand = new Panel { Dock = DockStyle.Top, Height = 83, BackColor = Color.Transparent };
        var logo = new PictureBox { Location = new Point(3, 12), Size = new Size(43, 43), SizeMode = PictureBoxSizeMode.Zoom,
            Image = Icon.ExtractAssociatedIcon(Application.ExecutablePath).ToBitmap(), BackColor = Color.Transparent };
        brand.Controls.Add(logo);
        var name = STTheme.Text("ST", 19, STTheme.Ink, FontStyle.Bold); name.SetBounds(54, 8, 120, 29); brand.Controls.Add(name);
        var caption = STTheme.Text("Speech to Text", 9, STTheme.Muted, FontStyle.Regular); caption.SetBounds(55, 37, 125, 22); brand.Controls.Add(caption);
        var navFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = side.BackColor };
        for (int i = 0; i < ids.Length; i++)
        {
            string id = ids[i]; var b = new SideButton(titles[i], id);
            b.Click += delegate { capturing = false; ShowPage(id); };
            nav.Add(b); navFlow.Controls.Add(b);
        }
        side.Controls.Add(navFlow); side.Controls.Add(brand);

        var main = new Panel { Dock = DockStyle.Fill, Padding = new Padding(22, 16, 22, 14), BackColor = STTheme.Surface };
        var header = new Panel { Dock = DockStyle.Top, Height = 75, BackColor = STTheme.Surface };
        heading.SetBounds(0, 0, 580, 36); subtitle.SetBounds(0, 37, 580, 28);
        header.Controls.Add(heading); header.Controls.Add(subtitle);
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 48, BackColor = STTheme.Surface };
        var save = STTheme.Action("Saqlash", true); var cancel = STTheme.Action("Yopish", false);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.LeftToRight };
        actions.Controls.Add(cancel); actions.Controls.Add(save); footer.Controls.Add(actions);
        message.Dock = DockStyle.Fill; footer.Controls.Add(message);
        cancel.Click += delegate { Close(); };
        save.Click += delegate {
            if (capturing) { message.Text = "Avval tugmalar birikmasini kiriting yoki Esc bosing."; return; }
            string error = apply(draft.Copy(), startup);
            if (error != null) { message.Text = error; return; }
            DialogResult = DialogResult.OK; Close();
        };
        content.Dock = DockStyle.Fill; content.FlowDirection = FlowDirection.TopDown; content.WrapContents = false;
        content.AutoScroll = true; content.BackColor = STTheme.Surface; content.Padding = new Padding(0, 2, 4, 5);
        content.SizeChanged += delegate { ResizeCards(); };
        main.Controls.Add(content); main.Controls.Add(header); main.Controls.Add(footer);
        Controls.Add(main); Controls.Add(side);
        ShowPage("general");
    }

    private void ResizeCards()
    {
        foreach (Control c in content.Controls)
            if (c is SoftCard || c is ModelBrowser || c is Label)
                c.Width = Math.Max(220, content.ClientSize.Width - content.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 2);
    }

    private void Card(string title, string description, Control control)
    {
        var card = new SoftCard { Height = 76, Margin = new Padding(0, 0, 0, 10), BackColor = Color.White };
        var label = STTheme.Text(title, 10, STTheme.Ink, FontStyle.Bold);
        var detail = STTheme.Text(description, 9, STTheme.Muted, FontStyle.Regular);
        label.AutoEllipsis = detail.AutoEllipsis = true;
        card.Controls.Add(label); card.Controls.Add(detail); card.Controls.Add(control);
        control.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        card.SizeChanged += delegate {
            int cw = control is ComboBox ? 190 : Math.Min(190, Math.Max(108, control.PreferredSize.Width));
            if (control is CheckBox) cw = 52;
            control.SetBounds(card.ClientSize.Width - cw - 14, (card.Height - 34) / 2, cw, 34);
            label.SetBounds(15, 12, Math.Max(50, card.Width - cw - 38), 23);
            detail.SetBounds(15, 36, Math.Max(50, card.Width - cw - 38), 28);
        };
        content.Controls.Add(card);
        card.Width = Math.Max(220, content.ClientSize.Width - content.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 2);
    }

    private void ShowPage(string id)
    {
        page = id; capturing = false; keyButton = null; message.Text = "";
        if (models.Parent == content) content.Controls.Remove(models);
        while (content.Controls.Count > 0) content.Controls[0].Dispose();
        for (int i = 0; i < nav.Count; i++) { nav[i].Selected = ids[i] == id; nav[i].Invalidate(); }
        int index = Array.IndexOf(ids, id); heading.Text = titles[index];
        subtitle.Text = new string[] { "Diktovka va Windows bilan ishlash sozlamalari.", "Ovoz tili va o‘zbekcha yozuvni tanlang.",
            "Mahalliy nutq modellari va til paketlari.", "Ovoz kiritish qurilmasini tanlang.", "ST Speech to Text · Windows" }[index];

        if (id == "general")
        {
            keyButton = STTheme.Action(Hotkey.Format(draft.Modifiers, draft.Key), false);
            keyButton.Click += delegate { capturing = true; keyButton.Text = "Tugmalarni bosing…"; message.Text = "Ctrl yoki Alt bilan tugma bosing. Esc bekor qiladi."; };
            Card("Diktovka tugmalari", "Yozishni boshlash va to‘xtatish.", keyButton);
            var toggle = new SoftSwitch { Checked = startup };
            toggle.CheckedChanged += delegate { startup = toggle.Checked; };
            Card("Kirishda ishga tushirish", "Windows hisobiga kirganda ST ochiladi.", toggle);
        }
        else if (id == "language")
        {
            var language = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (string code in LanguagePacks.Available()) language.Items.Add(new LanguageChoice(code));
            for (int i = 0; i < language.Items.Count; i++) if (((LanguageChoice)language.Items[i]).Code == draft.Language) language.SelectedIndex = i;
            language.SelectedIndexChanged += delegate { if (language.SelectedItem != null) draft.Language = ((LanguageChoice)language.SelectedItem).Code; };
            Card("Ovoz tili", "Standart til o‘zbekcha.", language);
            var script = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            script.Items.AddRange(new object[] { "Odatiy lotin", "Yangi lotin", "Kirill" });
            script.SelectedIndex = draft.Script == "latin1993" ? 1 : draft.Script == "cyrillic" ? 2 : 0;
            var sample = STTheme.Text("", 12, STTheme.Blue, FontStyle.Regular);
            sample.Height = 36; sample.Margin = new Padding(15, 0, 0, 8);
            Action update = delegate {
                draft.Script = script.SelectedIndex == 1 ? "latin1993" : script.SelectedIndex == 2 ? "cyrillic" : "latin1995";
                sample.Text = script.SelectedIndex == 1 ? "Özbekiston, ğalaba, şahar, çoy" :
                    script.SelectedIndex == 2 ? "Ўзбекистон, ғалаба, шаҳар, чой" : "O'zbekiston, g'alaba, shahar, choy";
            };
            update(); script.SelectedIndexChanged += delegate { update(); };
            Card("O‘zbekcha yozuv", "Alifbo o‘zbekcha matnga qo‘llanadi.", script); content.Controls.Add(sample);
            var browse = STTheme.Action("Til modellarini ko‘rish", false);
            browse.Click += delegate { ShowPage("models"); }; content.Controls.Add(browse);
        }
        else if (id == "models") { models.Margin = new Padding(0); content.Controls.Add(models); }
        else if (id == "mic")
        {
            var devices = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = 300 };
            devices.Items.Add("Standart mikrofon");
            foreach (string name in MicrophoneDevices.Names()) devices.Items.Add(name);
            int selected = draft.Microphone == "" ? 0 : devices.Items.IndexOf(draft.Microphone);
            devices.SelectedIndex = selected < 0 ? 0 : selected;
            devices.SelectedIndexChanged += delegate { draft.Microphone = devices.SelectedIndex == 0 ? "" : (string)devices.SelectedItem; };
            Card("Kirish qurilmasi", "Diktovka uchun mikrofon.", devices);
        }
        else
        {
            var info = STTheme.Text("ST  ·  Speech to Text\nOvoz matnga shu kompyuterda o‘giriladi.", 11, STTheme.Ink, FontStyle.Regular);
            info.Height = 64; content.Controls.Add(info);
        }
        ResizeCards();
        if (id == "models") models.RefreshModels();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys data)
    {
        if (!capturing) return base.ProcessCmdKey(ref msg, data);
        Keys key = data & Keys.KeyCode;
        if (key == Keys.Escape) { capturing = false; keyButton.Text = Hotkey.Format(draft.Modifiers, draft.Key); message.Text = ""; return true; }
        uint mods = 0;
        if ((data & Keys.Control) != 0) mods |= 2;
        if ((data & Keys.Alt) != 0) mods |= 1;
        if ((data & Keys.Shift) != 0) mods |= 4;
        if (key == Keys.ControlKey || key == Keys.Menu || key == Keys.ShiftKey) return true;
        if (!Hotkey.Valid(mods, key)) { message.Text = "Ctrl yoki Alt va harf, raqam, Space yoki F tugmasini bosing."; return true; }
        draft.Modifiers = mods; draft.Key = key; capturing = false;
        keyButton.Text = Hotkey.Format(mods, key); message.Text = "Saqlash tugmasini bosing.";
        return true;
    }

    internal void CaptureRegistered(uint modifiers, Keys key)
    {
        if (!capturing || keyButton == null) return;
        draft.Modifiers = modifiers; draft.Key = key; capturing = false;
        keyButton.Text = Hotkey.Format(modifiers, key); message.Text = "Saqlash tugmasini bosing.";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && models != null) models.Dispose();
        base.Dispose(disposing);
    }
}

internal sealed class ModelBrowser : UserControl
{
    private readonly TextBox search = new TextBox();
    private readonly ListView list = new ListView();
    private readonly Button download = STTheme.Action("Yuklab olish", true);
    private readonly ProgressBar progress = new ProgressBar();
    private readonly Label status = STTheme.Text("", 9, STTheme.Muted, FontStyle.Regular);
    private readonly BackgroundWorker worker = new BackgroundWorker();
    private LanguagePack active;

    internal ModelBrowser()
    {
        BackColor = STTheme.Surface; Height = 355;
        search.Dock = DockStyle.Top; search.Font = new Font("Segoe UI", 10F);
        var searchLabel = STTheme.Text("Til paketini qidirish", 9, STTheme.Muted, FontStyle.Regular);
        searchLabel.Dock = DockStyle.Top; searchLabel.Height = 23;
        list.View = View.Details; list.FullRowSelect = true; list.MultiSelect = false;
        list.BorderStyle = BorderStyle.FixedSingle; list.Dock = DockStyle.Fill; list.HideSelection = false;
        list.Columns.Add("Til paketi", 240); list.Columns.Add("Holat", 100);
        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 68 };
        download.SetBounds(0, 31, 125, 33); progress.SetBounds(0, 3, 300, 13);
        status.SetBounds(135, 30, 300, 34);
        bottom.Controls.Add(download); bottom.Controls.Add(progress); bottom.Controls.Add(status);
        Controls.Add(list); Controls.Add(bottom); Controls.Add(search); Controls.Add(searchLabel);
        Resize += delegate {
            int width = Math.Max(220, ClientSize.Width - 5);
            list.Columns[0].Width = (int)(width * 0.72);
            list.Columns[1].Width = width - list.Columns[0].Width;
            status.Width = Math.Max(90, width - 140);
            progress.Width = Math.Min(300, width);
        };
        status.Text = "Paketni tanlang.";
        search.TextChanged += delegate { RefreshModels(); };
        list.SelectedIndexChanged += delegate { UpdateButton(); };
        worker.WorkerReportsProgress = true; worker.WorkerSupportsCancellation = true;
        worker.DoWork += delegate(object sender, DoWorkEventArgs e) {
            try { LanguagePacks.Download((LanguagePack)e.Argument, worker); }
            catch (OperationCanceledException) { e.Cancel = true; }
        };
        worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs e) { if (!IsDisposed) progress.Value = e.ProgressPercentage; };
        worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e) {
            if (IsDisposed) return;
            status.Text = e.Cancelled ? "Bekor qilindi." : e.Error != null ? "Yuklash amalga oshmadi." : "Paket yuklandi.";
            active = null; progress.Value = 0; RefreshModels();
        };
        download.Click += delegate {
            if (worker.IsBusy) { worker.CancelAsync(); status.Text = "Bekor qilinmoqda…"; return; }
            if (list.SelectedItems.Count == 0) return;
            active = (LanguagePack)list.SelectedItems[0].Tag;
            if (LanguagePacks.Installed(active)) return;
            status.Text = "Yuklanmoqda…"; worker.RunWorkerAsync(active); UpdateButton();
        };
        RefreshModels();
    }

    internal void RefreshModels()
    {
        if (IsDisposed) return;
        var previous = list.SelectedItems.Count > 0 ? list.SelectedItems[0].Tag as LanguagePack : null;
        list.BeginUpdate(); list.Items.Clear();
        string query = search.Text.Trim().ToLowerInvariant();
        foreach (var pack in LanguagePacks.All)
        {
            var names = new List<string>();
            foreach (string code in pack.Codes) names.Add(LanguagePacks.Name(code));
            string title = String.Join(", ", names.ToArray());
            if (query.Length > 0 && !(title + " " + pack.Id).ToLowerInvariant().Contains(query)) continue;
            string state = pack.Bundled ? "Tayyor" : LanguagePacks.Installed(pack) ? "Yuklangan" : (pack.Bytes / 1048576.0).ToString("F0") + " MB";
            var item = new ListViewItem(new string[] { title, state }); item.Tag = pack; list.Items.Add(item);
            if (pack == previous) item.Selected = true;
        }
        list.EndUpdate(); UpdateButton();
    }

    private void UpdateButton()
    {
        download.Text = worker.IsBusy ? "Bekor qilish" : "Yuklab olish";
        download.Enabled = worker.IsBusy || (list.SelectedItems.Count > 0 && !LanguagePacks.Installed((LanguagePack)list.SelectedItems[0].Tag));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && worker.IsBusy) worker.CancelAsync();
        base.Dispose(disposing);
    }
}
