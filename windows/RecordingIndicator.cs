using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class RecordingIndicator : Form
{
    private readonly Timer animation = new Timer();
    private readonly float scale;
    private readonly LayeredSurface surface;
    private readonly float[] levels = new float[15], targets = new float[15];
    private float visibility;
    private bool finishing, fading, closePressed;
    internal Action CancelRequested;
    internal int SurfaceError { get { return surface.LastError; } }

    internal RecordingIndicator()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
        int width = (int)Math.Round(236 * scale), height = (int)Math.Round(62 * scale);
        ClientSize = new Size(width, height);
        surface = new LayeredSurface(width, height);
        animation.Interval = 33;
        animation.Tick += delegate { TickAnimation(); };
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.ExStyle |= 0x00080000 | 0x08000000 | 0x00000080;
            return p;
        }
    }
    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x0021) { message.Result = (IntPtr)3; return; }
        base.WndProc(ref message);
    }
    internal bool ContainsScreenPoint(Point point) { return Visible && Bounds.Contains(point); }
    private bool OverClose(Point p)
    {
        float x = p.X / scale, y = p.Y / scale;
        return (x - 208) * (x - 208) + (y - 31) * (y - 31) <= 15 * 15;
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && OverClose(e.Location)) { closePressed = true; Capture = true; }
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        bool cancel = closePressed && e.Button == MouseButtons.Left && OverClose(e.Location);
        closePressed = false;
        Capture = false;
        base.OnMouseUp(e);
        if (cancel && CancelRequested != null) CancelRequested();
    }
    internal void BeginAt(IntPtr window)
    {
        Rectangle area = Screen.FromHandle(window).WorkingArea;
        Location = new Point(area.Left + (area.Width - Width) / 2, area.Bottom - Height - (int)Math.Round(scale));
        Array.Clear(levels, 0, levels.Length);
        Array.Clear(targets, 0, targets.Length);
        visibility = 0;
        finishing = fading = closePressed = false;
        Present();
        if (!Visible) Show();
        Present();
        animation.Start();
    }
    internal void Audio(byte[] pcm)
    {
        if (finishing || fading || pcm.Length < 2) return;
        int count = pcm.Length / 2;
        for (int bar = 0; bar < targets.Length; bar++)
        {
            int start = count * bar / targets.Length, end = count * (bar + 1) / targets.Length;
            double sum = 0;
            for (int i = start; i < end; i++)
            {
                short sample = (short)(pcm[i * 2] | (pcm[i * 2 + 1] << 8));
                double v = sample / 32768.0;
                sum += v * v;
            }
            double rms = Math.Sqrt(sum / Math.Max(1, end - start));
            targets[bar] = (float)Math.Min(1, Math.Sqrt(Math.Max(0, rms - .005) * 9));
        }
    }
    internal void Finishing() { finishing = true; Array.Clear(targets, 0, targets.Length); if (Visible) animation.Start(); }
    internal void Dismiss() { fading = true; if (Visible) animation.Start(); else animation.Stop(); }
    private void TickAnimation()
    {
        visibility = Math.Max(0, Math.Min(1, visibility + (fading ? -.13f : .16f)));
        if (fading && visibility <= 0) { Hide(); animation.Stop(); return; }
        for (int i = 0; i < levels.Length; i++)
        {
            levels[i] += (targets[i] - levels[i]) * (targets[i] > levels[i] ? .55f : .24f);
            targets[i] *= .88f;
        }
        if (Visible) Present();
    }
    private void Present()
    {
        if (surface != null && !IsDisposed)
            surface.Present(Handle, Location, (byte)Math.Round(255 * visibility), DrawPill);
    }
    protected override void OnPaintBackground(PaintEventArgs e) { }
    protected override void OnPaint(PaintEventArgs e) { DrawPill(e.Graphics); }
    private static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        float d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    private void DrawPill(Graphics g)
    {
        var state = g.Save();
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 6; i >= 1; i--)
        {
            using (var shadow = RoundRect(new RectangleF(8-i*.65f, 8-i*.35f+2, 220+i*1.3f, 46+i*.7f), 24+i*.35f))
            using (var brush = new SolidBrush(Color.FromArgb(7, 30, 72, 126)))
                g.FillPath(brush, shadow);
        }
        using (var path = RoundRect(new RectangleF(8, 8, 220, 46), 23))
        {
            using (var fill = new LinearGradientBrush(new RectangleF(8, 8, 220, 46),
                Color.FromArgb(249, 255, 255, 255), Color.FromArgb(244, 225, 240, 255), 65f))
                g.FillPath(fill, path);
            using (var edge = new Pen(Color.FromArgb(242, 255, 255, 255), 1.2f)) g.DrawPath(edge, path);
        }
        using (var halo = new SolidBrush(Color.FromArgb(38, 70, 151, 250))) g.FillEllipse(halo, 18, 22, 18, 18);
        using (var dot = new LinearGradientBrush(new RectangleF(22, 26, 10, 10),
            Color.FromArgb(117, 208, 255), Color.FromArgb(47, 111, 234), 60f))
            g.FillEllipse(dot, 22, 26, 10, 10);
        for (int i = 0; i < levels.Length; i++)
        {
            float h = 3 + 20 * levels[i] * (1 - Math.Abs(i - 7) / 12f);
            float x = 59 + i * 7;
            using (var bar = RoundRect(new RectangleF(x, 31-h/2, 3, h), 1.5f))
            using (var brush = new SolidBrush(Color.FromArgb(70 + (int)(levels[i]*29), 142, 234)))
                g.FillPath(brush, bar);
        }
        using (var bg = new SolidBrush(closePressed ? Color.FromArgb(184, 207, 234) : Color.FromArgb(215, 230, 246)))
            g.FillEllipse(bg, 194, 17, 28, 28);
        using (var pen = new Pen(Color.FromArgb(82, 113, 148), 1.7f))
        {
            pen.StartCap = pen.EndCap = LineCap.Round;
            g.DrawLine(pen, 204, 27, 212, 35);
            g.DrawLine(pen, 212, 27, 204, 35);
        }
        g.Restore(state);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { animation.Dispose(); if (surface != null) surface.Dispose(); }
        base.Dispose(disposing);
    }

    private sealed class LayeredSurface : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct PointNative { internal int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        private struct SizeNative { internal int Width, Height; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct Blend { internal byte Operation, Flags, Alpha, Format; }
        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfo
        {
            internal uint HeaderSize;
            internal int Width, Height;
            internal ushort Planes, BitCount;
            internal uint Compression, ImageSize;
            internal int XPels, YPels;
            internal uint ColorsUsed, ColorsImportant, Color;
        }
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info,
            uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool UpdateLayeredWindow(
            IntPtr window, IntPtr screen, ref PointNative destination, ref SizeNative size,
            IntPtr sourceDC, ref PointNative source, uint key, ref Blend blend, uint flags);

        private readonly int width, height;
        private readonly Bitmap large, small;
        private readonly byte[] pixels;
        private IntPtr dc, bitmap, previous, bits;
        internal int LastError { get; private set; }
        internal LayeredSurface(int width, int height)
        {
            this.width = width; this.height = height;
            large = new Bitmap(width * 3, height * 3, PixelFormat.Format32bppPArgb);
            small = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            pixels = new byte[width * height * 4];
            IntPtr screen = GetDC(IntPtr.Zero);
            try
            {
                dc = CreateCompatibleDC(screen);
                var info = new BitmapInfo { HeaderSize = 40, Width = width, Height = -height,
                    Planes = 1, BitCount = 32, Compression = 0, ImageSize = (uint)(width * height * 4) };
                bitmap = CreateDIBSection(screen, ref info, 0, out bits, IntPtr.Zero, 0);
                if (dc == IntPtr.Zero || bitmap == IntPtr.Zero || bits == IntPtr.Zero)
                    throw new InvalidOperationException("Could not create indicator surface.");
                previous = SelectObject(dc, bitmap);
            }
            finally { ReleaseDC(IntPtr.Zero, screen); }
        }
        internal void Present(IntPtr window, Point location, byte alpha, Action<Graphics> draw)
        {
            using (Graphics g = Graphics.FromImage(large))
            {
                g.Clear(Color.Transparent);
                g.ScaleTransform(3, 3);
                draw(g);
            }
            using (Graphics g = Graphics.FromImage(small))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(large, new Rectangle(0, 0, width, height), 0, 0, large.Width, large.Height, GraphicsUnit.Pixel);
            }
            var data = small.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                for (int row = 0; row < height; row++)
                    Marshal.Copy(IntPtr.Add(data.Scan0, row * data.Stride), pixels, row * width * 4, width * 4);
            }
            finally { small.UnlockBits(data); }
            Marshal.Copy(pixels, 0, bits, pixels.Length);
            var dest = new PointNative { X = location.X, Y = location.Y };
            var source = new PointNative();
            var size = new SizeNative { Width = width, Height = height };
            var blend = new Blend { Alpha = alpha, Format = 1 };
            LastError = UpdateLayeredWindow(window, IntPtr.Zero, ref dest, ref size, dc, ref source, 0, ref blend, 2)
                ? 0 : Marshal.GetLastWin32Error();
        }
        public void Dispose()
        {
            if (dc != IntPtr.Zero && previous != IntPtr.Zero) SelectObject(dc, previous);
            if (bitmap != IntPtr.Zero) { DeleteObject(bitmap); bitmap = IntPtr.Zero; }
            if (dc != IntPtr.Zero) { DeleteDC(dc); dc = IntPtr.Zero; }
            large.Dispose(); small.Dispose();
        }
    }
}
