using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace OfflinePackageGenerator
{
    internal static class IconFactory
    {
        public static Bitmap CreatePackageIcon(int size)
        {
            Bitmap bmp = NewBitmap(size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Setup(g);
                float s = size / 64f;
                RectangleF folder = new RectangleF(7*s, 22*s, 39*s, 29*s);
                using (GraphicsPath path = RoundedRect(folder, 5*s))
                using (LinearGradientBrush brush = new LinearGradientBrush(folder, Color.FromArgb(255, 202, 45), Color.FromArgb(239, 155, 26), 90f))
                    g.FillPath(brush, path);
                using (SolidBrush tab = new SolidBrush(Color.FromArgb(255, 218, 92)))
                    g.FillRectangle(tab, 11*s, 16*s, 18*s, 10*s);
                using (Pen edge = new Pen(Color.FromArgb(202, 128, 18), Math.Max(1, 1.4f*s)))
                    g.DrawPath(edge, RoundedRect(folder, 5*s));

                PointF[] arrow = {
                    new PointF(32*s, 31*s), new PointF(48*s, 31*s), new PointF(48*s, 25*s),
                    new PointF(59*s, 36*s), new PointF(48*s, 47*s), new PointF(48*s, 41*s), new PointF(32*s, 41*s)
                };
                using (SolidBrush ab = new SolidBrush(Color.FromArgb(23, 126, 210))) g.FillPolygon(ab, arrow);
                using (Pen ap = new Pen(Color.FromArgb(12, 82, 147), Math.Max(1, 1.2f*s))) g.DrawPolygon(ap, arrow);
            }
            return bmp;
        }

        public static Bitmap CreateStatusIcon(int size, Color color, string glyph)
        {
            Bitmap bmp = NewBitmap(size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Setup(g);
                RectangleF r = new RectangleF(2, 2, size - 4, size - 4);
                using (SolidBrush b = new SolidBrush(color)) g.FillEllipse(b, r);
                using (Pen p = new Pen(Color.FromArgb(55, Color.Black), 1f)) g.DrawEllipse(p, r);
                using (Font f = new Font("Segoe UI", size * 0.46f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (SolidBrush wb = new SolidBrush(Color.White))
                {
                    StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(glyph, f, wb, r, sf);
                }
            }
            return bmp;
        }

        public static Bitmap CreateHeaderIcon(int size)
        {
            Bitmap bmp = NewBitmap(size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Setup(g);
                float s = size / 64f;
                using (SolidBrush back = new SolidBrush(Color.FromArgb(35, 255, 255, 255)))
                    g.FillEllipse(back, 2*s, 2*s, 60*s, 60*s);
                using (Pen line = new Pen(Color.FromArgb(220, 255, 255, 255), 3*s))
                {
                    line.StartCap = LineCap.Round; line.EndCap = LineCap.Round;
                    g.DrawRectangle(line, 14*s, 17*s, 29*s, 31*s);
                    g.DrawLine(line, 20*s, 25*s, 37*s, 25*s);
                    g.DrawLine(line, 20*s, 32*s, 34*s, 32*s);
                    g.DrawLine(line, 20*s, 39*s, 31*s, 39*s);
                }
                PointF[] a = { new PointF(38*s,34*s), new PointF(53*s,34*s), new PointF(53*s,28*s), new PointF(62*s,38*s), new PointF(53*s,48*s), new PointF(53*s,42*s), new PointF(38*s,42*s) };
                using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 205, 64))) g.FillPolygon(b, a);
            }
            return bmp;
        }

        private static Bitmap NewBitmap(int size)
        {
            return new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        }

        private static void Setup(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right-d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right-d, r.Bottom-d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom-d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
