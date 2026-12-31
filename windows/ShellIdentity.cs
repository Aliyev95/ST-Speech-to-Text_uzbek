using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Windows.Forms;

internal static class ShellIdentity
{
    internal const string AppId = "ST.SpeechToText.Desktop";
    private static readonly Guid Model = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey
    {
        internal Guid Format;
        internal uint Id;
        internal PropertyKey(uint id) { Format = Model; Id = id; }
    }
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PropVariant
    {
        [FieldOffset(0)] internal ushort Type;
        [FieldOffset(8)] internal IntPtr Pointer;
    }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        [PreserveSig] int SetValue(ref PropertyKey key, ref PropVariant value);
        [PreserveSig] int Commit();
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string id);
    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid iid, out IPropertyStore store);
    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant value);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern void SHChangeNotify(int eventId, uint flags, string path, IntPtr unused);

    internal static void Initialize()
    {
        SetCurrentProcessExplicitAppUserModelID(AppId);
    }
    private static void SetString(IPropertyStore store, uint id, string text)
    {
        var key = new PropertyKey(id);
        var value = new PropVariant { Type = 31, Pointer = Marshal.StringToCoTaskMemUni(text) };
        try { Marshal.ThrowExceptionForHR(store.SetValue(ref key, ref value)); }
        finally { PropVariantClear(ref value); }
    }
    internal static void Window(IntPtr hwnd)
    {
        IPropertyStore store = null;
        try
        {
            Guid iid = typeof(IPropertyStore).GUID;
            Marshal.ThrowExceptionForHR(SHGetPropertyStoreForWindow(hwnd, ref iid, out store));
            string exe = Application.ExecutablePath;
            SetString(store, 3, exe + ",0");
            SetString(store, 2, "\"" + exe + "\" --settings");
            SetString(store, 4, "ST");
            SetString(store, 5, AppId);
            Marshal.ThrowExceptionForHR(store.Commit());
        }
        catch (COMException) { }
        finally { if (store != null) Marshal.ReleaseComObject(store); }
    }
    internal static void Shortcut(string path)
    {
        object link = null;
        try
        {
            link = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046")));
            var file = (IPersistFile)link;
            file.Load(path, 2);
            var store = (IPropertyStore)link;
            SetString(store, 5, AppId);
            Marshal.ThrowExceptionForHR(store.Commit());
            file.Save(path, true);
            SHChangeNotify(0x00002000, 0x0005, path, IntPtr.Zero);
        }
        finally { if (link != null) Marshal.ReleaseComObject(link); }
    }
}
