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

using System.Reflection;

[assembly: AssemblyTitle("Pro Auto Clicker")]
[assembly: AssemblyDescription("Mouse and keyboard recorder, scheduler and auto clicker for Windows")]
[assembly: AssemblyProduct("Pro Auto Clicker")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace ProAutoClicker
{
    static class AppInfo
    {
        public const string Version = "1.1.0";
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
