using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

internal static class MakeSTIcon
{
    private static byte[] Frame(Bitmap art, int size)
    {
        using (var image = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(image))
        using (var stream = new MemoryStream())
        using (var attributes = new ImageAttributes())
        {
            g.Clear(Color.Transparent);
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            attributes.SetWrapMode(WrapMode.TileFlipXY);
            int pad = Math.Max(1, (int)Math.Round(size * .035));
            g.DrawImage(art, new Rectangle(pad, pad, size - 2 * pad, size - 2 * pad),
                0, 0, art.Width, art.Height, GraphicsUnit.Pixel, attributes);
            image.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }
    }

    public static void Main(string[] args)
    {
        using (var art = new Bitmap(args[0]))
        {
            int[] sizes = { 16, 24, 32, 48, 64, 128, 256 };
            byte[][] frames = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++) frames[i] = Frame(art, sizes[i]);
            using (var output = new BinaryWriter(File.Create(args[1])))
            {
                output.Write((ushort)0); output.Write((ushort)1); output.Write((ushort)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    output.Write((byte)(sizes[i] == 256 ? 0 : sizes[i]));
                    output.Write((byte)(sizes[i] == 256 ? 0 : sizes[i]));
                    output.Write((byte)0); output.Write((byte)0);
                    output.Write((ushort)1); output.Write((ushort)32);
                    output.Write(frames[i].Length); output.Write(offset);
                    offset += frames[i].Length;
                }
                foreach (byte[] frame in frames) output.Write(frame);
            }
        }
    }
}
