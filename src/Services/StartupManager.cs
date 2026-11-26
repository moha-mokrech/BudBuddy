using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace BudBuddy.Services
{
    public static class StartupManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppValueName = "BudBuddy";

        public static bool IsEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(AppValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetEnabled(bool enable, string exePath)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return false;
                    if (enable)
                    {
                        key.SetValue(AppValueName, "\"" + exePath + "\" --minimized");
                    }
                    else
                    {
                        if (key.GetValue(AppValueName) != null)
                        {
                            key.DeleteValue(AppValueName, false);
                        }
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void OpenWindowsSettings(string uri)
        {
            try
            {
                var psi = new ProcessStartInfo(uri);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch
            {
            }
        }
    }

    public static class TrayIconRenderer
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        public static Icon CreateTrayIcon(int? batteryPercent, bool isConnected, bool isCharging)
        {
            const int size = 32;
            using (var bmp = new Bitmap(size, size))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);

                Color accent;
                if (batteryPercent.HasValue)
                {
                    int pct = batteryPercent.Value;
                    if (pct <= 20 && !isCharging) accent = Color.FromArgb(255, 255, 69, 58);
                    else if (pct <= 40 && !isCharging) accent = Color.FromArgb(255, 255, 159, 10);
                    else accent = Color.FromArgb(255, 48, 209, 88);
                }
                else if (isConnected)
                {
                    accent = Color.FromArgb(255, 10, 132, 255);
                }
                else
                {
                    accent = Color.FromArgb(255, 142, 142, 147);
                }

                using (var bgBrush = new SolidBrush(Color.FromArgb(235, 28, 31, 38)))
                using (var ringPen = new Pen(accent, 2.5f))
                {
                    g.FillEllipse(bgBrush, 1.5f, 1.5f, size - 3f, size - 3f);
                    g.DrawEllipse(ringPen, 2.5f, 2.5f, size - 5f, size - 5f);
                }

                if (batteryPercent.HasValue)
                {
                    string txt = batteryPercent.Value >= 100 ? "100" : batteryPercent.Value.ToString();
                    float fontSize = batteryPercent.Value >= 100 ? 8.5f : 11f;
                    using (var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var textBrush = new SolidBrush(Color.White))
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString(txt, font, textBrush, new RectangleF(0, 0.5f, size, size), sf);
                    }
                }
                else
                {
                    Color podColor = isConnected ? Color.White : Color.FromArgb(190, 200, 210, 220);
                    using (var podBrush = new SolidBrush(podColor))
                    using (var stemPen = new Pen(podColor, 2.5f))
                    {
                        stemPen.StartCap = LineCap.Round;
                        stemPen.EndCap = LineCap.Round;
                        g.FillEllipse(podBrush, 7f, 8f, 6.5f, 6.5f);
                        g.DrawLine(stemPen, 11.2f, 13f, 11.2f, 22.5f);
                        g.FillEllipse(podBrush, 18.5f, 8f, 6.5f, 6.5f);
                        g.DrawLine(stemPen, 20.8f, 13f, 20.8f, 22.5f);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (var temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }
    }
}
