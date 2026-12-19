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
    class MainForm : Form
    {
        enum St { Idle, Recording, Playing, Running }

        const int FormW = 820;
        const int FormH = 596;

        Recorder rec = new Recorder();
        List<Ev> pattern = new List<Ev>();
        Thread worker;
        volatile bool cancel;
        volatile bool inPattern;
        volatile bool endNatural;
        volatile int runsDone;
        long nextTicks;
        long waitStartTicks;
        DateTime runStart;
        bool cfgUseCount;
        int cfgCount;
        string endReason = "Stopped";
        St st = St.Idle;
        bool cfgUseInterval = true;
        bool cfgUseDur;
        double cfgDurMs;
        OverlayForm overlay;
        int lastCorner = -1;
        DateTime overlayHold = DateTime.MinValue;
        string holdState = "", holdBig = "", holdSmall = "";
        Color holdDot = Theme.Green;
        double holdProg;
        List<RoundButton> chips = new List<RoundButton>();
        bool emOk = true;
        bool hkFail = false;

        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        NotifyIcon tray;
        ToolStripMenuItem miRun;
        ToolTip tip = new ToolTip();

        Pill pill;
        Card cardPat, cardRep, cardStop, cardStat;
        RoundButton btnRec, btnPlay, btnClear, btnSave, btnLoad, btnStart, btnHelp;
        Label lblInfo, lblCountdown, lblStats, lblHot;
        Timeline timeline;
        Bar bar;
        NumericUpDown numSpeed, numInt, numCount, numDur, numSH, numSM, numSS;
        ComboBox cmbInt, cmbDur, cmbEmMod, cmbEmKey, cmbCorner;
        FlatCheck chkMouse, chkKeys, chkAlign, chkNow, chkStartAt, chkCount, chkDur, chkMin, chkRepOn, chkStopOn, chkOverlay;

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

            // fit small screens: scroll instead of getting cut off
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int w = Math.Min(D(FormW), wa.Width - D(20));
            int h = Math.Min(D(FormH), wa.Height - D(60));
            AutoScroll = true;
            AutoScrollMinSize = new Size(D(FormW), D(FormH));
            ClientSize = new Size(w, h);

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { try { Icon = MakeIcon(); } catch { } }

            BuildUi();
            BuildTray();
            ApplySettings(Settings.Load());
            AttachEmergencyEvents();

            SetState(St.Idle);
            UpdateInfo();
            UpdateHotText();

            timer.Interval = 80;
            timer.Tick += delegate { Tick(); };
            timer.Start();
        }

        // ================================================================ UI building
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
            Font small = Theme.F(9f, FontStyle.Regular);
            Font tiny = Theme.F(8.5f, FontStyle.Regular);

            // ---- header
            Lbl(this, "Pro Auto Clicker", 24, 14, 360, 34, Theme.F(18f, FontStyle.Bold), Theme.Text);
            Lbl(this, "Mouse + keyboard recorder  \u2022  scheduler  \u2022  repeater      v" + AppInfo.Version,
                26, 48, 520, 20, small, Theme.Muted);
            pill = new Pill();
            pill.Left = D(FormW - 24 - 150); pill.Top = D(24); pill.Width = D(150); pill.Height = D(30);
            Controls.Add(pill);
            btnHelp = Btn(this, "?  Help", FormW - 24 - 150 - 12 - 90, 24, 90, 30, Theme.Neutral);
            btnHelp.Font = Theme.F(9f, FontStyle.Bold);

            // ---- 1. pattern (left column)
            cardPat = MakeCard("1  \u00B7  Pattern", 24, 84, 380, 296);
            btnRec = Btn(cardPat, "", 16, 38, 170, 38, Theme.Neutral);
            btnPlay = Btn(cardPat, "", 194, 38, 170, 38, Theme.Accent);
            Lbl(cardPat, "Capture", 16, 90, 60, 20, small, Theme.Muted);
            chkMouse = Chk(cardPat, "Mouse", 80, 88, 90, true);
            chkKeys = Chk(cardPat, "Keyboard", 176, 88, 110, true);
            timeline = new Timeline();
            timeline.Left = D(16); timeline.Top = D(120); timeline.Width = D(348); timeline.Height = D(60);
            cardPat.Controls.Add(timeline);
            lblInfo = Lbl(cardPat, "", 16, 184, 348, 34, small, Theme.Muted);
            btnClear = Btn(cardPat, "Clear", 16, 222, 106, 30, Theme.Neutral);
            btnSave = Btn(cardPat, "Save\u2026", 130, 222, 106, 30, Theme.Neutral);
            btnLoad = Btn(cardPat, "Load\u2026", 244, 222, 120, 30, Theme.Neutral);
            Lbl(cardPat, "Playback speed", 16, 265, 150, 20, small, Theme.Text);
            numSpeed = Num(cardPat, 264, 262, 76, 0.1m, 10m, 1.0m, 1, 0.1m);
            Lbl(cardPat, "\u00D7", 346, 264, 16, 20, Theme.F(10f, FontStyle.Regular), Theme.Muted);

            // ---- 3. stop condition (left column)
            cardStop = MakeCard("3  \u00B7  Stop condition", 24, 392, 380, 150);
            chkStopOn = Chk(cardStop, "Enabled", 280, 9, 84, true);
            chkCount = Chk(cardStop, "Number of repeats", 16, 42, 150, false);
            numCount = Num(cardStop, 176, 40, 110, 1, 1000000, 10, 0, 1);
            chkDur = Chk(cardStop, "Run for", 16, 82, 150, false);
            numDur = Num(cardStop, 176, 80, 84, 1, 99999, 30, 0, 1);
            cmbDur = Combo(cardStop, 266, 80, 98, 1, "Seconds", "Minutes", "Hours");
            Lbl(cardStop, "Both ticked: stops at whichever comes first.\nOff or none ticked: runs until you stop it.",
                16, 114, 348, 34, tiny, Theme.Muted);

            // ---- 2. repeat every (right column)
            cardRep = MakeCard("2  \u00B7  Repeat every", 416, 84, 380, 206);
            chkRepOn = Chk(cardRep, "Enabled", 280, 9, 84, true);
            numInt = Num(cardRep, 16, 38, 110, 1, 999999, 5, 0, 1);
            cmbInt = Combo(cardRep, 134, 38, 230, 2, "Hundredths of a second", "Seconds", "Minutes", "Hours");
            string[] chipText = new string[] { "1 s", "5 s", "30 s", "1 min", "5 min", "1 h" };
            int[] chipVal = new int[] { 1, 5, 30, 1, 5, 1 };
            int[] chipUnit = new int[] { 1, 1, 1, 2, 2, 3 };
            for (int i = 0; i < chipText.Length; i++)
            {
                RoundButton chip = Btn(cardRep, chipText[i], 16 + i * 58, 74, 52, 24, Theme.Neutral);
                chip.Font = Theme.F(8.5f, FontStyle.Bold);
                chips.Add(chip);
                int vi = chipVal[i], ui = chipUnit[i];
                chip.Click += delegate { numInt.Value = vi; cmbInt.SelectedIndex = ui; };
                tip.SetToolTip(chip, "Quick preset");
            }
            chkAlign = Chk(cardRep, "Align to clock  (5 min \u2192 :00 :05 :10 \u2026)", 16, 108, 348, false);
            chkNow = Chk(cardRep, "Run first cycle immediately on start", 16, 136, 348, true);
            chkStartAt = Chk(cardRep, "Start at", 16, 168, 80, false);
            numSH = Num(cardRep, 100, 166, 56, 0, 23, 12, 0, 1);
            Lbl(cardRep, ":", 158, 168, 8, 20, Theme.F(10f, FontStyle.Bold), Theme.Muted);
            numSM = Num(cardRep, 168, 166, 56, 0, 59, 0, 0, 1);
            Lbl(cardRep, ":", 226, 168, 8, 20, Theme.F(10f, FontStyle.Bold), Theme.Muted);
            numSS = Num(cardRep, 236, 166, 56, 0, 59, 0, 0, 1);
            Lbl(cardRep, "24 h", 298, 169, 50, 20, tiny, Theme.Muted);
            DateTime soon = DateTime.Now.AddMinutes(2);
            numSH.Value = soon.Hour; numSM.Value = soon.Minute;
            numSH.Enabled = numSM.Enabled = numSS.Enabled = false;
            chkStartAt.CheckedChanged += delegate
            {
                numSH.Enabled = numSM.Enabled = numSS.Enabled = chkStartAt.Checked;
                UpdateEnabled();
            };
            chkRepOn.CheckedChanged += delegate { UpdateEnabled(); };
            chkStopOn.CheckedChanged += delegate { UpdateEnabled(); };

            // ---- status (right column)
            cardStat = MakeCard("Status", 416, 302, 380, 176);
            Lbl(cardStat, "NEXT RUN IN", 16, 30, 200, 16, Theme.F(8f, FontStyle.Bold), Theme.Muted);
            lblCountdown = Lbl(cardStat, "--:--:--.-", 16, 42, 348, 36, new Font("Consolas", 22f, FontStyle.Bold), Theme.Accent);
            bar = new Bar();
            bar.Left = D(16); bar.Top = D(82); bar.Width = D(348); bar.Height = D(8);
            cardStat.Controls.Add(bar);
            lblStats = Lbl(cardStat, "Cycles done: 0", 16, 96, 348, 18, small, Theme.Muted);
            chkMin = Chk(cardStat, "Minimize this window while recording / running", 16, 118, 348, true);
            chkOverlay = Chk(cardStat, "Live progress overlay in a corner", 16, 146, 210, true);
            cmbCorner = Combo(cardStat, 232, 144, 132, 0, "Top right", "Top left", "Bottom right", "Bottom left");

            btnStart = Btn(this, "", 416, 490, 380, 52, Theme.Green);
            btnStart.Font = Theme.F(11f, FontStyle.Bold);

            // ---- bottom bar: emergency stop + hotkeys
            Lbl(this, "Emergency stop key", 24, 560, 150, 22, Theme.F(9f, FontStyle.Bold), Theme.Text);
            cmbEmMod = Combo(this, 170, 556, 84, 1, "None", "Shift", "Ctrl", "Alt");
            Lbl(this, "+", 258, 559, 12, 22, Theme.F(10f, FontStyle.Bold), Theme.Muted);
            cmbEmKey = Combo(this, 272, 556, 90, 0, "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12", "Esc", "Pause");
            lblHot = Lbl(this, "", 376, 561, 420, 20, tiny, Theme.Muted);
            lblHot.TextAlign = ContentAlignment.MiddleRight;

            // ---- tooltips
            tip.InitialDelay = 400;
            tip.SetToolTip(btnRec, "Record your mouse and/or keyboard. Press F9 to stop.");
            tip.SetToolTip(btnPlay, "Play the pattern one time to test it.");
            tip.SetToolTip(chkMouse, "Record mouse movement, clicks and scrolling.");
            tip.SetToolTip(chkKeys, "Record key presses. Do not record passwords!");
            tip.SetToolTip(timeline, "Preview: blue/orange/purple dots = left/right/middle clicks, green bars = key presses.");
            tip.SetToolTip(btnClear, "Delete the current pattern.");
            tip.SetToolTip(btnSave, "Save the pattern to a .acp file.");
            tip.SetToolTip(btnLoad, "Load a pattern from a .acp file.");
            tip.SetToolTip(numSpeed, "1.0 = original speed, 2.0 = twice as fast.");
            tip.SetToolTip(numInt, "How often the pattern should run.");
            tip.SetToolTip(cmbInt, "Unit of the repeat interval.");
            tip.SetToolTip(chkAlign, "Run exactly on clock boundaries, e.g. every 5 min at :00, :05, :10 ...");
            tip.SetToolTip(chkNow, "Run once right after pressing Start, then follow the interval.");
            tip.SetToolTip(chkStartAt, "Wait until a clock time (24 h), run then, and repeat after that.");
            tip.SetToolTip(chkCount, "Stop after this many runs.");
            tip.SetToolTip(chkDur, "Stop after this much time since the first run.");
            tip.SetToolTip(chkMin, "Keeps the window out of the way; it comes back when you finish.");
            tip.SetToolTip(btnStart, "Start or stop the schedule (F6).");
            tip.SetToolTip(chkRepOn, "Off: the next cycle starts right after the previous one finishes (use Stop condition to limit it).");
            tip.SetToolTip(chkStopOn, "Off: runs until you stop it.");
            tip.SetToolTip(chkOverlay, "Small click-through counter such as 7 / 40 while the schedule runs.");
            tip.SetToolTip(cmbCorner, "Where the progress overlay appears.");
            tip.SetToolTip(cmbEmMod, "Emergency stop works even while the mouse is moving.");
            tip.SetToolTip(cmbEmKey, "Emergency stop works even while the mouse is moving.");

            // ---- events
            btnRec.Click += delegate { ToggleRecord(true); };
            btnPlay.Click += delegate { TogglePlay(); };
            btnStart.Click += delegate { ToggleRun(); };
            btnClear.Click += delegate { pattern = new List<Ev>(); UpdateInfo(); };
            btnSave.Click += delegate { SavePattern(); };
            btnLoad.Click += delegate { LoadPattern(); };
            btnHelp.Click += delegate { ShowHelp(); };
        }

        void BuildTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem miShow = new ToolStripMenuItem("Show window");
            miShow.Click += delegate { ShowFromTray(); };
            miRun = new ToolStripMenuItem("Start schedule");
            miRun.Click += delegate { ToggleRun(); };
            ToolStripMenuItem miStop = new ToolStripMenuItem("Emergency stop");
            miStop.Click += delegate { EmergencyStop(); };
            ToolStripMenuItem miExit = new ToolStripMenuItem("Exit");
            miExit.Click += delegate { Close(); };
            menu.Items.Add(miShow);
            menu.Items.Add(miRun);
            menu.Items.Add(miStop);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);

            tray = new NotifyIcon();
            tray.Icon = Icon != null ? Icon : SystemIcons.Application;
            tray.Text = "Pro Auto Clicker";
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowFromTray(); };
            tray.Visible = true;
        }

        void ShowFromTray()
        {
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
        }

        void ShowHelp()
        {
            Msg("QUICK START\r\n\r\n" +
                "1.  Press Record (F9), then click and type what you want repeated. Press F9 again to stop.\r\n" +
                "2.  Press Play once (F7) to test it.\r\n" +
                "3.  Choose how often to repeat (step 2) and when to stop (step 3).\r\n" +
                "4.  Press START SCHEDULE (F6). Press F6 again to stop.\r\n\r\n" +
                "REPEAT / STOP\r\n" +
                "Both cards have an Enabled switch. Turn Repeat every off and set a repeat count in Stop condition to run the pattern back-to-back, for example 30 times in a row.\r\n\r\n" +
                "EMERGENCY STOP\r\n" +
                "The key at the bottom (default Shift+F1) stops everything instantly, even while the mouse is moving.\r\n\r\n" +
                "CAPTURE\r\n" +
                "Record the mouse, the keyboard, or both. Keystrokes are stored as plain key codes in saved pattern files, so never record passwords.");
        }

        // ================================================================ settings
        static void SetNum(NumericUpDown n, Dictionary<string, string> d, string key)
        {
            string v; decimal x;
            if (d.TryGetValue(key, out v) && decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out x))
            {
                if (x < n.Minimum) x = n.Minimum;
                if (x > n.Maximum) x = n.Maximum;
                n.Value = x;
            }
        }

        static void SetChk(FlatCheck c, Dictionary<string, string> d, string key)
        {
            string v;
            if (d.TryGetValue(key, out v)) c.Checked = v == "1";
        }

        static void SetCmb(ComboBox c, Dictionary<string, string> d, string key)
        {
            string v; int x;
            if (d.TryGetValue(key, out v) && int.TryParse(v, out x) && x >= 0 && x < c.Items.Count) c.SelectedIndex = x;
        }

        void ApplySettings(Dictionary<string, string> d)
        {
            SetNum(numSpeed, d, "speed");
            SetNum(numInt, d, "int_val"); SetCmb(cmbInt, d, "int_unit");
            SetChk(chkAlign, d, "align"); SetChk(chkNow, d, "now");
            SetChk(chkCount, d, "cnt_on"); SetNum(numCount, d, "cnt_val");
            SetChk(chkDur, d, "dur_on"); SetNum(numDur, d, "dur_val"); SetCmb(cmbDur, d, "dur_unit");
            SetChk(chkMin, d, "min");
            SetChk(chkRepOn, d, "rep_on"); SetChk(chkStopOn, d, "stop_on");
            SetChk(chkOverlay, d, "overlay"); SetCmb(cmbCorner, d, "corner");
            SetChk(chkMouse, d, "cap_mouse"); SetChk(chkKeys, d, "cap_keys");
            SetCmb(cmbEmMod, d, "em_mod"); SetCmb(cmbEmKey, d, "em_key");
        }

        void SaveSettings()
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            d["speed"] = numSpeed.Value.ToString(CultureInfo.InvariantCulture);
            d["int_val"] = numInt.Value.ToString(CultureInfo.InvariantCulture);
            d["int_unit"] = cmbInt.SelectedIndex.ToString();
            d["align"] = chkAlign.Checked ? "1" : "0";
            d["now"] = chkNow.Checked ? "1" : "0";
            d["cnt_on"] = chkCount.Checked ? "1" : "0";
            d["cnt_val"] = numCount.Value.ToString(CultureInfo.InvariantCulture);
            d["dur_on"] = chkDur.Checked ? "1" : "0";
            d["dur_val"] = numDur.Value.ToString(CultureInfo.InvariantCulture);
            d["dur_unit"] = cmbDur.SelectedIndex.ToString();
            d["min"] = chkMin.Checked ? "1" : "0";
            d["rep_on"] = chkRepOn.Checked ? "1" : "0";
            d["stop_on"] = chkStopOn.Checked ? "1" : "0";
            d["overlay"] = chkOverlay.Checked ? "1" : "0";
            d["corner"] = cmbCorner.SelectedIndex.ToString();
            d["cap_mouse"] = chkMouse.Checked ? "1" : "0";
            d["cap_keys"] = chkKeys.Checked ? "1" : "0";
            d["em_mod"] = cmbEmMod.SelectedIndex.ToString();
            d["em_key"] = cmbEmKey.SelectedIndex.ToString();
            Settings.Save(d);
        }

        // ================================================================ hotkeys
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                bool a = Native.RegisterHotKey(Handle, 1, 0, 0x78); // F9
                bool b = Native.RegisterHotKey(Handle, 2, 0, 0x76); // F7
                bool c = Native.RegisterHotKey(Handle, 3, 0, 0x75); // F6
                hkFail = !(a && b && c);
            }
            catch { hkFail = true; }
            UpdateHotText();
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
                SaveSettings();
                if (rec.Active) rec.Stop(false);
                for (int i = 1; i <= 4; i++) Native.UnregisterHotKey(Handle, i);
                tray.Visible = false;
                tray.Dispose();
                if (overlay != null) overlay.Close();
            }
            catch { }
            if (worker != null && worker.IsAlive) worker.Join(800);
            base.OnFormClosing(e);
        }

        // ---- emergency stop key (only grabbed while something is running)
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

        void AttachEmergencyEvents()
        {
            cmbEmMod.SelectedIndexChanged += delegate { EmChanged(); };
            cmbEmKey.SelectedIndexChanged += delegate { EmChanged(); };
        }

        void RegisterEmergency()
        {
            if (!IsHandleCreated) return;
            try
            {
                Native.UnregisterHotKey(Handle, 4);
                emOk = true;
                if (st != St.Idle) emOk = Native.RegisterHotKey(Handle, 4, EmMod(), EmVk());
            }
            catch { emOk = false; }
            UpdateHotText();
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

        void UpdateHotText()
        {
            string t = "F9 Record   \u2022   F7 Play once   \u2022   F6 Start / Stop";
            if (hkFail) t = "Some keys are used by another program - use the buttons";
            else if (!emOk) t = "Emergency key is busy - pick another one";
            lblHot.Text = t;
        }

        // ================================================================ state
        void SetState(St s)
        {
            st = s;
            string stateName;
            switch (s)
            {
                case St.Idle: pill.Set("IDLE", Theme.Muted); stateName = "idle"; break;
                case St.Recording: pill.Set("RECORDING", Theme.Red); stateName = "recording"; break;
                case St.Playing: pill.Set("PLAYING", Theme.Accent); stateName = "playing"; break;
                default: pill.Set("RUNNING", Theme.Green); stateName = "running"; break;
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
            chkMouse.Enabled = idle;
            chkKeys.Enabled = idle;

            btnStart.Text = s == St.Running ? "\u25A0  STOP SCHEDULE   F6" : "\u25BA  START SCHEDULE   F6";
            btnStart.Fill = s == St.Running ? Theme.Red : Theme.Green;
            btnStart.Enabled = idle || s == St.Running;

            if (miRun != null) miRun.Text = s == St.Running ? "Stop schedule" : "Start schedule";
            if (tray != null) tray.Text = "Pro Auto Clicker - " + stateName;

            UpdateEnabled();
            btnRec.Invalidate(); btnPlay.Invalidate(); btnStart.Invalidate();
            RegisterEmergency();
        }

        void UpdateEnabled()
        {
            bool idle = st == St.Idle;
            cardRep.Enabled = idle;
            cardStop.Enabled = idle;
            bool r = chkRepOn.Checked;
            numInt.Enabled = r; cmbInt.Enabled = r; chkAlign.Enabled = r;
            foreach (RoundButton b in chips) b.Enabled = r;
            chkNow.Enabled = r && !chkStartAt.Checked;
            bool sOn = chkStopOn.Checked;
            chkCount.Enabled = sOn; numCount.Enabled = sOn;
            chkDur.Enabled = sOn; numDur.Enabled = sOn; cmbDur.Enabled = sOn;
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
            timeline.SetPattern(pattern);
            if (pattern.Count == 0)
            {
                lblInfo.Text = "No pattern yet. Press Record, do your clicks and typing, then press F9.";
                return;
            }
            int clicks = 0, keys = 0;
            foreach (Ev e in pattern)
            {
                if (e.T == EvType.LDown || e.T == EvType.RDown || e.T == EvType.MDown) clicks++;
                else if (e.T == EvType.KDown) keys++;
            }
            lblInfo.Text = pattern.Count + " events   \u2022   " + clicks + " clicks   \u2022   " + keys + " keys   \u2022   " +
                (pattern[pattern.Count - 1].Ms / 1000.0).ToString("0.00", CultureInfo.InvariantCulture) + " s long";
        }

        // ================================================================ recording
        void ToggleRecord(bool viaButton)
        {
            if (st == St.Idle)
            {
                if (!chkMouse.Checked && !chkKeys.Checked)
                {
                    Msg("Tick Mouse and/or Keyboard under Capture first.");
                    return;
                }
                rec.IgnoreVk = new HashSet<int>();
                rec.IgnoreVk.Add(0x75); rec.IgnoreVk.Add(0x76); rec.IgnoreVk.Add(0x78);
                rec.IgnoreVk.Add((int)EmVk());
                if (!rec.Start(chkMouse.Checked, chkKeys.Checked)) { Msg("Could not start recording."); return; }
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

        // ================================================================ worker helpers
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
            bar.Set(0);
            if (wasRun)
            {
                lblStats.Text = endReason + "  \u2022  " + runsDone + " cycle(s) done";
                holdState = endNatural ? "DONE" : "STOPPED";
                holdDot = endNatural ? Theme.Green : Theme.Orange;
                holdBig = cfgUseCount ? runsDone + " / " + cfgCount : runsDone + " cycles";
                holdSmall = endReason;
                holdProg = cfgUseCount && cfgCount > 0 ? Math.Min(1.0, (double)runsDone / cfgCount) : 1.0;
                overlayHold = DateTime.Now.AddSeconds(6);
                if (endNatural)
                {
                    SystemSounds.Asterisk.Play();
                    try { tray.ShowBalloonTip(3000, "Pro Auto Clicker", endReason, ToolTipIcon.Info); } catch { }
                }
            }
            else lblStats.Text = "Pattern played once.";
        }

        // ================================================================ play once
        void TogglePlay()
        {
            if (st == St.Playing) { cancel = true; return; }
            if (st != St.Idle) return;
            if (pattern.Count == 0) { Msg("Record or load a pattern first (press F9 to record)."); return; }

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

        // ================================================================ scheduler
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
            if (pattern.Count == 0) { Msg("Record or load a pattern first (press F9 to record)."); return; }

            Cfg c = new Cfg();
            c.Pat = pattern;
            c.Speed = (double)numSpeed.Value;
            c.IntervalMs = IntervalMs();
            c.UseInterval = chkRepOn.Checked;
            c.Align = chkRepOn.Checked && chkAlign.Checked;
            c.StartAt = chkStartAt.Checked;
            c.Immediate = chkNow.Checked && !c.StartAt;
            c.SH = (int)numSH.Value; c.SM = (int)numSM.Value; c.SS = (int)numSS.Value;
            c.UseCount = chkStopOn.Checked && chkCount.Checked; c.Count = (int)numCount.Value;
            c.UseDur = chkStopOn.Checked && chkDur.Checked; c.DurMs = DurMs();
            c.Delay = chkMin.Checked ? 600 : 0;

            if (c.Align && c.IntervalMs > 86400000.0)
            {
                Msg("Clock alignment works for intervals up to 24 hours.");
                return;
            }

            if (!c.UseInterval && !c.UseCount && !c.UseDur)
            {
                DialogResult dr = MessageBox.Show(this,
                    "Repeat interval and stop condition are both off.\r\n\r\nThe pattern will repeat non-stop until you press " + EmName() + " (or F6). Continue?",
                    "Pro Auto Clicker", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (dr != DialogResult.Yes) return;
            }

            runsDone = 0;
            endReason = "Stopped";
            endNatural = false;
            cfgUseCount = c.UseCount; cfgCount = c.Count;
            cfgUseInterval = c.UseInterval; cfgUseDur = c.UseDur; cfgDurMs = c.DurMs;
            runStart = DateTime.Now;
            Interlocked.Exchange(ref nextTicks, 0);
            Interlocked.Exchange(ref waitStartTicks, 0);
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
                else if (c.Immediate || !c.UseInterval) next = now;
                else if (c.Align) next = NextAligned(now, c.IntervalMs);
                else next = now.AddMilliseconds(c.IntervalMs);

                while (true)
                {
                    Interlocked.Exchange(ref waitStartTicks, DateTime.Now.Ticks);
                    Interlocked.Exchange(ref nextTicks, next.Ticks);

                    while (true)
                    {
                        if (cancel) return;
                        now = DateTime.Now;
                        if (c.UseDur && started && (now - firstRun).TotalMilliseconds >= c.DurMs)
                        {
                            endReason = "Finished (time limit reached)";
                            endNatural = true;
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
                        endNatural = true;
                        return;
                    }

                    now = DateTime.Now;
                    if (!c.UseInterval) next = now.AddMilliseconds(20); // next cycle right after this one
                    else if (c.Align) next = NextAligned(now, c.IntervalMs);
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

        // ================================================================ UI refresh
        static string Fmt(TimeSpan ts)
        {
            if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
            return string.Format("{0:00}:{1:00}:{2:00}.{3}", (int)ts.TotalHours, ts.Minutes, ts.Seconds, ts.Milliseconds / 100);
        }

        static string FmtS(TimeSpan ts)
        {
            if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
            return string.Format("{0:00}:{1:00}:{2:00}", (int)ts.TotalHours, ts.Minutes, ts.Seconds);
        }

        void Tick()
        {
            bool live = false;
            string oState = "", oBig = "", oSmall = "";
            Color oDot = Theme.Green;
            double oProg = 0;

            if (st == St.Running)
            {
                long nt = Interlocked.Read(ref nextTicks);
                long ws = Interlocked.Read(ref waitStartTicks);
                TimeSpan el = DateTime.Now - runStart;
                double frac = 0;
                string next;
                if (inPattern)
                {
                    lblCountdown.Text = "clicking\u2026";
                    bar.Set(1.0);
                    frac = 1.0;
                    next = "cycle " + (runsDone + 1) + " in progress";
                }
                else if (!cfgUseInterval)
                {
                    lblCountdown.Text = "continuous";
                    bar.Set(0);
                    next = "next cycle starts right away";
                }
                else if (nt > 0)
                {
                    TimeSpan rem = new DateTime(nt) - DateTime.Now;
                    lblCountdown.Text = Fmt(rem);
                    if (ws > 0 && nt > ws)
                    {
                        frac = (double)(DateTime.Now.Ticks - ws) / (double)(nt - ws);
                        frac = Math.Max(0.0, Math.Min(1.0, frac));
                        bar.Set(frac);
                    }
                    next = "next in " + FmtS(rem);
                }
                else { lblCountdown.Text = "starting\u2026"; bar.Set(0); next = "starting\u2026"; }

                string done = runsDone.ToString();
                if (cfgUseCount) done += " / " + cfgCount;
                lblStats.Text = "Cycles done: " + done + "      Elapsed: " + FmtS(el);

                live = true;
                oState = inPattern ? "CLICKING" : "WAITING";
                oDot = inPattern ? Theme.Accent : Theme.Green;
                oBig = cfgUseCount ? runsDone + " / " + cfgCount : runsDone + " cycles";
                oSmall = next + "  \u2022  " + FmtS(el);
                if (cfgUseCount && cfgCount > 0) oProg = (double)runsDone / cfgCount;
                else if (cfgUseDur && cfgDurMs > 0) oProg = el.TotalMilliseconds / cfgDurMs;
                else oProg = frac;
            }
            else if (st == St.Recording)
            {
                lblCountdown.Text = "recording\u2026";
                lblStats.Text = "Events captured: " + rec.Events.Count + "   (press F9 to stop)";
                live = true; oState = "RECORDING"; oDot = Theme.Red;
                oBig = "REC"; oSmall = rec.Events.Count + " events captured";
            }
            else if (st == St.Playing)
            {
                lblCountdown.Text = "clicking\u2026";
                live = true; oState = "PLAYING"; oDot = Theme.Accent;
                oBig = "test run"; oSmall = "playing the pattern once"; oProg = 0;
            }

            UpdateOverlay(live, oState, oDot, oBig, oSmall, oProg);
        }

        void UpdateOverlay(bool live, string state, Color dot, string big, string small, double prog)
        {
            if (!chkOverlay.Checked)
            {
                if (overlay != null && overlay.Visible) overlay.Hide();
                return;
            }
            if (!live && DateTime.Now < overlayHold)
            {
                live = true; state = holdState; dot = holdDot; big = holdBig; small = holdSmall; prog = holdProg;
            }
            if (!live)
            {
                if (overlay != null && overlay.Visible) overlay.Hide();
                return;
            }
            if (overlay == null || overlay.IsDisposed) { overlay = new OverlayForm(); lastCorner = -1; }
            if (lastCorner != cmbCorner.SelectedIndex)
            {
                overlay.SetCorner(cmbCorner.SelectedIndex);
                lastCorner = cmbCorner.SelectedIndex;
            }
            overlay.SetData(state, dot, big, small, prog);
            if (!overlay.Visible) overlay.Show();
        }

        // ================================================================ save / load
        void SavePattern()
        {
            if (pattern.Count == 0) { Msg("There is no pattern to save."); return; }
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = "Click pattern (*.acp)|*.acp";
                d.FileName = "pattern.acp";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("ACP2");
                foreach (Ev e in pattern)
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0};{1};{2};{3};{4};{5};{6};{7}",
                        (int)e.T, e.Ms.ToString("0.###", CultureInfo.InvariantCulture), e.X, e.Y, e.Delta,
                        e.Vk, e.Scan, e.Ext ? 1 : 0));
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
                    string head = lines.Length > 0 ? lines[0].Trim() : "";
                    if (lines.Length < 2 || (head != "ACP1" && head != "ACP2"))
                        throw new Exception("Not a valid pattern file.");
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
                        if (p.Length >= 8)
                        {
                            e.Vk = int.Parse(p[5], CultureInfo.InvariantCulture);
                            e.Scan = int.Parse(p[6], CultureInfo.InvariantCulture);
                            e.Ext = p[7].Trim() == "1";
                        }
                        list.Add(e);
                    }
                    pattern = list;
                    UpdateInfo();
                }
                catch (Exception ex) { Msg("Could not load: " + ex.Message); }
            }
        }
    }
}
