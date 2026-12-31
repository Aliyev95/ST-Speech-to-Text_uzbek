using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Windows.Forms;

internal sealed class LanguagePack
{
    internal readonly string Id, Sha;
    internal readonly long Bytes;
    internal LanguagePack(string id, long bytes, string sha) { Id = id; Bytes = bytes; Sha = sha; }
    internal bool Bundled { get { return Id == "uz" || Id == "en-ru-uk"; } }
    internal string[] Codes
    {
        get
        {
            if (Id == "ku") return new string[] { "ku-Kurmanji", "ku-Sorani" };
            if (Id == "nl-sv-no-da-is-af") return new string[] { "nl", "sv", "no-Bokmål", "no-Nynorsk", "da", "is", "af" };
            if (Id == "bg-sr-hr-bs-sl-mk") return new string[] { "bg", "sr", "sr_latn", "hr", "bs", "sl", "mk" };
            return Id.Split('-');
        }
    }
    public override string ToString()
    {
        var names = new List<string>();
        foreach (string code in Codes) names.Add(LanguagePacks.Name(code));
        return String.Join(", ", names.ToArray()) + (Bundled ? "  ·  tayyor" : LanguagePacks.Installed(this) ? "  ·  yuklangan" : "  ·  " + (Bytes / 1048576.0).ToString("F0") + " MB");
    }
}

internal static class LanguagePacks
{
    internal const string Revision = "0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239";
    internal static readonly LanguagePack[] All = new LanguagePack[] {
        new LanguagePack("am", 36730123L, "51a75b6df8bdc1b1d220015c5a9849499dfe63b8e1c59b7e9d4fa5777f6bb827"),
        new LanguagePack("ar", 31288180L, "ab77dcb6a17fd2b4b0d0ecf1534f6b1147ab28dbabcd6e5a4c4340bdd5eeb4e3"),
        new LanguagePack("be", 36771925L, "550c75a2e67f7d9a8f9a294a30d174ea3d4e6823035ce7905581f034c406f744"),
        new LanguagePack("bg-sr-hr-bs-sl-mk", 36792910L, "5a0818f88129b4ca15a6e5684901329a056661d9b8b8025d69ac8bb242d9d189"),
        new LanguagePack("bn", 35834382L, "acf676cdf33b97072f83224a5af7af105f1a4d86d7e448b6a4afc5d387cba791"),
        new LanguagePack("el", 35845004L, "d3f8672c1908d2bcc34c92ee33b32ea89deea0c0e94559b923d5b4a7f3cc2361"),
        new LanguagePack("en-es-it-pt", 32201841L, "7f2dcfcf16abd076769291aff538afa48ae08697c1ec69b90c7b9896f28b2e20"),
        new LanguagePack("en-fa", 30111631L, "026ec5da9f9eede7619f2c18e1fe2766a389dd6368f998572d2edc7cb9e36411"),
        new LanguagePack("en-km", 30127841L, "3c967ecf85208ef859f8610084df306b844f01a82f072aeda1413f960774d590"),
        new LanguagePack("en-ru-uk", 33400935L, "5215d4e6c90b9c119f1267862d83833ba5b6ea9c28c5df4ebefe4265e26f2f53"),
        new LanguagePack("fa", 35815690L, "88dce8f9af55e337f325834222808017fe5764a35e5a8ac52375b4779808e71f"),
        new LanguagePack("fr-de", 32274593L, "bad824503ae2250abab9004e36e863746e540209e01200a2294314e185a6b226"),
        new LanguagePack("gu-bn-pa-si-or-as", 38290793L, "5199fb8981ed019731d7baa1b078043607814b9c10ee76f0ef741a4583d9c83d"),
        new LanguagePack("he", 37799563L, "dcda824d137c690816796803af6dfccaab82beb3a1d9387e446803b12aa2d365"),
        new LanguagePack("hi-mr-ur", 31845582L, "e3e961db0dfb0fc7508b70015280a1e7aae97d5a458840ca08b7d475e59a94ed"),
        new LanguagePack("hu-fi-et", 37774766L, "1a9748a89206e1dd0d34111d36e9c26e6ce81118da9258287601adcaaebca353"),
        new LanguagePack("id-ms", 31307736L, "5f4dc3a9a59b4ffbac3dfcef3cbd487c1859cb3967f38c1400e7a85230ae7eac"),
        new LanguagePack("ja", 38764152L, "a45ae9ceefd835f445129186d305162ee40a2c7603b2c8bd762e4a51cbb303d7"),
        new LanguagePack("ka-hy", 36813389L, "28977ea8f4dae34968e1bc8f717dc8c34773fdbad97e5991c4fa369e22e5d73b"),
        new LanguagePack("kk-ky", 37766858L, "9af0bc3bb49824d7c5e02a9f81118b19d5d8984af75479a8ab18e8e0ccc7bd12"),
        new LanguagePack("ko", 37771646L, "90628502ceb88b0d06f7d47a0d01f2a2c5be7ff5df940050c8a58837396a24f0"),
        new LanguagePack("ku", 36787158L, "142e1985f19571e75761fecd7d40d27d67f6c21090e4245cdebbb28205b08ae8"),
        new LanguagePack("lt-lv", 36807639L, "908d833e27a77289c20ff114b9567e45836d33eb7b79af037df649906b7d6991"),
        new LanguagePack("mn", 36715471L, "4ad0c074a4996f2e7de27a96504b5967fb53dc218b1c701c7c7b34d87f50f295"),
        new LanguagePack("my", 35838550L, "d0deec7b8c745e5f66424c3b98e745d300b0c5f881372a040216dfcbdffda7ce"),
        new LanguagePack("nl-sv-no-da-is-af", 38278216L, "f3953e13b986071c11fc333ae6d9ca973fc0a67e9364fb5203e4ac7082e8d234"),
        new LanguagePack("pl-cs-sk", 31813763L, "66ecf9a7b787e9dc77e8b1eb56357e38f309101ea8c531825b34961f8da891fd"),
        new LanguagePack("ro-sq", 36809390L, "3ded1e7a2330cf38ebabbf1521d90f91ab6f3c32fbf01be009910fc190546d91"),
        new LanguagePack("ta-te-kn-ml", 38749394L, "650a602c38c3472f0edc7aed79419fa059dc1b8887dc2e49e2333503add04853"),
        new LanguagePack("tg", 36742394L, "362f72d70df36b7c7dfeb78b440165d2c3035468dcb39eed0997aa371ebe2f69"),
        new LanguagePack("th-lo", 36804870L, "0293cfe94a3a344c308365e348570427d6436f7bcc737da961d69eedc4c2b7d8"),
        new LanguagePack("tk", 36778359L, "17c8a03f92f6a80f3d20536fea81b685b8fe801f7b2226c767cf0f27fb27c967"),
        new LanguagePack("tr-az", 31313496L, "8c24de3262e4615cb0734a32be7ebf9e48eaddf60d9a9bfd4f95d16bb0691a78"),
        new LanguagePack("tt-ba", 37754681L, "3417ec872ce7cd9fff0935534a01d788d05b66d5c3e1b6c84f2b46d020442052"),
        new LanguagePack("uz", 34192838L, "28593eb4d94907077162a508c3953913e25ee1ae7e1c49888812e86e4a955546"),
        new LanguagePack("vi", 36794068L, "57435cb0ccc03aabd571b15fe550dcb5474f7abc75d4e7f541aaa7d5cf6d25fe"),
        new LanguagePack("yue", 39728127L, "8e7cce5aed5c546930259bb7f0eb5073b72194c2a403775b5b30e00c32fec29e"),
        new LanguagePack("zh", 37248428L, "533cd1ccf30fc6f4e0308dfa81f80f0323bacc51a927c1850a24e7a8e176bb59")
    };
    internal static string DirectoryPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TinyUz", "models"); } }
    internal static string FilePath(LanguagePack pack) { return Path.Combine(DirectoryPath, pack.Id + ".tzf.gz"); }
    internal static bool Installed(LanguagePack pack) { return pack.Bundled || File.Exists(FilePath(pack)); }
    internal static LanguagePack Find(string code)
    {
        // Prefer bundled models when a language occurs in more than one pack.
        foreach (bool bundled in new bool[] { true, false })
            foreach (LanguagePack pack in All)
                if (pack.Bundled == bundled && Installed(pack) && Array.IndexOf(pack.Codes, code) >= 0) return pack;
        return null;
    }
    internal static string Name(string code)
    {
        switch (code)
        {
            case "auto": return "Avto aniqlash";
            case "uz": return "O‘zbekcha";
            case "ru": return "Русский";
            case "en": return "English";
            case "uk": return "Українська";
            case "ku-Kurmanji": return "Kurdî (Kurmancî)";
            case "ku-Sorani": return "کوردی (سۆرانی)";
            case "no-Bokmål": return "Norsk (Bokmål)";
            case "no-Nynorsk": return "Norsk (Nynorsk)";
            case "sr_latn": return "Srpski (latin)";
        }
        try { var c = CultureInfo.GetCultureInfo(code); return c.NativeName; }
        catch (CultureNotFoundException) { return code; }
    }
    internal static List<string> Available()
    {
        var result = new List<string>(new string[] { "uz", "ru", "en", "uk" });
        foreach (LanguagePack pack in All)
            if (Installed(pack)) foreach (string code in pack.Codes) if (!result.Contains(code)) result.Add(code);
        result.Add("auto");
        return result;
    }
    internal static void Download(LanguagePack pack, BackgroundWorker worker)
    {
        Directory.CreateDirectory(DirectoryPath);
        string temporary = Path.Combine(DirectoryPath, pack.Id + "." + Guid.NewGuid().ToString("N") + ".part");
        try
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            Uri uri = new Uri("https://huggingface.co/TelegramMessenger/TinyASR/resolve/" + Revision + "/models/" + pack.Id + ".tzf.gz");
            HttpWebResponse response = null;
            try
            {
                for (int redirects = 0; redirects <= 5; redirects++)
                {
                    if (uri.Scheme != Uri.UriSchemeHttps) throw new IOException("Xavfsiz HTTPS ulanishi talab qilinadi.");
                    var request = (HttpWebRequest)WebRequest.Create(uri);
                    request.AllowAutoRedirect = false;
                    request.Timeout = 20000;
                    request.ReadWriteTimeout = 30000;
                    request.UserAgent = "ST-Windows/1.0";
                    request.Headers[HttpRequestHeader.AcceptEncoding] = "identity";
                    response = (HttpWebResponse)request.GetResponse();
                    int status = (int)response.StatusCode;
                    if (status >= 300 && status < 400)
                    {
                        string location = response.Headers[HttpResponseHeader.Location];
                        response.Close(); response = null;
                        if (String.IsNullOrEmpty(location)) throw new IOException("Server yo‘naltirishida xato.");
                        uri = new Uri(uri, location);
                        continue;
                    }
                    if (status != 200) throw new IOException("Server javobi " + status);
                    break;
                }
                if (response == null) throw new IOException("Yo‘naltirishlar soni oshib ketdi.");
                if (response.ContentLength >= 0 && response.ContentLength != pack.Bytes) throw new IOException("Fayl hajmi mos kelmadi.");
                using (var input = response.GetResponseStream())
                using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var hash = SHA256.Create())
                {
                    byte[] buffer = new byte[65536];
                    long total = 0;
                    int read, last = -1;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        if (worker.CancellationPending) throw new OperationCanceledException();
                        total += read;
                        if (total > pack.Bytes) throw new IOException("Fayl hajmi mos kelmadi.");
                        output.Write(buffer, 0, read);
                        hash.TransformBlock(buffer, 0, read, buffer, 0);
                        int percent = (int)(total * 100 / pack.Bytes);
                        if (percent != last) { last = percent; worker.ReportProgress(percent); }
                    }
                    hash.TransformFinalBlock(new byte[0], 0, 0);
                    string digest = BitConverter.ToString(hash.Hash).Replace("-", "").ToLowerInvariant();
                    if (total != pack.Bytes || digest != pack.Sha) throw new IOException("Fayl tekshiruvdan o‘tmadi.");
                }
            }
            finally { if (response != null) response.Close(); }
            if (worker.CancellationPending) throw new OperationCanceledException();
            if (!File.Exists(FilePath(pack))) File.Move(temporary, FilePath(pack));
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}

internal sealed class LanguagePacksWindow : Form
{
    private readonly ListBox list = new ListBox();
    private readonly Button download = new Button();
    private readonly ProgressBar progress = new ProgressBar();
    private readonly Label status = new Label();
    private readonly BackgroundWorker worker = new BackgroundWorker();
    private bool closing;
    internal LanguagePacksWindow()
    {
        Text = "ST — Til paketlari";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(490, 420);
        MinimumSize = new Size(500, 440);
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.FromArgb(246, 249, 253);
        var title = new Label { Text = "Til paketlari", Font = new Font("Segoe UI", 16F, FontStyle.Bold), ForeColor = Color.FromArgb(28, 64, 115), Location = new Point(18, 14), AutoSize = true };
        Controls.Add(title);
        var info = new Label { Text = "Paketni tanlang va yuklab oling. Ovoz lokal qayta ishlanadi.", Location = new Point(20, 49), AutoSize = true };
        Controls.Add(info);
        list.Location = new Point(20, 78); list.Size = new Size(450, 244);
        list.HorizontalScrollbar = true;
        list.IntegralHeight = false;
        Controls.Add(list);
        progress.Location = new Point(20, 331); progress.Size = new Size(450, 12); Controls.Add(progress);
        status.Location = new Point(20, 349); status.Size = new Size(450, 23); Controls.Add(status);
        download.Text = "Yuklab olish"; download.Location = new Point(20, 378); download.Size = new Size(135, 32);
        download.FlatStyle = FlatStyle.Flat; download.BackColor = Color.FromArgb(34, 105, 215); download.ForeColor = Color.White;
        Controls.Add(download);
        var close = new Button { Text = "Yopish", Location = new Point(365, 378), Size = new Size(105, 32) };
        close.Click += delegate { Close(); }; Controls.Add(close);
        worker.WorkerReportsProgress = true; worker.WorkerSupportsCancellation = true;
        worker.DoWork += delegate(object sender, DoWorkEventArgs e) {
            try { LanguagePacks.Download((LanguagePack)e.Argument, worker); }
            catch (OperationCanceledException) { e.Cancel = true; }
        };
        worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs e) { progress.Value = e.ProgressPercentage; };
        worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e) {
            list.Enabled = true; progress.Value = 0; download.Text = "Yuklab olish";
            status.Text = e.Cancelled ? "Yuklash bekor qilindi." : e.Error != null ? "Yuklab bo‘lmadi. Internet va bo‘sh joyni tekshiring." : "Paket yuklandi.";
            RefreshList();
            if (closing) Close();
        };
        download.Click += delegate {
            if (worker.IsBusy) { worker.CancelAsync(); status.Text = "Bekor qilinmoqda…"; return; }
            var pack = list.SelectedItem as LanguagePack;
            if (pack == null || LanguagePacks.Installed(pack)) return;
            list.Enabled = false; download.Text = "Bekor qilish"; status.Text = "Yuklanmoqda…";
            worker.RunWorkerAsync(pack);
        };
        list.SelectedIndexChanged += delegate { if (!worker.IsBusy) download.Enabled = list.SelectedItem is LanguagePack && !LanguagePacks.Installed((LanguagePack)list.SelectedItem); };
        FormClosing += delegate(object sender, FormClosingEventArgs e) {
            if (worker.IsBusy) { e.Cancel = true; closing = true; worker.CancelAsync(); status.Text = "Bekor qilinmoqda…"; }
        };
        RefreshList();
    }
    private void RefreshList()
    {
        int selected = list.SelectedIndex;
        list.Items.Clear();
        foreach (LanguagePack pack in LanguagePacks.All) list.Items.Add(pack);
        if (list.Items.Count > 0) list.SelectedIndex = Math.Max(0, Math.Min(selected, list.Items.Count - 1));
    }
}
