// Pro Auto Clicker v1.0.0 - mouse recorder + scheduler (C# 5 / .NET Framework 4.x)
// Build: run build.bat (uses the csc.exe that ships with Windows)

using System;
using System.Reflection;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Pro Auto Clicker")]
[assembly: AssemblyDescription("Mouse recorder, scheduler and auto clicker for Windows")]
[assembly: AssemblyProduct("Pro Auto Clicker")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace ProAutoClicker
{
    // ------------------------------------------------------------------ model
    enum EvType { Move = 0, LDown = 1, LUp = 2, RDown = 3, RUp = 4, MDown = 5, MUp = 6, Wheel = 7 }

    class Ev
    {
        public EvType T;
        public int X;
        public int Y;
        public int Delta;
        public double Ms;
    }

    class Cfg
    {
        public List<Ev> Pat;
        public double Speed;
        public double IntervalMs;
        public bool Align, Immediate, StartAt;
        public int SH, SM, SS;
        public bool UseCount; public int Count;
        public bool UseDur; public double DurMs;
        public int Delay;
    }

    // ------------------------------------------------------------------ win32
    static class Native
    {
        public delegate IntPtr LowLevelProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll")]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);
        [DllImport("user32.dll")]
        public static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")]
        public static extern void mouse_event(uint dwFlags, int dx, int dy, int dwData, UIntPtr dwExtraInfo);
        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();
        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")]
        public static extern uint timeEndPeriod(uint ms);
    }

    // ------------------------------------------------------------------ theme
    static class Theme
    {
        public static float S = 1f;
        public static int D(int v) { return (int)Math.Round(v * S); }

        public static readonly Color Bg = Color.FromArgb(18, 20, 27);
        public static readonly Color Card = Color.FromArgb(28, 31, 41);
        public static readonly Color Field = Color.FromArgb(42, 46, 60);
        public static readonly Color Text = Color.FromArgb(232, 234, 240);
        public static readonly Color Muted = Color.FromArgb(135, 142, 160);
        public static readonly Color Accent = Color.FromArgb(79, 140, 255);
        public static readonly Color Green = Color.FromArgb(34, 183, 120);
        public static readonly Color Red = Color.FromArgb(239, 83, 80);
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

    // ------------------------------------------------------------------ custom controls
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

    // ------------------------------------------------------------------ mouse recorder (low level hook)
    class Recorder
    {
        public List<Ev> Events = new List<Ev>();
        public bool Active;

        IntPtr hook = IntPtr.Zero;
        Native.LowLevelProc proc;
        Stopwatch sw = new Stopwatch();
        double lastMove = -100;
        bool[] downRec = new bool[3];
        uint myPid = (uint)Process.GetCurrentProcess().Id;

        public Recorder() { proc = HookCb; }

        public bool Start()
        {
            Events = new List<Ev>();
            downRec = new bool[3];
            lastMove = -100;
            sw.Reset();
            sw.Start();
            hook = Native.SetWindowsHookEx(14, proc, Native.GetModuleHandle(null), 0);
            Active = hook != IntPtr.Zero;
            return Active;
        }

        public List<Ev> Stop(bool trimTail)
        {
            if (hook != IntPtr.Zero) { Native.UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
            Active = false;
            sw.Stop();
            double t = sw.Elapsed.TotalMilliseconds;
            Point pos = Cursor.Position;

            // release anything still held down
            EvType[] ups = new EvType[] { EvType.LUp, EvType.RUp, EvType.MUp };
            for (int b = 0; b < 3; b++)
                if (downRec[b]) Add(ups[b], pos.X, pos.Y, 0, t);

            if (trimTail)
            {
                bool hasAction = false;
                foreach (Ev e in Events) if (e.T != EvType.Move) { hasAction = true; break; }
                if (hasAction)
                    while (Events.Count > 0 && Events[Events.Count - 1].T == EvType.Move)
                        Events.RemoveAt(Events.Count - 1);
            }

            if (Events.Count > 0)
            {
                double t0 = Events[0].Ms;
                foreach (Ev e in Events) e.Ms -= t0;
            }
            return Events;
        }

        void Add(EvType type, int x, int y, int delta, double ms)
        {
            Ev e = new Ev();
            e.T = type; e.X = x; e.Y = y; e.Delta = delta; e.Ms = ms;
            Events.Add(e);
        }

        bool Own(Native.POINT pt)
        {
            IntPtr h = Native.WindowFromPoint(pt);
            if (h == IntPtr.Zero) return false;
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            return pid == myPid;
        }

        void Down(int b, EvType type, Native.MSLLHOOKSTRUCT s, double t)
        {
            if (Own(s.pt)) { downRec[b] = false; return; }
            downRec[b] = true;
            Add(type, s.pt.X, s.pt.Y, 0, t);
        }

        void Up(int b, EvType type, Native.MSLLHOOKSTRUCT s, double t)
        {
            if (!downRec[b]) return;
            downRec[b] = false;
            Add(type, s.pt.X, s.pt.Y, 0, t);
        }

        IntPtr HookCb(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Active)
            {
                try
                {
                    Native.MSLLHOOKSTRUCT s = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.MSLLHOOKSTRUCT));
                    if ((s.flags & 1) == 0) // ignore injected events
                    {
                        int msg = (int)wParam;
                        double t = sw.Elapsed.TotalMilliseconds;
                        switch (msg)
                        {
                            case 0x200:
                                if (t - lastMove >= 8) { Add(EvType.Move, s.pt.X, s.pt.Y, 0, t); lastMove = t; }
                                break;
                            case 0x201: Down(0, EvType.LDown, s, t); break;
                            case 0x202: Up(0, EvType.LUp, s, t); break;
                            case 0x204: Down(1, EvType.RDown, s, t); break;
                            case 0x205: Up(1, EvType.RUp, s, t); break;
                            case 0x207: Down(2, EvType.MDown, s, t); break;
                            case 0x208: Up(2, EvType.MUp, s, t); break;
                            case 0x20A:
                                if (!Own(s.pt))
                                    Add(EvType.Wheel, s.pt.X, s.pt.Y, (short)((s.mouseData >> 16) & 0xFFFF), t);
                                break;
                        }
                    }
                }
                catch { }
            }
            return Native.CallNextHookEx(hook, nCode, wParam, lParam);
        }
    }

    // ------------------------------------------------------------------ playback
    static class Player
    {
        const uint LD = 0x0002, LU = 0x0004, RD = 0x0008, RU = 0x0010, MD = 0x0020, MU = 0x0040, WH = 0x0800;

        public static void Play(List<Ev> evs, double speed, Func<bool> cancel)
        {
            bool[] down = new bool[3];
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                for (int i = 0; i < evs.Count; i++)
                {
                    Ev e = evs[i];
                    double target = e.Ms / speed;
                    while (true)
                    {
                        if (cancel()) return;
                        double rem = target - sw.Elapsed.TotalMilliseconds;
                        if (rem <= 0) break;
                        if (rem > 12) Thread.Sleep(5);
                        else if (rem > 1.5) Thread.Sleep(1);
                        else Thread.SpinWait(50);
                    }
                    Exec(e, down);
                }
            }
            finally
            {
                if (down[0]) Native.mouse_event(LU, 0, 0, 0, UIntPtr.Zero);
                if (down[1]) Native.mouse_event(RU, 0, 0, 0, UIntPtr.Zero);
                if (down[2]) Native.mouse_event(MU, 0, 0, 0, UIntPtr.Zero);
            }
        }

        static void Exec(Ev e, bool[] down)
        {
            Native.SetCursorPos(e.X, e.Y);
            switch (e.T)
            {
                case EvType.LDown: Native.mouse_event(LD, 0, 0, 0, UIntPtr.Zero); down[0] = true; break;
                case EvType.LUp: Native.mouse_event(LU, 0, 0, 0, UIntPtr.Zero); down[0] = false; break;
                case EvType.RDown: Native.mouse_event(RD, 0, 0, 0, UIntPtr.Zero); down[1] = true; break;
                case EvType.RUp: Native.mouse_event(RU, 0, 0, 0, UIntPtr.Zero); down[1] = false; break;
                case EvType.MDown: Native.mouse_event(MD, 0, 0, 0, UIntPtr.Zero); down[2] = true; break;
                case EvType.MUp: Native.mouse_event(MU, 0, 0, 0, UIntPtr.Zero); down[2] = false; break;
                case EvType.Wheel: Native.mouse_event(WH, 0, 0, e.Delta, UIntPtr.Zero); break;
            }
        }
    }

    // ------------------------------------------------------------------ main window
    class MainForm : Form
    {
        enum St { Idle, Recording, Playing, Running }

        Recorder rec = new Recorder();
        List<Ev> pattern = new List<Ev>();
        Thread worker;
        volatile bool cancel;
        volatile bool inPattern;
        volatile int runsDone;
        long nextTicks;
        DateTime runStart;
        bool cfgUseCount;
        int cfgCount;
        string endReason = "Stopped";
        St st = St.Idle;
        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

        Pill pill;
        Card cardPat, cardRep, cardStop, cardStat;
        RoundButton btnRec, btnPlay, btnClear, btnSave, btnLoad, btnStart;
        Label lblInfo, lblCountdown, lblStats, lblFooter;
        NumericUpDown numSpeed, numInt, numCount, numDur, numSH, numSM, numSS;
        ComboBox cmbInt, cmbDur, cmbEmMod, cmbEmKey;
        bool emOk = true, hkFail = false;
        FlatCheck chkAlign, chkNow, chkStartAt, chkCount, chkDur, chkMin;

        static int D(int v) { return Theme.D(v); }

        public MainForm()
        {
            Text = "Pro Auto Clicker";
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = Theme.F(9f, FontStyle.Regular);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(D(788), D(522));
            try { Icon = MakeIcon(); } catch { }

            BuildUi();

            SetState(St.Idle);
            UpdateInfo();

            timer.Interval = 80;
            timer.Tick += delegate { Tick(); };
            timer.Start();
        }

        // ---------------------------------------------------------- UI building
        static Icon MakeIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (GraphicsPath p = Theme.Round(new RectangleF(1, 1, 30, 30), 8))
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                    g.FillPath(b, p);
                PointF[] pts = new PointF[] {
                    new PointF(10, 7), new PointF(10, 23), new PointF(14, 19), new PointF(17, 25),
                    new PointF(19.5f, 24), new PointF(16.5f, 18), new PointF(22, 18) };
                g.FillPolygon(Brushes.White, pts);
                IntPtr h = bmp.GetHicon();
                using (Icon ic = Icon.FromHandle(h)) { return (Icon)ic.Clone(); }
            }
        }

        Color BackFor(Control p) { return p is Card ? Theme.Card : Theme.Bg; }

        Label Lbl(Control p, string text, int x, int y, int w, int h, Font f, Color c)
        {
            Label l = new Label();
            l.AutoSize = false;
            l.Text = text;
            l.Left = D(x); l.Top = D(y); l.Width = D(w); l.Height = D(h);
            l.Font = f; l.ForeColor = c; l.BackColor = BackFor(p);
            p.Controls.Add(l);
            return l;
        }

        Card MakeCard(string title, int x, int y, int w, int h)
        {
            Card c = new Card();
            c.Title = title.ToUpperInvariant();
            c.Left = D(x); c.Top = D(y); c.Width = D(w); c.Height = D(h);
            Controls.Add(c);
            return c;
        }

        RoundButton Btn(Control p, string text, int x, int y, int w, int h, Color fill)
        {
            RoundButton b = new RoundButton();
            b.Text = text; b.Fill = fill; b.Surround = BackFor(p);
            b.Left = D(x); b.Top = D(y); b.Width = D(w); b.Height = D(h);
            p.Controls.Add(b);
            return b;
        }

        FlatCheck Chk(Control p, string text, int x, int y, int w, bool val)
        {
            FlatCheck c = new FlatCheck();
            c.Text = text; c.Surround = BackFor(p);
            c.Left = D(x); c.Top = D(y); c.Width = D(w); c.Height = D(24);
            c.Checked = val;
            p.Controls.Add(c);
            return c;
        }

        NumericUpDown Num(Control p, int x, int y, int w, decimal min, decimal max, decimal val, int dec, decimal inc)
        {
            NumericUpDown n = new NumericUpDown();
            n.Font = Theme.F(10f, FontStyle.Regular);
            n.BackColor = Theme.Field; n.ForeColor = Theme.Text;
            n.BorderStyle = BorderStyle.FixedSingle;
            n.Left = D(x); n.Top = D(y); n.Width = D(w);
            n.Minimum = min; n.Maximum = max; n.DecimalPlaces = dec; n.Increment = inc;
            n.Value = val;
            n.Enter += delegate { n.Select(0, n.Text.Length); };
            p.Controls.Add(n);
            return n;
        }

        ComboBox Combo(Control p, int x, int y, int w, int sel, params string[] items)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.FlatStyle = FlatStyle.Flat;
            c.Font = Theme.F(10f, FontStyle.Regular);
            c.BackColor = Theme.Field; c.ForeColor = Theme.Text;
            c.Left = D(x); c.Top = D(y); c.Width = D(w);
            c.Items.AddRange(items);
            c.SelectedIndex = sel;
            p.Controls.Add(c);
            return c;
        }

        void BuildUi()
        {
            Lbl(this, "Pro Auto Clicker", 24, 14, 400, 34, Theme.F(18f, FontStyle.Bold), Theme.Text);
            Lbl(this, "Record a click pattern  \u2022  schedule it  \u2022  repeat it", 26, 48, 520, 20,
                Theme.F(9f, FontStyle.Regular), Theme.Muted);
            pill = new Pill();
            pill.Left = D(788 - 24 - 150); pill.Top = D(24); pill.Width = D(150); pill.Height = D(30);
            Controls.Add(pill);

            Font small = Theme.F(9f, FontStyle.Regular);
            Font tiny = Theme.F(8.5f, FontStyle.Regular);

            // ---- 1. pattern
            cardPat = MakeCard("1  \u00B7  Pattern", 24, 80, 364, 196);
            btnRec = Btn(cardPat, "", 16, 38, 162, 36, Theme.Neutral);
            btnPlay = Btn(cardPat, "", 186, 38, 162, 36, Theme.Accent);
            btnClear = Btn(cardPat, "Clear", 16, 82, 105, 32, Theme.Neutral);
            btnSave = Btn(cardPat, "Save\u2026", 129, 82, 105, 32, Theme.Neutral);
            btnLoad = Btn(cardPat, "Load\u2026", 242, 82, 106, 32, Theme.Neutral);
            lblInfo = Lbl(cardPat, "", 16, 124, 332, 34, small, Theme.Muted);
            Lbl(cardPat, "Playback speed", 16, 163, 150, 20, small, Theme.Text);
            numSpeed = Num(cardPat, 246, 160, 80, 0.1m, 10m, 1.0m, 1, 0.1m);
            Lbl(cardPat, "\u00D7", 332, 162, 16, 20, Theme.F(10f, FontStyle.Regular), Theme.Muted);

            // ---- 3. stop condition
            cardStop = MakeCard("3  \u00B7  Stop condition", 24, 288, 364, 156);
            chkCount = Chk(cardStop, "Number of repeats", 16, 42, 150, false);
            numCount = Num(cardStop, 176, 40, 110, 1, 1000000, 10, 0, 1);
            chkDur = Chk(cardStop, "Run for", 16, 82, 150, false);
            numDur = Num(cardStop, 176, 80, 84, 1, 99999, 30, 0, 1);
            cmbDur = Combo(cardStop, 266, 80, 82, 1, "Seconds", "Minutes", "Hours");
            Lbl(cardStop, "Both ticked: stops at whichever comes first.\nNone ticked: runs until you press F6.",
                16, 116, 332, 34, tiny, Theme.Muted);

            // ---- 2. repeat every
            cardRep = MakeCard("2  \u00B7  Repeat every", 400, 80, 364, 176);
            numInt = Num(cardRep, 16, 38, 110, 1, 999999, 5, 0, 1);
            cmbInt = Combo(cardRep, 134, 38, 214, 2, "Hundredths of a second", "Seconds", "Minutes", "Hours");
            chkAlign = Chk(cardRep, "Align to clock  (5 min \u2192 :00 :05 :10 \u2026)", 16, 80, 332, false);
            chkNow = Chk(cardRep, "Run first cycle immediately on start", 16, 108, 332, true);
            chkStartAt = Chk(cardRep, "Start at", 16, 138, 80, false);
            numSH = Num(cardRep, 100, 136, 56, 0, 23, 12, 0, 1);
            Lbl(cardRep, ":", 158, 138, 8, 20, Theme.F(10f, FontStyle.Bold), Theme.Muted);
            numSM = Num(cardRep, 168, 136, 56, 0, 59, 0, 0, 1);
            Lbl(cardRep, ":", 226, 138, 8, 20, Theme.F(10f, FontStyle.Bold), Theme.Muted);
            numSS = Num(cardRep, 236, 136, 56, 0, 59, 0, 0, 1);
            Lbl(cardRep, "24 h", 298, 139, 50, 20, tiny, Theme.Muted);
            DateTime soon = DateTime.Now.AddMinutes(2);
            numSH.Value = soon.Hour; numSM.Value = soon.Minute;
            numSH.Enabled = numSM.Enabled = numSS.Enabled = false;
            chkStartAt.CheckedChanged += delegate
            {
                numSH.Enabled = numSM.Enabled = numSS.Enabled = chkStartAt.Checked;
                chkNow.Enabled = !chkStartAt.Checked;
            };

            // ---- status
            cardStat = MakeCard("Status", 400, 268, 364, 124);
            Lbl(cardStat, "NEXT RUN IN", 16, 34, 200, 16, Theme.F(8f, FontStyle.Bold), Theme.Muted);
            lblCountdown = Lbl(cardStat, "--:--:--.-", 16, 50, 332, 36, new Font("Consolas", 22f, FontStyle.Bold), Theme.Accent);
            lblStats = Lbl(cardStat, "Cycles done: 0", 16, 88, 332, 18, small, Theme.Muted);
            chkMin = Chk(cardStat, "Minimize this window while recording / running", 16, 224 - 124 + 0, 332, true);
            chkMin.Top = D(98);

            btnStart = Btn(this, "", 400, 404, 364, 40, Theme.Green);
            btnStart.Font = Theme.F(10.5f, FontStyle.Bold);

            Lbl(this, "Emergency stop key", 24, 458, 150, 22, Theme.F(9f, FontStyle.Bold), Theme.Text);
            cmbEmMod = Combo(this, 170, 454, 84, 1, "None", "Shift", "Ctrl", "Alt");
            Lbl(this, "+", 258, 457, 12, 22, Theme.F(10f, FontStyle.Bold), Theme.Muted);
            cmbEmKey = Combo(this, 272, 454, 90, 0, "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12", "Esc", "Pause");
            Lbl(this, "Stops everything instantly, even while the mouse is being moved.", 376, 459, 388, 20, tiny, Theme.Muted);
            lblFooter = Lbl(this, "", 24, 492, 740, 20, Theme.F(8.5f, FontStyle.Regular), Theme.Muted);
            LoadSettings();
            UpdateFooter();
            cmbEmMod.SelectedIndexChanged += delegate { EmChanged(); };
            cmbEmKey.SelectedIndexChanged += delegate { EmChanged(); };

            // ---- events
            btnRec.Click += delegate { ToggleRecord(true); };
            btnPlay.Click += delegate { TogglePlay(); };
            btnStart.Click += delegate { ToggleRun(); };
            btnClear.Click += delegate { pattern = new List<Ev>(); UpdateInfo(); };
            btnSave.Click += delegate { SavePattern(); };
            btnLoad.Click += delegate { LoadPattern(); };
        }

        // ---------------------------------------------------------- hotkeys
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            bool a = Native.RegisterHotKey(Handle, 1, 0, 0x78); // F9
            bool b = Native.RegisterHotKey(Handle, 2, 0, 0x76); // F7
            bool c = Native.RegisterHotKey(Handle, 3, 0, 0x75); // F6
            hkFail = !(a && b && c);
            UpdateFooter();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312)
            {
                int id = m.WParam.ToInt32();
                if (id == 1) ToggleRecord(false);
                else if (id == 2) TogglePlay();
                else if (id == 3) ToggleRun();
                else if (id == 4) EmergencyStop();
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            cancel = true;
            try
            {
                if (rec.Active) rec.Stop(false);
                Native.UnregisterHotKey(Handle, 1);
                Native.UnregisterHotKey(Handle, 2);
                Native.UnregisterHotKey(Handle, 3);
                Native.UnregisterHotKey(Handle, 4);
            }
            catch { }
            if (worker != null && worker.IsAlive) worker.Join(800);
            base.OnFormClosing(e);
        }

        // ---------------------------------------------------------- emergency stop
        uint EmMod()
        {
            switch (cmbEmMod.SelectedIndex) { case 1: return 4; case 2: return 2; case 3: return 1; default: return 0; }
        }

        uint EmVk()
        {
            int i = cmbEmKey.SelectedIndex;
            if (i < 12) return (uint)(0x70 + i);
            return i == 12 ? 0x1Bu : 0x13u;
        }

        string EmName()
        {
            string m = cmbEmMod.SelectedIndex == 0 ? "" : cmbEmMod.Text + "+";
            return m + cmbEmKey.Text;
        }

        // The emergency key is only grabbed while something is running,
        // so it never steals that key from other programs while idle.
        void RegisterEmergency()
        {
            if (!IsHandleCreated) return;
            Native.UnregisterHotKey(Handle, 4);
            emOk = true;
            if (st != St.Idle) emOk = Native.RegisterHotKey(Handle, 4, EmMod(), EmVk());
            UpdateFooter();
        }

        void EmChanged()
        {
            uint vk = EmVk();
            if (EmMod() == 0 && (vk == 0x75 || vk == 0x76 || vk == 0x78))
            {
                Msg("F6, F7 and F9 are already used by the app. Please pick another key.");
                cmbEmMod.SelectedIndex = 1;
                cmbEmKey.SelectedIndex = 0;
                return;
            }
            SaveSettings();
            RegisterEmergency();
        }

        void EmergencyStop()
        {
            if (st == St.Recording) ToggleRecord(false);
            else if (st == St.Playing || st == St.Running) cancel = true;
        }

        void UpdateFooter()
        {
            string t = "F9 Record / Stop   \u2022   F7 Play once   \u2022   F6 Start / Stop schedule   \u2022   " + EmName() + " Emergency stop";
            if (hkFail) t += "   (some keys are used by another program)";
            else if (!emOk) t += "   (emergency key busy - pick another)";
            lblFooter.Text = t;
        }

        static string SettingsPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                Path.Combine("ProAutoClicker", "settings.txt"));
        }

        void LoadSettings()
        {
            try
            {
                string path = SettingsPath();
                if (!File.Exists(path)) return;
                foreach (string line in File.ReadAllLines(path))
                {
                    string[] kv = line.Split(new char[] { '=' });
                    int v;
                    if (kv.Length != 2 || !int.TryParse(kv[1].Trim(), out v)) continue;
                    if (kv[0] == "em_mod" && v >= 0 && v < cmbEmMod.Items.Count) cmbEmMod.SelectedIndex = v;
                    else if (kv[0] == "em_key" && v >= 0 && v < cmbEmKey.Items.Count) cmbEmKey.SelectedIndex = v;
                }
            }
            catch { }
        }

        void SaveSettings()
        {
            try
            {
                string path = SettingsPath();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, "em_mod=" + cmbEmMod.SelectedIndex + "\r\nem_key=" + cmbEmKey.SelectedIndex + "\r\n");
            }
            catch { }
        }

        // ---------------------------------------------------------- state
        void SetState(St s)
        {
            st = s;
            switch (s)
            {
                case St.Idle: pill.Set("IDLE", Theme.Muted); break;
                case St.Recording: pill.Set("RECORDING", Theme.Red); break;
                case St.Playing: pill.Set("PLAYING", Theme.Accent); break;
                default: pill.Set("RUNNING", Theme.Green); break;
            }
            bool idle = s == St.Idle;

            btnRec.Text = s == St.Recording ? "\u25A0  Stop recording   F9" : "\u25CF  Record   F9";
            btnRec.Fill = s == St.Recording ? Theme.Red : Theme.Neutral;
            btnRec.Enabled = idle || s == St.Recording;

            btnPlay.Text = s == St.Playing ? "\u25A0  Stop   F7" : "\u25BA  Play once   F7";
            btnPlay.Fill = s == St.Playing ? Theme.Red : Theme.Accent;
            btnPlay.Enabled = idle || s == St.Playing;

            btnClear.Enabled = idle;
            btnSave.Enabled = idle;
            btnLoad.Enabled = idle;
            numSpeed.Enabled = idle;
            cardRep.Enabled = idle;
            cardStop.Enabled = idle;

            btnStart.Text = s == St.Running ? "\u25A0  STOP SCHEDULE   F6" : "\u25BA  START SCHEDULE   F6";
            btnStart.Fill = s == St.Running ? Theme.Red : Theme.Green;
            btnStart.Enabled = idle || s == St.Running;

            btnRec.Invalidate(); btnPlay.Invalidate(); btnStart.Invalidate();
            RegisterEmergency();
        }

        void RestoreWindow()
        {
            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
                Activate();
            }
        }

        void Msg(string text)
        {
            MessageBox.Show(this, text, "Pro Auto Clicker", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void UpdateInfo()
        {
            if (pattern.Count == 0)
            {
                lblInfo.Text = "No pattern yet. Press Record, do your clicks, then press F9 to stop.";
                return;
            }
            int clicks = 0;
            foreach (Ev e in pattern)
                if (e.T == EvType.LDown || e.T == EvType.RDown || e.T == EvType.MDown) clicks++;
            lblInfo.Text = pattern.Count + " events   \u2022   " + clicks + " clicks   \u2022   " +
                (pattern[pattern.Count - 1].Ms / 1000.0).ToString("0.00", CultureInfo.InvariantCulture) + " s long";
        }

        // ---------------------------------------------------------- recording
        void ToggleRecord(bool viaButton)
        {
            if (st == St.Idle)
            {
                if (!rec.Start()) { Msg("Could not start mouse recording."); return; }
                SetState(St.Recording);
                if (chkMin.Checked) WindowState = FormWindowState.Minimized;
            }
            else if (st == St.Recording)
            {
                pattern = rec.Stop(viaButton);
                SetState(St.Idle);
                UpdateInfo();
                lblCountdown.Text = "--:--:--.-";
                RestoreWindow();
                if (pattern.Count == 0) lblInfo.Text = "Nothing was recorded. Try again.";
            }
        }

        // ---------------------------------------------------------- worker helpers
        bool CancelFn() { return cancel; }

        void StartWorker(ThreadStart body)
        {
            cancel = false;
            worker = new Thread(body);
            worker.IsBackground = true;
            worker.Start();
        }

        void NotifyDone()
        {
            try
            {
                if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(OnWorkerDone));
            }
            catch { }
        }

        void OnWorkerDone()
        {
            if (IsDisposed) return;
            bool wasRun = st == St.Running;
            SetState(St.Idle);
            RestoreWindow();
            lblCountdown.Text = "--:--:--.-";
            if (wasRun) lblStats.Text = endReason + "  \u2022  " + runsDone + " cycle(s) done";
            else lblStats.Text = "Pattern played once.";
        }

        // ---------------------------------------------------------- play once
        void TogglePlay()
        {
            if (st == St.Playing) { cancel = true; return; }
            if (st != St.Idle) return;
            if (pattern.Count == 0) { Msg("Record or load a click pattern first (press F9 to record)."); return; }

            List<Ev> pat = pattern;
            double sp = (double)numSpeed.Value;
            int delay = chkMin.Checked ? 600 : 0;
            SetState(St.Playing);
            if (chkMin.Checked) WindowState = FormWindowState.Minimized;
            StartWorker(delegate
            {
                Native.timeBeginPeriod(1);
                try
                {
                    Stopwatch w = Stopwatch.StartNew();
                    while (w.ElapsedMilliseconds < delay) { if (cancel) return; Thread.Sleep(20); }
                    Player.Play(pat, sp, CancelFn);
                }
                finally { Native.timeEndPeriod(1); NotifyDone(); }
            });
        }

        // ---------------------------------------------------------- scheduler
        double IntervalMs()
        {
            double v = (double)numInt.Value;
            switch (cmbInt.SelectedIndex)
            {
                case 0: return v * 10.0;
                case 1: return v * 1000.0;
                case 2: return v * 60000.0;
                default: return v * 3600000.0;
            }
        }

        double DurMs()
        {
            double v = (double)numDur.Value;
            switch (cmbDur.SelectedIndex)
            {
                case 0: return v * 1000.0;
                case 1: return v * 60000.0;
                default: return v * 3600000.0;
            }
        }

        void ToggleRun()
        {
            if (st == St.Running) { cancel = true; return; }
            if (st != St.Idle) return;
            if (pattern.Count == 0) { Msg("Record or load a click pattern first (press F9 to record)."); return; }

            Cfg c = new Cfg();
            c.Pat = pattern;
            c.Speed = (double)numSpeed.Value;
            c.IntervalMs = IntervalMs();
            c.Align = chkAlign.Checked;
            c.StartAt = chkStartAt.Checked;
            c.Immediate = chkNow.Checked && !c.StartAt;
            c.SH = (int)numSH.Value; c.SM = (int)numSM.Value; c.SS = (int)numSS.Value;
            c.UseCount = chkCount.Checked; c.Count = (int)numCount.Value;
            c.UseDur = chkDur.Checked; c.DurMs = DurMs();
            c.Delay = chkMin.Checked ? 600 : 0;

            if (c.Align && c.IntervalMs > 86400000.0)
            {
                Msg("Clock alignment works for intervals up to 24 hours.");
                return;
            }

            runsDone = 0;
            endReason = "Stopped";
            cfgUseCount = c.UseCount; cfgCount = c.Count;
            runStart = DateTime.Now;
            Interlocked.Exchange(ref nextTicks, 0);
            SetState(St.Running);
            if (chkMin.Checked) WindowState = FormWindowState.Minimized;
            StartWorker(delegate { RunLoop(c); });
        }

        static DateTime NextAligned(DateTime t, double interval)
        {
            DateTime day = t.Date;
            double el = (t - day).TotalMilliseconds;
            double k = Math.Floor(el / interval) + 1;
            DateTime n = day.AddMilliseconds(k * interval);
            DateTime mid = day.AddDays(1);
            if (n > mid) n = mid;
            return n;
        }

        void RunLoop(Cfg c)
        {
            Native.timeBeginPeriod(1);
            try
            {
                if (c.Delay > 0)
                {
                    Stopwatch w = Stopwatch.StartNew();
                    while (w.ElapsedMilliseconds < c.Delay) { if (cancel) return; Thread.Sleep(20); }
                }

                int runs = 0;
                bool started = false;
                DateTime firstRun = DateTime.MinValue;
                DateTime now = DateTime.Now;
                DateTime next;

                if (c.StartAt)
                {
                    DateTime t = now.Date.AddHours(c.SH).AddMinutes(c.SM).AddSeconds(c.SS);
                    if (t <= now) t = t.AddDays(1);
                    next = t;
                }
                else if (c.Immediate) next = now;
                else if (c.Align) next = NextAligned(now, c.IntervalMs);
                else next = now.AddMilliseconds(c.IntervalMs);

                while (true)
                {
                    Interlocked.Exchange(ref nextTicks, next.Ticks);

                    while (true)
                    {
                        if (cancel) return;
                        now = DateTime.Now;
                        if (c.UseDur && started && (now - firstRun).TotalMilliseconds >= c.DurMs)
                        {
                            endReason = "Finished (time limit reached)";
                            return;
                        }
                        double rem = (next - now).TotalMilliseconds;
                        if (rem <= 0) break;
                        if (rem > 15) Thread.Sleep(10);
                        else if (rem > 2) Thread.Sleep(1);
                        else Thread.SpinWait(100);
                    }

                    if (!started) { started = true; firstRun = DateTime.Now; }

                    inPattern = true;
                    Player.Play(c.Pat, c.Speed, CancelFn);
                    inPattern = false;
                    if (cancel) return;

                    runs++;
                    runsDone = runs;
                    if (c.UseCount && runs >= c.Count)
                    {
                        endReason = "Finished (repeat count reached)";
                        return;
                    }

                    now = DateTime.Now;
                    if (c.Align) next = NextAligned(now, c.IntervalMs);
                    else
                    {
                        next = next.AddMilliseconds(c.IntervalMs);
                        if (next < now) next = now;
                    }
                }
            }
            finally
            {
                inPattern = false;
                Native.timeEndPeriod(1);
                NotifyDone();
            }
        }

        // ---------------------------------------------------------- UI refresh
        static string Fmt(TimeSpan ts)
        {
            if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
            return string.Format("{0:00}:{1:00}:{2:00}.{3}", (int)ts.TotalHours, ts.Minutes, ts.Seconds, ts.Milliseconds / 100);
        }

        void Tick()
        {
            if (st == St.Running)
            {
                long nt = Interlocked.Read(ref nextTicks);
                if (inPattern) lblCountdown.Text = "clicking\u2026";
                else if (nt > 0) lblCountdown.Text = Fmt(new DateTime(nt) - DateTime.Now);
                else lblCountdown.Text = "starting\u2026";
                string done = runsDone.ToString();
                if (cfgUseCount) done += " / " + cfgCount;
                lblStats.Text = "Cycles done: " + done + "      Elapsed: " + Fmt(DateTime.Now - runStart).Substring(0, 8);
            }
            else if (st == St.Recording)
            {
                lblCountdown.Text = "recording\u2026";
                lblStats.Text = "Events captured: " + rec.Events.Count + "   (press F9 to stop)";
            }
            else if (st == St.Playing)
            {
                lblCountdown.Text = "clicking\u2026";
            }
        }

        // ---------------------------------------------------------- save / load
        void SavePattern()
        {
            if (pattern.Count == 0) { Msg("There is no pattern to save."); return; }
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "Click pattern (*.acp)|*.acp";
                d.FileName = "pattern.acp";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("ACP1");
                foreach (Ev e in pattern)
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0};{1};{2};{3};{4}",
                        (int)e.T, e.Ms.ToString("0.###", CultureInfo.InvariantCulture), e.X, e.Y, e.Delta));
                try { File.WriteAllText(d.FileName, sb.ToString()); }
                catch (Exception ex) { Msg("Could not save: " + ex.Message); }
            }
        }

        void LoadPattern()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "Click pattern (*.acp)|*.acp|All files (*.*)|*.*";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string[] lines = File.ReadAllLines(d.FileName);
                    if (lines.Length < 2 || lines[0].Trim() != "ACP1") throw new Exception("Not a valid pattern file.");
                    List<Ev> list = new List<Ev>();
                    for (int i = 1; i < lines.Length; i++)
                    {
                        if (lines[i].Trim().Length == 0) continue;
                        string[] p = lines[i].Split(new char[] { ';' });
                        Ev e = new Ev();
                        e.T = (EvType)int.Parse(p[0], CultureInfo.InvariantCulture);
                        e.Ms = double.Parse(p[1], CultureInfo.InvariantCulture);
                        e.X = int.Parse(p[2], CultureInfo.InvariantCulture);
                        e.Y = int.Parse(p[3], CultureInfo.InvariantCulture);
                        e.Delta = int.Parse(p[4], CultureInfo.InvariantCulture);
                        list.Add(e);
                    }
                    pattern = list;
                    UpdateInfo();
                }
                catch (Exception ex) { Msg("Could not load: " + ex.Message); }
            }
        }
    }

    static class Program
    {
        static void Report(Exception ex)
        {
            try
            {
                string msg = ex == null ? "Unknown error" : ex.ToString();
                File.WriteAllText(Path.Combine(Path.GetTempPath(), "ProAutoClicker_error.txt"), msg);
                MessageBox.Show("Pro Auto Clicker error:\r\n\r\n" + msg, "Pro Auto Clicker",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }

        [STAThread]
        static void Main()
        {
            try
            {
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Report(e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Report(e.ExceptionObject as Exception); };
                try { Native.SetProcessDPIAware(); } catch { }
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Theme.S = g.DpiX / 96f;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
            catch (Exception ex) { Report(ex); }
        }
    }
}
