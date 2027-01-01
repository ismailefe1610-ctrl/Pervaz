using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using static Pervaz.Native;

namespace Pervaz
{
    /// <summary>Ekranın dört köşesi: imleç köşede kısa süre bekleyince seçilen komut çalışır.</summary>
    static class Kose
    {
        static readonly DispatcherTimer t; static DateTime bas; static string yer = ""; static bool oldu;
        static Kose() { t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }; t.Tick += (s, e) => { try { Bak(); } catch (Exception ex) { Log.Write("kose: " + ex.Message); } }; }
        static readonly string[] Adlar = { "solUst", "sagUst", "solAlt", "sagAlt" };
        public static string Komut(Ayar a, string k) { return a.Get("koseler." + k, k == "sagAlt" ? "masaustu" : "yok"); }
        public static bool Gerekli(Ayar a) { return a.Get("koseler.on", true) && Adlar.Any(k => Komut(a, k) != "yok"); }
        /// <summary>Kabuk iş parçacığından çağrılır.</summary>
        public static void Ayarla(bool on) { if (on) t.Start(); else t.Stop(); yer = ""; oldu = false; }

        static void Bak()
        {
            POINT p; Ada.Imlec(out p); var ek = System.Windows.Forms.Screen.AllScreens.FirstOrDefault(s => s.Bounds.Contains(p.X, p.Y)); if (ek == null) { yer = ""; return; } var b = ek.Bounds; const int e = 2;
            bool sol = p.X < b.Left + e, sag = p.X >= b.Right - e, ust = p.Y < b.Top + e, alt = p.Y >= b.Bottom - e; var y = ust && sol ? "solUst" : ust && sag ? "sagUst" : alt && sol ? "solAlt" : alt && sag ? "sagAlt" : "";
            if (y != yer) { yer = y; bas = DateTime.UtcNow; oldu = false; } if (y == "" || oldu) return; var k = Komut(Kabuk.A, y); if (k == "yok" || Kabuk.TamEkran.Contains(ek.DeviceName)) return;
            if ((GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0) { bas = DateTime.UtcNow; return; } // pencere sürüklerken çalışmasın
            if ((DateTime.UtcNow - bas).TotalMilliseconds < Kabuk.A.Get("koseler.bekle", 300)) return; oldu = true; if (Ada.DeneAcik) Log.Write("kose " + y + ": " + k); Isik(sol ? b.Left : b.Right, ust ? b.Top : b.Bottom); Calistir(k);
        }

        public static void Calistir(string k)
        {
            switch (k)
            {
                case "masaustu": Masaustu(); break;
                case "kucult": { var h = GetForegroundWindow(); if (h != IntPtr.Zero && !PowerGuard.ShellClasses.Contains(ClassOf(h))) Gorev.ShowWindow(h, 6); break; }
                case "gorunum": Kabuk.WinTus(0x09); break;
                case "baslat": if (!Kabuk.PanelVarsa("baslat")) Kabuk.WinTus(); break;
                case "ses": if (!Kabuk.PanelVarsa("ses")) Kabuk.Ac("ms-settings:sound"); break;
                case "ag": if (!Kabuk.PanelVarsa("ag")) Kabuk.WinTus(0x41); break;
                case "takvim": if (!Kabuk.PanelVarsa("takvim")) Kabuk.WinTus(0x4E); break;
                case "ada": Kabuk.AdaAc(); break;
                case "muzik": if (Kabuk.Medya != null) Kabuk.Medya.Toggle(); break;
                case "sessiz": Sistem.Muted = !Sistem.Muted; break;
                case "kesit": Kabuk.WinTus(0x10, 0x53); break;
                case "gezgin": Kabuk.Ac("explorer.exe"); break;
                case "yonetici": Kabuk.Ac("taskmgr.exe"); break;
                case "kilit": LockWorkStation(); break;
                case "ekran": PostMessage(new IntPtr(0xFFFF), 0x112, new IntPtr(0xF170), new IntPtr(2)); break;
                case "sonraki": Kabuk.Istek("sonraki", null); break;
                case "duraklat": Kabuk.Istek("duraklat", null); break;
                case "pervaz": Kabuk.Istek("ac", "ada"); break;
            }
        }
        /// <summary>Bütün pencereleri alta alır; ikinci çağrıda geri getirir.</summary>
        public static void Masaustu()
        {
            // Windows'un kendi komutu görev çubuğundan geçtiği için, çubuk bizdeyken çalışmıyor.
            var l = new List<IntPtr>(); EnumWindows((h, _) => { int ex = GetWindowLong(h, GWL_EXSTYLE), c; if (!IsWindowVisible(h) || IsIconic(h) || (ex & WS_EX_TOOLWINDOW) != 0 || (ex & WS_EX_NOACTIVATE) != 0 && (ex & 0x40000) == 0 || GetWindowTextLength(h) == 0) return true; if (DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c != 0 || PowerGuard.ShellClasses.Contains(ClassOf(h)) || (GetWindowLong(h, GWL_STYLE) & 0x20000) == 0 || inatci.Contains(h) || Ada.DeneAcik && !Pencereler.Baslik(h).StartsWith("ortu")) return true; l.Add(h); return true; }, IntPtr.Zero); // 0x20000: küçültülebilen pencere
            if (Ada.DeneAcik) Log.Write("alta al: acik=" + l.Count + " inen=" + inenler.Count + " simge=" + inenler.Count(h => IsIconic(h)));
            if (l.Count > 0) { inenler = l; foreach (var h in l) ShowWindowAsync(h, 7); var bak = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; bak.Tick += (s, e) => { bak.Stop(); inatci.RemoveWhere(h => !IsWindow(h)); foreach (var h in l) if (IsWindow(h) && !IsIconic(h)) inatci.Add(h); }; bak.Start(); return; } // yönetici izniyle çalışanlar küçülmeyebilir
            var g = inenler.Where(h => IsWindow(h) && IsIconic(h)).ToList(); inenler = new List<IntPtr>(); for (int i = g.Count - 1; i >= 0; i--) ShowWindowAsync(g[i], 9); if (g.Count > 0) { var son = g[0]; var q = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) }; q.Tick += (s, e) => { q.Stop(); if (!IsIconic(son)) Pencereler.One(son); }; q.Start(); }
        }
        static List<IntPtr> inenler = new List<IntPtr>(); static readonly HashSet<IntPtr> inatci = new HashSet<IntPtr>();
        [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int c);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);

        /// <summary>Komut çalışınca köşede kısa, yumuşak bir ışık belirir; tıklamayı engellemez.</summary>
        static void Isik(int x, int y)
        {
            if (!SystemParameters.ClientAreaAnimation) return; const double R = 110; var c = Kabuk.Renk2; var f = new RadialGradientBrush(U.Al(c, .6), U.Al(c, 0)); f.Freeze(); var sc = new ScaleTransform(.2, .2); var el = new Ellipse { Width = R * 2, Height = R * 2, Fill = f, RenderTransform = sc, RenderTransformOrigin = new Point(.5, .5), IsHitTestVisible = false };
            var w = new Window { Title = "Pervaz kose", WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, ShowActivated = false, Topmost = true, IsHitTestVisible = false, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.Manual, Left = -4000, Top = -4000, Width = R * 2, Height = R * 2, Content = el };
            w.SourceInitialized += (s, e) => { var h = new WindowInteropHelper(w).Handle; SetWindowLong(h, GWL_EXSTYLE, GetWindowLong(h, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT); }; w.Show(); var src = PresentationSource.FromVisual(w); double k = src == null ? 1 : src.CompositionTarget.TransformToDevice.M11; SetWindowPos(new WindowInteropHelper(w).Handle, new IntPtr(-1), x - (int)(R * k), y - (int)(R * k), (int)(R * 2 * k), (int)(R * 2 * k), SWP_NOACTIVATE);
            var ez = new QuinticEase { EasingMode = EasingMode.EaseOut }; var a = new DoubleAnimation(.2, 1, TimeSpan.FromMilliseconds(480)) { EasingFunction = ez }; sc.BeginAnimation(ScaleTransform.ScaleXProperty, a); sc.BeginAnimation(ScaleTransform.ScaleYProperty, a); var o = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(520)) { BeginTime = TimeSpan.FromMilliseconds(60) }; o.Completed += (s, e) => w.Close(); el.BeginAnimation(UIElement.OpacityProperty, o);
        }
        [DllImport("user32.dll")] static extern bool LockWorkStation();
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    }
}
