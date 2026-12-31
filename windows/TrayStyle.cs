using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class STMenuColors : ProfessionalColorTable
{
    public override Color ToolStripDropDownBackground { get { return Color.FromArgb(246, 250, 255); } }
    public override Color ImageMarginGradientBegin { get { return ToolStripDropDownBackground; } }
    public override Color ImageMarginGradientMiddle { get { return ToolStripDropDownBackground; } }
    public override Color ImageMarginGradientEnd { get { return ToolStripDropDownBackground; } }
    public override Color MenuBorder { get { return STTheme.Line; } }
    public override Color MenuItemBorder { get { return STTheme.Pale; } }
    public override Color MenuItemSelected { get { return STTheme.Pale; } }
    public override Color MenuItemSelectedGradientBegin { get { return STTheme.Pale; } }
    public override Color MenuItemSelectedGradientEnd { get { return STTheme.Pale; } }
    public override Color SeparatorDark { get { return STTheme.Line; } }
    public override Color SeparatorLight { get { return ToolStripDropDownBackground; } }
}

internal sealed class STMenuRenderer : ToolStripProfessionalRenderer
{
    internal STMenuRenderer() : base(new STMenuColors()) { RoundedEdges = true; }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (e.Item.Enabled) e.TextColor = STTheme.Ink;
        base.OnRenderItemText(e);
    }
    internal static Bitmap Image(string name)
    {
        var image = new Bitmap(20, 20);
        using (var g = Graphics.FromImage(image))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (name == "copy" || name == "exit")
            {
                using (var p = new Pen(STTheme.Blue, 1.7f))
                {
                    p.StartCap = p.EndCap = LineCap.Round;
                    if (name == "copy")
                    {
                        g.DrawRectangle(p, 6, 6, 10, 12);
                        g.DrawLines(p, new Point[] { new Point(3, 14), new Point(3, 3), new Point(13, 3) });
                    }
                    else
                    {
                        g.DrawArc(p, 3, 4, 14, 14, -55, 290);
                        g.DrawLine(p, 10, 2, 10, 10);
                    }
                }
            }
            else STTheme.Glyph(g, name, new Rectangle(1, 1, 18, 18), STTheme.Blue);
        }
        return image;
    }
}
