using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

internal sealed class InlineInput : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct GuiInfo
    {
        internal int Size, Flags;
        internal IntPtr Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        internal System.Drawing.Rectangle CaretRect;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        internal ushort Key, Scan;
        internal uint Flags, Time;
        internal UIntPtr Extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        internal int X, Y;
        internal uint Data, Flags, Time;
        internal UIntPtr Extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct HardwareInput
    {
        internal uint Message;
        internal ushort Low, High;
    }
    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] internal KeyboardInput Keyboard;
        [FieldOffset(0)] internal MouseInput Mouse;
        [FieldOffset(0)] internal HardwareInput Hardware;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        internal uint Type;
        internal InputUnion Data;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardHookData
    {
        internal uint Key, Scan, Flags, Time;
        internal UIntPtr Extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseHookData
    {
        internal int X, Y;
        internal uint Data, Flags, Time;
        internal UIntPtr Extra;
    }
    private delegate IntPtr HookProc(int code, IntPtr message, IntPtr data);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int kind, HookProc proc, IntPtr module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
    [DllImport("kernel32.dll", CharSet = CharSet.Auto)] private static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread, ref GuiInfo info);
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, Input[] inputs, int size);
    private readonly HookProc keyboardProc, mouseProc;
    private IntPtr keyboardHook, mouseHook;
    internal Action UserInteracted;
    internal Func<System.Drawing.Point, bool> IgnoreMouseAt;

    internal InlineInput()
    {
        keyboardProc = KeyboardCallback;
        mouseProc = MouseCallback;
        IntPtr module = GetModuleHandle(null);
        keyboardHook = SetWindowsHookEx(13, keyboardProc, module, 0);
        mouseHook = SetWindowsHookEx(14, mouseProc, module, 0);
        if (keyboardHook == IntPtr.Zero || mouseHook == IntPtr.Zero)
        {
            Dispose();
            throw new InvalidOperationException("Could not install input monitoring.");
        }
    }
    private IntPtr KeyboardCallback(int code, IntPtr message, IntPtr data)
    {
        if (code >= 0 && (message.ToInt32() == 0x100 || message.ToInt32() == 0x104))
        {
            var key = Marshal.PtrToStructure<KeyboardHookData>(data);
            // Ignore injected keys and modifier keys used by the dictation shortcut.
            if ((key.Flags & 0x10) == 0 && key.Key != 0x10 && key.Key != 0x11 &&
                key.Key != 0x12 && key.Key != 0xA0 && key.Key != 0xA1 &&
                key.Key != 0xA2 && key.Key != 0xA3 && key.Key != 0xA4 && key.Key != 0xA5 &&
                key.Key != 0x5B && key.Key != 0x5C)
            {
                bool shortcut = key.Key == 0x44 &&
                    (System.Windows.Forms.Control.ModifierKeys & System.Windows.Forms.Keys.Control) != 0 &&
                    (System.Windows.Forms.Control.ModifierKeys & System.Windows.Forms.Keys.Alt) != 0;
                if (!shortcut && UserInteracted != null) UserInteracted();
            }
        }
        return CallNextHookEx(keyboardHook, code, message, data);
    }
    private IntPtr MouseCallback(int code, IntPtr message, IntPtr data)
    {
        int kind = message.ToInt32();
        if (code >= 0 && (kind == 0x201 || kind == 0x204 || kind == 0x207 || kind == 0x20B))
        {
            var mouse = Marshal.PtrToStructure<MouseHookData>(data);
            bool ignored = IgnoreMouseAt != null && IgnoreMouseAt(new System.Drawing.Point(mouse.X, mouse.Y));
            if ((mouse.Flags & 1) == 0 && !ignored && UserInteracted != null) UserInteracted();
        }
        return CallNextHookEx(mouseHook, code, message, data);
    }
    internal static IntPtr FocusedControl()
    {
        var info = new GuiInfo { Size = Marshal.SizeOf(typeof(GuiInfo)) };
        return GetGUIThreadInfo(0, ref info) ? info.Focus : IntPtr.Zero;
    }
    private static Input Key(ushort virtualKey, ushort scan, uint flags)
    {
        return new Input { Type = 1, Data = new InputUnion {
            Keyboard = new KeyboardInput { Key = virtualKey, Scan = scan, Flags = flags }
        }};
    }
    internal static bool ReplaceSuffix(string previous, string next)
    {
        int common = 0;
        while (common < previous.Length && common < next.Length && previous[common] == next[common]) common++;
        if (common > 0 && common < previous.Length && Char.IsHighSurrogate(previous[common - 1])) common--;
        var inputs = new List<Input>();
        int remove = previous.Length - common;
        for (int i = 0; i < remove; i++)
        {
            inputs.Add(Key(0x08, 0, 0));
            inputs.Add(Key(0x08, 0, 2));
        }
        for (int i = common; i < next.Length; i++)
        {
            inputs.Add(Key(0, next[i], 4));
            inputs.Add(Key(0, next[i], 6));
        }
        if (inputs.Count == 0) return true;
        return SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(Input))) == inputs.Count;
    }
    public void Dispose()
    {
        if (keyboardHook != IntPtr.Zero) { UnhookWindowsHookEx(keyboardHook); keyboardHook = IntPtr.Zero; }
        if (mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(mouseHook); mouseHook = IntPtr.Zero; }
    }
}
