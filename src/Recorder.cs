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
    /// <summary>Records mouse and/or keyboard input with low-level hooks (must be used from the UI thread).</summary>
    class Recorder
    {
        public List<Ev> Events = new List<Ev>();
        public bool Active;
        public HashSet<int> IgnoreVk = new HashSet<int>();

        IntPtr mHook = IntPtr.Zero;
        IntPtr kHook = IntPtr.Zero;
        Native.LowLevelProc mProc;
        Native.LowLevelProc kProc;
        Stopwatch sw = new Stopwatch();
        double lastMove = -100;
        bool recMouse, recKeys;
        bool[] downRec = new bool[3];
        bool[] keyDown = new bool[256];
        int[] scanOf = new int[256];
        bool[] extOf = new bool[256];
        uint myPid = (uint)Process.GetCurrentProcess().Id;

        public Recorder()
        {
            mProc = MouseCb;
            kProc = KeyCb;
        }

        public bool Start(bool mouse, bool keys)
        {
            Events = new List<Ev>();
            downRec = new bool[3];
            keyDown = new bool[256];
            lastMove = -100;
            recMouse = mouse;
            recKeys = keys;
            sw.Reset();
            sw.Start();
            IntPtr mod = Native.GetModuleHandle(null);
            if (mouse) mHook = Native.SetWindowsHookEx(14, mProc, mod, 0);
            if (keys) kHook = Native.SetWindowsHookEx(13, kProc, mod, 0);
            bool ok = (!mouse || mHook != IntPtr.Zero) && (!keys || kHook != IntPtr.Zero);
            if (!ok) { Unhook(); return false; }
            Active = true;
            return true;
        }

        void Unhook()
        {
            if (mHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(mHook); mHook = IntPtr.Zero; }
            if (kHook != IntPtr.Zero) { Native.UnhookWindowsHookEx(kHook); kHook = IntPtr.Zero; }
        }

        public List<Ev> Stop(bool trimTail)
        {
            Unhook();
            Active = false;
            sw.Stop();
            double t = sw.Elapsed.TotalMilliseconds;
            Point pos = Cursor.Position;

            // release anything still held down
            EvType[] ups = new EvType[] { EvType.LUp, EvType.RUp, EvType.MUp };
            for (int b = 0; b < 3; b++)
                if (downRec[b]) AddMouse(ups[b], pos.X, pos.Y, 0, t);
            for (int k = 0; k < 256; k++)
                if (keyDown[k]) { keyDown[k] = false; AddKey(EvType.KUp, k, t); }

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

        void AddMouse(EvType type, int x, int y, int delta, double ms)
        {
            Ev e = new Ev();
            e.T = type; e.X = x; e.Y = y; e.Delta = delta; e.Ms = ms;
            Events.Add(e);
        }

        void AddKey(EvType type, int vk, double ms)
        {
            Ev e = new Ev();
            e.T = type; e.Vk = vk; e.Scan = scanOf[vk & 0xFF]; e.Ext = extOf[vk & 0xFF]; e.Ms = ms;
            Events.Add(e);
        }

        bool OwnPoint(Native.POINT pt)
        {
            IntPtr h = Native.WindowFromPoint(pt);
            if (h == IntPtr.Zero) return false;
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            return pid == myPid;
        }

        bool OwnForeground()
        {
            IntPtr h = Native.GetForegroundWindow();
            if (h == IntPtr.Zero) return false;
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            return pid == myPid;
        }

        void Down(int b, EvType type, Native.MSLLHOOKSTRUCT s, double t)
        {
            if (OwnPoint(s.pt)) { downRec[b] = false; return; }
            downRec[b] = true;
            AddMouse(type, s.pt.X, s.pt.Y, 0, t);
        }

        void Up(int b, EvType type, Native.MSLLHOOKSTRUCT s, double t)
        {
            if (!downRec[b]) return;
            downRec[b] = false;
            AddMouse(type, s.pt.X, s.pt.Y, 0, t);
        }

        IntPtr MouseCb(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Active && recMouse)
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
                                if (t - lastMove >= 8) { AddMouse(EvType.Move, s.pt.X, s.pt.Y, 0, t); lastMove = t; }
                                break;
                            case 0x201: Down(0, EvType.LDown, s, t); break;
                            case 0x202: Up(0, EvType.LUp, s, t); break;
                            case 0x204: Down(1, EvType.RDown, s, t); break;
                            case 0x205: Up(1, EvType.RUp, s, t); break;
                            case 0x207: Down(2, EvType.MDown, s, t); break;
                            case 0x208: Up(2, EvType.MUp, s, t); break;
                            case 0x20A:
                                if (!OwnPoint(s.pt))
                                    AddMouse(EvType.Wheel, s.pt.X, s.pt.Y, (short)((s.mouseData >> 16) & 0xFFFF), t);
                                break;
                        }
                    }
                }
                catch { }
            }
            return Native.CallNextHookEx(mHook, nCode, wParam, lParam);
        }

        IntPtr KeyCb(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Active && recKeys)
            {
                try
                {
                    Native.KBDLLHOOKSTRUCT k = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                    if ((k.flags & 0x10) == 0) // ignore injected events
                    {
                        int vk = (int)k.vkCode & 0xFF;
                        int msg = (int)wParam;
                        bool down = msg == 0x100 || msg == 0x104;
                        bool up = msg == 0x101 || msg == 0x105;
                        if (!IgnoreVk.Contains(vk))
                        {
                            double t = sw.Elapsed.TotalMilliseconds;
                            if (down)
                            {
                                if (!keyDown[vk] && !OwnForeground())
                                {
                                    keyDown[vk] = true;
                                    scanOf[vk] = (int)k.scanCode;
                                    extOf[vk] = (k.flags & 1) != 0;
                                    AddKey(EvType.KDown, vk, t);
                                }
                            }
                            else if (up)
                            {
                                if (keyDown[vk])
                                {
                                    keyDown[vk] = false;
                                    AddKey(EvType.KUp, vk, t);
                                }
                            }
                        }
                    }
                }
                catch { }
            }
            return Native.CallNextHookEx(kHook, nCode, wParam, lParam);
        }
    }
}
