using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace ProAutoClicker
{
    static class Theme
    {
        public static float S = 1f;
        public static int D(int v) { return (int)Math.Round(v * S); }

        public static readonly Color Bg = Color.FromArgb(17, 19, 26);
        public static readonly Color Card = Color.FromArgb(27, 30, 40);
        public static readonly Color Field = Color.FromArgb(41, 45, 59);
        public static readonly Color Text = Color.FromArgb(233, 235, 241);
        public static readonly Color Muted = Color.FromArgb(137, 144, 163);
        public static readonly Color Accent = Color.FromArgb(79, 140, 255);
        public static readonly Color Green = Color.FromArgb(34, 183, 120);
        public static readonly Color Red = Color.FromArgb(239, 83, 80);
        public static readonly Color Orange = Color.FromArgb(255, 167, 38);
        public static readonly Color Purple = Color.FromArgb(171, 117, 255);
        public static readonly Color Neutral = Color.FromArgb(52, 57, 74);

        public static Font F(float size, FontStyle st) { return new Font("Segoe UI", size, st); }

        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb(
                (int)(a.R * (1 - t) + b.R * t),
                (int)(a.G * (1 - t) + b.G * t),
                (int)(a.B * (1 - t) + b.B * t));
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2f;
            if (d > r.Height) d = r.Height;
            if (d > r.Width) d = r.Width;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
