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
    /// <summary>Replays a list of recorded events with precise timing.</summary>
    static class Player
    {
        const uint LD = 0x0002, LU = 0x0004, RD = 0x0008, RU = 0x0010, MD = 0x0020, MU = 0x0040, WH = 0x0800;

        public static void Play(List<Ev> evs, double speed, Func<bool> cancel)
        {
            bool[] down = new bool[3];
            bool[] keys = new bool[256];
            int[] scans = new int[256];
            bool[] exts = new bool[256];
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
                    Exec(e, down, keys, scans, exts);
                }
            }
            finally
            {
                // never leave a button or key stuck down
                if (down[0]) Native.mouse_event(LU, 0, 0, 0, UIntPtr.Zero);
                if (down[1]) Native.mouse_event(RU, 0, 0, 0, UIntPtr.Zero);
                if (down[2]) Native.mouse_event(MU, 0, 0, 0, UIntPtr.Zero);
                for (int k = 0; k < 256; k++)
                    if (keys[k]) Native.keybd_event((byte)k, (byte)scans[k], (uint)(2 | (exts[k] ? 1 : 0)), UIntPtr.Zero);
            }
        }

        static void Exec(Ev e, bool[] down, bool[] keys, int[] scans, bool[] exts)
        {
            if (e.IsKey)
            {
                int vk = e.Vk & 0xFF;
                bool up = e.T == EvType.KUp;
                Native.keybd_event((byte)vk, (byte)e.Scan, (uint)((up ? 2 : 0) | (e.Ext ? 1 : 0)), UIntPtr.Zero);
                keys[vk] = !up;
                scans[vk] = e.Scan;
                exts[vk] = e.Ext;
                return;
            }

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
}
