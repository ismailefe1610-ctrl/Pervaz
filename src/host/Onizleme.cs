using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using static Pervaz.Native;

namespace Pervaz
{
    /// <summary>Görev çubuğunda uygulama üzerine gelince pencerelerin canlı DWM küçük resimlerini yan yana gösterir.</summary>
    class Onizleme : Window
    {
        static Onizleme acik;
        public static bool Acik { get { return acik != null; } }
        public static IntPtr AktifUygIlk { get { return acik == null ? IntPtr.Zero : acik.ilkHwnd; } }

        const double KART_W = 216, KART_H = 152, BASLIK_H = 30, ONIZ_W = 200, ONIZ_H = 112, PAD = 10, GAP = 8;

        readonly StackPanel satir = new StackPanel { Orientation = Orientation.Horizontal };
        readonly List<Kart> kartlar = new List<Kart>();
        readonly List<IntPtr> thumbs = new List<IntPtr>();
        readonly DispatcherTimer kapaT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
        readonly string kenar;
        readonly System.Drawing.Rectangle hedef;
        readonly IntPtr ilkHwnd;
        IntPtr hwnd;
        double dpi = 1;
        bool kapaniyor;

        class Kart
        {
            public IntPtr Target;
            public Border Kutu, Alan;
        }

        public static void Goster(List<IntPtr> pencereler, ImageSource simge, System.Drawing.Rectangle hedef, string kenar, Action kapandi)
        {
            var canli = pencereler.Where(h => IsWindow(h)).Take(6).ToList();
            if (canli.Count == 0) { Kapat(); return; }
            if (acik != null && acik.ilkHwnd == canli[0] && acik.kartlar.Count == canli.Count)
            {
                acik.kapaT.Stop();
                return;
            }
            Kapat();
            var w = new Onizleme(canli, simge, hedef, kenar, kapandi);
            acik = w;
            w.Ac();
        }

        public static void BekleKapat()
        {
            if (acik == null) return;
            acik.kapaT.Stop();
            acik.kapaT.Start();
        }

        public static void IptalKapat()
        {
            if (acik != null) acik.kapaT.Stop();
        }

        public static void Kapat()
        {
            var w = acik;
            if (w != null) w.Kapa();
        }

        readonly Action kapandi;

        Onizleme(List<IntPtr> pencereler, ImageSource simge, System.Drawing.Rectangle hedef, string kenar, Action kapandi)
        {
            this.hedef = hedef;
            this.kenar = kenar;
            this.kapandi = kapandi;
            ilkHwnd = pencereler[0];

            Title = "Pervaz önizleme";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = false;
            Background = U.Firca(U.C(255, 20, 24, 34));
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = Top = -4000;
            UseLayoutRounding = true;
            System.Windows.Documents.TextElement.SetForeground(this, Brushes.White);

            var fg = GetForegroundWindow();
            for (int i = 0; i < pencereler.Count; i++)
            {
                var h = pencereler[i];
                var k = KartKur(h, simge, h == fg, i > 0 ? GAP : 0);
                kartlar.Add(k);
                satir.Children.Add(k.Kutu);
            }

            var dis = new Border
            {
                Padding = new Thickness(PAD),
                Background = U.Firca(U.C(255, 20, 24, 34)),
                BorderThickness = new Thickness(1),
                BorderBrush = U.Firca(U.C(58, 255, 255, 255)),
                Child = satir
            };
            Content = dis;

            kapaT.Tick += (s, e) => { kapaT.Stop(); Kapa(); };
            MouseEnter += (s, e) => kapaT.Stop();
            MouseLeave += (s, e) => { kapaT.Stop(); kapaT.Start(); };
        }

        Kart KartKur(IntPtr target, ImageSource simge, bool aktif, double solPay)
        {
            var normalBg = U.Firca(U.C(255, 28, 33, 46));
            var hoverBg = U.Firca(U.C(255, 38, 45, 62));
            var normalBr = U.Firca(aktif ? U.C(190, 255, 196, 107) : U.C(36, 255, 255, 255));
            var hoverBr = U.Firca(U.C(255, 255, 196, 107));

            string baslik = "";
            try { baslik = Pencereler.Baslik(target); } catch { }
            if (string.IsNullOrWhiteSpace(baslik)) baslik = "Pencere";

            var kapaBtn = new Border
            {
                Width = 22,
                Height = 22,
                CornerRadius = new CornerRadius(6),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = "Pencereyi kapat",
                Child = new TextBlock
                {
                    Text = "✕",
                    FontSize = 11,
                    Foreground = U.Firca(U.C(200, 255, 255, 255)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            kapaBtn.MouseEnter += (s, e) => kapaBtn.Background = U.Firca(U.C(220, 215, 68, 68));
            kapaBtn.MouseLeave += (s, e) => kapaBtn.Background = Brushes.Transparent;

            var ust = new DockPanel { Height = BASLIK_H, Margin = new Thickness(8, 2, 5, 2), LastChildFill = true };
            DockPanel.SetDock(kapaBtn, Dock.Right);
            ust.Children.Add(kapaBtn);
            if (simge != null)
            {
                var im = new Image { Source = simge, Width = 15, Height = 15, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                DockPanel.SetDock(im, Dock.Left);
                ust.Children.Add(im);
            }
            var txt = U.T(baslik, 12, aktif ? FontWeights.SemiBold : FontWeights.Normal, .94);
            txt.VerticalAlignment = VerticalAlignment.Center;
            txt.Margin = new Thickness(0, 0, 6, 0);
            ust.Children.Add(txt);

            var alan = new Border
            {
                Width = ONIZ_W,
                Height = ONIZ_H,
                CornerRadius = new CornerRadius(7),
                Background = U.Firca(U.C(255, 12, 15, 22)),
                BorderThickness = new Thickness(1),
                BorderBrush = U.Firca(U.C(22, 255, 255, 255)),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(7, 0, 7, 7)
            };

            var ic = new StackPanel();
            ic.Children.Add(ust);
            ic.Children.Add(alan);

            var kutu = new Border
            {
                Width = KART_W,
                Height = KART_H,
                Margin = new Thickness(solPay, 0, 0, 0),
                CornerRadius = new CornerRadius(10),
                Background = normalBg,
                BorderThickness = new Thickness(1),
                BorderBrush = normalBr,
                Cursor = Cursors.Hand,
                Child = ic
            };

            kutu.MouseEnter += (s, e) => { kutu.Background = hoverBg; kutu.BorderBrush = hoverBr; };
            kutu.MouseLeave += (s, e) => { kutu.Background = normalBg; kutu.BorderBrush = normalBr; };
            kutu.MouseLeftButtonUp += (s, e) =>
            {
                if (e.Handled) return;
                e.Handled = true;
                Kapa();
                Pencereler.One(target);
            };
            kutu.MouseDown += (s, e) =>
            {
                if (e.ChangedButton == MouseButton.Middle)
                {
                    e.Handled = true;
                    PostMessage(target, 0x10, IntPtr.Zero, IntPtr.Zero);
                    Kapa();
                }
            };
            kapaBtn.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                PostMessage(target, 0x10, IntPtr.Zero, IntPtr.Zero);
                Kapa();
            };

            return new Kart { Target = target, Kutu = kutu, Alan = alan };
        }

        void Ac()
        {
            double w = PAD * 2 + kartlar.Count * KART_W + Math.Max(0, kartlar.Count - 1) * GAP + 2;
            double h = PAD * 2 + KART_H + 2;
            Width = w;
            Height = h;
            Show();
            hwnd = new WindowInteropHelper(this).Handle;
            SetWindowLong(hwnd, GWL_EXSTYLE, GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
            int round = 2;
            DwmSetWindowAttribute(hwnd, 33, ref round, 4);
            int dark = 1;
            DwmSetWindowAttribute(hwnd, 20, ref dark, 4);

            var src = PresentationSource.FromVisual(this);
            if (src != null) dpi = src.CompositionTarget.TransformToDevice.M11;

            var ekran = System.Windows.Forms.Screen.FromRectangle(hedef).Bounds;
            int pw = (int)Math.Ceiling(w * dpi);
            int ph = (int)Math.Ceiling(h * dpi);
            int ara = (int)(10 * dpi);
            int px, py;
            if (kenar == "sol" || kenar == "sag")
            {
                px = kenar == "sol" ? hedef.Right + ara : hedef.Left - ara - pw;
                py = hedef.Y + hedef.Height / 2 - ph / 2;
            }
            else
            {
                px = hedef.X + hedef.Width / 2 - pw / 2;
                py = kenar == "alt" ? hedef.Top - ara - ph : hedef.Bottom + ara;
            }
            px = Math.Max(ekran.Left + ara, Math.Min(ekran.Right - ara - pw, px));
            py = Math.Max(ekran.Top + ara, Math.Min(ekran.Bottom - ara - ph, py));
            SetWindowPos(hwnd, new IntPtr(-1), px, py, pw, ph, SWP_NOACTIVATE);
            UpdateLayout();
            Bagla();
        }

        void Bagla()
        {
            if (hwnd == IntPtr.Zero || kapaniyor) return;
            foreach (var k in kartlar)
            {
                try
                {
                    if (!IsWindow(k.Target)) continue;
                    IntPtr th;
                    if (DwmRegisterThumbnail(hwnd, k.Target, out th) != 0 || th == IntPtr.Zero) continue;
                    thumbs.Add(th);
                    var pt = k.Alan.TranslatePoint(new Point(0, 0), this);
                    int rx = (int)Math.Round(pt.X * dpi) + 1;
                    int ry = (int)Math.Round(pt.Y * dpi) + 1;
                    int rw = Math.Max(16, (int)Math.Round(k.Alan.ActualWidth * dpi) - 2);
                    int rh = Math.Max(16, (int)Math.Round(k.Alan.ActualHeight * dpi) - 2);

                    PSIZE sz;
                    if (DwmQueryThumbnailSourceSize(th, out sz) == 0 && sz.x > 0 && sz.y > 0)
                    {
                        double oran = Math.Min((double)rw / sz.x, (double)rh / sz.y);
                        int dw = Math.Max(16, (int)Math.Round(sz.x * oran));
                        int dh = Math.Max(16, (int)Math.Round(sz.y * oran));
                        rx += (rw - dw) / 2;
                        ry += (rh - dh) / 2;
                        rw = dw;
                        rh = dh;
                    }

                    var props = new DWM_THUMBNAIL_PROPERTIES
                    {
                        dwFlags = 0x1 | 0x4 | 0x8,
                        rcDestination = new RECT { Left = rx, Top = ry, Right = rx + rw, Bottom = ry + rh },
                        opacity = 255,
                        fVisible = true
                    };
                    DwmUpdateThumbnailProperties(th, ref props);
                }
                catch (Exception ex) { Log.Write("onizleme: " + ex.Message); }
            }
        }

        void Kapa()
        {
            if (kapaniyor) return;
            kapaniyor = true;
            kapaT.Stop();
            if (acik == this) acik = null;
            foreach (var th in thumbs)
            {
                try { DwmUnregisterThumbnail(th); } catch { }
            }
            thumbs.Clear();
            hwnd = IntPtr.Zero;
            if (kapandi != null) try { kapandi(); } catch { }
            Close();
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PSIZE { public int x, y; }

        [StructLayout(LayoutKind.Sequential)]
        struct DWM_THUMBNAIL_PROPERTIES
        {
            public int dwFlags;
            public RECT rcDestination;
            public RECT rcSource;
            public byte opacity;
            [MarshalAs(UnmanagedType.Bool)] public bool fVisible;
            [MarshalAs(UnmanagedType.Bool)] public bool fSourceClientAreaOnly;
        }

        [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr thumb);
        [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr thumb);
        [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr thumb, out PSIZE size);
        [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr thumb, ref DWM_THUMBNAIL_PROPERTIES props);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    }
}
