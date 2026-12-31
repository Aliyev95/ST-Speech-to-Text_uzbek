using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct WaveFormat
    {
        internal ushort FormatTag, Channels;
        internal uint SamplesPerSecond, AverageBytesPerSecond;
        internal ushort BlockAlign, BitsPerSample, ExtraSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct WaveHeader
    {
        internal IntPtr Data;
        internal uint BufferLength, BytesRecorded;
        internal UIntPtr User;
        internal uint Flags, Loops;
        internal IntPtr Next;
        internal UIntPtr Reserved;
    }

    [DllImport("winmm.dll")] internal static extern int waveInOpen(out IntPtr handle, uint device, ref WaveFormat format, IntPtr callback, IntPtr instance, uint flags);
    [DllImport("winmm.dll")] internal static extern int waveInPrepareHeader(IntPtr handle, IntPtr header, uint size);
    [DllImport("winmm.dll")] internal static extern int waveInUnprepareHeader(IntPtr handle, IntPtr header, uint size);
    [DllImport("winmm.dll")] internal static extern int waveInAddBuffer(IntPtr handle, IntPtr header, uint size);
    [DllImport("winmm.dll")] internal static extern int waveInStart(IntPtr handle);
    [DllImport("winmm.dll")] internal static extern int waveInReset(IntPtr handle);
    [DllImport("winmm.dll")] internal static extern int waveInClose(IntPtr handle);
    [DllImport("user32.dll", SetLastError = true)] internal static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr window, int id);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
}

internal sealed class Microphone : IDisposable
{
    private sealed class Buffer
    {
        internal IntPtr Header, Data;
        internal bool Prepared;
    }

    private const int ChunkBytes = 6400;
    private static readonly uint HeaderSize = (uint)Marshal.SizeOf(typeof(Native.WaveHeader));
    private readonly List<Buffer> buffers = new List<Buffer>();
    private readonly Queue<Buffer> queued = new Queue<Buffer>();
    private IntPtr handle;
    internal Action<byte[]> Audio;
    internal IntPtr Handle { get { return handle; } }

    internal void Start(IntPtr window, string device)
    {
        var format = new Native.WaveFormat {
            FormatTag = 1, Channels = 1, SamplesPerSecond = 16000,
            AverageBytesPerSecond = 32000, BlockAlign = 2, BitsPerSample = 16
        };
        try
        {
            Check(Native.waveInOpen(out handle, MicrophoneDevices.Resolve(device), ref format, window, IntPtr.Zero, 0x10000));
            for (int index = 0; index < 4; index++)
            {
                var buffer = new Buffer();
                buffers.Add(buffer);
                buffer.Data = Marshal.AllocHGlobal(ChunkBytes);
                buffer.Header = Marshal.AllocHGlobal((int)HeaderSize);
                Marshal.StructureToPtr(new Native.WaveHeader {
                    Data = buffer.Data, BufferLength = ChunkBytes
                }, buffer.Header, false);
                Check(Native.waveInPrepareHeader(handle, buffer.Header, HeaderSize));
                buffer.Prepared = true;
                Check(Native.waveInAddBuffer(handle, buffer.Header, HeaderSize));
                queued.Enqueue(buffer);
            }
            Check(Native.waveInStart(handle));
        }
        catch { Dispose(); throw; }
    }

    internal void Drain(bool requeue)
    {
        while (queued.Count > 0)
        {
            var buffer = queued.Peek();
            var header = Marshal.PtrToStructure<Native.WaveHeader>(buffer.Header);
            if ((header.Flags & 1) == 0) break;
            queued.Dequeue();
            int length = Math.Min((int)header.BytesRecorded, ChunkBytes) & ~1;
            if (length > 0)
            {
                var audio = new byte[length];
                Marshal.Copy(buffer.Data, audio, 0, length);
                if (Audio != null) Audio(audio);
            }
            if (requeue)
            {
                Check(Native.waveInAddBuffer(handle, buffer.Header, HeaderSize));
                queued.Enqueue(buffer);
            }
        }
    }

    internal void Stop()
    {
        if (handle == IntPtr.Zero) return;
        Check(Native.waveInReset(handle));
        Drain(false);
        Dispose();
    }

    private static void Check(int result)
    {
        if (result != 0) throw new InvalidOperationException("Microphone error: " + result);
    }

    public void Dispose()
    {
        if (handle != IntPtr.Zero)
        {
            Native.waveInReset(handle);
            foreach (var buffer in buffers)
                if (buffer.Prepared) Native.waveInUnprepareHeader(handle, buffer.Header, HeaderSize);
            Native.waveInClose(handle);
            handle = IntPtr.Zero;
        }
        foreach (var buffer in buffers)
        {
            if (buffer.Header != IntPtr.Zero) Marshal.FreeHGlobal(buffer.Header);
            if (buffer.Data != IntPtr.Zero) Marshal.FreeHGlobal(buffer.Data);
        }
        buffers.Clear();
        queued.Clear();
    }
}

internal sealed class DictationWindow : Form
{
    private readonly NotifyIcon tray;
    private readonly Icon brandIcon;
    private readonly InlineInput inline;
    private readonly RecordingIndicator indicator = new RecordingIndicator();
    private TinySettings settings = TinySettings.Load();
    private readonly BlockingCollection<string> commands = new BlockingCollection<string>();
    private Process worker;
    private Microphone microphone;
    private IntPtr target, focus;
    private bool ready, stopping, interrupted;
    private bool hotkeyRegistered;
    private SettingsWindow settingsWindow;
    private string lastTranscript = "";
    private ToolStripMenuItem languageMenu, dictateMenu, statusMenu;
    private string committed = "";
    private string partial = "";
    private string displayed = "";

    internal DictationWindow()
    {
        ShowInTaskbar = false;
        brandIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? (Icon)SystemIcons.Application.Clone();
        var menu = new ContextMenuStrip { Renderer = new STMenuRenderer(), ShowImageMargin = true };
        statusMenu = new ToolStripMenuItem("ST · tayyor") { Enabled = false };
        menu.Items.Add(statusMenu);
        menu.Items.Add(new ToolStripSeparator());
        dictateMenu = new ToolStripMenuItem("Diktovkani boshlash", STMenuRenderer.Image("mic"), delegate { Toggle(); });
        menu.Items.Add(dictateMenu);
        menu.Items.Add("Oxirgi matndan nusxa olish", STMenuRenderer.Image("copy"), delegate {
            try { if (lastTranscript.Length > 0) Clipboard.SetText(lastTranscript); }
            catch (Exception error) { Notice(error.Message); }
        });
        languageMenu = new ToolStripMenuItem("Til", STMenuRenderer.Image("language"));
        menu.Items.Add(languageMenu);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Sozlamalar…", STMenuRenderer.Image("general"), delegate { OpenSettings(); });
        menu.Items.Add("Chiqish", STMenuRenderer.Image("exit"), delegate { Close(); });
        menu.Opening += delegate {
            statusMenu.Text = microphone != null ? "ST · tinglayapti" : stopping ? "ST · yakunlanmoqda" : ready ? "ST · tayyor" : "ST · yuklanmoqda";
            dictateMenu.Text = (microphone != null ? "Diktovkani to‘xtatish" : "Diktovkani boshlash") + " (" + Hotkey.Format(settings.Modifiers, settings.Key) + ")";
            dictateMenu.Enabled = ready && !stopping;
            menu.Items[3].Enabled = lastTranscript.Length > 0;
            languageMenu.Text = "Til · " + LanguagePacks.Name(settings.Language);
            languageMenu.DropDownItems.Clear();
            foreach (string code in LanguagePacks.Available())
            {
                string chosen = code;
                var item = new ToolStripMenuItem(LanguagePacks.Name(code)) { Checked = code == settings.Language };
                item.Click += delegate {
                    if (microphone != null || stopping) return;
                    var next = settings.Copy(); next.Language = chosen;
                    string error = ApplySettings(next, StartupSetting.Enabled());
                    if (error != null) Notice(error);
                };
                languageMenu.DropDownItems.Add(item);
            }
        };
        tray = new NotifyIcon { Icon = brandIcon, Text = "ST", ContextMenuStrip = menu, Visible = true };
        hotkeyRegistered = Native.RegisterHotKey(Handle, 1, 0x4000 | settings.Modifiers, (uint)settings.Key);
        if (!hotkeyRegistered) Notice("Diktovka tugmalari band. Sozlamalarda boshqasini tanlang.");
        inline = new InlineInput();
        inline.IgnoreMouseAt = indicator.ContainsScreenPoint;
        indicator.CancelRequested = CancelRecording;
        inline.UserInteracted = delegate {
            if (microphone == null || interrupted) return;
            interrupted = true;
            Post(delegate { if (microphone != null) StopRecording(); });
        };
        StartWorker();
    }

    protected override void SetVisibleCore(bool value) { base.SetVisibleCore(false); }

    internal void OpenSettings()
    {
        if (microphone != null || stopping) { Notice("Avval diktovkani to‘xtating."); return; }
        if (settingsWindow != null) { settingsWindow.Activate(); return; }
        using (var window = new SettingsWindow(settings, ApplySettings))
        {
            settingsWindow = window;
            try { window.ShowDialog(); }
            finally { settingsWindow = null; }
        }
    }

    private string ApplySettings(TinySettings next, bool startup)
    {
        bool changed = !hotkeyRegistered || next.Modifiers != settings.Modifiers || next.Key != settings.Key;
        bool oldRegistered = hotkeyRegistered;
        bool oldStartup = false, startupChanged = false;
        if (changed)
        {
            if (hotkeyRegistered) Native.UnregisterHotKey(Handle, 1);
            hotkeyRegistered = Native.RegisterHotKey(Handle, 1, 0x4000 | next.Modifiers, (uint)next.Key);
            if (!hotkeyRegistered)
            {
                if (oldRegistered) hotkeyRegistered = Native.RegisterHotKey(Handle, 1, 0x4000 | settings.Modifiers, (uint)settings.Key);
                return "Bu tugmalar band. Boshqa birikmani tanlang.";
            }
        }
        try
        {
            oldStartup = StartupSetting.Enabled();
            if (oldStartup != startup) { StartupSetting.SetEnabled(startup); startupChanged = true; }
            next.Save(); settings = next;
            Notice("Sozlamalar saqlandi.");
            return null;
        }
        catch (Exception error)
        {
            if (startupChanged) { try { StartupSetting.SetEnabled(oldStartup); } catch (Exception) { } }
            if (changed)
            {
                Native.UnregisterHotKey(Handle, 1);
                hotkeyRegistered = oldRegistered && Native.RegisterHotKey(Handle, 1, 0x4000 | settings.Modifiers, (uint)settings.Key);
            }
            return "Saqlab bo‘lmadi: " + error.Message;
        }
    }

    private void Notice(string message)
    {
        tray.ShowBalloonTip(3000, "ST", message, ToolTipIcon.Info);
    }

    private void StartWorker()
    {
        string bundledNode = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "node.exe");
        var start = new ProcessStartInfo {
            FileName = File.Exists(bundledNode) ? bundledNode : "node.exe",
            Arguments = "\"" + Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "live-worker.js") + "\"",
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        start.EnvironmentVariables["ST_MODEL_DIR"] = LanguagePacks.DirectoryPath;
        worker = new Process { StartInfo = start, EnableRaisingEvents = true };
        worker.OutputDataReceived += delegate(object sender, DataReceivedEventArgs args) {
            if (args.Data != null) Post(delegate { Receive(args.Data); });
        };
        worker.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs args) {
            if (!String.IsNullOrWhiteSpace(args.Data)) Post(delegate { Notice(args.Data); });
        };
        worker.Exited += delegate {
            Post(delegate {
                ready = false;
                indicator.Dismiss();
                if (microphone != null) { microphone.Dispose(); microphone = null; }
                stopping = false;
                Notice("Ovozni tanish jarayoni to‘xtadi. ST ni qayta ishga tushiring.");
            });
        };
        worker.Start();
        worker.BeginOutputReadLine();
        worker.BeginErrorReadLine();
        Task.Run(delegate {
            try
            {
                foreach (string command in commands.GetConsumingEnumerable())
                {
                    worker.StandardInput.WriteLine(command);
                    worker.StandardInput.Flush();
                }
            }
            catch (Exception error) { Post(delegate { Notice(error.Message); }); }
        });
    }

    private void Post(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        try { BeginInvoke(action); } catch (InvalidOperationException) { }
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x0312 && message.WParam.ToInt32() == 1)
        {
            if (settingsWindow != null) settingsWindow.CaptureRegistered(settings.Modifiers, settings.Key);
            else Toggle();
        }
        if (message.Msg == 0x03C0 && microphone != null && message.WParam == microphone.Handle)
        {
            try { microphone.Drain(true); }
            catch (Exception error) { Notice(error.Message); StopRecording(); }
        }
        base.WndProc(ref message);
    }

    private void Toggle()
    {
        if (!ready || stopping) return;
        if (microphone != null) { StopRecording(); return; }
        target = Native.GetForegroundWindow();
        focus = InlineInput.FocusedControl();
        interrupted = false;
        committed = partial = displayed = "";
        microphone = new Microphone();
        microphone.Audio = delegate(byte[] audio) {
            indicator.Audio(audio);
            commands.Add("A" + Convert.ToBase64String(audio));
        };
        try
        {
            LanguagePack pack = LanguagePacks.Find(settings.Language);
            commands.Add("START " + Uri.EscapeDataString(settings.Language) + " " + settings.Script + " " + (pack == null ? "-" : pack.Id));
            microphone.Start(Handle, settings.Microphone);
            indicator.BeginAt(target);
            tray.Text = "ST - tinglayapti";
        }
        catch (Exception error)
        {
            microphone.Dispose();
            microphone = null;
            indicator.Dismiss();
            commands.Add("STOP");
            Notice(error.Message);
        }
    }

    private void StopRecording()
    {
        if (microphone == null) return;
        try { microphone.Stop(); }
        catch (Exception error) { Notice(error.Message); }
        finally { microphone.Dispose(); microphone = null; }
        stopping = true;
        indicator.Finishing();
        commands.Add("STOP");
        tray.Text = "ST - yakunlanmoqda";
    }

    private void CancelRecording()
    {
        if (microphone == null) return;
        if (!interrupted && Native.GetForegroundWindow() == target && InlineInput.FocusedControl() == focus)
        {
            if (InlineInput.ReplaceSuffix(displayed, "")) displayed = "";
        }
        interrupted = true;
        StopRecording();
        indicator.Dismiss();
    }

    private void UpdateInline()
    {
        if (interrupted || (microphone == null && !stopping)) return;
        if (Native.GetForegroundWindow() != target || InlineInput.FocusedControl() != focus)
        {
            interrupted = true;
            if (microphone != null) StopRecording();
            return;
        }
        string next = committed + (partial.Length > 0 && committed.Length > 0 ? " " : "") + partial;
        if (!InlineInput.ReplaceSuffix(displayed, next))
        {
            interrupted = true;
            if (microphone != null) StopRecording();
            Notice("This field could not accept dictation.");
            return;
        }
        displayed = next;
    }

    private void Receive(string line)
    {
        if (line.Length == 0) return;
        string text = Encoding.UTF8.GetString(Convert.FromBase64String(line.Substring(1)));
        switch (line[0])
        {
            case 'R':
                ready = true;
                tray.Text = "ST - tayyor";
                Notice(Hotkey.Format(settings.Modifiers, settings.Key) + ": jonli diktovka");
                break;
            case 'C':
                committed += (committed.Length > 0 ? " " : "") + text;
                partial = partial.StartsWith(text, StringComparison.Ordinal) ? partial.Substring(text.Length).TrimStart() : "";
                UpdateInline();
                break;
            case 'P':
                partial = text;
                UpdateInline();
                break;
            case 'L':
                string[] detected = text.Split('|');
                string languageName = LanguagePacks.Name(detected[0]);
                tray.Text = "ST - " + languageName;
                if (detected.Length > 1 && detected[1] == "fallback")
                    Notice("Tilni ishonchli aniqlab bo‘lmadi. " + languageName + " ishlatilmoqda.");
                break;
            case 'D':
                indicator.Dismiss();
                if (!interrupted && committed.Length > 0) lastTranscript = committed;
                if (!interrupted && stopping)
                {
                    partial = "";
                    UpdateInline();
                }
                stopping = false;
                tray.Text = "ST - tayyor";
                break;
            case 'E':
                indicator.Dismiss();
                ready = false;
                stopping = false;
                if (microphone != null) { microphone.Dispose(); microphone = null; }
                Notice("TinyASR: " + text);
                break;
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        if (hotkeyRegistered) Native.UnregisterHotKey(Handle, 1);
        if (inline != null) inline.Dispose();
        indicator.Dispose();
        if (microphone != null) microphone.Dispose();
        commands.CompleteAdding();
        if (worker != null)
        {
            try { if (!worker.HasExited) worker.Kill(); } catch (InvalidOperationException) { }
            worker.Dispose();
        }
        tray.Visible = false;
        if (tray.ContextMenuStrip != null) tray.ContextMenuStrip.Dispose();
        tray.Dispose();
        brandIcon.Dispose();
        base.OnFormClosed(e);
    }

    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--set-shortcut-id")
        {
            try { ShellIdentity.Shortcut(args[1]); }
            catch (Exception) { Environment.ExitCode = 1; }
            return;
        }
        ShellIdentity.Initialize();
        Application.EnableVisualStyles();
        bool created;
        using (var mutex = new Mutex(true, @"Local\STSpeechToText", out created))
        try
        {
            bool background = Array.IndexOf(args, "--background") >= 0;
            bool showSettings = !background;
            if (!created)
            {
                if (!background)
                {
                    for (int attempt = 0; attempt < 20; attempt++)
                    {
                        try { using (var signal = EventWaitHandle.OpenExisting(@"Local\STSpeechToTextSettings")) signal.Set(); break; }
                        catch (WaitHandleCannotBeOpenedException) { Thread.Sleep(100); }
                    }
                }
                return;
            }
            using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\STSpeechToTextSettings"))
            using (var window = new DictationWindow())
            {
                var wait = ThreadPool.RegisterWaitForSingleObject(signal, delegate { window.RequestSettings(); }, null, Timeout.Infinite, false);
                try
                {
                    if (showSettings) window.BeginInvoke(new MethodInvoker(window.OpenSettings));
                    Application.Run(window);
                }
                finally { wait.Unregister(null); }
            }
        }
        catch (Exception error) { MessageBox.Show(error.Message, "ST"); }
    }

    private void RequestSettings() { Post(OpenSettings); }
}
