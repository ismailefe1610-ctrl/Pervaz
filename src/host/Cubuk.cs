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
using System.Windows.Threading;
using static Pervaz.Native;

namespace Pervaz
{
    /// <summary>Cam çubuk: uygulamalar, hava, müzik, sistem ve saat. İstenirse Windows görev çubuğunun yerine geçer.</summary>
    class Cubuk : Window
    {
        const double TASMA = 62, YAN = 26; // büyüyen simgeler ve isim balonu için boşluk
        readonly Grid kok = new Grid(), govde = new Grid(); readonly StackPanel dizi = new StackPanel(), uyglar = new StackPanel(); readonly CamYuzey cam = new CamYuzey(); readonly Border rim = new Border { BorderThickness = new Thickness(1.1), IsHitTestVisible = false }, balon = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 5, 10, 6), Background = U.Firca(U.C(240, 20, 23, 31)), BorderThickness = new Thickness(1), BorderBrush = U.Firca(U.C(40, 255, 255, 255)), Visibility = Visibility.Hidden, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }, isaret = new Border { Width = 3, CornerRadius = new CornerRadius(2), Background = U.Firca(U.C(255, 255, 196, 107)), Visibility = Visibility.Collapsed };
        readonly DispatcherTimer liste = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) }, saat = new DispatcherTimer(), ilerle = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }, onizAcT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) }; readonly Yay sak = new Yay(0, 190, 25), uz = new Yay(0, 210, 26), sg = new Yay(0, 230, 25);
        Oge onizOge;
        IntPtr hwnd; double boy = 52, dpi = 1; string kenar = "alt"; bool dik, kayitli, cizim, sakli, ustunde, menuAcik, ilk = true; TimeSpan son; System.Drawing.Rectangle yer; DateTime gosterene; TextBlock saatT, tarihT, sesI, agI, pilT; Border ilerT; double ilerW; string sonListe = ""; HashSet<string> sonKumeler = new HashSet<string>(); SesCubugu sesC; Border sesGen; Surgu sesS; TextBlock sesY, sesOyn; bool sesAcik; double sesEn, enCok = 1e9; readonly DispatcherTimer sesAcT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(110) }, sesKapaT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(380) };
        readonly List<Uyg> sabit = new List<Uyg>(); List<Oge> ogeler = new List<Oge>(); readonly List<Oge> cikanlar = new List<Oge>(); WinEventProc kanca; IntPtr kancaH;
        readonly List<string> sira = new List<string>(); bool siraOkundu; // açık uygulamaların ilk görülme sırası: odak değişince yerleri oynamaz
        class Oge
        {
            public Uyg U; public string Id; public HashSet<IntPtr> Hw = new HashSet<IntPtr>(); public Grid Kutu, Ic; public Border Nokta; public int Durum = -1, Yer; public bool Hareketli;
            public Yay S = new Yay(1, 330, 24), Bas = new Yay(1, 520, 30), G = new Yay(1, 260, 30), K = new Yay(0, 300, 30), P = new Yay(0, 320, 26);
            public readonly ScaleTransform T = new ScaleTransform(1, 1); public readonly TranslateTransform Kal = new TranslateTransform(), Kay = new TranslateTransform();
        }
        // ---------------- Görünüm ayarları ----------------
        internal static readonly Color Lamba = U.C(255, 255, 196, 107);
        string karo = "hafif", gosterge = "hap", ogeImza = ""; double buyut = .5, aralik = 6, kose = .75, golge = .5; bool ayrac = true; FrameworkElement ayracOge; readonly Grid golgeK = new Grid { IsHitTestVisible = false }; readonly Border kaplama = new Border { IsHitTestVisible = false };
        double KaroEn { get { return Math.Round(boy * .72); } }
        double KaroKose { get { return Math.Round(KaroEn * .42 * kose); } }
        double Tam { get { return KaroEn + aralik; } }
        double Yaricap { get { return Math.Min(boy * .5 * kose, 38); } }
        internal static Brush Gecis(Color a, Color b, bool yatay = false) { var f = new LinearGradientBrush(a, b, yatay ? 0 : 90); f.Freeze(); return f; }
        static readonly Brush kilcal = Gecis(U.C(66, 255, 255, 255), U.C(10, 255, 255, 255));
        static T Cilala<T>(T b) where T : Border { b.BorderThickness = new Thickness(1); b.BorderBrush = kilcal; return b; }
        /// <summary>Simge altlığı: alt gölge, hafif geçiş ve üstte ince ışık. "yok" ise null.</summary>
        internal static FrameworkElement Karo(double en, string stil, double r, double golge)
        {
            if (stil == "yok") return null; bool dolu = stil == "dolu"; var g = new Grid { Width = en, Height = en, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            if (golge > 0) g.Children.Add(new Border { CornerRadius = new CornerRadius(r + 1), BorderThickness = new Thickness(0, 0, 0, 2), BorderBrush = U.Firca(U.C((byte)(120 * golge), 0, 0, 0)), Margin = new Thickness(0, 2, 0, -2) });
            g.Children.Add(Cilala(new Border { CornerRadius = new CornerRadius(r), Background = dolu ? Gecis(U.C(245, 62, 67, 84), U.C(245, 31, 34, 46)) : Gecis(U.C(48, 255, 255, 255), U.C(16, 255, 255, 255)) })); return g;
        }
        void AyarOku(Ayar a)
        {
            karo = a.Get("cubuk.karo", "hafif"); gosterge = a.Get("cubuk.gosterge", "hap"); buyut = Math.Max(0, Math.Min(1, a.Get("cubuk.buyut", .5))); aralik = Math.Max(0, Math.Min(16, a.Get("cubuk.aralik", 6.0))); kose = Math.Max(0, Math.Min(1, a.Get("cubuk.kose", .75))); golge = Math.Max(0, Math.Min(1, a.Get("cubuk.golge", .5))); ayrac = a.Get("cubuk.ayrac", true);
        }
        FrameworkElement Ayrac() { var c = U.C(70, 255, 255, 255); var o = U.C(0, 255, 255, 255); var f = new LinearGradientBrush(new GradientStopCollection { new GradientStop(o, 0), new GradientStop(c, .5), new GradientStop(o, 1) }, dik ? 0 : 90); f.Freeze(); return new Border { Width = dik ? boy * .56 : 1, Height = dik ? 1 : boy * .56, Background = f, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = dik ? new Thickness(0, 4, 0, 4) : new Thickness(4, 0, 4, 0) }; }

        public Cubuk()
        {
            Title = "Pervaz çubuk"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -4000; Width = 400; Height = 120; UseLayoutRounding = true;
            System.Windows.Documents.TextElement.SetForeground(kok, Brushes.White); govde.Children.Add(cam.Gorsel); govde.Children.Add(kaplama); govde.Children.Add(rim); kok.Children.Add(golgeK); kok.Children.Add(govde); kok.Children.Add(dizi); kok.Children.Add(isaret); kok.Children.Add(balon); Content = kok; govde.Background = U.Firca(U.C(1, 0, 0, 0)); dizi.Background = U.Firca(U.C(1, 0, 0, 0)); isaret.HorizontalAlignment = HorizontalAlignment.Left; isaret.VerticalAlignment = VerticalAlignment.Top; isaret.IsHitTestVisible = false;
            liste.Tick += (s, e) => Dongu(false); sesAcT.Tick += (s, e) => { sesAcT.Stop(); SesAc(true); }; sesKapaT.Tick += (s, e) => { if (sesS != null && sesS.Tutuluyor) return; sesKapaT.Stop(); SesAc(false); }; saat.Tick += (s, e) => SaatYaz(); ilerle.Tick += (s, e) => Ilerleme(); onizAcT.Tick += (s, e) => { onizAcT.Stop(); if (onizOge != null && !menuAcik && !Panel.Acik && tasinan == null) OnizlemeAc(onizOge); }; MouseEnter += (s, e) => { ustunde = true; Hedef(); }; MouseLeave += (s, e) => { ustunde = false; onizAcT.Stop(); onizOge = null; Onizleme.BekleKapat(); Buyut(null); balon.Visibility = Visibility.Hidden; }; dizi.MouseMove += (s, e) => { if (tasinan == null) Buyut(e); };
            kok.MouseRightButtonUp += (s, e) => { if (!e.Handled) CubukMenu(); e.Handled = true; }; kok.AllowDrop = true; kok.DragOver += (s, e) => { bool d = e.Data.GetDataPresent(DataFormats.FileDrop); e.Effects = d ? DragDropEffects.Link : DragDropEffects.None; e.Handled = true; if (d) IsaretKoy(Math.Min(sabit.Count, Sira(e.GetPosition(uyglar), null)), null); }; kok.DragLeave += (s, e) => isaret.Visibility = Visibility.Collapsed;
            kok.Drop += (s, e) => { isaret.Visibility = Visibility.Collapsed; var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f == null) return; e.Handled = true; int i = Math.Min(sabit.Count, Sira(e.GetPosition(uyglar), null)); foreach (var x in f) Sabitle(x, i++); };
        }
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e); hwnd = new WindowInteropHelper(this).Handle; SetWindowLong(hwnd, GWL_EXSTYLE, GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE); kanca = (a, b, c, d, f, g, i) => { if (b == 3 || b == 0xB || b == 0x16 || b == 0x17) Dispatcher.BeginInvoke(new Action(() => { if (hwnd != IntPtr.Zero) Dongu(); })); }; kancaH = SetWinEventHook(3, 0x17, IntPtr.Zero, kanca, 0, 0, 0);
        }

        // ---------------- Kurulum ----------------
        bool Var(string b) { return Kabuk.A.Liste("cubuk.bolum", "baslat,uygulama,hava,muzik,sistem,saat").Contains(b); }
        public void Kur()
        {
            var a = Kabuk.A; kenar = a.Get("cubuk.kenar", "alt"); dik = kenar == "sol" || kenar == "sag"; boy = Math.Max(40, Math.Min(76, a.Get("cubuk.boy", 52.0))); U.Kat = Colors.White; bool goz = a.Get("cam.goruntude", false); Kabuk.SetWindowDisplayAffinity(hwnd, goz ? 0u : 0x11u);
            AyarOku(a); if (!siraOkundu) { siraOkundu = true; var eskiSira = a.Raw("cubuk.sira") as System.Collections.IEnumerable; if (eskiSira != null) foreach (var x in eskiSira) { var s = x as string; if (s != null && !sira.Contains(s)) sira.Add(s); } }
            var pins = a.Raw("cubuk.pins") as System.Collections.IEnumerable; if (pins == null) { sabit.Clear(); foreach (var f in WindowsSabitleri()) sabit.Add(Pencereler.Kisayol(f)); SabitKaydet(); } else { var yollar = pins.Cast<object>().OfType<string>().ToList(); if (!yollar.SequenceEqual(sabit.Select(s => s.Yol))) { var eski = sabit.ToList(); sabit.Clear(); foreach (var y in yollar) sabit.Add(eski.FirstOrDefault(s => s.Yol == y) ?? Pencereler.Kisayol(y)); } }
            sonListe = ""; Doldur(); CamMotoru.Ekle(cam); SonSabitler = sabit.ToList(); bool yerine = a.Get("cubuk.gorevGizle", true); if (yerine) { Gorev.Gizle(); Tepsi.Baslat(); } else { Tepsi.Dur(); Gorev.GeriGetir(); } Uygulamalar.Tazele(); WinTusu.Ayarla(yerine && a.Get("cubuk.winTus", true)); Yerlestir(); Gorunurluk(); liste.Start(); SaatYaz(); if (ilk) { ilk = false; Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(Yerlestir)); }
        }
        static IEnumerable<string> WindowsSabitleri() { var d = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"); try { return new DirectoryInfo(d).GetFiles("*.lnk").OrderBy(f => f.CreationTimeUtc).Take(14).Select(f => f.FullName).ToList(); } catch { return new List<string>(); } }
        void SabitKaydet() { Kabuk.Istek("ayar:cubuk.pins", sabit.Select(s => s.Yol).ToArray()); }

        void Doldur()
        {
            U.Kat = Colors.White; hedefler.Clear(); dizi.Children.Clear(); dizi.Orientation = uyglar.Orientation = dik ? Orientation.Vertical : Orientation.Horizontal; saatT = tarihT = sesI = agI = pilT = null; ilerT = null; sesC = null; sesGen = null; sesS = null; sesY = sesOyn = null; sesAcik = false; sg.Atla(0); const double g = 8;
            var imza = boy + "|" + kenar + "|" + karo + "|" + gosterge + "|" + aralik + "|" + kose + "|" + golge + "|" + ayrac + "|" + Var("uygulama"); if (imza != ogeImza) { ogeImza = imza; uyglar.Children.Clear(); ogeler.Clear(); cikanlar.Clear(); ayracOge = null; sonListe = ""; }
            if (Var("baslat")) { var b = Cilala(new Dugme(BaslatSimgesi(boy * .38), KaroEn, KaroEn, KaroKose, .09, .12, "Başlat").On(() => PanelAc("baslat")).SagTik(BaslatMenusu)); dizi.Children.Add(Pay(b, g, 0)); }
            if (Var("uygulama")) dizi.Children.Add(uyglar); var sag = new List<FrameworkElement>(); if (Var("hava") && Kabuk.Hava != null) sag.Add(HavaKap()); if (Var("muzik") && Kabuk.Parca != null) sag.Add(MuzikKap()); if (Var("sistem")) sag.Add(SistemKap()); if (Var("saat")) sag.Add(SaatKap());
            if (ayrac && sag.Count > 0 && dizi.Children.Count > 0) dizi.Children.Add(Ayrac()); foreach (var q in sag) dizi.Children.Add(Pay(q, g, 0));
            Listele(); SaatYaz(); ilerle.IsEnabled = ilerT != null && Kabuk.Parca != null && Kabuk.Parca.Playing;
        }
        FrameworkElement Pay(FrameworkElement e, double a, double b) { e.Margin = dik ? new Thickness(0, a * .5, 0, a * .5) : new Thickness(a * .5, 0, a * .5, 0); e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = VerticalAlignment.Center; return e; }
        static UIElement BaslatSimgesi(double s) { var g = new DrawingGroup(); var f = new LinearGradientBrush(U.C(255, 150, 220, 255), U.C(255, 40, 140, 240), 45); f.Freeze(); foreach (var p in new[] { new Point(0, 0), new Point(10.6, 0), new Point(0, 10.6), new Point(10.6, 10.6) }) g.Children.Add(new GeometryDrawing(f, null, new RectangleGeometry(new Rect(p, new Size(9.4, 9.4)), 1.4, 1.4))); var i = new DrawingImage(g); i.Freeze(); return new Image { Source = i, Width = s, Height = s, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; }
        Dugme Kapsul(UIElement ic, double gen, string ad) { return Cilala(new Dugme(ic, gen, dik ? double.NaN : KaroEn, KaroKose, .08, .09, ad)); }
        static TextBlock Rakam(TextBlock t) { System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular); return t; }

        FrameworkElement HavaKap() { var h = Kabuk.Hava; var si = HavaOzet.Simge(h.Kod, h.Gunduz, boy * .46); var t = Rakam(U.T(h.T + "°", boy * .3, FontWeights.SemiBold, 1, true)); FrameworkElement ic = dik ? (FrameworkElement)U.Dikey(si, t.Ortala()).Pay(0, 5, 0, 5) : U.Yatay(si, t.Pay(7)).Pay(11, 0, 12); var k = Kapsul(ic, dik ? KaroEn : 0, h.Sehir + ", " + h.Ne); k.On(() => Kabuk.Istek("ac", "ada")); return k; }
        FrameworkElement MuzikKap()
        {
            var t = Kabuk.Parca; double y = KaroEn; if (dik) { var kp = U.Kapak(U.Resim(t.Cover), KaroEn * .96, KaroKose); var d = new Dugme(kp, KaroEn, KaroEn, KaroKose, 0, .1, t.Title + ", " + t.Artist).On(Kabuk.Medya.Toggle); return d; }
            double gen = Math.Max(210, boy * 4.6); var g = new Grid { Width = gen, Height = y, Clip = new RectangleGeometry(new Rect(0, 0, gen, y), KaroKose, KaroKose) }; var res = U.Resim(t.Cover); g.Children.Add(new Border { Background = U.Firca(U.C(150, 8, 10, 16)) }); // kapak, kapsülün içinde soluk zemin olur
            if (res != null) { g.Children.Add(new Border { Background = new ImageBrush(res) { Stretch = Stretch.UniformToFill, Viewbox = new Rect(0, .3, 1, .4) }, Opacity = .5 }); g.Children.Add(new Border { Background = Gecis(U.C(215, 8, 10, 16), U.C(70, 8, 10, 16), true) }); }
            var o = new DockPanel { Margin = new Thickness(4, 0, 6, 0) }; var kpk = U.Kapak(res, y - 8, Math.Max(0, KaroKose - 4)); DockPanel.SetDock(kpk, Dock.Left); o.Children.Add(kpk); double b = y * .74; var tus = U.Yatay(new Dugme(U.I("\uE892", b * .38), b * .85, b, b / 2, 0, .18, "Önceki şarkı").On(Kabuk.Medya.Prev), new Dugme(U.I(t.Playing ? "\uE769" : "\uE768", b * .42), b, b, b / 2, .2, .18, "Oynat ya da duraklat").On(Kabuk.Medya.Toggle), new Dugme(U.I("\uE893", b * .38), b * .85, b, b / 2, 0, .18, "Sonraki şarkı").On(Kabuk.Medya.Next)); DockPanel.SetDock(tus, Dock.Right); o.Children.Add(tus); o.Children.Add(U.Dikey(U.T(t.Title, boy * .235, FontWeights.SemiBold), t.Artist == "" ? null : U.T(t.Artist, boy * .2, null, .7)).Pay(9, 0, 5)); g.Children.Add(o);
            if (t.Len > 1) { ilerW = gen; ilerT = new Border { Height = 2, Background = U.Firca(U.M(t.A)), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom }; g.Children.Add(ilerT); Ilerleme(); } g.Children.Add(Cilala(new Border { CornerRadius = new CornerRadius(KaroKose), IsHitTestVisible = false })); g.MouseWheel += (s, e) => { SesDegis(e.Delta); e.Handled = true; }; return g;
        }
        void Ilerleme() { var t = Kabuk.Parca; if (ilerT != null && t != null && t.Len > 0) ilerT.Width = Math.Max(0, ilerW * t.Now / t.Len); }
        void SesDegis(int d) { var v = Sistem.Volume; if (v < 0) return; v = Math.Max(0, Math.Min(1, v + (d > 0 ? .02f : -.02f))); Sistem.Volume = v; SistemYaz(); if (!sesAcik) BalonYaz("Ses " + Math.Round(v * 100), null); }
        FrameworkElement SistemKap()
        {
            double s = boy * .29; var p = dik ? U.Dikey() : U.Yatay(); if (Kabuk.A.Get("cubuk.gorevGizle", true)) { var tp = new Dugme(U.I(kenar == "ust" ? "\uE70D" : kenar == "sol" ? "\uE76C" : kenar == "sag" ? "\uE76B" : "\uE70E", s * .8), boy * .5, boy * .6, boy * .2, 0, .16, "Arka plandaki uygulamalar").On(() => PanelAc("tepsi")); hedefler["tepsi"] = tp; p.Children.Add(tp); }
            agI = U.I("", s); sesI = U.I("", s); FrameworkElement ic; bool pr; int pil = Sistem.Battery(out pr); if (pil >= 0) pilT = Rakam(U.T("", boy * .23, FontWeights.SemiBold)); double kn = dik ? KaroEn : boy * .6, ky = dik ? boy * .56 : KaroEn - 2; var agD = new Dugme(agI, kn, ky, boy * .26, 0, .16, "İnternet").On(() => PanelAc("ag")); var sesD = new Dugme(sesI, kn, ky, boy * .26, 0, .16, "Ses karıştırıcı. Tekerlek: ses").On(() => PanelAc("ses")); hedefler["ag"] = agD; hedefler["ses"] = sesD; sesD.MouseRightButtonUp += (q, e) => { e.Handled = true; Sistem.Muted = !Sistem.Muted; SistemYaz(); };
            ic = dik ? U.Dikey(agD, sesD, SesGoster(boy * .5, boy * .26, 5), pilT == null ? null : pilT.Pay(0, 3, 0, 6).Ortala()) : U.Yatay(agD, SesKap(sesD), pilT == null ? null : pilT.Pay(6, 0, 11));
            var d = Cilala(new Border { Child = ic, CornerRadius = new CornerRadius(KaroKose), Background = U.Zemin(.08), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }); if (!dik) d.Height = KaroEn; d.MouseWheel += (q, e) => { SesDegis(e.Delta); e.Handled = true; }; d.MouseEnter += (q, e) => { SistemYaz(); if (!sesAcik && !menuAcik && !Panel.Acik) { double ku, tp; Sistem.Ram(out ku, out tp); BalonYaz("CPU %" + Math.Round(Sistem.Cpu() * 100) + "  ·  RAM " + ku.ToString("0.0") + " / " + tp.ToString("0") + " GB  ·  Disk %" + Math.Round(Sistem.Disk() * 100), d); } }; d.MouseLeave += (q, e) => balon.Visibility = Visibility.Hidden; p.Children.Add(d); SistemYaz(); return p;
        }
        FrameworkElement SesGoster(double w, double h, int n)
        {
            if (!Kabuk.A.Get("cubuk.sesCubugu", true)) return null; var t = Kabuk.Parca; bool cal = t != null && t.Playing; sesC = new SesCubugu(w, h, n, Kabuk.A.Get("cubuk.sesBicim", "cubuk"), cal ? U.M(t.A) : Kabuk.Renk1, cal ? U.M(t.B) : Kabuk.Renk2); sesC.Visibility = Kabuk.SesVar || cal ? Visibility.Visible : Visibility.Collapsed; return dik ? sesC.Pay(0, 0, 0, 7) : sesC.Pay(1, 0, boy * .16);
        }
        /// <summary>Ses simgesi ve yanındaki hareketli çubuk. Üstüne gelince genişler, içinden ses ayarı çıkar.</summary>
        FrameworkElement SesKap(Dugme sesD)
        {
            var o = U.Yatay(sesD, SesGoster(boy * .68, boy * .4, 7)); if (!Kabuk.A.Get("cubuk.sesBuyu", true)) return o; double b = boy * .56; var ic = U.Yatay(); ic.HorizontalAlignment = HorizontalAlignment.Left; sesS = new Surgu(Kabuk.Renk2) { Width = boy * 2.5, VerticalAlignment = VerticalAlignment.Center }; sesY = Rakam(U.T("", boy * .24, FontWeights.SemiBold)); sesY.Width = boy * .6; sesY.TextAlignment = TextAlignment.Center;
            sesS.Degisti += (v, son) => { Sistem.Volume = (float)v; if (v > 0 && Sistem.Muted) Sistem.Muted = false; SistemYaz(); }; ic.Children.Add(sesS.Pay(4, 0, 4)); ic.Children.Add(sesY); sesEn = 8 + sesS.Width + sesY.Width;
            if (Kabuk.Parca != null && !Var("muzik")) { sesOyn = U.I(Kabuk.Parca.Playing ? "\uE769" : "\uE768", b * .46); foreach (var d in new[] { new Dugme(U.I("\uE892", b * .42), b, b, b / 2, 0, .18, "Önceki şarkı").On(Kabuk.Medya.Prev), new Dugme(sesOyn, b, b, b / 2, .16, .18, "Oynat ya da duraklat").On(Kabuk.Medya.Toggle), new Dugme(U.I("\uE893", b * .42), b, b, b / 2, 0, .18, "Sonraki şarkı").On(Kabuk.Medya.Next) }) { ic.Children.Add(d); sesEn += b; } }
            var kr = new Dugme(U.I("\uE9E9", b * .46), b, b, b * .36, 0, .18, "Ses karıştırıcı").On(() => PanelAc("ses")); ic.Children.Add(kr.Pay(2, 0, 6)); sesEn += b + 8; sesGen = new Border { Child = ic, Width = 0, ClipToBounds = true, Opacity = 0, VerticalAlignment = VerticalAlignment.Center }; ic.Width = sesEn; o.Children.Add(sesGen); o.Background = U.Firca(U.C(1, 0, 0, 0));
            o.MouseEnter += (s, e) => { sesKapaT.Stop(); if (!sesAcik) sesAcT.Start(); }; o.MouseLeave += (s, e) => { sesAcT.Stop(); sesKapaT.Stop(); sesKapaT.Start(); }; return o;
        }
        public void SesAc(bool on)
        {
            if (sesGen == null || on == sesAcik || on && (menuAcik || Panel.Acik || tasinan != null)) return; sesAcik = on; if (on) { onizAcT.Stop(); Onizleme.Kapat(); } balon.Visibility = Visibility.Hidden; if (on) SistemYaz(); sg.Hedef = on ? sesEn : 0; if (!SystemParameters.ClientAreaAnimation) sg.Atla(sg.Hedef); Dondur();
        }
        public void SesDurumu() { if (sesC == null) return; var t = Kabuk.Parca; var y = Kabuk.SesVar || t != null && t.Playing ? Visibility.Visible : Visibility.Collapsed; if (y == sesC.Visibility) return; sesC.Visibility = y; Yerlestir(); }
        void SistemYaz() { if (sesI == null) return; var v = Sistem.Volume; var g = v < 0 || Sistem.Muted || v == 0 ? "\uE74F" : v < .34 ? "\uE993" : v < .67 ? "\uE994" : "\uE995"; if (sesI.Text != g) sesI.Text = g; var n = Sistem.Net(); g = n == "wifi" ? "\uE701" : n == "kablo" ? "\uE839" : "\uF384"; if (agI.Text != g) agI.Text = g; if (sesS != null && sesAcik) { sesS.Deger = Math.Max(0, v); sesS.Opacity = Sistem.Muted ? .45 : 1; sesY.Text = Sistem.Muted ? "Kapalı" : Math.Round(Math.Max(0, v) * 100).ToString(); sesY.FontSize = boy * (Sistem.Muted ? .19 : .24); } if (pilT != null) { bool p; pilT.Text = (Sistem.Battery(out p) + "%") + (p ? " ⚡" : ""); } }
        FrameworkElement SaatKap() { saatT = Rakam(U.T("", boy * (dik ? .27 : .3), FontWeights.SemiBold, 1, true)); tarihT = Rakam(U.T("", boy * (dik ? .18 : .2), null, .68)); var o = U.Dikey(saatT, tarihT); foreach (FrameworkElement q in o.Children) q.HorizontalAlignment = dik ? HorizontalAlignment.Center : HorizontalAlignment.Right; o.Margin = dik ? new Thickness(0, 6, 0, 6) : new Thickness(12, 0, 12, 0); var d = Kapsul(o, dik ? KaroEn : 0, "Takvim"); d.On(() => PanelAc("takvim")); hedefler["takvim"] = d; d.MouseRightButtonUp += (s, e) => { e.Handled = true; var m = MenuKur(d); foreach (var b in new[] { new[] { "tarihli", "Saat ve tarih" }, new[] { "saniyeli", "Saniyeli" }, new[] { "sade", "Yalnızca saat" } }) { var q = b; Ekle(m, (Kabuk.A.Get("cubuk.saat", "tarihli") == q[0] ? "● " : "") + q[1], () => Kabuk.Istek("ayar:cubuk.saat", q[0])); } m.IsOpen = true; }; return d; }
        void SaatYaz() { var n = DateTime.Now; var tr = new System.Globalization.CultureInfo("tr-TR"); var bic = Kabuk.A.Get("cubuk.saat", "tarihli"); bool sn = bic == "saniyeli" && !dik; if (saatT != null) { saatT.Text = n.ToString(sn ? "HH:mm:ss" : "HH:mm"); tarihT.Visibility = bic == "sade" ? Visibility.Collapsed : Visibility.Visible; tarihT.Text = n.ToString(dik ? "d MMM" : "d MMMM ddd", tr); } saat.Stop(); saat.Interval = TimeSpan.FromMilliseconds(sn ? 1004 - n.Millisecond : (60 - n.Second) * 1000 - n.Millisecond + 40); saat.Start(); if (!ilk) { double g = Uzunluk(); if (Math.Abs(g - sonUz) > 1) Yerlestir(); } }

        // ---------------- Uygulamalar ----------------
        static string Id(Uyg u) { return (u.Sabit ? "s|" + u.Yol : "a|") + "|" + u.Anahtar; }
        void Listele()
        {
            if (!Var("uygulama")) return; var acik = Pencereler.Acik(); var fg = GetForegroundWindow(); var l = new List<Uyg>(); foreach (var s in sabit) { s.Pencere.Clear(); s.Pid.Clear(); l.Add(s); }
            if (Kabuk.A.Get("cubuk.aciklar", true))
            {
                var diger = new List<Uyg>(); foreach (var a in acik) { if (!sira.Contains(a.Anahtar)) sira.Add(a.Anahtar); var s = sabit.FirstOrDefault(x => Pencereler.Ayni(x, a)); if (s != null) { s.Pencere.AddRange(a.Pencere); foreach (var p in a.Pid) s.Pid.Add(p); } else diger.Add(a); }
                l.AddRange(diger.OrderBy(x => sira.IndexOf(x.Anahtar))); for (int i = 0; sira.Count > 200 && i < sira.Count;) if (acik.Any(a => a.Anahtar == sira[i])) i++; else sira.RemoveAt(i);
            }
            var key = string.Join("|", l.Select(Id)); if (key != sonListe) { sonListe = key; Diz(l); }
            else for (int i = 0; i < l.Count && i < ogeler.Count; i++) { if (l[i].Ad == "") l[i].Ad = ogeler[i].U.Ad; ogeler[i].U = l[i]; }
            foreach (var o in ogeler) { o.Hw.Clear(); o.Hw.UnionWith(o.U.Pencere); Goster(o, fg); }
        }
        /// <summary>Simgeleri yeniden kurmadan dizer: kalanlar yeni yerine kayar, yeniler büyüyerek gelir, gidenler küçülür.</summary>
        void Diz(List<Uyg> l)
        {
            bool canli = ogeler.Count > 0 && SystemParameters.ClientAreaAnimation && IsVisible && uyglar.IsLoaded; var eskiYer = new Dictionary<Oge, double>(); var kalan = ogeler.Concat(cikanlar).ToList(); if (canli) foreach (var o in kalan) if (o.Kutu.IsDescendantOf(uyglar)) eskiYer[o] = Konum(o);
            for (int i = 0; i < ogeler.Count; i++) ogeler[i].Yer = i; var yeni = new List<Oge>();
            foreach (var u in l)
            {
                var id = Id(u); var o = kalan.FirstOrDefault(x => x.Id == id) ?? kalan.FirstOrDefault(x => u.Pencere.Count > 0 && x.Hw.Overlaps(u.Pencere));
                if (o == null) { o = OgeKur(u); if (canli) { o.G.X = 0; Uygula(o); } } else { kalan.Remove(o); cikanlar.Remove(o); if (u.Ad == "") u.Ad = o.U.Ad; o.U = u; o.Kutu.IsHitTestVisible = true; o.G.Hedef = 1; if (!canli) { o.G.Atla(1); Uygula(o); } }
                o.Id = id; yeni.Add(o);
            }
            foreach (var o in kalan) if (!canli) cikanlar.Remove(o); else if (!cikanlar.Contains(o)) { o.G.Hedef = 0; o.Kutu.IsHitTestVisible = false; o.Durum = -1; o.P.Hedef = 0; cikanlar.Add(o); }
            ogeler = yeni; uyglar.Children.Clear(); int pin = ogeler.Count(o => o.U.Sabit); for (int i = 0; i < ogeler.Count; i++) { if (ayrac && i == pin && i > 0) uyglar.Children.Add(ayracOge ?? (ayracOge = Ayrac())); uyglar.Children.Add(ogeler[i].Kutu); }
            foreach (var o in cikanlar.OrderBy(o => o.Yer)) uyglar.Children.Insert(Math.Min(o.Yer, uyglar.Children.Count), o.Kutu);
            if (canli) { foreach (var o in ogeler) o.Kay.X = o.Kay.Y = 0; uyglar.UpdateLayout(); foreach (var o in ogeler) { double y; if (eskiYer.TryGetValue(o, out y)) { o.K.Atla(0); o.K.X = y - Konum(o); o.Hareketli = true; } Uygula(o); } Dondur(); }
            if (!ilk && IsVisible) Yerlestir();
        }
        double Konum(Oge o) { var q = o.Kutu.TranslatePoint(new Point(o.Kutu.ActualWidth / 2, o.Kutu.ActualHeight / 2), uyglar); return dik ? q.Y : q.X; }
        void Goster(Oge o, IntPtr fg)
        {
            int n = o.U.Pencere.Count; bool on = n > 0 && o.U.Pencere.Contains(fg); int d = n == 0 ? 0 : on ? 3 : n > 1 ? 2 : 1; if (d == o.Durum) return; o.Durum = d; double k = Math.Max(3, boy * .068), e = KaroEn, w;
            if (gosterge == "nokta") w = d == 3 ? k * 1.6 : d == 2 ? k * 2.8 : k; else if (gosterge == "cizgi") w = e * (d == 3 ? .78 : d == 2 ? .54 : .32); else if (gosterge == "isik") w = e * (d == 3 ? 1.15 : .74); else w = d == 3 ? e * (n > 1 ? .56 : .46) : d == 2 ? k * 3.0 : k;
            if (d == 0) w = 0; o.P.Hedef = w; if (gosterge == "isik") o.Nokta.Background = d == 3 ? isikAcik : isikSonuk; else o.Nokta.Background = U.Firca(d == 3 ? Lamba : U.C(190, 255, 255, 255)); if (gosterge == "nokta") { if (dik) o.Nokta.Width = d == 3 ? k * 1.5 : k; else o.Nokta.Height = d == 3 ? k * 1.5 : k; }
            if (!SystemParameters.ClientAreaAnimation || !IsVisible) { o.P.Atla(w); Uygula(o); } else { o.Hareketli = true; Dondur(); }
        }
        static readonly Brush isikAcik = Isik(U.C(235, 255, 196, 107)), isikSonuk = Isik(U.C(120, 255, 255, 255));
        static Brush Isik(Color c) { var f = new RadialGradientBrush(c, Color.FromArgb(0, c.R, c.G, c.B)); f.Freeze(); return f; }
        /// <summary>Yayların o anki değerlerini simgeye uygular.</summary>
        void Uygula(Oge o)
        {
            double g = Math.Max(0, Math.Min(1.05, o.G.X)), s = Math.Max(.5, o.S.X) * o.Bas.X * (.3 + .7 * g), kalk = Math.Max(0, o.S.X - 1) * boy * .14, len = Tam * g, m = Math.Min(0, (len - KaroEn) / 2), w = Math.Max(0, o.P.X); o.T.ScaleX = o.T.ScaleY = s; o.Ic.Opacity = Math.Min(1, g);
            o.Kal.X = kenar == "sol" ? kalk : kenar == "sag" ? -kalk : 0; o.Kal.Y = kenar == "alt" ? -kalk : kenar == "ust" ? kalk : 0; if (dik) { o.Kutu.Height = len; o.Ic.Margin = new Thickness(0, m, 0, m); o.Kay.Y = o.K.X; o.Nokta.Height = w; } else { o.Kutu.Width = len; o.Ic.Margin = new Thickness(m, 0, m, 0); o.Kay.X = o.K.X; o.Nokta.Width = w; }
            o.Nokta.Visibility = w > .5 ? Visibility.Visible : Visibility.Hidden;
        }
        static bool Hassas(Yay y, double dt) { y.X *= 100; y.Hedef *= 100; y.V *= 100; bool d = y.Adim(dt); y.X /= 100; y.Hedef /= 100; y.V /= 100; return d; }
        bool Canlan(Oge o, double dt) { bool d = Hassas(o.S, dt) | Hassas(o.Bas, dt) | Hassas(o.G, dt) | o.K.Adim(dt) | o.P.Adim(dt); if (d || o.Hareketli) Uygula(o); o.Hareketli = d; return d; }

        static string AdBul(Uyg u) { if (u.Ad != "") return u.Ad; try { var f = System.Diagnostics.FileVersionInfo.GetVersionInfo(u.Exe).FileDescription; if (!string.IsNullOrWhiteSpace(f) && !u.Exe.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) return u.Ad = f.Trim(); } catch { } return u.Pencere.Count > 0 ? Pencereler.Baslik(u.Pencere[0]) : System.IO.Path.GetFileNameWithoutExtension(u.Exe); }
        static ImageSource SimgeBul(Uyg u) { ImageSource s = null; if (u.Yol != "") s = Simgeler.Al(u.Yol, 128); if (s == null && u.Kimlik != "" && Simgeler.Var("shell:AppsFolder\\" + u.Kimlik)) s = Simgeler.Al("shell:AppsFolder\\" + u.Kimlik, 128); return s ?? Simgeler.Al(u.Exe, 128); }
        class Sekil { public ImageSource Res; public bool Dolu; public double Oran = 1; }
        static readonly Dictionary<ImageSource, Sekil> sekiller = new Dictionary<ImageSource, Sekil>();
        /// <summary>Simgenin boş kenarlarını atar, kare mi serbest biçim mi olduğunu bulur: hepsi gözde aynı boyda dursun.</summary>
        static Sekil Incele(ImageSource s)
        {
            Sekil r; if (sekiller.TryGetValue(s, out r)) return r; r = new Sekil { Res = s }; var b = s as BitmapSource;
            try
            {
                if (b != null && b.PixelWidth >= 16 && b.PixelWidth <= 512 && b.PixelHeight >= 16 && b.PixelHeight <= 512)
                {
                    var f = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0); int w = f.PixelWidth, h = f.PixelHeight, x0 = w, y0 = h, x1 = -1, y1 = -1, dolu = 0; var px = new byte[w * h * 4]; f.CopyPixels(px, w * 4, 0);
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { byte al = px[(y * w + x) * 4 + 3]; if (al > 40) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } if (al > 200) dolu++; }
                    if (x1 >= x0)
                    {
                        int gw = x1 - x0 + 1, gh = y1 - y0 + 1, k = Math.Max(gw, gh); double oran = dolu / (double)(gw * gh); Func<double, double, bool> kose_ = (u, v) => px[((y0 + (int)(v * (gh - 1))) * w + x0 + (int)(u * (gw - 1))) * 4 + 3] > 200;
                        r.Dolu = oran > .9 && Math.Abs(gw - gh) <= k * .06 && kose_(.09, .09) && kose_(.91, .09) && kose_(.09, .91) && kose_(.91, .91); r.Oran = oran > .82 ? .9 : 1;
                        if (k <= Math.Min(w, h) && (k < w || k < h)) { var c = new CroppedBitmap(b, new Int32Rect(Math.Max(0, Math.Min(w - k, x0 + gw / 2 - k / 2)), Math.Max(0, Math.Min(h - k, y0 + gh / 2 - k / 2)), k, k)); c.Freeze(); r.Res = c; }
                    }
                }
            }
            catch (Exception ex) { Log.Write("simge olcusu: " + ex.Message); }
            if (sekiller.Count > 300) sekiller.Clear(); sekiller[s] = r; return r;
        }
        Oge OgeKur(Uyg u)
        {
            double e = KaroEn; var o = new Oge { U = u }; o.G.Hedef = 1; var src = SimgeBul(u); var sk = src == null ? null : Incele(src); bool dolu = sk != null && sk.Dolu;
            o.Ic = new Grid { Width = e, Height = e, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false, RenderTransformOrigin = kenar == "alt" ? new Point(.5, 1) : kenar == "ust" ? new Point(.5, 0) : kenar == "sol" ? new Point(0, .5) : new Point(1, .5) }; var tg = new TransformGroup(); tg.Children.Add(o.T); tg.Children.Add(o.Kal); o.Ic.RenderTransform = tg;
            var alt = Karo(e, karo, KaroKose, golge); if (alt != null) o.Ic.Children.Add(alt);
            if (sk != null) { double im = Math.Round(dolu ? (karo == "yok" ? e * .86 : e) : e * (karo == "yok" ? .84 : .68) * sk.Oran); var f = new ImageBrush(sk.Res) { Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(f, BitmapScalingMode.HighQuality); f.Freeze(); var sb = new Border { Width = im, Height = im, Background = f, CornerRadius = new CornerRadius(dolu ? Math.Round(KaroKose * im / e) : 0), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; RenderOptions.SetBitmapScalingMode(sb, BitmapScalingMode.HighQuality); o.Ic.Children.Add(sb); if (dolu && karo != "yok") o.Ic.Children.Add(Cilala(new Border { Width = im, Height = im, CornerRadius = sb.CornerRadius })); }
            double k = gosterge == "isik" ? Math.Round(boy * .2) : gosterge == "cizgi" ? 2.5 : Math.Max(3, boy * .068), ic = gosterge == "isik" ? 0 : 2; o.Nokta = new Border { CornerRadius = new CornerRadius(gosterge == "isik" ? k / 2 : 2.5), IsHitTestVisible = false, Visibility = Visibility.Hidden, HorizontalAlignment = kenar == "sol" ? HorizontalAlignment.Left : kenar == "sag" ? HorizontalAlignment.Right : HorizontalAlignment.Center, VerticalAlignment = dik ? VerticalAlignment.Center : kenar == "ust" ? VerticalAlignment.Top : VerticalAlignment.Bottom, Margin = new Thickness(dik ? ic : 0, dik ? 0 : ic, dik ? ic : 0, dik ? 0 : ic) }; if (dik) o.Nokta.Width = k; else o.Nokta.Height = k;
            o.Kutu = new Grid { Width = dik ? boy : Tam, Height = dik ? Tam : boy, Background = U.Firca(U.C(1, 0, 0, 0)), Tag = o, Cursor = Cursors.Hand, RenderTransform = o.Kay }; o.Kutu.Children.Add(o.Ic); o.Kutu.Children.Add(o.Nokta); System.Windows.Automation.AutomationProperties.SetName(o.Kutu, AdBul(u));
            o.Kutu.MouseEnter += (s, a) => { if (menuAcik || tasinan != null || Panel.Acik) return; if (o.U.Pencere.Count > 0) { onizOge = o; Onizleme.IptalKapat(); if (Onizleme.Acik) { onizAcT.Stop(); OnizlemeAc(o); } else { onizAcT.Stop(); onizAcT.Start(); } } else { onizAcT.Stop(); Onizleme.BekleKapat(); BalonYaz(AdBul(o.U), o.Kutu); } }; o.Kutu.MouseLeave += (s, a) => { onizAcT.Stop(); if (onizOge == o) onizOge = null; Onizleme.BekleKapat(); balon.Visibility = Visibility.Hidden; }; Point bas = new Point();
            o.Kutu.MouseLeftButtonDown += (s, a) => { bas = a.GetPosition(uyglar); basili = o; Bastir(o, .86); o.Kutu.CaptureMouse(); a.Handled = true; };
            o.Kutu.MouseMove += (s, a) => { if (basili != o) return; var p = a.GetPosition(uyglar); if (tasinan == null && (p - bas).Length > 7) { tasinan = o; onizAcT.Stop(); Onizleme.Kapat(); System.Windows.Controls.Panel.SetZIndex(o.Kutu, 10); o.Kutu.Opacity = .8; balon.Visibility = Visibility.Hidden; Buyut(null); } if (tasinan == o) { o.K.Atla(dik ? p.Y - bas.Y : p.X - bas.X); Uygula(o); IsaretKoy(Sira(p, o), o); } };
            o.Kutu.MouseLeftButtonUp += (s, a) => { a.Handled = true; if (basili != o) return; basili = null; var t = tasinan; tasinan = null; o.Kutu.ReleaseMouseCapture(); Birak(o); if (t == o) { Tasi(o, a.GetPosition(uyglar)); return; } Tikla(o); };
            o.Kutu.LostMouseCapture += (s, a) => { if (basili == o) { basili = null; tasinan = null; Birak(o); } }; o.Kutu.MouseDown += (s, a) => { if (a.ChangedButton == MouseButton.Middle) { Baslat(o.U); a.Handled = true; } }; o.Kutu.MouseRightButtonUp += (s, a) => { a.Handled = true; UygMenu(o); };
            o.Kutu.MouseWheel += (s, a) => { a.Handled = true; if (o.U.Pid.Count == 0) return; var v = Sistem.NudgeApp(o.U.Pid, a.Delta > 0 ? .05f : -.05f); if (v >= 0) BalonYaz(AdBul(o.U) + ", ses " + Math.Round(v * 100), o.Kutu); }; Uygula(o); return o;
        }
        Oge basili, tasinan;
        void Bastir(Oge o, double h) { if (!SystemParameters.ClientAreaAnimation) return; o.Bas.Hedef = h; o.Hareketli = true; Dondur(); }
        void Birak(Oge o) { System.Windows.Controls.Panel.SetZIndex(o.Kutu, 0); o.Kutu.Opacity = 1; isaret.Visibility = Visibility.Collapsed; o.Bas.Hedef = 1; o.K.Hedef = 0; if (!SystemParameters.ClientAreaAnimation) { o.K.Atla(0); Uygula(o); return; } o.Hareketli = true; Dondur(); }
        /// <summary>Sürüklenen simgeyi bırakılan yere koyar. Açık bir uygulama sabitlerin arasına bırakılırsa sabitlenir.</summary>
        void Tasi(Oge o, Point p)
        {
            var u = o.U; var diger = ogeler.Where(x => x != o).ToList(); int i = Sira(p, o), pin = diger.Count(x => x.U.Sabit);
            if (u.Sabit) { int j = sabit.IndexOf(u), y = Math.Min(i, pin); if (j < 0 || y == j) return; sabit.RemoveAt(j); sabit.Insert(Math.Min(y, sabit.Count), u); SabitKaydet(); Listele(); return; }
            bool sabitle = i < pin; if (i == pin && pin > 0) { double x = dik ? p.Y : p.X, sinir = Konum(diger[pin - 1]) + Tam / 2 + (ayrac ? 5 : 0); sabitle = x < sinir; }
            if (sabitle) { Sabitle(SabitYolu(u), Math.Min(i, pin)); return; }
            var acik = diger.Skip(pin).ToList(); int k = Math.Max(0, i - pin); if (acik.Count == 0) return; sira.Remove(u.Anahtar);
            int yer = k < acik.Count ? sira.IndexOf(acik[k].U.Anahtar) : sira.IndexOf(acik[acik.Count - 1].U.Anahtar) + 1; sira.Insert(Math.Max(0, Math.Min(yer, sira.Count)), u.Anahtar); var once = sonListe; Listele(); if (once != sonListe) Kabuk.Istek("ayar:cubuk.sira", sira.ToArray());
        }
        static string SabitYolu(Uyg u) { return u.Kimlik != "" && Simgeler.Var("shell:AppsFolder\\" + u.Kimlik) ? "shell:AppsFolder\\" + u.Kimlik : u.Exe; }
        void Baslat(Uyg u) { Kabuk.Ac(u.Yol != "" ? u.Yol : u.Kimlik != "" && Simgeler.Var("shell:AppsFolder\\" + u.Kimlik) ? "shell:AppsFolder\\" + u.Kimlik : u.Exe); }
        void OnizlemeAc(Oge o)
        {
            if (o == null || o.U.Pencere.Count == 0 || !IsVisible) return;
            balon.Visibility = Visibility.Hidden;
            var g = GovdeYeri();
            var h = g;
            if (o.Kutu.IsVisible)
            {
                var q = o.Kutu.TranslatePoint(new Point(), govde);
                if (dik) { h.Y = g.Y + (int)(q.Y * dpi); h.Height = Math.Max(16, (int)(o.Kutu.ActualHeight * dpi)); }
                else { h.X = g.X + (int)(q.X * dpi); h.Width = Math.Max(16, (int)(o.Kutu.ActualWidth * dpi)); }
            }
            Onizleme.Goster(o.U.Pencere, SimgeBul(o.U), h, kenar, () => Dispatcher.BeginInvoke(new Action(() => { if (hwnd != IntPtr.Zero) Hedef(); })));
            Hedef();
        }
        void Tikla(Oge o)
        {
            onizAcT.Stop();
            var u = o.U; if (u.Pencere.Count == 0) { Onizleme.Kapat(); Baslat(u); Zipla(o); return; } var fg = GetForegroundWindow(); if (u.Pencere.Count == 1) { Onizleme.Kapat(); if (u.Pencere[0] == fg && !IsIconic(fg)) Gorev.ShowWindow(fg, 6); else Pencereler.One(u.Pencere[0]); return; } OnizlemeAc(o);
        }
        void Zipla(Oge o) { o.S.V = 4.5; o.Hareketli = true; Dondur(); }
        int Sira(Point p, Oge haric) { double x = dik ? p.Y : p.X; int i = 0; foreach (var o in ogeler) if (o != haric && x > Konum(o) - o.K.X) i++; return i; }
        void IsaretKoy(int i, Oge haric)
        {
            var l = ogeler.Where(x => x != haric).ToList(); if (l.Count == 0) return; bool son = i >= l.Count; var o = l[son ? l.Count - 1 : i].Kutu; var p = o.TranslatePoint(new Point(son ? o.ActualWidth : 0, son ? o.ActualHeight : 0), kok); var q = o.TranslatePoint(new Point(), kok); isaret.Visibility = Visibility.Visible;
            if (dik) { isaret.Width = boy * .6; isaret.Height = 3; isaret.Margin = new Thickness(q.X + boy * .2, p.Y - 1, 0, 0); } else { isaret.Width = 3; isaret.Height = boy * .6; isaret.Margin = new Thickness(p.X - 1, q.Y + boy * .2, 0, 0); }
        }
        void Sabitle(string yol, int i) { if (sabit.Any(s => string.Equals(s.Yol, yol, StringComparison.OrdinalIgnoreCase)) || sabit.Count >= 30) return; sabit.Insert(Math.Max(0, Math.Min(i, sabit.Count)), Pencereler.Kisayol(yol)); SabitKaydet(); Listele(); }

        // ---------------- Menüler ----------------
        internal static readonly Style Menu, Satir;
        static Cubuk()
        {
            const string ns = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'"; // koyu, yuvarlak köşeli menü
            Menu = (Style)System.Windows.Markup.XamlReader.Parse("<Style " + ns + " TargetType='ContextMenu'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ContextMenu'><Border Background='#F2161A24' BorderBrush='#33FFFFFF' BorderThickness='1' CornerRadius='13' Padding='5'><StackPanel IsItemsHost='True'/></Border></ControlTemplate></Setter.Value></Setter><Setter Property='HasDropShadow' Value='False'/></Style>");
            Satir = (Style)System.Windows.Markup.XamlReader.Parse("<Style " + ns + " TargetType='MenuItem'><Setter Property='Foreground' Value='White'/><Setter Property='FontFamily' Value='Segoe UI Variable Text, Segoe UI'/><Setter Property='FontSize' Value='13'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='MenuItem'><Border x:Name='b' CornerRadius='8' Padding='12,7,16,8' Background='Transparent'><ContentPresenter ContentSource='Header'/></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='#26FFFFFF'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.55'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
        }
        ContextMenu MenuKur(UIElement hedef) { onizAcT.Stop(); Onizleme.Kapat(); balon.Visibility = Visibility.Hidden; sesAcT.Stop(); SesAc(false); menuAcik = true; var m = new ContextMenu { Style = Menu, PlacementTarget = hedef, Placement = kenar == "alt" ? System.Windows.Controls.Primitives.PlacementMode.Top : kenar == "ust" ? System.Windows.Controls.Primitives.PlacementMode.Bottom : kenar == "sol" ? System.Windows.Controls.Primitives.PlacementMode.Right : System.Windows.Controls.Primitives.PlacementMode.Left }; m.Closed += (s, e) => { menuAcik = false; Hedef(); }; return m; }
        internal static void Ekle(ContextMenu m, string ad, Action f, bool acik = true) { var t = U.T(ad, 13); t.MaxWidth = 300; var i = new MenuItem { Header = t, Style = Satir, IsEnabled = acik }; if (f != null) i.Click += (s, e) => { try { f(); } catch (Exception ex) { Log.Write("menu: " + ex.Message); } }; m.Items.Add(i); }
        internal static void Ayirac(ContextMenu m) { m.Items.Add(new Separator { Margin = new Thickness(8, 4, 8, 4), Background = U.Firca(U.C(40, 255, 255, 255)) }); }
        void UygMenu(Oge o)
        {
            var u = o.U; var m = MenuKur(o.Kutu); foreach (var h in u.Pencere.Take(10)) { var q = h; Ekle(m, Pencereler.Baslik(h), () => Pencereler.One(q)); } if (u.Pencere.Count > 0) Ayirac(m);
            if (u.Sabit) Simgeli(m, "\uE77A", "Çubuktan kaldır", () => { sabit.Remove(u); SabitKaydet(); Listele(); }); else Simgeli(m, "\uE718", "Çubuğa sabitle", () => Sabitle(SabitYolu(u), sabit.Count));
            Ekle(m, u.Pencere.Count > 0 ? "Yeni pencere aç" : AdBul(u) + " uygulamasını aç", () => Baslat(u)); if (u.Pencere.Count > 0) Ekle(m, u.Pencere.Count > 1 ? "Bütün pencereleri kapat" : "Pencereyi kapat", () => { foreach (var h in u.Pencere.ToList()) PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); }); m.IsOpen = true;
        }
        static void Simgeli(ContextMenu m, string simge, string ad, Action f) { Ekle(m, ad, f); var i = (MenuItem)m.Items[m.Items.Count - 1]; var t = (UIElement)i.Header; i.Header = null; var s = U.I(simge, 14); s.Foreground = U.Firca(Lamba); i.Header = U.Yatay(s.Pay(0, 0, 9), t); }
        void CubukMenu()
        {
            var m = MenuKur(govde); foreach (var k in Malzeme.Hepsi) { var q = k.Key; Ekle(m, (Kabuk.A.Get("cubuk.malzeme", "sivi") == q ? "● " : "") + k.Value.Ad, () => Kabuk.Istek("ayar:cubuk.malzeme", q)); } Ayirac(m); Ekle(m, "Tüm uygulamaları alta al", Kose.Masaustu); Ekle(m, "Görev görünümü", () => Kabuk.WinTus(0x09)); Ekle(m, "Görev Yöneticisi", () => Kabuk.Ac("taskmgr.exe")); Ekle(m, "Çubuk ayarları", () => Kabuk.Istek("ac", "cubuk"));
            if (Kabuk.A.Get("cubuk.gorevGizle", true)) Ekle(m, "Windows çubuğunu geri getir (Ctrl+Alt+Shift+R)", () => Kabuk.Istek("ayar:cubuk.gorevGizle", false)); Ekle(m, "Cam çubuğu kapat", () => Kabuk.Istek("ayar:cubuk.on", false)); m.IsOpen = true;
        }

        // ---------------- Yer, saklanma, büyüteç ----------------
        double sonUz; double Uzunluk()
        {
            double w = dizi.Width, h = dizi.Height, g = 0; if (sesGen != null) { g = sesGen.Width; sesGen.Width = 0; } foreach (var o in ogeler) Boy(o, Tam); foreach (var o in cikanlar) Boy(o, 0);
            dizi.Width = dizi.Height = double.NaN; dizi.InvalidateMeasure(); dizi.Measure(new Size(5000, 5000)); double s = dik ? dizi.DesiredSize.Height : dizi.DesiredSize.Width; dizi.Width = w; dizi.Height = h; if (sesGen != null) sesGen.Width = g; foreach (var o in ogeler.Concat(cikanlar)) Uygula(o); return s;
        }
        void Boy(Oge o, double len) { if (dik) o.Kutu.Height = len; else o.Kutu.Width = len; }
        public int UstPay(string ekran) { return kenar == "ust" && Kabuk.EkranBul(Kabuk.A.Get("cubuk.ekran", "")).DeviceName == ekran && !sakli ? (int)((boy + 14) * dpi) : 0; }
        public void Yerlestir()
        {
            if (hwnd == IntPtr.Zero) return; var ekran = Kabuk.EkranBul(Kabuk.A.Get("cubuk.ekran", "")); var b = ekran.Bounds; bool gizle = Kabuk.A.Get("cubuk.gorevGizle", true); SetWindowPos(hwnd, new IntPtr(-1), b.X + b.Width / 2, b.Y + b.Height / 2, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE); var src = PresentationSource.FromVisual(this); dpi = src == null ? 1 : src.CompositionTarget.TransformToDevice.M11;
            bool yerAyir = Kabuk.A.Get("cubuk.yer", true) && gizle && Kabuk.A.Get("cubuk.sakla", "akilli") == "yok" && IsVisible; Gorev.YerAyir(hwnd, ref kayitli, kenar, b, yerAyir ? (int)((boy + 16) * dpi) : 0); var alan = gizle || kayitli ? b : ekran.WorkingArea; // Windows çubuğu duruyorsa onun üstüne otur
            sonUz = Uzunluk(); double L = Math.Min(sonUz + 16, (dik ? b.Height : b.Width) / dpi - 24), sinir = (dik ? b.Height : b.Width) / dpi, tam = Math.Min(sinir, Math.Ceiling((L + YAN * 2 + (dik ? 0 : 330)) / 96) * 96), en = dik ? boy + TASMA : tam, yuk = dik ? tam : boy + TASMA; enCok = sinir - 24; Width = en; Height = yuk; int w = (int)Math.Ceiling(en * dpi), h = (int)Math.Ceiling(yuk * dpi), pay = (int)(8 * dpi), x, y;
            if (dik) { x = kenar == "sol" ? alan.Left + pay : alan.Right - pay - w; y = b.Y + (b.Height - h) / 2; } else { x = b.X + (b.Width - w) / 2; y = kenar == "alt" ? alan.Bottom - pay - h : alan.Top + pay; } yer = new System.Drawing.Rectangle(x, y, w, h);
            Golgele(); uz.Hedef = L; if (uz.X < 50 || !IsVisible || sakli || !SystemParameters.ClientAreaAnimation) uz.Atla(L); else if (uz.X != L) Dondur(); var ha = kenar == "sol" ? HorizontalAlignment.Left : kenar == "sag" ? HorizontalAlignment.Right : HorizontalAlignment.Center; var va = dik ? VerticalAlignment.Center : kenar == "ust" ? VerticalAlignment.Top : VerticalAlignment.Bottom; foreach (var e in new FrameworkElement[] { govde, dizi }) { e.HorizontalAlignment = ha; e.VerticalAlignment = va; } rim.CornerRadius = kaplama.CornerRadius = new CornerRadius(Yaricap); kaplama.Background = Gecis(U.C(26, 255, 255, 255), U.C(34, 0, 0, 0), dik); golgeK.HorizontalAlignment = ha; golgeK.VerticalAlignment = va; Govdele();
            double ic = 8; foreach (var q in new[] { dizi }) if (dik) q.RenderTransform = new TranslateTransform(0, ic); else q.RenderTransform = new TranslateTransform(ic, 0); rim.BorderBrush = new LinearGradientBrush(new GradientStopCollection { new GradientStop(U.C(215, 255, 255, 255), 0), new GradientStop(U.C(52, 255, 255, 255), .35), new GradientStop(U.C(28, 255, 255, 255), .72), new GradientStop(U.C(145, 255, 255, 255), 1) }, 75); Oturt(); Kabuk.AdaYerlestir();
        }
        /// <summary>Gövdenin çevresine efektsiz yumuşak gölge: giderek solan ince halkalar.</summary>
        void Golgele()
        {
            var imza = golge + "|" + Yaricap; if ((string)golgeK.Tag == imza) return; golgeK.Tag = imza; golgeK.Children.Clear(); if (golge <= 0) return;
            for (int i = 1; i <= 6; i++) { double a = 1 - (i - 1) / 6.0; golgeK.Children.Add(new Border { Margin = new Thickness(-i, -i + 1, -i, -i - 1), BorderThickness = new Thickness(1), BorderBrush = U.Firca(U.C((byte)(70 * golge * a * a), 0, 0, 0)), CornerRadius = new CornerRadius(Yaricap + i) }); }
        }
        /// <summary>Gövdeyi yayların o anki uzunluğuna getirir.</summary>
        void Govdele()
        {
            double L = Math.Min(enCok, Math.Max(40, uz.X + (dik ? 0 : sg.X))), r = Yaricap; govde.Width = golgeK.Width = dizi.Width = dik ? boy : L; govde.Height = golgeK.Height = dizi.Height = dik ? L : boy; govde.Clip = new RectangleGeometry(new Rect(0, 0, govde.Width, govde.Height), r, r); dizi.Clip = new RectangleGeometry(dik ? new Rect(-TASMA, -8, boy + TASMA * 2, L) : new Rect(-8, -TASMA, L, boy + TASMA * 2));
            if (sesGen != null) { sesGen.Width = Math.Max(0, sg.X); sesGen.Opacity = Math.Max(0, Math.Min(1, (sg.X / Math.Max(1, sesEn) - .15) / .7)); }
        }
        void Oturt()
        {
            int d = (int)Math.Round(sak.X * dpi), x = yer.X + (kenar == "sol" ? -d : kenar == "sag" ? d : 0), y = yer.Y + (kenar == "alt" ? d : kenar == "ust" ? -d : 0); SetWindowPos(hwnd, new IntPtr(-1), x, y, yer.Width, yer.Height, SWP_NOACTIVATE); int gw = (int)Math.Round(govde.Width * dpi), gh = (int)Math.Round(govde.Height * dpi); var t = Kabuk.Parca; var a = Kabuk.A;
            cam.Bicim = new CamBicim { X = dik ? (kenar == "sol" ? x : x + yer.Width - gw) : x + (yer.Width - gw) / 2, Y = dik ? y + (yer.Height - gh) / 2 : kenar == "alt" ? y + yer.Height - gh : y, W = gw, H = gh, R = (int)(rim.CornerRadius.TopLeft * dpi), Kir = !cizim, M = a.Get("cam.goruntude", false) ? Malzeme.Hepsi["duz"] : Malzeme.Bul(a.Get("cubuk.malzeme", "sivi")), Tema = Kabuk.Renk1, A = t == null ? Kabuk.Renk1 : U.M(t.A), B = t == null ? Kabuk.Renk2 : U.M(t.B), Isik = a.Get("cubuk.isik", true) ? a.Get("cubuk.isikGuc", .8) : 0 }; CamMotoru.Uyandir();
        }
        public void Gorunurluk() { bool g = !Kabuk.TamEkran.Contains(Kabuk.EkranBul(Kabuk.A.Get("cubuk.ekran", "")).DeviceName); if (g != IsVisible) { if (g) { Show(); Yerlestir(); } else Hide(); } cam.Gorunur = g && !sakli; }
        /// <summary>İçerik sonradan genişlediyse (hava, saat yazısı, ses) çubuk da ona uysun; yoksa sağ uç kesilir.</summary>
        double sonIcerik; void BoyBak()
        {
            if (cizim || sesAcik || tasinan != null || Panel.Acik) return; double t = 0; foreach (UIElement c in dizi.Children) t += dik ? c.DesiredSize.Height : c.DesiredSize.Width; if (Math.Abs(t - sonIcerik) < 1) return;
            sonIcerik = t; if (Math.Abs(Uzunluk() - sonUz) > 1) Yerlestir();
        }
        DateTime listeAn;
        /// <summary>Saklanma denetimi sık, pencere listesi en çok 900 ms'de bir; pencere olaylarında hemen.</summary>
        void Dongu(bool olay = true)
        {
            if (Kabuk.A.Get("cubuk.gorevGizle", true)) { Tepsi.Tazele(); Gorev.Gizle(); } if (!IsVisible) return; if (tasinan == null && basili == null && !menuAcik && (olay || (DateTime.UtcNow - listeAn).TotalMilliseconds > 850)) { listeAn = DateTime.UtcNow; Listele(); } SistemYaz(); BoyBak(); Hedef(); if (!sakli) SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
        /// <summary>Saklanma: "hep" imleç kenara gelene dek, "akilli" yalnızca bir pencere üstüne gelince.</summary>
        void Hedef()
        {
            var k = Kabuk.A.Get("cubuk.sakla", "akilli"); bool s = false; if (k != "yok" && !menuAcik && !Panel.Acik && !Onizleme.Acik && tasinan == null)
            {
                POINT p; GetCursorPos(out p); var b = Kabuk.EkranBul(Kabuk.A.Get("cubuk.ekran", "")).Bounds; bool kenarda = b.Contains(p.X, p.Y) && !Kosede(p, b) && (kenar == "alt" ? p.Y >= b.Bottom - 3 : kenar == "ust" ? p.Y <= b.Top + 2 : kenar == "sol" ? p.X <= b.Left + 2 : p.X >= b.Right - 3); var alan = GovdeYeri();
                if (kenarda || ustunde && !sakli) gosterene = DateTime.UtcNow.AddMilliseconds(700); bool engel = k == "hep" || Pencereler.Orter(alan); s = engel && DateTime.UtcNow > gosterene;
                if (!hizli && k != "yok") { hizli = true; liste.Interval = TimeSpan.FromMilliseconds(250); }
            }
            else if (hizli) { hizli = false; liste.Interval = TimeSpan.FromMilliseconds(900); }
            if (s == sakli) return; sakli = s; sak.Hedef = s ? boy + 24 + (Kabuk.A.Get("cubuk.gorevGizle", true) ? 0 : 60) : 0; if (!s) cam.Gorunur = IsVisible; Dondur();
        }
        /// <summary>Köşede komut varsa çubuk o köşeden çıkmaya kalkmasın.</summary>
        static bool Kosede(POINT p, System.Drawing.Rectangle b) { return Kose.Gerekli(Kabuk.A) && (p.X < b.Left + 6 || p.X > b.Right - 7) && (p.Y < b.Top + 6 || p.Y > b.Bottom - 7); }
        bool hizli;
        void Dondur() { if (cizim) return; cizim = true; son = TimeSpan.Zero; CompositionTarget.Rendering += Kare; }
        void Kare(object s, EventArgs e)
        {
            var t = ((RenderingEventArgs)e).RenderingTime; if (t == son) return; double dt = son == TimeSpan.Zero ? .016 : Math.Min(.04, (t - son).TotalSeconds); son = t; double es = sak.X; double eu = uz.X + sg.X; bool d = sak.Adim(dt) | uz.Adim(dt) | sg.Adim(dt), kay = es != sak.X; if (eu != uz.X + sg.X) { kay = true; Govdele(); } if (!sesAcik && sg.X == 0 && eu != uz.X && sonraDoldur && !Panel.Acik) Dispatcher.BeginInvoke(new Action(() => { if (hwnd != IntPtr.Zero && sonraDoldur && !sesAcik && !Panel.Acik) { sonraDoldur = false; Doldur(); Yerlestir(); } })); foreach (var o in ogeler) d |= Canlan(o, dt); for (int i = cikanlar.Count - 1; i >= 0; i--) { var o = cikanlar[i]; bool c = Canlan(o, dt); d |= c; if (!c && o.G.Hedef == 0) { uyglar.Children.Remove(o.Kutu); cikanlar.RemoveAt(i); } }
            if (!d) { CompositionTarget.Rendering -= Kare; cizim = false; if (sakli) cam.Gorunur = false; } if (kay || !d) Oturt();
        }
        void Buyut(MouseEventArgs e)
        {
            bool on = e != null && buyut > 0 && Kabuk.A.Get("cubuk.buyutec", true) && SystemParameters.ClientAreaAnimation; bool degis = false; foreach (var o in ogeler) { double h = 1; if (on) { var p = e.GetPosition(o.Kutu); double u = Math.Abs(dik ? p.Y - o.Kutu.ActualHeight / 2 : p.X - o.Kutu.ActualWidth / 2) / (boy * 1.9), en = dik ? p.X : p.Y; if (u < 1 && en > -20 && en < boy + 20) h = 1 + buyut * .6 * (Math.Cos(u * Math.PI) + 1) / 2; } if (Math.Abs(o.S.Hedef - h) > .004) { o.S.Hedef = h; o.Hareketli = true; degis = true; } } if (degis) Dondur();
        }
        public void DeneBuyut(int i) { for (int k = 0; k < ogeler.Count; k++) { ogeler[k].S.Hedef = i < 0 ? 1 : 1 + buyut * .6 * Math.Max(0, 1 - Math.Abs(k - i) / 2.2); ogeler[k].Hareketli = true; } if (i >= 0 && i < ogeler.Count) BalonYaz(AdBul(ogeler[i].U), ogeler[i].Kutu); else balon.Visibility = Visibility.Hidden; Dondur(); }
        void BalonYaz(string s, FrameworkElement hedef)
        {
            var t = U.T(s, 12.5, FontWeights.SemiBold); t.MaxWidth = 260; balon.Child = t; balon.Margin = new Thickness(); balon.Visibility = Visibility.Visible; balon.Measure(new Size(400, 60)); var p = (hedef ?? govde).TranslatePoint(new Point((hedef ?? govde).ActualWidth / 2, (hedef ?? govde).ActualHeight / 2), kok); double w = balon.DesiredSize.Width, h = balon.DesiredSize.Height;
            if (dik) balon.Margin = new Thickness(kenar == "sol" ? boy + 14 : 0, Math.Max(0, p.Y - h / 2), 0, 0); else balon.Margin = new Thickness(Math.Max(0, Math.Min(Width - w, p.X - w / 2)), kenar == "alt" ? TASMA - h - 16 - (Kabuk.A.Get("cubuk.buyutec", true) ? boy * .1 : 0) : boy + 16, 0, 0);
            if (hedef == null) { var q = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) }; q.Tick += (a, b) => { q.Stop(); if (balon.Child == t) balon.Visibility = Visibility.Hidden; }; q.Start(); }
        }

        public void ParcaDegisti() { if (tasinan != null || menuAcik || Panel.Acik || sesAcik) { sonraDoldur = true; if (sesOyn != null && Kabuk.Parca != null) sesOyn.Text = Kabuk.Parca.Playing ? "\uE769" : "\uE768"; return; } Doldur(); Yerlestir(); }
        public void Tazele() { if (Panel.Acik || sesAcik) { sonraDoldur = true; return; } Doldur(); Yerlestir(); }
        bool sonraDoldur; public static List<Uyg> SonSabitler = new List<Uyg>(); readonly Dictionary<string, FrameworkElement> hedefler = new Dictionary<string, FrameworkElement>();
        public void SabitleSona(string yol) { Sabitle(yol, sabit.Count); }

        // ---------------- Paneller ----------------
        System.Drawing.Rectangle GovdeYeri() { int gw = (int)(govde.Width * dpi), gh = (int)(govde.Height * dpi); return new System.Drawing.Rectangle(dik ? (kenar == "sol" ? yer.X : yer.Right - gw) : yer.X + (yer.Width - gw) / 2, dik ? yer.Y + (yer.Height - gh) / 2 : kenar == "alt" ? yer.Bottom - gh : yer.Y, gw, gh); }
        public void PanelAc(string ad)
        {
            if (menuAcik) return; onizAcT.Stop(); Onizleme.Kapat(); sesAcT.Stop(); SesAc(false); bool ara = ad == "ara"; if (ara) { ad = "baslat"; if (Panel.AcikAd == "baslat") return; } var g = GovdeYeri(); Panel.Cubuk = g; var h = g; FrameworkElement e; if (hedefler.TryGetValue(ad, out e) && e.IsVisible) { var q = e.TranslatePoint(new Point(), govde); if (dik) { h.Y = g.Y + (int)(q.Y * dpi); h.Height = (int)(e.ActualHeight * dpi); } else { h.X = g.X + (int)(q.X * dpi); h.Width = (int)(e.ActualWidth * dpi); } } balon.Visibility = Visibility.Hidden;
            Func<Panel, Func<FrameworkElement>, FrameworkElement> sar = (p, f) => { p.Kapaninca += () => { if (sonraDoldur) { sonraDoldur = false; Dispatcher.BeginInvoke(new Action(() => { if (hwnd != IntPtr.Zero && !Panel.Acik) { Doldur(); Yerlestir(); } })); } Dispatcher.BeginInvoke(new Action(() => { if (hwnd != IntPtr.Zero) Hedef(); })); }; return f(); };
            switch (ad)
            {
                case "baslat": var bb = BaslatPaneli.Boyut(); Panel.Degistir(ad, bb.Width, bb.Height, h, kenar, p => sar(p, () => BaslatPaneli.Kur(p, sabit))); break;
                case "ag": Panel.Degistir(ad, 370, 720, h, kenar, p => sar(p, () => AgPaneli.Kur(p, 370))); break;
                case "ses": Panel.Degistir(ad, 400, 760, h, kenar, p => sar(p, () => { var k = new StackPanel { Margin = new Thickness(18, 16, 18, 16) }; k.Children.Add(U.T("Ses karıştırıcı", 19, FontWeights.SemiBold, 1, true).Pay(9, 0, 0, 8)); if (Kabuk.A.Get("cubuk.sesCubugu", true)) k.Children.Add(new SesCubugu(346, 42, 40, Kabuk.A.Get("cubuk.sesBicim", "cubuk"), Kabuk.Renk1, Kabuk.Renk2).Pay(9, 2, 9, 8)); k.Children.Add(Karistirici.Kur(364, Kabuk.Renk2, true, p.Boyutla)); k.Children.Add(U.Yatay(Panel.Bag("Windows ses ayarları", () => { p.Kapa(); Kabuk.Ac("ms-settings:sound"); })).Pay(4, 12)); return k; })); break;
                case "takvim": Panel.Degistir(ad, 42 * 7 + 36, 560, h, kenar, p => sar(p, () => TakvimPaneli.Kur(p))); break;
                case "tepsi": { int n = Math.Max(1, Tepsi.Liste().Count); Panel.Degistir(ad, Math.Max(3, Math.Min(6, (int)Math.Ceiling(Math.Sqrt(n)) + 1)) * 44 + 33, 420, h, kenar, p => sar(p, () => Tepsi.Kur(p))); break; }
            }
            Hedef();
        }
        void BaslatMenusu(UIElement h)
        {
            var m = MenuKur(h); foreach (var x in new[] { new[] { "Yüklü uygulamalar", "ms-settings:appsfeatures" }, new[] { "Güç seçenekleri", "ms-settings:powersleep" }, new[] { "Sistem", "ms-settings:about" }, new[] { "Aygıt Yöneticisi", "devmgmt.msc" }, new[] { "Ağ bağlantıları", "ms-settings:network" }, new[] { "Disk Yönetimi", "diskmgmt.msc" }, null, new[] { "Terminal", "wt.exe" }, new[] { "Görev Yöneticisi", "taskmgr.exe" }, new[] { "Ayarlar", "ms-settings:" }, new[] { "Dosya Gezgini", "explorer.exe" }, null }) { if (x == null) { Ayirac(m); continue; } var q = x; Ekle(m, x[0], () => Kabuk.Ac(q[1])); }
            Ekle(m, "Çalıştır", () => Kabuk.WinTus(0x52)); Ekle(m, "Tüm uygulamaları alta al", Kose.Masaustu); Ayirac(m); BaslatPaneli.GucMenusu(m, () => { }); m.IsOpen = true;
        }
        public void Kapat() { liste.Stop(); onizAcT.Stop(); Onizleme.Kapat(); sesAcT.Stop(); sesKapaT.Stop(); saat.Stop(); ilerle.Stop(); if (kancaH != IntPtr.Zero) UnhookWinEvent(kancaH); if (cizim) { CompositionTarget.Rendering -= Kare; cizim = false; } CamMotoru.Cikar(cam); WinTusu.Ayarla(false); Tepsi.Dur(); Gorev.YerAyir(hwnd, ref kayitli, kenar, System.Drawing.Rectangle.Empty, 0); Gorev.GeriGetir(); hwnd = IntPtr.Zero; Close(); }

        delegate void WinEventProc(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, WinEventProc p, uint pid, uint tid, uint f);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    }
}
