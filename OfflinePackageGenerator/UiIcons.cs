using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace OfflinePackageGenerator
{
    internal static class UiIcons
    {
        public static Bitmap CreatePackageIcon(int size)
        {
            var bmp = NewBitmap(size);
            using (var g = Graphics.FromImage(bmp))
            {
                Prepare(g);
                float s = size / 64f;

                using (var folderShadow = new SolidBrush(Color.FromArgb(42, 0, 0, 0)))
                    g.FillRoundedRectangle(folderShadow, new RectangleF(9 * s, 22 * s, 47 * s, 30 * s), 6 * s);

                using (var folderBrush = new LinearGradientBrush(
                    new RectangleF(7 * s, 16 * s, 48 * s, 34 * s),
                    Color.FromArgb(255, 204, 74), Color.FromArgb(237, 151, 24), 90f))
                {
                    var path = new GraphicsPath();
                    path.AddLine(8 * s, 19 * s, 24 * s, 19 * s);
                    path.AddLine(29 * s, 14 * s, 43 * s, 14 * s);
                    path.AddLine(47 * s, 19 * s, 55 * s, 19 * s);
                    path.AddLine(55 * s, 49 * s, 8 * s, 49 * s);
                    path.CloseFigure();
                    g.FillPath(folderBrush, path);
                    using (var pen = new Pen(Color.FromArgb(201, 126, 13), Math.Max(1f, 1.2f * s)))
                        g.DrawPath(pen, path);
                }

                using (var paper = new SolidBrush(Color.FromArgb(248, 250, 253)))
                    g.FillRoundedRectangle(paper, new RectangleF(13 * s, 21 * s, 36 * s, 22 * s), 3 * s);

                using (var frontBrush = new LinearGradientBrush(
                    new RectangleF(8 * s, 27 * s, 47 * s, 23 * s),
                    Color.FromArgb(255, 218, 91), Color.FromArgb(244, 169, 31), 90f))
                {
                    g.FillRoundedRectangle(frontBrush, new RectangleF(8 * s, 27 * s, 47 * s, 23 * s), 5 * s);
                }

                DrawGear(g, new PointF(46 * s, 43 * s), 13 * s, Color.FromArgb(45, 117, 196), Color.White);
                DrawPlay(g, new PointF(46 * s, 43 * s), 5.8f * s, Color.White);
            }
            return bmp;
        }

        public static Bitmap CreateStatusIcon(int size, Color color, StatusGlyph glyph)
        {
            var bmp = NewBitmap(size);
            using (var g = Graphics.FromImage(bmp))
            {
                Prepare(g);
                float s = size / 32f;
                using (var shadow = new SolidBrush(Color.FromArgb(35, 0, 0, 0)))
                    g.FillEllipse(shadow, 4 * s, 5 * s, 24 * s, 24 * s);
                using (var brush = new SolidBrush(color))
                    g.FillEllipse(brush, 3 * s, 3 * s, 24 * s, 24 * s);

                using (var pen = new Pen(Color.White, Math.Max(2f, 2.2f * s)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    if (glyph == StatusGlyph.Check)
                    {
                        g.DrawLines(pen, new[] { new PointF(9 * s, 15 * s), new PointF(14 * s, 20 * s), new PointF(22 * s, 11 * s) });
                    }
                    else if (glyph == StatusGlyph.Error)
                    {
                        g.DrawLine(pen, 10 * s, 10 * s, 21 * s, 21 * s);
                        g.DrawLine(pen, 21 * s, 10 * s, 10 * s, 21 * s);
                    }
                    else if (glyph == StatusGlyph.Warning)
                    {
                        g.DrawLine(pen, 16 * s, 9 * s, 16 * s, 17 * s);
                        g.DrawEllipse(pen, 15.2f * s, 21 * s, 1.6f * s, 1.6f * s);
                    }
                    else
                    {
                        g.DrawLine(pen, 16 * s, 13 * s, 16 * s, 21 * s);
                        g.DrawEllipse(pen, 15.2f * s, 8 * s, 1.6f * s, 1.6f * s);
                    }
                }
            }
            return bmp;
        }

        public enum StatusGlyph { Info, Warning, Error, Check }

        private static Bitmap NewBitmap(int size)
        {
            return new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        }

        private static void Prepare(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        private static void DrawGear(Graphics g, PointF center, float radius, Color color, Color border)
        {
            var path = new GraphicsPath();
            const int teeth = 10;
            for (int i = 0; i < teeth * 2; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / teeth;
                float r = i % 2 == 0 ? radius : radius * .78f;
                var p = new PointF(center.X + (float)Math.Cos(a) * r, center.Y + (float)Math.Sin(a) * r);
                if (i == 0) path.StartFigure();
                path.AddLine(i == 0 ? p : path.GetLastPoint(), p);
            }
            path.CloseFigure();
            using (var b = new SolidBrush(color)) g.FillPath(b, path);
            using (var p = new Pen(border, Math.Max(1f, radius * .09f))) g.DrawPath(p, path);
        }

        private static void DrawPlay(Graphics g, PointF center, float radius, Color color)
        {
            PointF[] pts =
            {
                new PointF(center.X - radius * .42f, center.Y - radius * .68f),
                new PointF(center.X - radius * .42f, center.Y + radius * .68f),
                new PointF(center.X + radius * .72f, center.Y)
            };
            using (var b = new SolidBrush(color)) g.FillPolygon(b, pts);
        }

        private static void FillRoundedRectangle(this Graphics g, Brush brush, RectangleF rect, float radius)
        {
            using (var path = RoundedRectangle(rect, radius)) g.FillPath(brush, path);
        }

        private static GraphicsPath RoundedRectangle(RectangleF rect, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
