using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

static class MakeIcons
{
    static GraphicsPath RoundRect(int x, int y, int w, int h, int r)
    {
        int d = r * 2;
        var path = new GraphicsPath();
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    static Bitmap Draw(int size, bool pause)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        using (var tile = RoundRect(5, 5, 246, 246, 57))
        using (var bg = new LinearGradientBrush(new Point(128, 5), new Point(128, 251),
            Color.FromArgb(36, 54, 80), Color.FromArgb(9, 17, 34)))
        using (var ink = new SolidBrush(Color.FromArgb(12, 26, 44)))
        using (var rim = new Pen(Color.FromArgb(55, 255, 255, 255), 3))
        using (var pad = new GraphicsPath())
        using (var green = new LinearGradientBrush(new Point(128, 44), new Point(128, 193),
            pause ? Color.LightSteelBlue : Color.FromArgb(151, 255, 177),
            pause ? Color.SlateGray : Color.FromArgb(7, 207, 151)))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(size / 256f, size / 256f);
            g.FillPath(bg, tile);
            g.DrawPath(rim, tile);
            pad.AddBezier(27, 149, 34, 88, 46, 48, 82, 48);
            pad.AddBezier(82, 48, 107, 48, 106, 55, 128, 55);
            pad.AddBezier(128, 55, 150, 55, 149, 48, 174, 48);
            pad.AddBezier(174, 48, 210, 48, 222, 88, 229, 149);
            pad.AddBezier(229, 149, 235, 190, 202, 202, 178, 169);
            pad.AddLine(178, 169, 164, 151);
            pad.AddLine(164, 151, 92, 151);
            pad.AddLine(92, 151, 78, 169);
            pad.AddBezier(78, 169, 54, 202, 21, 190, 27, 149);
            pad.CloseFigure();
            g.FillPath(green, pad);
            using (var cross = new Pen(ink, 18) { StartCap=LineCap.Round, EndCap=LineCap.Round })
            {
                g.DrawLine(cross, 62, 104, 100, 104);
                g.DrawLine(cross, 81, 85, 81, 123);
            }
            g.FillEllipse(ink, 150, 96, 23, 23);
            g.FillEllipse(ink, 174, 74, 23, 23);
            if (pause)
            {
                g.FillEllipse(ink, 119, 124, 112, 112);
                g.FillEllipse(Brushes.Gold, 128, 133, 94, 94);
                g.FillRectangle(ink, 151, 155, 17, 50);
                g.FillRectangle(ink, 182, 155, 17, 50);
            }
            else
            {
                Point[] arrow = { new Point(120, 115), new Point(213, 160), new Point(179, 170),
                    new Point(208, 207), new Point(186, 224), new Point(157, 186), new Point(136, 217) };
                using (var outline = new Pen(ink, 17) { LineJoin = LineJoin.Round })
                    g.DrawPolygon(outline, arrow);
                g.FillPolygon(Brushes.White, arrow);
            }
        }
        return bmp;
    }

    static void WriteIcon(string name, bool pause)
    {
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        using (var file = new BinaryWriter(File.Create(name + ".ico")))
        {
            file.Write((short)0); file.Write((short)1); file.Write((short)sizes.Length);
            int offset = 6 + sizes.Length * 16;
            foreach (int size in sizes)
            using (var bmp = Draw(size, pause))
            using (var data = new MemoryStream())
            using (var w = new BinaryWriter(data))
            {
                if (size == 256)
                {
                    bmp.Save(data, ImageFormat.Png);
                    bmp.Save(name + ".png", ImageFormat.Png);
                }
                else
                {
                    int rowBytes = ((size + 31) / 32) * 4;
                    byte[] mask = new byte[rowBytes * size];
                    w.Write(40); w.Write(size); w.Write(size * 2);
                    w.Write((short)1); w.Write((short)32);
                    for (int i = 0; i < 6; i++) w.Write(0);
                    for (int row = 0; row < size; row++)
                    for (int x = 0; x < size; x++)
                    {
                        Color c = bmp.GetPixel(x, size - 1 - row);
                        w.Write(c.ToArgb());
                        if (c.A == 0) mask[row * rowBytes + x / 8] |= (byte)(128 >> (x % 8));
                    }
                    w.Write(mask);
                }
                file.Write((byte)size); file.Write((byte)size); file.Write((short)0);
                file.Write((short)1); file.Write((short)32);
                file.Write((int)data.Length); file.Write(offset);
                long next = file.BaseStream.Position;
                file.BaseStream.Position = offset;
                file.Write(data.ToArray());
                file.BaseStream.Position = next;
                offset += (int)data.Length;
            }
        }
    }

    static void Main(string[] args)
    {
        if (args.Length == 1) Directory.SetCurrentDirectory(args[0]);
        WriteIcon("MouseXbox", false);
        WriteIcon("Pause", true);
    }
}
