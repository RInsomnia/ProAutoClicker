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
    /// <summary>
    /// Small always-on-top, click-through window in a screen corner that shows live progress
    /// (for example "7 / 40"). It never takes focus and never blocks mouse clicks.
    /// </summary>
    class OverlayForm : Form
    {
        string state = "", big = "", small = "";
        Color dot = Theme.Green;
        double prog;
        Font fState = Theme.F(8.5f, FontStyle.Bold);
        Font fBig = new Font("Consolas", 22f, FontStyle.Bold);
        Font fSmall = Theme.F(8.5f, FontStyle.Regular);

        public OverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Card;
            Size = new Size(Theme.D(236), Theme.D(94));
            Opacity = 0.94;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // TOOLWINDOW | NOACTIVATE | TRANSPARENT (click-through)
                cp.ExStyle |= 0x80 | 0x08000000 | 0x20;
                return cp;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath p = Theme.Round(new RectangleF(0, 0, Width, Height), Theme.D(12)))
                Region = new Region(p);
        }

        /// <summary>0 = top right, 1 = top left, 2 = bottom right, 3 = bottom left.</summary>
        public void SetCorner(int corner)
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int m = Theme.D(14);
            int x = (corner == 0 || corner == 2) ? wa.Right - Width - m : wa.Left + m;
            int y = (corner == 0 || corner == 1) ? wa.Top + m : wa.Bottom - Height - m;
            Location = new Point(x, y);
        }

        public void SetData(string st, Color c, string b, string s, double p)
        {
            p = Math.Max(0.0, Math.Min(1.0, p));
            if (st == state && b == big && s == small && c == dot && Math.Abs(p - prog) < 0.003) return;
            state = st; dot = c; big = b; small = s; prog = p;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Theme.D(12)))
            using (Pen pen = new Pen(Theme.Mix(dot, Theme.Card, 0.6), 1.2f))
                g.DrawPath(pen, p);

            float ds = Theme.D(8);
            using (SolidBrush b = new SolidBrush(dot))
                g.FillEllipse(b, Theme.D(14), Theme.D(14), ds, ds);
            TextRenderer.DrawText(g, state, fState, new Point(Theme.D(28), Theme.D(10)), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, big, fBig, new Point(Theme.D(12), Theme.D(24)), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, small, fSmall, new Rectangle(Theme.D(14), Theme.D(60), Width - Theme.D(28), Theme.D(16)), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.Left);

            float bx = Theme.D(14), by = Theme.D(80), bw = Width - Theme.D(28), bh = Theme.D(6);
            using (GraphicsPath tp = Theme.Round(new RectangleF(bx, by, bw, bh), bh / 2f))
            using (SolidBrush tb = new SolidBrush(Theme.Field))
                g.FillPath(tb, tp);
            float fw = bw * (float)prog;
            if (fw > bh)
            {
                using (GraphicsPath fp = Theme.Round(new RectangleF(bx, by, fw, bh), bh / 2f))
                using (SolidBrush fb = new SolidBrush(dot))
                    g.FillPath(fb, fp);
            }
        }
    }
}
