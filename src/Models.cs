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
    enum EvType
    {
        Move = 0, LDown = 1, LUp = 2, RDown = 3, RUp = 4, MDown = 5, MUp = 6, Wheel = 7,
        KDown = 8, KUp = 9
    }

    /// <summary>One recorded input event (mouse or keyboard) with its time offset in ms.</summary>
    class Ev
    {
        public EvType T;
        public int X;
        public int Y;
        public int Delta;
        public int Vk;
        public int Scan;
        public bool Ext;
        public double Ms;

        public bool IsKey { get { return T == EvType.KDown || T == EvType.KUp; } }
    }

    /// <summary>Snapshot of the scheduler settings used by the worker thread.</summary>
    class Cfg
    {
        public List<Ev> Pat;
        public double Speed;
        public double IntervalMs;
        public bool UseInterval;
        public bool Align, Immediate, StartAt;
        public int SH, SM, SS;
        public bool UseCount; public int Count;
        public bool UseDur; public double DurMs;
        public int Delay;
    }
}
