using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static Pervaz.Native;

namespace Pervaz
{
    class PowerState
    {
        public bool Paused; public string Reason = ""; public int Fps; public double Scale;
        public string Key { get { return Paused + "|" + Reason + "|" + Fps + "|" + Scale; } }
    }

    class OpenWindow { public IntPtr Handle; public Rectangle Rect; public bool Zoomed; public string Exe; }

    /// <summary>Ne zaman çizileceğine, ne zaman durulacağına karar verir. Güç tasarrufunun kalbi.</summary>
    static class PowerGuard
    {
        public static bool Locked, DisplayOff, UserPaused;
        /// <summary>Öndeki pencere ekranın büyük kısmını kaplıyor (pencereli oyun gibi): kabuk çizimleri seyrekleşir.</summary>
        public static volatile bool Yogun;
        /// <summary>İşlemci başka işlerle dolu: müzik ışığı durur, duvar ve ses çubukları seyrekleşir. Boşalınca kendiliğinden geri gelir.</summary>
        public static volatile bool Yuk;
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long bos, out long cekirdek, out long kullanici);
        static long yBos, yTop; static DateTime yukAn, sakinAn;
        static void YukOlc()
        {
            if (!Store.Get("power.yuk", true)) { Yuk = false; return; }
            long b, c, k; if (!GetSystemTimes(out b, out c, out k)) return; long top = c + k; if (yTop != 0 && top - yTop < 5000000L * Environment.ProcessorCount) return;
            double dolu = yTop == 0 ? 0 : 1 - (b - yBos) / (double)(top - yTop); yBos = b; yTop = top; var an = DateTime.UtcNow;
            if (dolu < .88) yukAn = an; if (dolu > .75) sakinAn = an;
            if (!Yuk && (an - yukAn).TotalSeconds > 4) { Yuk = true; } else if (Yuk && (an - sakinAn).TotalSeconds > 6) Yuk = false;
        }
        public static List<OpenWindow> Windows = new List<OpenWindow>();
        public static readonly HashSet<string> ShellClasses = new HashSet<string> { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "TopLevelWindowForWinRTExpandablePopup", "NotifyIconOverflowWindow", "ForegroundStaging" };

        public static void Scan(HashSet<IntPtr> own)
        {
            var list = new List<OpenWindow>();
            EnumWindows((h, l) =>
            {
                if (!IsWindowVisible(h) || IsIconic(h) || own.Contains(h)) return true;
                int ex = GetWindowLong(h, GWL_EXSTYLE), cloaked;
                if ((ex & (WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW)) != 0) return true;
                if (DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
                RECT r; if (DwmGetWindowAttribute(h, 9, out r, 16) != 0 && !GetWindowRect(h, out r)) return true;
                var rect = r.ToRectangle(); if (rect.Width < 120 || rect.Height < 60) return true;
                if (ShellClasses.Contains(ClassOf(h))) return true;
                list.Add(new OpenWindow { Handle = h, Rect = rect, Zoomed = IsZoomed(h) });
                return true;
            }, IntPtr.Zero);
            Windows = list; var on = GetForegroundWindow(); bool buyuk = false; foreach (var w in list) if (w.Handle == on) { var b = Screen.FromHandle(on).Bounds; buyuk = (long)w.Rect.Width * w.Rect.Height * 10 >= (long)b.Width * b.Height * 4; break; } Yogun = buyuk; YukOlc();
        }

        static double Coverage(Rectangle area)
        {
            int hit = 0; const int nx = 16, ny = 9;
            for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
            {
                var p = new Point(area.X + (2 * x + 1) * area.Width / (2 * nx), area.Y + (2 * y + 1) * area.Height / (2 * ny));
                foreach (var w in Windows) if (w.Rect.Contains(p)) { hit++; break; }
            }
            return hit / (double)(nx * ny);
        }

        /// <summary>Tam ekran uygulama gerçekten önde mi? Arkada kalmış bir oyun ada ve çubuğu gizlemesin.</summary>
        public static bool FullscreenInFront(Rectangle b)
        {
            foreach (var w in Windows) { var r = Rectangle.Intersect(w.Rect, b); if ((long)r.Width * r.Height * 2 < (long)b.Width * b.Height) continue; return !w.Zoomed && w.Rect.Contains(b); } // liste öndekinden arkaya sıralı
            return false;
        }

        static bool FullscreenOn(Rectangle b) { return Windows.Any(w => !w.Zoomed && w.Rect.Contains(b)) ; }

        static bool AppRulePauses()
        {
            var apps = Store.Raw("power.apps") as IEnumerable; if (apps == null) return false;
            var set = new HashSet<string>(apps.Cast<object>().Select(a => (a as string ?? "").Trim().ToLowerInvariant()).Where(a => a != ""));
            if (set.Count == 0) return false;
            foreach (var w in Windows) { if (w.Exe == null) w.Exe = ExeOf(w.Handle); if (set.Contains(w.Exe)) return true; }
            return false;
        }

        static void Profile(string name, out int fps, out double scale)
        {
            switch (name)
            {
                case "eco": fps = 20; scale = 0.7; break;
                case "quality": fps = 60; scale = 1; break;
                case "custom": fps = Store.Get("power.fps", 30); scale = Store.Get("power.scale", 1.0); break;
                default: fps = 30; scale = 1; break;
            }
            fps = Math.Max(5, Math.Min(240, fps)); scale = Math.Max(0.3, Math.Min(1, scale));
        }

        public static PowerState Decide(Screen s, bool overlay)
        {
            var st = new PowerState(); Profile(Store.Get("power.profile", "balanced"), out st.Fps, out st.Scale);
            SYSTEM_POWER_STATUS ps; GetSystemPowerStatus(out ps);
            bool battery = ps.ACLineStatus == 0, saver = ps.SystemStatusFlag == 1;
            Func<string, PowerState> pause = why => { st.Paused = true; st.Reason = why; return st; };

            if (UserPaused) return pause("Sen duraklattın");
            if (Locked) return pause("Ekran kilitli");
            if (DisplayOff) return pause("Ekran kapalı");
            int idle = Store.Get("power.idleMinutes", 0);
            if (idle > 0 && IdleSeconds() > idle * 60) return pause("Bilgisayar boşta");
            if (AppRulePauses()) return pause("Listedeki bir uygulama açık");

            if (Store.Get("power.onFullscreen", "pause") == "pause")
            {
                if (FullscreenOn(s.Bounds)) return pause("Tam ekran uygulama");
                if (Store.Get("power.gameAllScreens", true) && Screen.AllScreens.Any(x => FullscreenOn(x.Bounds))) return pause("Diğer ekranda tam ekran uygulama");
            }
            var batteryRule = Store.Get("power.onBattery", "eco");
            if (battery && batteryRule == "pause") return pause("Pilde çalışıyor");
            if ((battery || saver) && batteryRule == "eco") { int f; double c; Profile("eco", out f, out c); st.Fps = Math.Min(st.Fps, f); st.Scale = Math.Min(st.Scale, c); st.Reason = "Pil tasarrufu"; }

            if (Yuk && st.Fps > 12) { st.Fps = 12; st.Reason = "İşlemci dolu, kısıldı"; }

            if (!overlay)
            {
                var rule = Store.Get("power.onCovered", "pause");
                if (rule != "none")
                {
                    bool zoomed = Windows.Any(w => w.Zoomed && s.Bounds.Contains(new Point(w.Rect.X + w.Rect.Width / 2, w.Rect.Y + w.Rect.Height / 2)));
                    double kapali = zoomed ? 1 : Coverage(s.WorkingArea);
                    if (kapali > 0.93)
                    {
                        if (rule == "pause") return pause("Masaüstü görünmüyor");
                        st.Fps = Math.Min(st.Fps, 10); st.Reason = "Masaüstü görünmüyor";
                    }
                    else if (kapali > 0.75) { st.Fps = Math.Min(st.Fps, 15); st.Reason = "Masaüstünün çoğu kapalı"; }
                }
            }
            return st;
        }

        public static double IdleSeconds()
        {
            var i = new LASTINPUTINFO { cbSize = 8 };
            return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.dwTime) / 1000.0 : 0;
        }
    }
}
