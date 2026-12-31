using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

internal static class MakeAndroidBrand
{
    private static void Quad(GraphicsPath path, float x, float y, float cx, float cy, float ex, float ey)
    {
        path.AddBezier(x, y, x + (cx - x) * 2 / 3, y + (cy - y) * 2 / 3,
            ex + (cx - ex) * 2 / 3, ey + (cy - ey) * 2 / 3, ex, ey);
    }

    public static void Main(string[] args)
    {
        using (var bitmap = new Bitmap(1024, 1024, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.ScaleTransform(1024f / 100f, 1024f / 100f);
            using (var outline = new GraphicsPath())
            {
                outline.StartFigure();
                outline.AddLine(24, 0, 76, 0);
                Quad(outline, 76, 0, 100, 0, 100, 24);
                outline.AddLine(100, 24, 100, 76);
                Quad(outline, 100, 76, 100, 100, 76, 100);
                outline.AddLine(76, 100, 24, 100);
                Quad(outline, 24, 100, 0, 100, 0, 76);
                outline.AddLine(0, 76, 0, 24);
                Quad(outline, 0, 24, 0, 0, 24, 0);
                outline.CloseFigure();
                using (var fill = new LinearGradientBrush(new PointF(0, 0), new PointF(100, 100),
                    Color.FromArgb(87, 206, 255), Color.FromArgb(22, 69, 201)))
                {
                    fill.InterpolationColors = new ColorBlend {
                        Colors = new Color[] { Color.FromArgb(87, 206, 255), Color.FromArgb(39, 133, 255), Color.FromArgb(22, 69, 201) },
                        Positions = new float[] { 0, .45f, 1 }
                    };
                    g.FillPath(fill, outline);
                }
                var saved = g.Save();
                g.SetClip(outline, CombineMode.Intersect);
                using (var gloss = new GraphicsPath())
                using (var brush = new SolidBrush(Color.FromArgb(32, 255, 255, 255)))
                {
                    gloss.StartFigure();
                    Quad(gloss, 0, 27, 40, 1, 100, 18);
                    gloss.AddLine(100, 18, 100, 24);
                    Quad(gloss, 100, 24, 100, 0, 76, 0);
                    gloss.AddLine(76, 0, 24, 0);
                    Quad(gloss, 24, 0, 0, 0, 0, 24);
                    gloss.CloseFigure();
                    g.FillPath(brush, gloss);
                }
                g.Restore(saved);
            }
            using (var white = new Pen(Color.White, 9))
            using (var cyan = new Pen(Color.FromArgb(165, 233, 255), 4))
            {
                white.StartCap = white.EndCap = LineCap.Round;
                cyan.StartCap = cyan.EndCap = LineCap.Round;
                g.DrawLine(white, 25, 31, 75, 31);
                g.DrawLine(white, 50, 33, 50, 71);
                g.DrawLine(cyan, 28, 43, 28, 53);
                g.DrawLine(cyan, 36, 40, 36, 61);
                g.DrawLine(cyan, 64, 40, 64, 61);
                g.DrawLine(cyan, 72, 43, 72, 53);
            }
            bitmap.Save(args[0], ImageFormat.Png);
        }
    }
}
