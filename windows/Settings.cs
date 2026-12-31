using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class TinySettings
{
    internal string Language = "uz";
    internal string Script = "latin1995";
    internal uint Modifiers = 3;
    internal Keys Key = Keys.D;
    internal string Microphone = "";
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
            uint mods; int key;
            if (lines.Length > 3 && UInt32.TryParse(lines[2], out mods) && Int32.TryParse(lines[3], out key) && Hotkey.Valid(mods, (Keys)key))
            { settings.Modifiers = mods; settings.Key = (Keys)key; }
            if (lines.Length > 4) settings.Microphone = lines[4];
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return settings;
    }

    internal TinySettings Copy()
    {
        return (TinySettings)MemberwiseClone();
    }

    internal void Save()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllLines(FilePath, new string[] { Language, Script, Modifiers.ToString(), ((int)Key).ToString(), Microphone });
    }
}

internal static class Hotkey
{
    internal static bool Valid(uint modifiers, Keys key)
    {
        bool letter = key >= Keys.A && key <= Keys.Z;
        bool digit = key >= Keys.D0 && key <= Keys.D9;
        bool function = key >= Keys.F1 && key <= Keys.F24;
        return (modifiers & ~7u) == 0 && (modifiers & 3u) != 0 && (letter || digit || function || key == Keys.Space);
    }
    internal static string Format(uint modifiers, Keys key)
    {
        var parts = new List<string>();
        if ((modifiers & 2) != 0) parts.Add("Ctrl");
        if ((modifiers & 1) != 0) parts.Add("Alt");
        if ((modifiers & 4) != 0) parts.Add("Shift");
        parts.Add(key >= Keys.D0 && key <= Keys.D9 ? ((int)key - (int)Keys.D0).ToString() : key.ToString());
        return String.Join(" + ", parts.ToArray());
    }
}

internal static class StartupSetting
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "STSpeechToText";
    internal static bool Enabled()
    {
        using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
            return key != null && key.GetValue(ValueName) != null;
    }
    internal static void SetEnabled(bool enabled)
    {
        using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (enabled) key.SetValue(ValueName, "\"" + Application.ExecutablePath + "\" --background", RegistryValueKind.String);
            else key.DeleteValue(ValueName, false);
        }
    }
}

internal static class MicrophoneDevices
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Caps
    {
        internal ushort Manufacturer, Product;
        internal uint Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] internal string Name;
        internal uint Formats;
        internal ushort Channels, Reserved;
    }
    [DllImport("winmm.dll")] private static extern uint waveInGetNumDevs();
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern int waveInGetDevCapsW(UIntPtr id, out Caps caps, uint size);
    internal static List<string> Names()
    {
        var names = new List<string>();
        for (uint i = 0; i < waveInGetNumDevs(); i++)
        {
            Caps caps;
            if (waveInGetDevCapsW(new UIntPtr(i), out caps, (uint)Marshal.SizeOf(typeof(Caps))) == 0)
                names.Add(caps.Name);
        }
        return names;
    }
    internal static uint Resolve(string name)
    {
        if (String.IsNullOrEmpty(name)) return UInt32.MaxValue;
        for (uint i = 0; i < waveInGetNumDevs(); i++)
        {
            Caps caps;
            if (waveInGetDevCapsW(new UIntPtr(i), out caps, (uint)Marshal.SizeOf(typeof(Caps))) == 0 && caps.Name == name) return i;
        }
        return UInt32.MaxValue;
    }
}
