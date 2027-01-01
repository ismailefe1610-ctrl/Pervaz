using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using static Pervaz.Native;

namespace Pervaz
{
    /// <summary>Çubuğun açtığı cam panel: başlat, ağ, ses, takvim, simgeler. Aynı anda yalnızca biri açıktır; dışına tıklanınca kapanır.</summary>
    class Panel : Window
    {
        static Panel acik; public static string AcikAd { get { return acik == null ? "" : acik.ad; } } public static bool Acik { get { return acik != null; } } public static Panel Simdiki { get { return acik; } }
        /// <summary>Denemelerde odağı kullanıcının uygulamasından almamak için.</summary>
        public static bool Sessiz;
        /// <summary>Çubuğun ekrandaki yeri; oraya tıklamak paneli kapatmaz, düğme kendisi karar verir.</summary>
        public static System.Drawing.Rectangle Cubuk;

        readonly string ad, kenar; readonly double gen, enYuk; System.Drawing.Rectangle hedef; readonly Grid kok = new Grid(); readonly CamYuzey cam = new CamYuzey(); readonly Border rim = new Border { BorderThickness = new Thickness(1.1), CornerRadius = new CornerRadius(22), IsHitTestVisible = false };
        FrameworkElement icerik; IntPtr hwnd; double dpi = 1; readonly DispatcherTimer goz = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) }; bool basili = true, kapaniyor; System.Drawing.Rectangle yer; int menu;
        public Action<KeyEventArgs> Tus; public Action Kapaninca;

        /// <summary>Panel kapalıysa açar, aynı panel açıksa kapatır.</summary>
        public static void Degistir(string ad, double gen, double enYuk, System.Drawing.Rectangle hedef, string kenar, Func<Panel, FrameworkElement> kur)
        {
            bool ayni = AcikAd == ad; KapatHepsi(); if (ayni) return; U.Kat = Colors.White; var p = new Panel(ad, gen, enYuk, hedef, kenar); acik = p; try { p.icerik = kur(p); p.Goster(); } catch (Exception ex) { Log.Write("panel " + ad + ": " + ex); p.Kapa(); }
        }
        public static void KapatHepsi() { var p = acik; if (p != null) p.Kapa(); }

        Panel(string ad, double gen, double enYuk, System.Drawing.Rectangle hedef, string kenar)
        {
            this.ad = ad; this.gen = gen; this.enYuk = enYuk; this.hedef = hedef; this.kenar = kenar; Title = "Pervaz " + ad; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -4000; Width = gen; Height = 100; UseLayoutRounding = true;
            System.Windows.Documents.TextElement.SetForeground(kok, Brushes.White); kok.Children.Add(cam.Gorsel); kok.Children.Add(new Border { Background = U.Firca(U.C(156, 13, 16, 25)) }); Content = kok;
            rim.BorderBrush = new LinearGradientBrush(new GradientStopCollection { new GradientStop(U.C(170, 255, 255, 255), 0), new GradientStop(U.C(36, 255, 255, 255), .4), new GradientStop(U.C(30, 255, 255, 255), .7), new GradientStop(U.C(100, 255, 255, 255), 1) }, 62);
            PreviewKeyDown += (s, e) => { if (Tus != null) Tus(e); if (!e.Handled && e.Key == Key.Escape) { e.Handled = true; Kapa(); } }; Deactivated += (s, e) => { if (menu == 0 && !Sessiz) Dispatcher.BeginInvoke(new Action(() => { if (!IsActive && menu == 0) Kapa(); })); }; goz.Tick += (s, e) => Izle();
        }
        void Goster()
        {
            kok.Children.Add(icerik); kok.Children.Add(rim); Show(); hwnd = new WindowInteropHelper(this).Handle; SetWindowLong(hwnd, GWL_EXSTYLE, GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | (Sessiz ? WS_EX_NOACTIVATE : 0)); Kabuk.SetWindowDisplayAffinity(hwnd, Kabuk.A.Get("cam.goruntude", false) ? 0u : 0x11u); SetWindowPos(hwnd, new IntPtr(-1), hedef.X, hedef.Y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE); var src = PresentationSource.FromVisual(this); if (src != null) dpi = src.CompositionTarget.TransformToDevice.M11;
            CamMotoru.Ekle(cam); Boyutla(); cam.Gorunur = true; CamMotoru.Uyandir(); if (!Sessiz) { Pencereler.One(hwnd); Activate(); } goz.Start();
            if (SystemParameters.ClientAreaAnimation) { var tt = new TranslateTransform(); kok.RenderTransform = tt; var ez = new QuinticEase { EasingMode = EasingMode.EaseOut }; var sure = TimeSpan.FromMilliseconds(300); double d = 26; kok.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(170))); tt.BeginAnimation(kenar == "sol" || kenar == "sag" ? TranslateTransform.XProperty : TranslateTransform.YProperty, new DoubleAnimation(kenar == "alt" || kenar == "sag" ? d : -d, 0, sure) { EasingFunction = ez }); }
        }
        /// <summary>İçerik değişince boyu ve yeri yeniden hesaplar.</summary>
        public void Boyutla()
        {
            if (hwnd == IntPtr.Zero || kapaniyor) return; var ekran = System.Windows.Forms.Screen.FromRectangle(hedef).Bounds; double sinir = Math.Min(enYuk, (ekran.Height - 110) / dpi), g = Math.Min(gen, (ekran.Width - 24) / dpi); icerik.InvalidateMeasure(); icerik.Measure(new Size(g, sinir)); double y = Math.Min(sinir, icerik.DesiredSize.Height); Width = g; Height = y; int w = (int)Math.Ceiling(g * dpi), h = (int)Math.Ceiling(y * dpi), ara = (int)(10 * dpi), px, py;
            if (kenar == "sol" || kenar == "sag") { px = kenar == "sol" ? hedef.Right + ara : hedef.Left - ara - w; py = hedef.Y + hedef.Height / 2 - h / 2; } else { px = hedef.X + hedef.Width / 2 - w / 2; py = kenar == "alt" ? hedef.Top - ara - h : hedef.Bottom + ara; }
            px = Math.Max(ekran.Left + ara, Math.Min(ekran.Right - ara - w, px)); py = Math.Max(ekran.Top + ara, Math.Min(ekran.Bottom - ara - h, py)); yer = new System.Drawing.Rectangle(px, py, w, h); SetWindowPos(hwnd, new IntPtr(-1), px, py, w, h, SWP_NOACTIVATE); kok.Clip = new RectangleGeometry(new Rect(0, 0, g, y), 22, 22);
            var m = Kabuk.A.Get("cam.goruntude", false) ? Malzeme.Hepsi["duz"] : Malzeme.Bul(Kabuk.A.Get("cubuk.malzeme", "sivi")); cam.Bicim = new CamBicim { X = px, Y = py, W = w, H = h, R = (int)(22 * dpi), M = m, Tema = Kabuk.Renk1, A = Kabuk.Renk1, B = Kabuk.Renk2 }; CamMotoru.Uyandir();
        }
        void Izle()
        {
            bool b = (GetAsyncKeyState(1) & 0x8000) != 0 || (GetAsyncKeyState(2) & 0x8000) != 0; bool yeni = b && !basili; basili = b; if (!yeni || menu > 0 || Sessiz) return; POINT p; GetCursorPos(out p); if (!yer.Contains(p.X, p.Y) && !Cubuk.Contains(p.X, p.Y)) Kapa();
        }
        public void Kapa()
        {
            if (kapaniyor) return; kapaniyor = true; if (acik == this) acik = null; goz.Stop(); cam.Gorunur = false; CamMotoru.Cikar(cam); if (Kapaninca != null) try { Kapaninca(); } catch (Exception ex) { Log.Write("panel kapanis: " + ex.Message); } hwnd = IntPtr.Zero; IsHitTestVisible = false;
            if (!SystemParameters.ClientAreaAnimation || !IsVisible || Kabuk.Kapaniyor) { Close(); return; } bool bitti = false; Action son = () => { if (!bitti) { bitti = true; Close(); } }; var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(110)); a.Completed += (s, e) => son(); kok.BeginAnimation(OpacityProperty, a);
        }
        public ContextMenu Menu(UIElement h) { var m = new ContextMenu { Style = Pervaz.Cubuk.Menu, PlacementTarget = h, Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint }; menu++; m.Closed += (s, e) => { var q = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) }; q.Tick += (a, b) => { q.Stop(); menu--; basili = true; }; q.Start(); }; return m; }

        // ---------------- Panellerin ortak parçaları ----------------
        const string NS = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";
        static readonly Style Kaydirma = (Style)System.Windows.Markup.XamlReader.Parse("<Style " + NS + " TargetType='ScrollBar'><Setter Property='Width' Value='8'/><Setter Property='MinWidth' Value='8'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Background='#55FFFFFF' Margin='2,0,1,0'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Style>");
        public static ScrollViewer Kaydir(UIElement c, double enYuk = double.PositiveInfinity) { var s = new ScrollViewer { Content = c, MaxHeight = enYuk, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, PanningMode = PanningMode.VerticalOnly }; s.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), Kaydirma); return s; }
        public static TextBlock Altbaslik(string s) { return U.T(s, 12.5, FontWeights.SemiBold, .7); }
        /// <summary>Solda simge, yanında iki satır yazı olan tam genişlikte düğme.</summary>
        public static Dugme Satir(UIElement simge, string ad, string alt, double yuk, UIElement sag = null)
        {
            var o = new DockPanel { Margin = new Thickness(9, 0, 10, 0), LastChildFill = true }; if (simge != null) { var k = new Grid { Width = 28, Margin = new Thickness(0, 0, 11, 0) }; k.Children.Add(simge); DockPanel.SetDock(k, Dock.Left); o.Children.Add(k); } if (sag != null) { DockPanel.SetDock(sag, Dock.Right); o.Children.Add(sag); }
            o.Children.Add(U.Dikey(U.T(ad, 13.5), string.IsNullOrEmpty(alt) ? null : U.T(alt, 11.5, null, .62))); var d = new Dugme(o, 0, yuk, 11, 0, .13); System.Windows.Automation.AutomationProperties.SetName(d, ad); return d;
        }
        public static Dugme Bag(string ad, Action f) { return new Dugme(U.T(ad, 12.5, null, .85).Pay(12, 0, 12), 0, 32, 10, .07, .12).On(f); }
        /// <summary>Açık/kapalı anahtarı olan geniş düğme.</summary>
        public static Dugme Anahtar(string simge, string ad, string alt, bool on, double w, Action f)
        {
            var o = U.Yatay(U.I(simge, 18).Pay(14, 0, 12), U.Dikey(U.T(ad, 13, FontWeights.SemiBold), U.T(alt, 11.5, null, .75))); var d = new Dugme(o, w, 58, 15, on ? .26 : .08, .1).On(f); System.Windows.Automation.AutomationProperties.SetName(d, ad + ", " + alt); return d;
        }
    }

    /// <summary>Simgeleri arayüzü bekletmeden, ayrı bir iş parçacığında yükler.</summary>
    static class SimgeKuyruk
    {
        static readonly Stack<Action> acele = new Stack<Action>(); static readonly Queue<Action> sonra = new Queue<Action>(); static int calisan; // en son istenen, yani ekranda görünen önce yüklenir
        public static void Iste(string yol, int px, Image im)
        {
            var hazir = Simgeler.Hazir(yol, px); if (hazir != null) { im.Source = hazir; return; } var d = im.Dispatcher; Ekle(true, () => { var s = Simgeler.Al(yol, px); if (s != null) d.BeginInvoke(DispatcherPriority.Background, new Action(() => im.Source = s)); });
        }
        /// <summary>Başlat menüsü beklemesin diye simgeleri boş zamanda hazırlar.</summary>
        public static void Isit(IEnumerable<string> yollar) { foreach (var y in yollar) { var q = y; Ekle(false, () => { Simgeler.Al(q, 64); System.Threading.Thread.Sleep(4); }); } }
        static void Ekle(bool on, Action a)
        {
            lock (acele) { if (on) acele.Push(a); else sonra.Enqueue(a); if (calisan >= (on ? 2 : 1)) return; calisan++; } var t = new System.Threading.Thread(() => { while (true) { Action f; bool on1 = false; lock (acele) { if (acele.Count > 0) { f = acele.Pop(); on1 = true; } else if (sonra.Count > 0) f = sonra.Dequeue(); else { calisan--; return; } } System.Threading.Thread.CurrentThread.Priority = on1 ? System.Threading.ThreadPriority.Normal : System.Threading.ThreadPriority.BelowNormal; try { f(); } catch (Exception ex) { Log.Write("simge kuyrugu: " + ex.Message); } } }) { IsBackground = true, Name = "simge", Priority = System.Threading.ThreadPriority.BelowNormal };
            t.SetApartmentState(System.Threading.ApartmentState.STA); t.Start();
        }
        public static Image Resim(string yol, double boy, int px = 64) { var i = new Image { Width = boy, Height = boy, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); Iste(yol, px, i); return i; }
    }
}
