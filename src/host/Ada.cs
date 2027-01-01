using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using static Pervaz.Native;

namespace Pervaz
{
    /// <summary>Ekranın üstünde duran dinamik ada: saat, müzik, sayaç, hava, dosya rafı, not, duvar kağıtları.</summary>
    class Ada : Window
    {
        public const double GW = 740, GH = 480; const double KH = 34, Kenar = 16;
        readonly Grid kok = new Grid(), govde = new Grid(), kucuk = new Grid { Height = KH, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center }, buyuk = new Grid { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center };
        readonly Rectangle zemin = new Rectangle(); readonly System.Windows.Shapes.Path rim = new System.Windows.Shapes.Path { StrokeThickness = 1, IsHitTestVisible = false }; readonly CamYuzey cam = new CamYuzey(); readonly ScaleTransform olcek = new ScaleTransform(1, 1), kucukS = new ScaleTransform(1, 1), buyukS = new ScaleTransform(1, 1); readonly TranslateTransform kucukT = new TranslateTransform(), buyukT = new TranslateTransform();
        readonly AdaGolge golge = new AdaGolge(); readonly RectangleGeometry klip = new RectangleGeometry(); readonly StreamGeometry centikG = new StreamGeometry(); readonly Grid giden = new Grid { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false }, arkaKat = new Grid { IsHitTestVisible = false }; readonly Rectangle arka = new Rectangle { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, Opacity = 0 };
        string kapakBicim = "kare", hareket = "dogal"; double kapakIsik = .55, golgeGuc = .6, kose = 32; bool kapakArka = true, kapakKucult = true, oncekiBil; int saatBoy;
        double IcR { get { return Math.Max(8, kose - Kenar); } }
        readonly Yay w = new Yay(130), h = new Yay(KH), r = new Yay(17), p = new Yay(0, 210, 27), sak = new Yay(0);
        readonly DispatcherTimer ac = new DispatcherTimer(), kapa = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(420) }, saat = new DispatcherTimer(), canliT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }, bilT = new DispatcherTimer(), notT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        readonly List<Action> canli = new List<Action>();
        IntPtr hwnd; bool acik, cizim, camli, centik, tutulu, kendi, akilli, tikla, bilOnemli, ortulu, beyazMi, ustunde; DateTime kenarBas = DateTime.MinValue, ortAn; int bekleme = 200; double bolX = 200, bolY = 6; readonly DispatcherTimer ortT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) }; TimeSpan sonKare; string sayfa = "ana"; double ust = 8, dpi = 1; int ekX, ekY; Size boyut; UIElement bildirim; Brush yazi; TextBox notKutu;
        // sayaç
        DateTime bitis; TimeSpan kalan = TimeSpan.FromMinutes(5), tam = TimeSpan.FromMinutes(5); bool sayiyor, mola, odak; DateTime krBas; TimeSpan krTop; bool kr, krMod; bool? priz; int sonPil = 101; string sonSaat = "";

        public Ada()
        {
            Title = "Pervaz ada"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -3000; Width = GW; Height = GH;
            UseLayoutRounding = true; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
            var ck = new Canvas { IsHitTestVisible = false }; ck.Children.Add(cam.Gorsel); var kg = new TransformGroup(); kg.Children.Add(kucukS); kg.Children.Add(kucukT); kucuk.RenderTransform = kg; var bg = new TransformGroup(); bg.Children.Add(buyukS); bg.Children.Add(buyukT); buyuk.RenderTransform = bg; var dis = new GeometryGroup { FillRule = FillRule.EvenOdd }; dis.Children.Add(new RectangleGeometry(new Rect(-50, -50, GW + 100, GH + 100))); kucuk.RenderTransformOrigin = buyuk.RenderTransformOrigin = new Point(.5, 0); govde.Children.Add(zemin); govde.Children.Add(ck); arkaKat.Children.Add(arka); govde.Children.Add(arkaKat); govde.Children.Add(kucuk); govde.Children.Add(giden); govde.Children.Add(buyuk); govde.AllowDrop = true; golge.Tag = dis; kok.Children.Add(golge); kok.Children.Add(govde); kok.Children.Add(rim); kok.LayoutTransform = olcek; Content = kok;
            govde.MouseEnter += (s, e) => Geldi(); govde.MouseLeave += (s, e) => { ustunde = false; ac.Stop(); kapa.Stop(); kapa.Start(); }; ortT.Tick += (s, e) => Ortu();
            govde.MouseLeftButtonUp += (s, e) => { if (!acik) Ac(true); }; govde.MouseWheel += Teker;
            govde.DragEnter += (s, e) => { if (!Dosya(e) || tutulu) return; if (sayfa != "raf" || !acik) { sayfa = "raf"; Ac(true); } }; govde.DragOver += (s, e) => { e.Effects = Dosya(e) && !tutulu ? DragDropEffects.Link | DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; kapa.Stop(); }; govde.DragLeave += (s, e) => { kapa.Stop(); kapa.Start(); }; govde.Drop += Birak;
            ac.Tick += (s, e) => { ac.Stop(); if (ustunde) Ac(true); }; kapa.Tick += (s, e) => { kapa.Stop(); if (acik ? Icinde() : (kendi || ortulu) && Yakin(64)) { kapa.Start(); return; } if (!govde.IsMouseOver && !tutulu && !(notKutu != null && notKutu.IsKeyboardFocused && IsActive)) { ustunde = false; if (acik) Ac(false); else Hedef(); } }; Deactivated += (s, e) => { if (acik) { kapa.Stop(); kapa.Start(); } };
            saat.Tick += (s, e) => Saniye(); canliT.Tick += (s, e) => { foreach (var f in canli.ToList()) f(); }; bilT.Tick += (s, e) => { bilT.Stop(); bildirim = null; KucukKur(); Hedef(); }; notT.Tick += (s, e) => { notT.Stop(); NotKaydet(); };
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e); hwnd = new WindowInteropHelper(this).Handle; SetWindowLong(hwnd, GWL_EXSTYLE, GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        }

        // ---------------- Kurulum ve yer ----------------
        public void Kur()
        {
            var a = Kabuk.A; centik = a.Get("ada.bicim", "ada") == "centik"; var tema = a.Get("ada.tema", "siyah"); camli = tema == "cam"; var skl = a.Get("ada.sakla", "akilli"); kendi = skl == "kendi"; akilli = skl == "akilli"; ortT.IsEnabled = true; if (!akilli && !kendi) ortulu = false; var acl = a.Get("ada.acilis", "bekle"); tikla = acl == "tikla"; bekleme = Math.Max(0, Math.Min(1500, a.Get("ada.bekleme", 200))); ac.Interval = TimeSpan.FromMilliseconds(tikla ? 1e8 : Math.Max(15, bekleme)); var aln = a.Get("ada.alan", "normal"); bolX = aln == "dar" ? 130 : aln == "genis" ? 300 : 200; bolY = aln == "dar" ? 2 : aln == "genis" ? 14 : 6;
            olcek.ScaleX = olcek.ScaleY = Math.Max(.8, Math.Min(1.5, a.Get("ada.boyut", 1.0))); ust = centik ? 0 : 8; kapakBicim = a.Get("ada.kapakBicim", "kare"); kapakIsik = Math.Max(0, Math.Min(1, a.Get("ada.kapakIsik", .55))); kapakArka = a.Get("ada.kapakArka", true); kapakKucult = a.Get("ada.kapakKucult", true); hareket = a.Get("ada.hareket", "dogal"); golgeGuc = Math.Max(0, Math.Min(1, a.Get("ada.golge", .6))); kose = Math.Max(18, Math.Min(40, a.Get("ada.kose", 32.0))); bool beyaz = beyazMi = tema == "beyaz"; U.Kat = beyaz ? Colors.Black : Colors.White; yazi = beyaz ? U.Firca(U.C(255, 20, 22, 28)) : Brushes.White;
            System.Windows.Documents.TextElement.SetForeground(kok, yazi); var c = Kabuk.Renk1;
            zemin.Fill = beyaz ? U.Firca(U.C(250, 250, 250, 252)) : tema == "tema" ? new LinearGradientBrush(Color.FromRgb((byte)(c.R * .3), (byte)(c.G * .3), (byte)(c.B * .34)), Color.FromRgb((byte)(c.R * .13), (byte)(c.G * .13), (byte)(c.B * .16)), 90) : (Brush)U.Firca(camli ? U.C(1, 0, 0, 0) : U.C(255, 4, 5, 7));
            rim.Stroke = camli ? new LinearGradientBrush(new GradientStopCollection { new GradientStop(U.C(170, 255, 255, 255), 0), new GradientStop(U.C(40, 255, 255, 255), .45), new GradientStop(U.C(120, 255, 255, 255), 1) }, 65) : beyaz ? (Brush)U.Firca(U.C(30, 0, 0, 0)) : new LinearGradientBrush(U.C(42, 255, 255, 255), U.C(18, 255, 255, 255), 90);
            golge.Clip = null; var dg = (GeometryGroup)golge.Tag; if (dg.Children.Count > 1) dg.Children.RemoveAt(1); if (centik) { dg.Children.Add(centikG); govde.Clip = centikG; rim.Data = centikG; } else { dg.Children.Add(klip); govde.Clip = klip; rim.Data = klip; } golge.Clip = dg;
            cam.Gorsel.Visibility = camli ? Visibility.Visible : Visibility.Collapsed; Kabuk.SetWindowDisplayAffinity(hwnd, camli && !a.Get("cam.goruntude", false) ? 0x11u : 0u); if (camli) CamMotoru.Ekle(cam); else CamMotoru.Cikar(cam);
            if (!Sayfalar().Contains(sayfa)) sayfa = Sayfalar()[0]; raf = null;
            Yerlestir(); KucukKur(); if (acik) BuyukKur(); Hedef(); Gorunurluk(); SaatKur();
        }
        public void Yerlestir()
        {
            var ekran = Kabuk.EkranBul(Kabuk.A.Get("ada.ekran", "")); var b = ekran.Bounds; int pay = Kabuk.UstPay(ekran.DeviceName); if (hwnd == IntPtr.Zero) return;
            SetWindowPos(hwnd, new IntPtr(-1), b.X + 10, b.Y + pay, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE); var src = PresentationSource.FromVisual(this); dpi = src == null ? 1 : src.CompositionTarget.TransformToDevice.M11; Width = GW * olcek.ScaleX; Height = GH * olcek.ScaleY;
            int gw = (int)Math.Round(Width * dpi), gh = (int)Math.Round(Height * dpi); ekX = b.X + (b.Width - gw) / 2; ekY = b.Y + pay; SetWindowPos(hwnd, new IntPtr(-1), ekX, ekY, gw, gh, SWP_NOACTIVATE); Sekil();
        }
        public void Gorunurluk()
        {
            var ekran = Kabuk.EkranBul(Kabuk.A.Get("ada.ekran", "")); bool g = !Kabuk.TamEkran.Contains(ekran.DeviceName); if (g != IsVisible) { if (g) { Show(); Yerlestir(); } else Hide(); } cam.Gorunur = g && camli && !(sak.Hedef < 0 && sak.X <= sak.Hedef + .5);
        }
        public void Kapat() { odak = false; OdakYolla(); NotKaydet(); CamMotoru.Cikar(cam); foreach (var t in new[] { ortT, ac, kapa, saat, canliT, bilT, notT }) t.Stop(); giden.Children.Clear(); buyuk.Children.Clear(); kucuk.Children.Clear(); if (cizim) { CompositionTarget.Rendering -= Kare; cizim = false; } Close(); }

        /// <summary>İmleç adanın durduğu yerin yakınında mı?</summary>
        bool Yakin(int yuk) { POINT p; Imlec(out p); var b = Kabuk.EkranBul(Kabuk.A.Get("ada.ekran", "")).Bounds; return b.Contains(p.X, p.Y) && p.Y < ekY + yuk * dpi && Math.Abs(p.X - (b.X + b.Width / 2)) < 130 * dpi; }
        /// <summary>İmleç açık adanın ya da onunla ekran kenarı arasındaki boşluğun üstünde mi?</summary>
        bool Icinde() { POINT p; Imlec(out p); double k = dpi * olcek.ScaleX, x = ekX + GW * k / 2, en = Math.Max(w.X, w.Hedef) * k / 2, b = Kabuk.EkranBul(Kabuk.A.Get("ada.ekran", "")).Bounds.Y; return p.Y >= b && p.Y <= ekY + (ust + h.Hedef) * k && Math.Abs(p.X - x) <= en; }
        internal static void Imlec(out POINT p) { if (DeneImlec.HasValue) p = DeneImlec.Value; else GetCursorPos(out p); }
        public static POINT? DeneImlec; public string Durum { get { return "acik=" + acik + " ortulu=" + ortulu + " ustunde=" + ustunde + " kayma=" + sak.X.ToString("0") + "/" + sak.Hedef.ToString("0"); } }
        /// <summary>Üstüne bir uygulama gelince saklanır; imleç üst kenarda kısa süre bekleyince görünür, biraz daha bekleyince açılır.</summary>
        void Ortu()
        {
            if (!IsVisible) return; double k = dpi * olcek.ScaleX; if ((kendi || akilli) && (DateTime.UtcNow - ortAn).TotalMilliseconds > 170) { ortAn = DateTime.UtcNow; var b = Kabuk.EkranBul(Kabuk.A.Get("ada.ekran", "")).Bounds; int g = (int)(220 * k); bool o = Pencereler.Orter(new System.Drawing.Rectangle(b.X + (b.Width - g) / 2, ekY, g, (int)(48 * k))); if (o != ortulu) { ortulu = o; if (o && bildirim != null && !bilOnemli) { bilT.Stop(); bildirim = null; KucukKur(); } Hedef(); } }
            POINT p; Imlec(out p); var eb = Kabuk.EkranBul(Kabuk.A.Get("ada.ekran", "")).Bounds; double uzak = Math.Abs(p.X - (eb.X + eb.Width / 2)) / dpi; bool ekranda = eb.Contains(p.X, p.Y), kenarda = !acik && ekranda && p.Y < ekY + bolY * dpi && uzak < bolX; var ara = TimeSpan.FromMilliseconds(ekranda && p.Y < ekY + 140 * dpi && uzak < 420 ? 30 : 160); if (ortT.Interval != ara) ortT.Interval = ara; if (!kenarda) { kenarBas = DateTime.MinValue; return; }
            if (kenarBas == DateTime.MinValue) kenarBas = DateTime.UtcNow; double ms = (DateTime.UtcNow - kenarBas).TotalMilliseconds; if (ms < Math.Min(250, bekleme * .4)) return; if (!ustunde) { ustunde = true; Hedef(); kapa.Stop(); kapa.Start(); }
            if (!tikla && ms >= bekleme && (GetAsyncKeyState(1) & 0x8000) == 0) { kenarBas = DateTime.MinValue; Ac(true); kapa.Stop(); kapa.Start(); } // sürüklenen pencere adayı açmasın
        }
        void SesBoyu() { if (!acik || sayfa != "ses" || buyuk.Children.Count == 0) return; var d = (FrameworkElement)buyuk.Children[0]; buyuk.Height = double.NaN; d.InvalidateMeasure(); d.Measure(new Size(440 + 2 * Kenar, 900)); boyut = new Size(440 + 2 * Kenar, Math.Min(GH - ust - 6, d.DesiredSize.Height)); buyuk.Height = boyut.Height; Hedef(); }

        // ---------------- Biçim ve hareket ----------------
        void Hedef()
        {
            bool gizli = (kendi || ortulu) && !acik && !ustunde && bildirim == null;
            bool sakin = hareket == "sakin", canliH = hareket == "canli"; foreach (var y in new[] { w, h, r }) if (acik) y.Ayarla(sakin ? 170 : canliH ? 300 : 230, sakin ? 26 : canliH ? 22 : 24); else y.Ayarla(sakin ? 210 : canliH ? 330 : 270, sakin ? 29 : canliH ? 28 : 31); if (acik) p.Ayarla(sakin ? 130 : canliH ? 220 : 170, sakin ? 23 : canliH ? 29 : 26); else p.Ayarla(520, 46); if (acik) { w.Hedef = boyut.Width; h.Hedef = boyut.Height; r.Hedef = kose; } else { kucuk.Measure(new Size(700, 60)); w.Hedef = Math.Max(centik ? 170 : 112, Math.Ceiling(kucuk.DesiredSize.Width)); h.Hedef = bildirim != null ? 46 : KH; r.Hedef = centik ? 14 : h.Hedef / 2; }
            p.Hedef = acik ? 1 : 0; sak.Hedef = gizli ? -(h.Hedef + ust + 4) : 0; kucuk.Height = bildirim != null ? 46 : KH; kucuk.Margin = new Thickness(0, ust, 0, 0); giden.Margin = new Thickness(0, ust + Kenar + 44, 0, 0); arka.Margin = new Thickness(0, ust, 0, 0); buyuk.Margin = new Thickness(0, ust, 0, 0); buyuk.IsHitTestVisible = acik; kucuk.IsHitTestVisible = !acik;
            if (!SystemParameters.ClientAreaAnimation) { w.Atla(w.Hedef); h.Atla(h.Hedef); r.Atla(r.Hedef); p.Atla(p.Hedef); sak.Atla(sak.Hedef); Sekil(); return; }
            if (!cizim) { cizim = true; kareN = 0; kareBas = DateTime.UtcNow; sonKare = TimeSpan.Zero; CompositionTarget.Rendering += Kare; }
        }
        void Kare(object s, EventArgs e)
        {
            var t = ((RenderingEventArgs)e).RenderingTime; if (t == sonKare) return; double dt = sonKare == TimeSpan.Zero ? .016 : Math.Min(.04, (t - sonKare).TotalSeconds); sonKare = t;
            bool d = w.Adim(dt) | h.Adim(dt) | r.Adim(dt) | p.Adim(dt) | sak.Adim(dt); kareN++; if (!d) { CompositionTarget.Rendering -= Kare; cizim = false; if (DeneAcik) Log.Write("ada hareketi: " + kareN + " kare, " + (DateTime.UtcNow - kareBas).TotalMilliseconds.ToString("0") + " ms"); } Sekil();
        }
        static double Yumusat(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
        void Sekil()
        {
            double W = Math.Max(40, w.X), H = Math.Max(20, h.X), R = Math.Max(4, Math.Min(r.X, H / 2)), x = (GW - W) / 2, y = ust + sak.X;
            if (!centik) { klip.Rect = new Rect(x, y, W, H); klip.RadiusX = klip.RadiusY = R; }
            else { const double f = 9; using (var c = centikG.Open()) { var sz = new Size(R, R); var fz = new Size(f, f); c.BeginFigure(new Point(x - f, y), true, true); c.LineTo(new Point(x + W + f, y), true, false); c.ArcTo(new Point(x + W, y + f), fz, 0, false, SweepDirection.Counterclockwise, true, false); c.LineTo(new Point(x + W, y + H - R), true, false); c.ArcTo(new Point(x + W - R, y + H), sz, 0, false, SweepDirection.Clockwise, true, false); c.LineTo(new Point(x + R, y + H), true, false); c.ArcTo(new Point(x, y + H - R), sz, 0, false, SweepDirection.Clockwise, true, false); c.LineTo(new Point(x, y + f), true, false); c.ArcTo(new Point(x - f, y), fz, 0, false, SweepDirection.Counterclockwise, true, false); } }
            double k = Math.Max(0, Math.Min(1.05, p.X)), kk = Math.Min(1, k); bool gizlendi = sak.Hedef < 0 && sak.X <= sak.Hedef + .5;
            cam.Gorunur = camli && IsVisible && !gizlendi; golge.Ayarla(gizlendi ? Rect.Empty : new Rect(x, y, W, H), R, 7 + 17 * kk, golgeGuc * (.7 + .3 * kk));
            double yakin = Math.Max(0, Math.Min(1, 1 - (H - kucuk.Height - 6) / 70)), ko = yakin * (1 - Yumusat(k * 2)), bo = Yumusat((k - .22) / .66);
            kucukS.ScaleX = kucukS.ScaleY = 1 + .14 * kk; kucukT.Y = sak.X; buyukS.ScaleX = buyukS.ScaleY = .93 + .07 * k; buyukT.Y = -12 * (1 - k); kucuk.Opacity = ko; buyuk.Opacity = bo; arkaKat.Opacity = bo;
            var kg = ko > .005 && !gizlendi ? Visibility.Visible : Visibility.Hidden; if (kucuk.Visibility != kg) kucuk.Visibility = kg;
            var bg = k > .02 ? Visibility.Visible : Visibility.Hidden; if (buyuk.Visibility != bg) { buyuk.Visibility = bg; arkaKat.Visibility = bg; giden.Visibility = bg; }
            if (!camli) return; double D = dpi * olcek.ScaleX; bool dur = !cizim; double cw = dur ? W : Math.Max(W, w.Hedef) + 4, ch = dur ? H : Math.Max(H, h.Hedef) + 4; int px = (int)Math.Round((GW - cw) / 2 * D), py = (int)Math.Round((ust + (dur ? sak.X : 0)) * D), pw = (int)Math.Round(cw * D), ph = (int)Math.Round(ch * D);
            cam.Bicim = new CamBicim { X = ekX + px, Y = ekY + py, W = pw, H = ph, R = (int)(R * D), Kir = dur, Ust = centik, M = Kabuk.A.Get("cam.goruntude", false) ? Malzeme.Hepsi["duz"] : Malzeme.Bul(Kabuk.A.Get("ada.malzeme", "sivi")), Tema = Kabuk.Renk1, A = Kabuk.Renk1, B = Kabuk.Renk2 };
            Canvas.SetLeft(cam.Gorsel, px / D); Canvas.SetTop(cam.Gorsel, py / D); cam.Gorsel.Width = pw / D; cam.Gorsel.Height = ph / D; CamMotoru.Uyandir();
        }

        public void DeneSayfa(string s) { if (s == "kapa") { Ac(false); return; } sayfa = s; Ac(true); }
        public static readonly bool DeneAcik = Environment.GetEnvironmentVariable("PERVAZ_DATA") != null; int kareN; DateTime kareBas;
        void Geldi() { ustunde = true; kapa.Stop(); if (acik) return; Hedef(); ac.Start(); }
        void Ac(bool v)
        {
            if (v == acik) { if (v) { BuyukKur(); Hedef(); } return; } acik = v; ac.Stop(); if (v) { bildirim = null; bilT.Stop(); BuyukKur(); canliT.Start(); } else { canliT.Stop(); canli.Clear(); giden.Children.Clear(); NotKaydet(); notKutu = null; SetWindowLong(hwnd, GWL_EXSTYLE, GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_NOACTIVATE); KucukKur(); } Hedef();
        }
        DateTime sonTeker;
        void Teker(object s, MouseWheelEventArgs e)
        {
            e.Handled = true; if (!acik) { Ses(e.Delta > 0 ? .02f : -.02f); return; } if (DateTime.UtcNow - sonTeker < TimeSpan.FromMilliseconds(240)) return; sonTeker = DateTime.UtcNow; var l = Sayfalar(); int i = l.IndexOf(sayfa) + (e.Delta < 0 ? 1 : -1); Git(l[(i + l.Count) % l.Count], e.Delta < 0 ? 26 : -26);
        }
        void Ses(float d) { var v = Sistem.Volume; if (v < 0) return; v = Math.Max(0, Math.Min(1, v + d)); Sistem.Volume = v; SesGoster(v); }
        void SesGoster(float v) { var s = new Surgu(yazi == Brushes.White ? Colors.White : Colors.Black) { Width = 150, IsHitTestVisible = false }; s.Deger = v; Goster(U.Yatay(U.I(v <= 0 ? "\uE74F" : "\uE767", 16), s.Pay(12, 0, 12), U.T(Math.Round(v * 100).ToString(), 13, FontWeights.SemiBold)), 1400); }
        List<string> Sayfalar() { var l = Kabuk.A.Liste("ada.sayfalar", "ana,muzik,ses,raf,sayac,takvim,not,duvar").Where(Adlar.ContainsKey).ToList(); if (l.Count == 0) l.Add("ana"); return l; }
        static readonly Dictionary<string, string[]> Adlar = new Dictionary<string, string[]> { { "ana", new[] { "\uE80F", "Özet" } }, { "muzik", new[] { "\uE8D6", "Müzik" } }, { "ses", new[] { "\uE9E9", "Ses karıştırıcı" } }, { "raf", new[] { "\uE8B7", "Dosya rafı" } }, { "sayac", new[] { "\uE916", "Sayaç" } }, { "takvim", new[] { "\uE787", "Takvim" } }, { "not", new[] { "\uE70B", "Not" } }, { "duvar", new[] { "\uE8B9", "Duvar kağıdı" } } };
        void Git(string s, double dx) { if (s == sayfa) return; NotKaydet(); if (dx == 0) { var l = Sayfalar(); dx = l.IndexOf(s) > l.IndexOf(sayfa) ? 26 : -26; } sayfa = s; BuyukKur(dx); Hedef(); }
        AdaKapak Kapak(Track t, double boy, double yaricap, string yuva) { return new AdaKapak(t, boy, yaricap, kapakBicim, yuva == "kucuk" ? kapakIsik * .6 : kapakIsik, kapakKucult, yuva); }
        static TextBlock Rakam(TextBlock t) { System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular); return t; }
        /// <summary>Yeni içerik hafifçe büyüyerek belirir.</summary>
        static void Girsin(FrameworkElement e) { if (!SystemParameters.ClientAreaAnimation) return; var sc = new ScaleTransform(1, 1); e.RenderTransform = sc; e.RenderTransformOrigin = new Point(.5, .5); var ez = new System.Windows.Media.Animation.QuinticEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut }; var an = new System.Windows.Media.Animation.DoubleAnimation(.86, 1, TimeSpan.FromMilliseconds(340)) { EasingFunction = ez }; sc.BeginAnimation(ScaleTransform.ScaleXProperty, an); sc.BeginAnimation(ScaleTransform.ScaleYProperty, an); e.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300)) { FillBehavior = System.Windows.Media.Animation.FillBehavior.Stop }); }

        SesCubugu SesKur(double w, double h, int n) { var t = Kabuk.Parca; bool cal = t != null && t.Playing; return new SesCubugu(w, h, n, Kabuk.A.Get("ada.ritimBicim", "cubuk"), cal ? U.M(t.A) : Kabuk.Renk1, cal ? U.M(t.B) : Kabuk.Renk2); }
        /// <summary>Köşe komutu: adayı açar, açıksa kapatır.</summary>
        public void Goster() { if (!IsVisible) return; if (acik) { ustunde = false; Ac(false); } else { ustunde = true; Ac(true); kapa.Stop(); kapa.Interval = TimeSpan.FromMilliseconds(2600); kapa.Start(); kapa.Tick += Kisalt; } }

        // ---------------- Küçük hâl ----------------
        TextBlock kSaat, kSayac;
        void KucukKur()
        {
            U.Kat = beyazMi ? Colors.Black : Colors.White; kucuk.Children.Clear(); kSaat = kSayac = null; var a = Kabuk.A;
            if (bildirim != null) { var b = (FrameworkElement)bildirim; var bp = b as System.Windows.Controls.Panel; bool kapakli = bp != null && bp.Children.Count > 0 && bp.Children[0] is AdaKapak; b.Margin = new Thickness(kapakli ? 7 : 18, 0, 18, 0); kucuk.Children.Add(b); if (!oncekiBil) Girsin(b); oncekiBil = true; return; }
            var sol = U.Yatay(); var sag = U.Yatay(); var t = Kabuk.Parca; bool cal = t != null && t.Playing && a.Get("ada.muzik", true); bool say = sayiyor || kr, adli = false, ritimli = false;
            if (cal) { sol.Children.Add(Kapak(t, 24, 7, "kucuk")); if (a.Get("ada.sarkiAdi", false)) { var ad = U.T(t.Title, 12.5, FontWeights.SemiBold); ad.MaxWidth = 150; sol.Children.Add(ad.Pay(8)); adli = true; } }
            if (a.Get("ada.saat", true) || !cal && !say && (Kabuk.Hava == null || !a.Get("ada.hava", true))) { kSaat = Rakam(U.T("", 13.5, FontWeights.SemiBold, adli ? .7 : 1)); sol.Children.Add(kSaat.Pay(cal ? 10 : 0)); }
            if (say) { sag.Children.Add(U.I(kr ? "\uE916" : mola ? "\uEC32" : "\uE916", 13, .9).Pay(0, 0, 6)); sag.Children.Add(kSayac = Rakam(U.T("", 13.5, FontWeights.SemiBold))); kSayac.Foreground = U.Firca(Kabuk.Renk2); }
            else if (Kabuk.Hava != null && a.Get("ada.hava", true)) { sag.Children.Add(HavaOzet.Simge(Kabuk.Hava.Kod, Kabuk.Hava.Gunduz, 20)); sag.Children.Add(Rakam(U.T(Kabuk.Hava.T + "°", 13, FontWeights.SemiBold)).Pay(6)); }
            if ((cal || Kabuk.SesVar) && a.Get("ada.ritim", true)) { var e = SesKur(36, 18, 8); ritimli = true; sag.Children.Add(sag.Children.Count > 0 ? e.Pay(12) : e); }
            sonSaat = ""; SaatYaz(); var d = U.Yatay(sol); if (sag.Children.Count > 0) d.Children.Add(sag.Pay(sol.Children.Count > 0 ? 20 : 0)); d.Margin = new Thickness(cal ? 5 : 16, 0, ritimli ? 14 : 16, 0); kucuk.Children.Add(d); if (oncekiBil) Girsin(d); oncekiBil = false;
        }
        void SaatYaz() { var n = DateTime.Now; var s = n.ToString("HH:mm"); if (kSaat != null && s != sonSaat) { kSaat.Text = s; sonSaat = s; } if (kSayac != null) { kSayac.Text = kr ? Sure(krTop + (DateTime.UtcNow - krBas)) : Sure(Kalan()); if (kSayac.Text.Length != saatBoy) { saatBoy = kSayac.Text.Length; if (!acik && kucuk.Children.Count > 0) Hedef(); } } }
        void SaatKur() { saat.Stop(); saat.Interval = sayiyor || kr ? TimeSpan.FromMilliseconds(1005 - DateTime.Now.Millisecond) : TimeSpan.FromMilliseconds(Math.Min(15000, (60 - DateTime.Now.Second) * 1000 + 30)); saat.Start(); }
        void Saniye()
        {
            SaatYaz(); if (sayiyor && Kalan() <= TimeSpan.Zero) Bitti();
            bool prizde; int pil = Sistem.Battery(out prizde); if (pil >= 0) { if (priz.HasValue && priz != prizde) Bildir(prizde ? "\uE83E" : "\uE83F", prizde ? "Şarj oluyor" : "Pilde çalışıyor", "%" + pil); if (!prizde && pil <= 20 && sonPil > 20) Bildir("\uE851", "Pil azaldı", "%" + pil); priz = prizde; sonPil = pil; }
            SaatKur();
        }
        public void SesDurumu() { if (!acik) { KucukKur(); Hedef(); } }
        public void Tazele() { if (!acik) { KucukKur(); Hedef(); } else if (sayfa != "not" && !tutulu) { BuyukKur(); Hedef(); } }
        public void ParcaDegisti(Track eski)
        {
            var t = Kabuk.Parca; bool yeni = t != null && t.Playing && (eski == null || eski.Key != t.Key), kapakGeldi = t != null && eski != null && eski.Key == t.Key && eski.Cover == null && t.Cover != null; bool hal = (eski != null && eski.Playing) != (t != null && t.Playing);
            if (yeni && !acik && Kabuk.A.Get("ada.bildirim", true) && Kabuk.A.Get("ada.muzik", true)) { var ad = U.T(t.Title, 13, FontWeights.SemiBold); var sa = U.T(t.Artist, 11.5, null, .7); ad.MaxWidth = sa.MaxWidth = 220; var e = SesKur(52, 24, 10); Goster(U.Yatay(Kapak(t, 32, 9, "bildirim"), U.Dikey(ad, sa.Text == "" ? null : sa).Pay(11), e.Pay(20)), 3200); return; }
            if (yeni || hal || kapakGeldi || t == null) Tazele();
        }
        void Goster(UIElement icerik, int ms, bool onemli = false) { if (acik || !IsVisible || ortulu && !ustunde && !onemli) return; bilOnemli = onemli; // bir uygulama açıkken yalnızca biten sayaç ve azalan pil görünür
            bildirim = icerik; KucukKur(); Hedef(); bilT.Stop(); bilT.Interval = TimeSpan.FromMilliseconds(ms); bilT.Start(); }
        public void Bildir(string simge, string baslik, string alt) { if (!Kabuk.A.Get("ada.bildirim", true)) return; bool onemli = simge == "\uEA8F" || simge == "\uE851"; var b = U.T(baslik, 13, FontWeights.SemiBold); b.MaxWidth = 260; var s = string.IsNullOrEmpty(alt) ? null : U.T(alt, 13, null, .7).Pay(10); if (s != null) s.MaxWidth = 240; Goster(U.Yatay(U.I(simge, 17).Pay(0, 0, 12), b, s), onemli ? 6000 : 2800, onemli); }

        // ---------------- Açık hâl ----------------
        Grid Baslik(double gen)
        {
            var g = new Grid { Height = 32, Width = gen }; var sol = U.Yatay(); sol.HorizontalAlignment = HorizontalAlignment.Left;
            foreach (var s in Sayfalar()) { var k = s; var d = new Dugme(U.I(Adlar[s][0], 14), 32, 32, 16, 0, .14, Adlar[s][1]).On(() => Git(k, 0)); d.Secili = s == sayfa; sol.Children.Add(d.Pay(0, 0, 3)); }
            var sag = U.Yatay(); sag.HorizontalAlignment = HorizontalAlignment.Right; var ss = Rakam(U.T("", 12.5, FontWeights.SemiBold, .65)); Canli(() => ss.Text = DateTime.Now.ToString("HH:mm")); sag.Children.Add(ss.Pay(0, 0, 8)); sag.Children.Add(new Dugme(U.I("\uE713", 14), 32, 32, 16, 0, .14, "Ada ayarları").On(() => { Kabuk.Istek("ac", "ada"); Ac(false); })); g.Children.Add(sol); g.Children.Add(sag); return g;
        }
        void Canli(Action f) { canli.Add(f); f(); }
        void BuyukKur(double dx = 0)
        {
            U.Kat = beyazMi ? Colors.Black : Colors.White; canli.Clear(); notKutu = null; if (dx != 0) Ugurla(); buyuk.Children.Clear(); FrameworkElement s; double gen;
            switch (sayfa) { case "muzik": gen = 440; s = Muzik(gen); if (Kabuk.A.Get("ada.ritim", true)) { var mk = new StackPanel(); mk.Children.Add(s); mk.Children.Add(SesKur(gen, 36, 48).Pay(0, 12, 0, 0)); s = mk; } break; case "raf": gen = 440; s = Raf(gen); break; case "ses": gen = 440; s = SesUstu(gen, Karistirici.Kur(gen, Kabuk.Renk2, false, () => { if (acik && sayfa == "ses" && buyuk.IsLoaded) Dispatcher.BeginInvoke(new Action(SesBoyu)); })); break; case "sayac": gen = 440; s = Sayac(gen); break; case "takvim": gen = 440; s = Takvim(gen); break; case "not": gen = 440; s = Not(gen); break; case "duvar": gen = 520; s = DuvarSayfasi(gen); break; default: gen = 500; s = Ozet(gen); break; }
            s.Width = gen; s.VerticalAlignment = VerticalAlignment.Top; s.Measure(new Size(gen, 400)); var b = Baslik(gen); b.Margin = new Thickness(0, 0, 0, 12); var d = new StackPanel { Margin = new Thickness(Kenar) }; d.Children.Add(b); d.Children.Add(s); buyuk.Children.Add(d); boyut = new Size(gen + 2 * Kenar, Math.Min(GH - ust - 6, Kenar + 32 + 12 + s.DesiredSize.Height + Kenar)); buyuk.Width = boyut.Width; buyuk.Height = boyut.Height; if (dx != 0) U.Belir(s, 0, dx); ArkaKur();
        }
        /// <summary>Sayfa değişirken eski sayfa bir anda kaybolmaz, kısa sürede solar.</summary>
        void Ugurla()
        {
            giden.Children.Clear(); if (!acik || !SystemParameters.ClientAreaAnimation || buyuk.Children.Count == 0 || p.X < .9) return; var d = buyuk.Children[0] as StackPanel; if (d == null || d.Children.Count < 2) return; var s = (FrameworkElement)d.Children[1]; d.Children.RemoveAt(1); s.RenderTransform = null; giden.Children.Add(s);
            var an = new System.Windows.Media.Animation.DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(130)); an.Completed += (q, e) => giden.Children.Remove(s); s.BeginAnimation(OpacityProperty, an);
        }
        void ArkaKur()
        {
            var t = Kabuk.Parca; var f = kapakArka && sayfa == "muzik" && t != null ? AdaKapak.Bulanik(t.Cover, beyazMi) : null; double hedef = f == null ? 0 : camli ? .6 : 1; if (f != null) { arka.Fill = f; arka.Width = boyut.Width + 60; arka.Height = boyut.Height + 40; }
            if (SystemParameters.ClientAreaAnimation) arka.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(hedef, TimeSpan.FromMilliseconds(380))); else { arka.BeginAnimation(OpacityProperty, null); arka.Opacity = hedef; }
        }
        FrameworkElement SesUstu(double gen, FrameworkElement k) { if (!Kabuk.A.Get("ada.ritim", true)) return k; var o = new StackPanel(); o.Children.Add(SesKur(gen, 40, 48).Pay(0, 2, 0, 8)); o.Children.Add(k); return o; }
        Border Kart(UIElement c, double gen, double yuk) { return new Border { Width = gen, Height = yuk, CornerRadius = new CornerRadius(IcR), Background = U.Zemin(.08), Padding = new Thickness(12, 8, 12, 8), Child = c, HorizontalAlignment = HorizontalAlignment.Left }; }
        static string Sure(TimeSpan t) { if (t < TimeSpan.Zero) t = TimeSpan.Zero; t = TimeSpan.FromSeconds(Math.Ceiling(t.TotalSeconds - .02)); return t.TotalHours >= 1 ? ((int)t.TotalHours) + t.ToString("\\:mm\\:ss") : t.ToString("mm\\:ss"); }
        static string Dk(double s) { var t = TimeSpan.FromSeconds(Math.Max(0, s)); return t.TotalHours >= 1 ? t.ToString("h\\:mm\\:ss") : t.ToString("m\\:ss"); }

        // -- Özet
        FrameworkElement Ozet(double gen)
        {
            var g = new WrapPanel(); const double ara = 8; double kw = (gen - ara - .5) / 2; var l = Kabuk.A.Liste("ada.kartlar", "muzik,hava,sayac,raf").Take(6).ToList(); int i = 0;
            foreach (var k in l)
            {
                FrameworkElement c = null; bool son = i == l.Count - 1 && i % 2 == 0; double gn = son ? gen : kw;
                switch (k)
                {
                    case "muzik": c = MuzikKarti(gn); break;
                    case "hava": { var hv = Kabuk.Hava; if (hv == null) { var d = U.Dikey(U.T("Hava durumu", 13, FontWeights.SemiBold), U.T("Ayarlardan şehrini seç", 12, null, .65)); c = d; break; } var de = Rakam(U.T(hv.T + "°", 30, FontWeights.Light, 1, true)); c = U.Yatay(HavaOzet.Simge(hv.Kod, hv.Gunduz, 44), de.Pay(10, 0, 12), U.Dikey(U.T(hv.Sehir, 13, FontWeights.SemiBold), U.T(hv.Ne, 12, null, .75), U.T(hv.Alt + "° / " + hv.Ust + "°", 11.5, null, .6))); break; }
                    case "sayac": { var t = Rakam(U.T("", 25, FontWeights.SemiBold, 1, true)); var bi = U.I("", 15); Canli(() => { t.Text = Sure(Kalan()); bi.Text = sayiyor ? "\uE769" : "\uE768"; }); var o = new DockPanel(); var bt = new Dugme(bi, 36, 36, 18, .16, .16, "Başlat ya da duraklat").On(() => { Baslat(!sayiyor); }); var ar = new Dugme(U.T("+5 dk", 12, FontWeights.SemiBold).Ortala(), 50, 30, 15, .08, .14).On(() => { Ekle(5); }); DockPanel.SetDock(bt, Dock.Right); DockPanel.SetDock(ar, Dock.Right); o.Children.Add(bt); o.Children.Add(ar.Pay(0, 0, 8)); o.Children.Add(U.Dikey(t, U.T(mola ? "Mola" : odak ? "Odaklanma" : "Sayaç", 11.5, null, .65))); c = o; break; }
                    case "raf": { var o = U.Yatay(); var d = RafListe().Take(5).ToList(); foreach (var f in d) o.Children.Add(RafOge(f, 34, false)); if (d.Count == 0) { o.Children.Add(U.I("\uE8B7", 20, .7).Pay(2, 0, 11)); o.Children.Add(U.Dikey(U.T("Dosya rafı", 13, FontWeights.SemiBold), U.T("Dosyayı buraya sürükle", 12, null, .65))); } c = o; break; }
                    case "takvim": { var n = DateTime.Now; var tr = new System.Globalization.CultureInfo("tr-TR"); var kl = new DateTime(n.Year + 1, 1, 1) - n; c = U.Yatay(U.T(n.Day.ToString(), 36, FontWeights.Light, 1, true).Pay(0, 0, 13), U.Dikey(U.T(n.ToString("dddd", tr), 13, FontWeights.SemiBold), U.T(n.ToString("MMMM yyyy", tr), 12, null, .75), n.Month == 12 ? U.T("Yeni yıla " + (kl.TotalDays >= 1 ? (int)kl.TotalDays + " gün" : kl.TotalHours >= 1 ? (int)kl.TotalHours + " saat " + kl.Minutes + " dk" : kl.Minutes + " dk"), 11.5, null, .75) : null)); break; }
                    case "sistem": c = SistemKarti(gn - 24); break;
                }
                if (c == null) continue; var kt = Kart(c, gn, 76); kt.Margin = new Thickness(0, 0, i % 2 == 0 && !son ? ara : 0, ara); g.Children.Add(kt); i++;
            }
            g.Margin = new Thickness(0, 0, 0, -ara); return g;
        }
        FrameworkElement SistemKarti(double gen)
        {
            var o = U.Dikey(); Action<string, Func<double>, Func<string>> satir = (ad, f, y) => { var d = new DockPanel { Margin = new Thickness(0, 1, 0, 1) }; var et = U.T(ad, 11.5, null, .75); et.Width = 52; var de = U.T("", 11.5, FontWeights.SemiBold); de.Width = 62; de.TextAlignment = TextAlignment.Right; var iz = new Border { Height = 5, CornerRadius = new CornerRadius(3), Background = U.Zemin(.18), VerticalAlignment = VerticalAlignment.Center }; var dl = new Border { Height = 5, CornerRadius = new CornerRadius(3), Background = U.Firca(Kabuk.Renk1), HorizontalAlignment = HorizontalAlignment.Left }; iz.Child = dl; double bw = gen - 116; DockPanel.SetDock(et, Dock.Left); DockPanel.SetDock(de, Dock.Right); d.Children.Add(et); d.Children.Add(de); d.Children.Add(iz); o.Children.Add(d); int n = 0; Canli(() => { if (n++ % 2 != 0) return; dl.Width = Math.Max(3, bw * f()); de.Text = y(); }); };
            double u, t; satir("İşlemci", Sistem.Cpu, () => "%" + Math.Round(Sistem.Cpu() * 100)); satir("Bellek", () => Sistem.Ram(out u, out t), () => { Sistem.Ram(out u, out t); return u.ToString("0.0") + " GB"; }); bool pr; int pil = Sistem.Battery(out pr); if (pil >= 0) satir("Pil", () => Sistem.Battery(out pr) / 100.0, () => "%" + Sistem.Battery(out pr)); else satir("Disk", Sistem.Disk, () => "%" + Math.Round(Sistem.Disk() * 100)); return o;
        }

        // -- Müzik
        FrameworkElement MuzikKarti(double gen)
        {
            var t = Kabuk.Parca; if (t == null) return U.Yatay(U.I("\uE8D6", 20, .7).Pay(2, 0, 11), U.Dikey(U.T("Müzik", 13, FontWeights.SemiBold), U.T("Bir şarkı başlat", 12, null, .65)));
            var o = new DockPanel(); var k = Kapak(t, 52, 10, "kart"); k.Cursor = Cursors.Hand; k.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (Sayfalar().Contains("muzik")) Git("muzik", 20); }; DockPanel.SetDock(k, Dock.Left); var bt = U.Yatay(new Dugme(U.I(t.Playing ? "\uE769" : "\uE768", 14), 32, 32, 16, .16, .16, "Oynat ya da duraklat").On(Kabuk.Medya.Toggle), new Dugme(U.I("\uE893", 13), 30, 30, 15, 0, .16, "Sonraki şarkı").On(Kabuk.Medya.Next).Pay(3)); DockPanel.SetDock(bt, Dock.Right); o.Children.Add(k); o.Children.Add(bt); o.Children.Add(U.Dikey(U.T(t.Title, 13, FontWeights.SemiBold), U.T(t.Artist, 12, null, .7)).Pay(11, 0, 8)); return o;
        }
        FrameworkElement Muzik(double gen)
        {
            var t = Kabuk.Parca; if (t == null) return Kart(U.Yatay(Kapak(null, 64, 12, "sayfa"), U.Dikey(U.T("Şu an çalan bir şey yok", 15, FontWeights.SemiBold), U.T("Spotify, YouTube ya da başka bir oynatıcıyı aç.", 12.5, null, .7)).Pay(14)), gen, 96);
            var c = U.M(t.A); var ust = new DockPanel(); var kap = Kapak(t, 128, 16, "sayfa"); DockPanel.SetDock(kap, Dock.Left); ust.Children.Add(kap);
            var ad = U.T(t.Title, 19, FontWeights.SemiBold, 1, true); ad.TextWrapping = TextWrapping.Wrap; ad.LineHeight = 24; ad.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; ad.MaxHeight = 48; ad.ToolTip = t.Title;
            var sg = U.Dikey(ad); if (t.Artist != "") sg.Children.Add(U.T(t.Artist, 13.5, null, .75).Pay(0, 4)); if (t.App != "") sg.Children.Add(U.T(t.App, 11.5, null, .5).Pay(0, 2));
            if (t.Len > 1)
            {
                var s = new Surgu(c); s.IsEnabled = t.CanSeek; var a1 = Rakam(U.T(Dk(t.Now), 11.5, null, .65)); var a2 = Rakam(U.T(Dk(t.Len), 11.5, null, .65)); a1.HorizontalAlignment = HorizontalAlignment.Left; a2.HorizontalAlignment = HorizontalAlignment.Right; DateTime bekle = DateTime.MinValue; s.Degisti += (v, son) => { a1.Text = Dk(v * t.Len); if (son) { Kabuk.Medya.Seek(v * t.Len); bekle = DateTime.UtcNow.AddSeconds(1.5); } }; Canli(() => { var q = Kabuk.Parca; if (q == null || q.Key != t.Key || DateTime.UtcNow < bekle) return; s.Deger = q.Now / t.Len; a1.Text = Dk(q.Now); });
                var zaman = new Grid(); zaman.Children.Add(a1); zaman.Children.Add(a2); sg.Children.Add(s.Pay(0, 10)); sg.Children.Add(zaman);
            }
            ust.Children.Add(sg.Pay(Kenar));
            var d = new StackPanel(); d.Children.Add(ust);
            var tus = U.Yatay(new Dugme(U.I("\uE892", 16), 40, 40, 20, 0, .14, "Önceki şarkı").On(Kabuk.Medya.Prev), new Dugme(U.I(t.Playing ? "\uE769" : "\uE768", 20), 48, 48, 24, .16, .14, "Oynat ya da duraklat").On(Kabuk.Medya.Toggle).Pay(16, 0, 16), new Dugme(U.I("\uE893", 16), 40, 40, 20, 0, .14, "Sonraki şarkı").On(Kabuk.Medya.Next)); tus.HorizontalAlignment = HorizontalAlignment.Center; d.Children.Add(tus.Pay(0, 12));
            var v0 = Sistem.Volume; if (v0 >= 0) { var vs = new Surgu(Colors.White == U.Kat ? U.C(210, 255, 255, 255) : U.C(210, 30, 30, 34)); vs.Deger = v0; vs.Degisti += (v, son) => Sistem.Volume = (float)v; Canli(() => vs.Deger = Sistem.Volume); var si = U.I("\uE993", 14, .6); si.Width = 28; si.TextAlignment = TextAlignment.Left; var bo = U.I("\uE995", 14, .6); bo.Width = 28; bo.TextAlignment = TextAlignment.Right; d.Children.Add(Satir(si, vs, bo).Pay(0, 8)); }
            return d;
        }
        static DockPanel Satir(FrameworkElement a, FrameworkElement b, FrameworkElement c) { var d = new DockPanel(); DockPanel.SetDock(a, Dock.Left); DockPanel.SetDock(c, Dock.Right); d.Children.Add(a); d.Children.Add(c); d.Children.Add(b); return d; }

        // -- Dosya rafı
        List<string> raf; List<string> RafListe() { if (raf == null) raf = Kabuk.A.Liste("ada.raf", "").Where(x => x != "").ToList(); return raf; }
        void RafKaydet() { Kabuk.Istek("ayar:ada.raf", raf.ToArray()); }
        static bool Dosya(DragEventArgs e) { return e.Data.GetDataPresent(DataFormats.FileDrop); }
        void Birak(object s, DragEventArgs e)
        {
            e.Handled = true; if (tutulu || !Dosya(e)) return; var l = RafListe(); int n = 0; foreach (var f in (string[])e.Data.GetData(DataFormats.FileDrop)) if (l.Count < 40 && !l.Contains(f, StringComparer.OrdinalIgnoreCase)) { l.Insert(0, f); n++; } if (n > 0) RafKaydet(); sayfa = Sayfalar().Contains("raf") ? "raf" : sayfa; BuyukKur(); Hedef(); kapa.Stop(); kapa.Interval = TimeSpan.FromMilliseconds(1600); kapa.Start(); kapa.Tick += Kisalt;
        }
        void Kisalt(object s, EventArgs e) { kapa.Tick -= Kisalt; kapa.Interval = TimeSpan.FromMilliseconds(420); }
        FrameworkElement RafOge(string f, double boy, bool ad)
        {
            bool var = File.Exists(f) || Directory.Exists(f); var im = new Image { Source = var ? Simgeler.Al(f) : null, Width = boy, Height = boy }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); var isim = System.IO.Path.GetFileNameWithoutExtension(f); if (isim == "") isim = f; FrameworkElement ic = im;
            if (ad) { var t = U.T(isim, 11.5, null, var ? 1 : .5); t.TextAlignment = TextAlignment.Center; t.Width = 74; ic = U.Dikey(var ? (UIElement)im : U.I("\uE783", 24, .6), t.Pay(0, 5)); }
            var d = new Dugme(ic, ad ? 84 : boy + 8, ad ? 78 : boy + 8, 12, 0, .13); d.ToolTip = U.T(var ? f + "\nÇift tıkla: aç. Sürükle: başka yere bırak." : "Dosya yerinde yok: " + f, 12); Point bas = new Point(); bool hazir = false;
            d.PreviewMouseLeftButtonDown += (s, e) => { bas = e.GetPosition(this); hazir = true; if (e.ClickCount == 2 && var) { hazir = false; Kabuk.Ac(f); Ac(false); } };
            d.PreviewMouseMove += (s, e) => { if (!hazir || !var || e.LeftButton != MouseButtonState.Pressed || (e.GetPosition(this) - bas).Length < 5) return; hazir = false; tutulu = true; try { DragDrop.DoDragDrop(d, new DataObject(DataFormats.FileDrop, new[] { f }), DragDropEffects.Copy | DragDropEffects.Link | DragDropEffects.Move); } finally { tutulu = false; } if (!File.Exists(f) && !Directory.Exists(f)) { raf.Remove(f); RafKaydet(); } BuyukKur(); kapa.Stop(); kapa.Start(); };
            if (!ad) return d; var g = new Grid { Width = 84, Height = 80 }; g.Children.Add(d); var x = new Dugme(U.I("\uE8BB", 8), 20, 20, 10, .35, .3, "Raftan çıkar") { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Hidden }.On(() => { raf.Remove(f); RafKaydet(); BuyukKur(); Hedef(); }); g.Children.Add(x); g.MouseEnter += (s, e) => x.Visibility = Visibility.Visible; g.MouseLeave += (s, e) => x.Visibility = Visibility.Hidden; return g;
        }
        FrameworkElement Raf(double gen)
        {
            var l = RafListe(); if (l.Count == 0) { var b = new Grid { Height = 118 }; b.Children.Add(new Rectangle { RadiusX = IcR, RadiusY = IcR, Stroke = U.Zemin(.35), StrokeThickness = 1.5, StrokeDashArray = new DoubleCollection { 5, 4 }, Fill = U.Zemin(.05) }); var y = U.Dikey(U.I("\uE8B7", 24, .8), U.T("Dosyaları buraya sürükle", 14, FontWeights.SemiBold).Pay(0, 8), U.T("Sonra çift tıklayıp aç ya da başka bir yere sürükle.", 12, null, .65).Pay(0, 3)); y.HorizontalAlignment = HorizontalAlignment.Center; foreach (FrameworkElement q in y.Children) q.HorizontalAlignment = HorizontalAlignment.Center; b.Children.Add(y); return b; }
            var w = new WrapPanel(); foreach (var f in l) w.Children.Add(RafOge(f, 40, true).Pay(0, 0, 4, 4)); var sv = new ScrollViewer { MaxHeight = 250, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Content = w }; if (l.Count > 15) sv.PreviewMouseWheel += (s, e) => { sv.ScrollToVerticalOffset(sv.VerticalOffset - e.Delta * .6); e.Handled = true; };
            var alt = new DockPanel(); var sil = new Dugme(U.T("Rafı boşalt", 12).Ortala(), 88, 28, 14, .09, .14).On(() => { raf.Clear(); RafKaydet(); BuyukKur(); Hedef(); }); DockPanel.SetDock(sil, Dock.Right); alt.Children.Add(sil); alt.Children.Add(U.T(l.Count + " öğe. Dosyaların yeri değişmez, rafta yalnızca kısayolu durur.", 11.5, null, .6)); var d = new StackPanel(); d.Children.Add(sv); d.Children.Add(alt.Pay(0, 6)); return d;
        }

        // -- Sayaç
        TimeSpan Kalan() { return sayiyor ? bitis - DateTime.UtcNow : kalan; }
        void Baslat(bool v) { if (v == sayiyor) return; if (v) { if (kalan <= TimeSpan.Zero) kalan = tam; bitis = DateTime.UtcNow + kalan; } else kalan = bitis - DateTime.UtcNow; sayiyor = v; OdakYolla(); SaatKur(); foreach (var f in canli.ToList()) f(); }
        void Ayarla(double dk, bool od = false) { odak = od; mola = false; sayiyor = false; tam = kalan = TimeSpan.FromMinutes(dk); OdakYolla(); }
        bool odakHal; /// <summary>Odak süresince sahne bulanıklaşıp durur; mola gelince geri açılır.</summary>
        void OdakYolla() { bool v = odak && sayiyor && !mola && Kabuk.A.Get("ada.odakSahne", true); if (v == odakHal) return; odakHal = v; Kabuk.Istek("odak", v); }
        void Ekle(double dk) { if (sayiyor) bitis = bitis.AddMinutes(dk); else kalan += TimeSpan.FromMinutes(dk); if (kalan < TimeSpan.Zero) kalan = TimeSpan.Zero; if (kalan > TimeSpan.FromHours(23)) kalan = TimeSpan.FromHours(23); tam = Kalan() > tam ? Kalan() : tam; foreach (var f in canli.ToList()) f(); }
        void Bitti()
        {
            sayiyor = false; kalan = tam; System.Media.SystemSounds.Exclamation.Play(); Kabuk.Istek("action", "burst"); var m = mola ? "Mola bitti" : odak ? "Mola zamanı" : "Süre doldu"; var al = mola ? "Yeniden odaklan" : odak ? "5 dakika dinlen" : Sure(tam);
            if (odak) { mola = !mola; tam = kalan = TimeSpan.FromMinutes(mola ? 5 : 25); Baslat(true); } OdakYolla(); Bildir("\uEA8F", m, al); if (acik) { BuyukKur(); Hedef(); }
        }
        FrameworkElement Sayac(double gen)
        {
            var d = new StackPanel(); var mod = U.Yatay(); foreach (var q in new[] { false, true }) { var b = new Dugme(U.T(q ? "Kronometre" : "Geri sayım", 12.5, FontWeights.SemiBold).Ortala(), 100, 28, 14, 0, .1).On(() => { krMod = q; BuyukKur(); Hedef(); }); b.Secili = krMod == q; mod.Children.Add(b.Pay(0, 0, 4)); } d.Children.Add(mod);
            var t = Rakam(U.T("", 52, FontWeights.Light, 1, true)); t.HorizontalAlignment = HorizontalAlignment.Center; var bi = U.I("", 19);
            if (krMod)
            {
                Canli(() => { t.Text = Sure(krTop + (kr ? DateTime.UtcNow - krBas : TimeSpan.Zero)); bi.Text = kr ? "\uE769" : "\uE768"; }); var s = U.Yatay(new Dugme(U.I("\uE72C", 15), 40, 40, 20, .09, .14, "Sıfırla").On(() => { krTop = TimeSpan.Zero; krBas = DateTime.UtcNow; foreach (var f in canli.ToList()) f(); }), new Dugme(bi, 52, 52, 26, .2, .16, "Başlat ya da durdur").On(() => { if (kr) krTop += DateTime.UtcNow - krBas; else krBas = DateTime.UtcNow; kr = !kr; SaatKur(); foreach (var f in canli.ToList()) f(); }).Pay(10, 0, 50)); s.HorizontalAlignment = HorizontalAlignment.Center; d.Children.Add(t.Pay(0, 2)); d.Children.Add(s.Pay(0, 6)); return d;
            }
            var iz = new Border { Height = 5, CornerRadius = new CornerRadius(3), Background = U.Zemin(.16) }; var dl = new Border { Height = 5, CornerRadius = new CornerRadius(3), Background = U.Firca(Kabuk.Renk2), HorizontalAlignment = HorizontalAlignment.Left }; iz.Child = dl;
            Canli(() => { t.Text = Sure(Kalan()); bi.Text = sayiyor ? "\uE769" : "\uE768"; dl.Width = Math.Max(0, gen * Math.Max(0, Math.Min(1, Kalan().TotalSeconds / Math.Max(1, tam.TotalSeconds)))); });
            var ort = U.Yatay(new Dugme(U.T("−1", 14, FontWeights.SemiBold).Ortala(), 40, 40, 20, .09, .14, "Bir dakika azalt").On(() => Ekle(-1)), new Dugme(bi, 52, 52, 26, .2, .16, "Başlat ya da duraklat").On(() => Baslat(!sayiyor)).Pay(10, 0, 10), new Dugme(U.T("+1", 14, FontWeights.SemiBold).Ortala(), 40, 40, 20, .09, .14, "Bir dakika ekle").On(() => Ekle(1))); ort.HorizontalAlignment = HorizontalAlignment.Center;
            var on = U.Yatay(); foreach (var m in new[] { 1, 5, 10, 15, 30, 60 }) { int k = m; on.Children.Add(new Dugme(U.T(m + " dk", 12.5).Ortala(), 50, 30, 15, .09, .14).On(() => { Ayarla(k); BuyukKur(); }).Pay(0, 0, 5)); } on.Children.Add(new Dugme(U.T("Odak 25 + 5", 12.5, FontWeights.SemiBold).Ortala(), 104, 30, 15, odak ? .24 : .09, .14, "25 dakika çalış, 5 dakika mola ver; kendi kendine döner").On(() => { Ayarla(25, true); Baslat(true); BuyukKur(); })); on.HorizontalAlignment = HorizontalAlignment.Center;
            d.Children.Add(t.Pay(0, 2)); if (odak) { var od = U.T(mola ? "Mola" : "Odaklanma", 12.5, null, .7); od.HorizontalAlignment = HorizontalAlignment.Center; d.Children.Add(od); } d.Children.Add(iz.Pay(0, 6, 0, 12)); d.Children.Add(ort); d.Children.Add(on.Pay(0, 14)); return d;
        }

        // -- Takvim
        DateTime ay = DateTime.Today;
        FrameworkElement Takvim(double gen)
        {
            var tr = new System.Globalization.CultureInfo("tr-TR"); var o = new DockPanel(); var n = DateTime.Now; var sol = new StackPanel { Width = 150, VerticalAlignment = VerticalAlignment.Center }; sol.Children.Add(U.T(n.ToString("dddd", tr), 15, FontWeights.SemiBold, .85)); sol.Children.Add(U.T(n.Day.ToString(), 62, FontWeights.Light, 1, true)); sol.Children.Add(U.T(n.ToString("MMMM yyyy", tr), 13.5, null, .75));
            var yb = new DateTime(n.Year + 1, 1, 1) - n; sol.Children.Add(U.T(yb.TotalDays >= 1 ? "Yılbaşına " + (int)Math.Ceiling(yb.TotalDays) + " gün" : "Yılbaşına " + (int)yb.TotalHours + " saat " + yb.Minutes + " dk", 12, null, .7).Pay(0, 8)); DockPanel.SetDock(sol, Dock.Left); o.Children.Add(sol);
            var g = new StackPanel(); var bs = new DockPanel(); Action<int> kay = k => { ay = new DateTime(ay.Year, ay.Month, 1).AddMonths(k); BuyukKur(); Hedef(); }; var ile = new Dugme(U.I("\uE76C", 10), 26, 26, 13, 0, .14, "Sonraki ay").On(() => kay(1)); var ger = new Dugme(U.I("\uE76B", 10), 26, 26, 13, 0, .14, "Önceki ay").On(() => kay(-1)); DockPanel.SetDock(ile, Dock.Right); DockPanel.SetDock(ger, Dock.Right); bs.Children.Add(ile); bs.Children.Add(ger); bs.Children.Add(U.T(ay.ToString("MMMM yyyy", tr), 13.5, FontWeights.SemiBold).Pay(9)); g.Children.Add(bs);
            var iz = new System.Windows.Controls.Primitives.UniformGrid { Columns = 7 }; foreach (var x in new[] { "Pt", "Sa", "Ça", "Pe", "Cu", "Ct", "Pz" }) iz.Children.Add(new Border { Height = 24, Child = U.T(x, 11, null, .5).Ortala() }); int bos = ((int)new DateTime(ay.Year, ay.Month, 1).DayOfWeek + 6) % 7, gun = DateTime.DaysInMonth(ay.Year, ay.Month); for (int i = 0; i < bos; i++) iz.Children.Add(new Border());
            for (int i = 1; i <= gun; i++) { bool bugun = ay.Year == n.Year && ay.Month == n.Month && i == n.Day; var t = U.T(i.ToString(), 12.5, bugun ? FontWeights.Bold : FontWeights.Normal, !bugun && (bos + i - 1) % 7 > 4 ? .6 : 1).Ortala(); if (bugun) t.Foreground = U.Firca(U.C(255, 24, 18, 8)); iz.Children.Add(new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = bugun ? U.Firca(Kabuk.Renk2) : null, Child = t }); } g.Children.Add(iz); o.Children.Add(g); return o;
        }

        // -- Not
        static string NotYolu { get { return System.IO.Path.Combine(Paths.Data, "not.txt"); } }
        void NotKaydet() { if (notKutu == null) return; try { if (!File.Exists(NotYolu) && notKutu.Text == "" || File.Exists(NotYolu) && File.ReadAllText(NotYolu) == notKutu.Text) return; File.WriteAllText(NotYolu, notKutu.Text); Kabuk.Istek("not", null); } catch (Exception ex) { Log.Write("not: " + ex.Message); } }
        FrameworkElement Not(double gen)
        {
            var k = notKutu = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 168, Background = U.Zemin(.08), Foreground = yazi, CaretBrush = yazi, BorderThickness = new Thickness(0), Padding = new Thickness(12, 10, 12, 10), FontFamily = U.Yazi, FontSize = 14, MaxLength = 20000, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; System.Windows.Automation.AutomationProperties.SetName(k, "Not");
            try { if (File.Exists(NotYolu)) k.Text = File.ReadAllText(NotYolu); } catch { } k.TextChanged += (s, e) => { notT.Stop(); notT.Start(); };
            k.PreviewMouseLeftButtonDown += (s, e) => { SetWindowLong(hwnd, GWL_EXSTYLE, GetWindowLong(hwnd, GWL_EXSTYLE) & ~WS_EX_NOACTIVATE); Activate(); SetForegroundWindow(hwnd); k.Focus(); }; k.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) { Keyboard.ClearFocus(); Ac(false); } }; k.PreviewMouseWheel += (s, e) => { if (k.ExtentHeight > k.ViewportHeight + 1) { k.ScrollToVerticalOffset(k.VerticalOffset - e.Delta * .5); e.Handled = true; } };
            var ip = U.T("Aklına geleni yaz", 14, null, .5).Pay(14, 11); ip.VerticalAlignment = VerticalAlignment.Top; ip.IsHitTestVisible = false; ip.Visibility = k.Text == "" ? Visibility.Visible : Visibility.Hidden; k.TextChanged += (s, e) => ip.Visibility = k.Text == "" ? Visibility.Visible : Visibility.Hidden; var kg = new Grid(); kg.Children.Add(k); kg.Children.Add(ip); var ks = new Border { CornerRadius = new CornerRadius(IcR), Child = kg, Clip = new RectangleGeometry(new Rect(0, 0, gen, 168), IcR, IcR) }; var d = new StackPanel(); d.Children.Add(ks); d.Children.Add(U.T("Yazdıkların bu bilgisayarda saklanır, kendiliğinden kaydedilir.", 11.5, null, .55).Pay(4, 7)); return d;
        }

        // -- Duvar kağıdı
        FrameworkElement DuvarSayfasi(double gen)
        {
            var w = new WrapPanel(); const int kol = 4; double kw = (gen - 8 * (kol - 1) - .5) / kol; int i = 0;
            foreach (var d in Kabuk.Duvarlar) { var q = d; var im = new Border { CornerRadius = new CornerRadius(10), Height = kw * .56, Background = new ImageBrush(AdaKapak.Kucuk(d.Resim, 260)) { Stretch = Stretch.UniformToFill } }; var ic = new Grid(); ic.Children.Add(im); if (d.Id == Kabuk.Secili) ic.Children.Add(new Border { CornerRadius = new CornerRadius(10), BorderBrush = U.Firca(Kabuk.Renk2), BorderThickness = new Thickness(2.5) }); var bt = new Dugme(ic, kw, kw * .56, 10, 0, .1, d.Ad).On(() => Kabuk.Istek("uygula", q.Id)); bt.Margin = new Thickness(0, 0, i++ % kol == kol - 1 ? 0 : 8, 8); w.Children.Add(bt); }
            var sv = new ScrollViewer { Height = kw * .56 * 2 + 8 + 24, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Content = w }; sv.PreviewMouseWheel += (s, e) => { sv.ScrollToVerticalOffset(sv.VerticalOffset - e.Delta * .6); e.Handled = true; }; int sec = Kabuk.Duvarlar.FindIndex(x => x.Id == Kabuk.Secili); if (sec >= 8) sv.Loaded += (s, e) => sv.ScrollToVerticalOffset((sec / kol - 1) * (kw * .56 + 8));
            Func<string, string, string, object, Dugme> tus = (g, ad, ist, arg) => new Dugme(U.Yatay(U.I(g, 14).Pay(0, 0, 8), U.T(ad, 12.5, FontWeights.SemiBold)).Ortala(), 0, 34, 17, .1, .14) { Padding = new Thickness(14, 0, 15, 0) }.On(() => Kabuk.Istek(ist, arg)); var alt = U.Yatay(tus("\uE8B1", "Sıradaki", "sonraki", null).Pay(0, 0, 7), tus("\uE753", "Hızlı yağış", "action", "burst").Pay(0, 0, 7), tus("\uE734", "Sürpriz", "action", "special").Pay(0, 0, 7), tus("\uE70F", "Düzenle", "ac", "duzenle")); var o = new StackPanel(); o.Children.Add(sv); o.Children.Add(alt.Pay(0, 12)); return o;
        }
    }
    static class AdaEk { public static E Ortala<E>(this E e) where E : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = VerticalAlignment.Center; return e; } }
}
