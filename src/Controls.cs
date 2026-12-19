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
    class Card : Panel
    {
        public string Title = "";
        static Font titleFont = Theme.F(8.5f, FontStyle.Bold);

        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), Theme.D(10)))
            using (SolidBrush b = new SolidBrush(Theme.Card))
                g.FillPath(b, p);
            TextRenderer.DrawText(g, Title, titleFont, new Point(Theme.D(16), Theme.D(12)), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }

    class RoundButton : Button
    {
        public Color Fill = Theme.Neutral;
        public Color Surround = Theme.Card;
        bool hot, down;

        public RoundButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = Theme.F(9.5f, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e) { hot = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Surround);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color c = Fill;
            if (!Enabled) c = Theme.Mix(Fill, Surround, 0.65);
            else if (down) c = Theme.Mix(Fill, Color.Black, 0.18);
            else if (hot) c = Theme.Mix(Fill, Color.White, 0.12);
            using (GraphicsPath p = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), Theme.D(8)))
            using (SolidBrush b = new SolidBrush(c))
                g.FillPath(b, p);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Color.White : Theme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }

    class FlatCheck : CheckBox
    {
        public Color Surround = Theme.Card;

        public FlatCheck()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            AutoSize = false;
            Font = Theme.F(9f, FontStyle.Regular);
            ForeColor = Theme.Text;
        }

        protected override void OnCheckedChanged(EventArgs e) { Invalidate(); base.OnCheckedChanged(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Surround);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int s = Theme.D(16);
            int y = (Height - s) / 2;
            RectangleF r = new RectangleF(0.5f, y + 0.5f, s - 1, s - 1);
            using (GraphicsPath p = Theme.Round(r, Theme.D(4)))
            {
                if (Checked)
                {
                    using (SolidBrush b = new SolidBrush(Enabled ? Theme.Accent : Theme.Mix(Theme.Accent, Surround, 0.6)))
                        g.FillPath(b, p);
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(Theme.Field)) g.FillPath(b, p);
                    using (Pen pen = new Pen(Theme.Mix(Theme.Neutral, Theme.Muted, 0.35), 1f)) g.DrawPath(pen, p);
                }
            }
            if (Checked)
            {
                using (Pen pen = new Pen(Color.White, Math.Max(1.6f, 1.9f * Theme.S)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, new PointF[] {
                        new PointF(s * 0.25f, y + s * 0.53f),
                        new PointF(s * 0.43f, y + s * 0.72f),
                        new PointF(s * 0.76f, y + s * 0.30f) });
                }
            }
            int tx = s + Theme.D(8);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(tx, 0, Width - tx, Height),
                Enabled ? ForeColor : Theme.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    class Pill : Control
    {
        public Color Dot = Theme.Muted;

        public Pill()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = Theme.F(8.5f, FontStyle.Bold);
        }

        public void Set(string text, Color c) { Text = text; Dot = c; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath p = Theme.Round(r, Height / 2f))
            {
                using (SolidBrush b = new SolidBrush(Theme.Card)) g.FillPath(b, p);
                using (Pen pen = new Pen(Theme.Mix(Dot, Theme.Card, 0.55), 1f)) g.DrawPath(pen, p);
            }
            float ds = Theme.D(8);
            using (SolidBrush b = new SolidBrush(Dot))
                g.FillEllipse(b, Theme.D(14), (Height - ds) / 2f, ds, ds);
            int tx = Theme.D(28);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(tx, 0, Width - tx, Height), Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Thin progress bar (used for the countdown to the next run).</summary>
    class Bar : Control
    {
        public double Value;
        public Color Fill = Theme.Accent;
        public Color Surround = Theme.Card;

        public Bar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void Set(double v)
        {
            if (Math.Abs(v - Value) < 0.002) return;
            Value = v;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Surround);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float rad = Height / 2f;
            using (GraphicsPath p = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), rad))
            using (SolidBrush b = new SolidBrush(Theme.Field))
                g.FillPath(b, p);
            float w = (float)(Width - 1) * (float)Math.Max(0, Math.Min(1, Value));
            if (w > Height / 2f)
            {
                using (GraphicsPath p = Theme.Round(new RectangleF(0, 0, w, Height - 1), rad))
                using (SolidBrush b = new SolidBrush(Fill))
                    g.FillPath(b, p);
            }
        }
    }

    /// <summary>Small preview of the recorded pattern: mouse lane (clicks) and keyboard lane (key presses).</summary>
    class Timeline : Control
    {
        List<Ev> pat = new List<Ev>();

        public Timeline()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = Theme.F(8f, FontStyle.Regular);
        }

        public void SetPattern(List<Ev> p) { pat = p ?? new List<Ev>(); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Card);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Theme.Round(new RectangleF(0, 0, Width - 1, Height - 1), Theme.D(8)))
            using (SolidBrush b = new SolidBrush(Theme.Field))
                g.FillPath(b, p);

            if (pat.Count == 0)
            {
                TextRenderer.DrawText(g, "Your recorded pattern will appear here", Font, ClientRectangle, Theme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }

            double total = Math.Max(1.0, pat[pat.Count - 1].Ms);
            float pad = Theme.D(12);
            float w = Width - 2 * pad;
            float yMouse = Height * 0.33f;
            float yKey = Height * 0.62f;

            using (Pen lane = new Pen(Color.FromArgb(45, 255, 255, 255), 1f))
            {
                g.DrawLine(lane, pad, yMouse, pad + w, yMouse);
                g.DrawLine(lane, pad, yKey, pad + w, yKey);
            }

            Dictionary<int, double> keyStart = new Dictionary<int, double>();
            using (SolidBrush move = new SolidBrush(Color.FromArgb(70, 160, 175, 210)))
            using (SolidBrush lb = new SolidBrush(Theme.Accent))
            using (SolidBrush rb = new SolidBrush(Theme.Orange))
            using (SolidBrush mb = new SolidBrush(Theme.Purple))
            using (SolidBrush wb = new SolidBrush(Theme.Muted))
            using (SolidBrush kb = new SolidBrush(Theme.Green))
            {
                float tick = Theme.D(3);
                float rad = Theme.D(4);
                foreach (Ev ev in pat)
                {
                    float x = pad + (float)(ev.Ms / total * w);
                    switch (ev.T)
                    {
                        case EvType.Move:
                            g.FillRectangle(move, x, yMouse - tick, 1f, tick * 2);
                            break;
                        case EvType.LDown: g.FillEllipse(lb, x - rad, yMouse - rad, rad * 2, rad * 2); break;
                        case EvType.RDown: g.FillEllipse(rb, x - rad, yMouse - rad, rad * 2, rad * 2); break;
                        case EvType.MDown: g.FillEllipse(mb, x - rad, yMouse - rad, rad * 2, rad * 2); break;
                        case EvType.Wheel: g.FillRectangle(wb, x - 1, yMouse - rad, 2f, rad * 2); break;
                        case EvType.KDown:
                            if (!keyStart.ContainsKey(ev.Vk)) keyStart[ev.Vk] = ev.Ms;
                            break;
                        case EvType.KUp:
                            double s0;
                            if (keyStart.TryGetValue(ev.Vk, out s0))
                            {
                                float x0 = pad + (float)(s0 / total * w);
                                float wd = Math.Max(Theme.D(3), x - x0);
                                float hh = Theme.D(9);
                                using (GraphicsPath kp = Theme.Round(new RectangleF(x0, yKey - hh / 2f, wd, hh), 2f))
                                    g.FillPath(kb, kp);
                                keyStart.Remove(ev.Vk);
                            }
                            break;
                    }
                }
            }

            TextRenderer.DrawText(g, "mouse", Font, new Point((int)pad, 1), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "keys", Font, new Point((int)pad, (int)(yKey + Theme.D(7))), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            string endLabel = (total / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s";
            Size sz = TextRenderer.MeasureText(endLabel, Font);
            TextRenderer.DrawText(g, endLabel, Font, new Point((int)(Width - pad - sz.Width + 4), Height - sz.Height - 1), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }
}
