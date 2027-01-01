using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Pervaz
{
    class UygBilgi { public string Ad, Kimlik, Katli; public string Yol { get { return "shell:AppsFolder\\" + Kimlik; } } }

    /// <summary>Kurulu uygulamaların listesi (Windows'un başlat menüsündekiyle aynı kaynak).</summary>
    static class Uygulamalar
    {
        static volatile List<UygBilgi> liste = new List<UygBilgi>(); static DateTime at; static int calisiyor; public static event Action Degisti; public static List<UygBilgi> Hepsi { get { return liste; } }
        public static void Tazele()
        {
            if (DateTime.UtcNow - at < TimeSpan.FromSeconds(40) || Interlocked.Exchange(ref calisiyor, 1) == 1) return;
            var t = new Thread(() =>
            {
                object sh = null; try
                {
                    sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); dynamic f = ((dynamic)sh).NameSpace("shell:AppsFolder"); var l = new List<UygBilgi>(); foreach (dynamic i in f.Items()) { string ad = i.Name, id = i.Path; if (!string.IsNullOrWhiteSpace(ad) && !string.IsNullOrEmpty(id)) l.Add(new UygBilgi { Ad = ad.Trim(), Kimlik = id, Katli = Katla(ad) }); }
                    var tr = StringComparer.Create(new CultureInfo("tr-TR"), true); l = l.Where(x => !x.Kimlik.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !Copluk(x.Katli)).GroupBy(x => x.Katli).Select(x => x.First()).OrderBy(x => x.Ad, tr).ToList(); bool ayni = l.Count == liste.Count && l.Zip(liste, (a, b) => a.Kimlik == b.Kimlik && a.Ad == b.Ad).All(x => x); at = DateTime.UtcNow; if (!ayni) { liste = l; SimgeKuyruk.Isit(Oncelikli(l).Select(x => x.Yol)); var d = Degisti; if (d != null) d(); }
                }
                catch (Exception ex) { Log.Write("uygulama listesi: " + ex.Message); } finally { if (sh != null) Marshal.ReleaseComObject(sh); calisiyor = 0; }
            }) { IsBackground = true, Name = "uygulamalar" }; t.SetApartmentState(ApartmentState.STA); t.Start();
        }
        /// <summary>Simge ısıtmada önce başlatta ve çubukta sabit olanlar.</summary>
        static List<UygBilgi> Oncelikli(List<UygBilgi> l)
        {
            try
            {
                var once = new List<string>(Kabuk.A.Liste("baslat.pins", "")); var c = Cubuk.SonSabitler; if (c != null) once.AddRange(c.Select(x => x.Kimlik)); once.AddRange(new[] { "windows.immersivecontrolpanel", "Microsoft.Windows", "Microsoft.Paint", "Microsoft.ScreenSketch", "MSEdge" }); once.RemoveAll(string.IsNullOrEmpty);
                return l.OrderBy(x => once.Any(o => x.Kimlik.StartsWith(o, StringComparison.OrdinalIgnoreCase)) ? 0 : 1).ToList();
            }
            catch { return l; }
        }
        static bool Copluk(string k) { return k.StartsWith("uninstall") || k.EndsWith(" kaldir") || k.StartsWith("readme") || k.Contains("release notes"); }
        /// <summary>Büyük/küçük harf ve Türkçe harf farkını siler: "Işık" ile "isik" aynı bulunur.</summary>
        public static string Katla(string s) { var b = new StringBuilder(); foreach (var c in s.ToLower(new CultureInfo("tr-TR")).Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(c == 'ı' ? 'i' : c); return b.ToString(); }
        /// <summary>Arama puanı: başından eşleşen, sonra kelime başından, sonra içinde geçen. 0: eşleşmedi.</summary>
        public static double Puan(string ad, string q)
        {
            if (ad == q) return 130; if (ad.StartsWith(q)) return 110 - ad.Length * .2; var k = ad.Split(new[] { ' ', '-', '.', '(', '&' }, StringSplitOptions.RemoveEmptyEntries); if (k.Any(x => x.StartsWith(q))) return 88 - ad.Length * .2; var qk = q.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (qk.Length > 1 && qk.All(x => k.Any(y => y.StartsWith(x)))) return 80; if (q.Length > 1 && string.Concat(k.Select(x => x[0])).StartsWith(q)) return 70; return q.Length > 1 && ad.Contains(q) ? 50 - ad.Length * .1 : 0;
        }
    }

    /// <summary>Başlat menüsü ve arama.</summary>
    static class BaslatPaneli
    {
        class Sonuc { public string Ad, Alt, Tur; public double P; public Func<UIElement> Simge; public Action Ac; public UygBilgi U; public string Yol; }
        static readonly string[] Ayarlar = { // ad | aranan sözler | adres | simge
            "Ekran ayarları|cozunurluk monitor parlaklik gece isigi|ms-settings:display|E7F4", "Ses ayarları|hoparlor mikrofon|ms-settings:sound|E767", "Ağ ve internet|wifi ethernet baglanti|ms-settings:network|E774", "Wi-Fi|kablosuz|ms-settings:network-wifi|E701", "Bluetooth ve cihazlar|kulaklik fare klavye|ms-settings:bluetooth|E702", "Yazıcılar|printer tarayici|ms-settings:printers|E749", "Fare|imlec mouse|ms-settings:mousetouchpad|E962", "Kişiselleştirme|tema renk|ms-settings:personalization|E771", "Arka plan|duvar kagidi|ms-settings:personalization-background|E8B9", "Kilit ekranı||ms-settings:lockscreen|E72E", "Yüklü uygulamalar|program kaldir sil|ms-settings:appsfeatures|E71D", "Varsayılan uygulamalar||ms-settings:defaultapps|E71D", "Başlangıç uygulamaları|acilis|ms-settings:startupapps|E7B5", "Windows Update|guncelleme|ms-settings:windowsupdate|E895", "Güç ve pil|uyku enerji|ms-settings:powersleep|E83F", "Depolama|disk alan temizle|ms-settings:storagesense|EDA2", "Bildirimler|rahatsiz etmeyin|ms-settings:notifications|EA8F", "Tarih ve saat||ms-settings:dateandtime|E823", "Dil ve klavye|bolge turkce|ms-settings:regionlanguage|F2B7", "Hesaplar|kullanici parola oturum|ms-settings:yourinfo|E77B", "Gizlilik ve güvenlik|izin|ms-settings:privacy|E72E", "Windows Güvenliği|defender virus|windowsdefender:|EA18", "Oyun modu||ms-settings:gaming-gamemode|E7FC", "Erişilebilirlik|buyutec|ms-settings:easeofaccess|E776", "Sistem hakkında|ozellik islemci ram bilgisayar|ms-settings:about|E946", "VPN||ms-settings:network-vpn|E705", "Denetim Masası|kontrol paneli|control.exe|E713", "Görev Yöneticisi|islem|taskmgr.exe|E9D9", "Aygıt Yöneticisi|surucu|devmgmt.msc|E772", "Disk Yönetimi|bolum|diskmgmt.msc|EDA2", "Kayıt Defteri|regedit|regedit.exe|E70B", "Komut İstemi|cmd terminal|cmd.exe|E756", "PowerShell|terminal|powershell.exe|E756", "Ekran alıntısı|goruntu screenshot|ms-screenclip:|E8C6", "Geri dönüşüm kutusu|cop|shell:RecycleBinFolder|E74D" };
        static string sonArama = "";

        /// <summary>Menünün boyu: baslat.boyut ayarı (kucuk, orta, buyuk).</summary>
        public static Size Boyut() { var b = Kabuk.A.Get("baslat.boyut", "orta"); return b == "kucuk" ? new Size(660, 580) : b == "buyuk" ? new Size(880, 740) : new Size(760, 660); }
        static Color Lamba { get { return Cubuk.Lamba; } }
        static Border Kart(UIElement ic, double r = 18) { return new Border { Child = ic, CornerRadius = new CornerRadius(r), Background = Cubuk.Gecis(U.C(20, 255, 255, 255), U.C(9, 255, 255, 255)), BorderThickness = new Thickness(1), BorderBrush = Cubuk.Gecis(U.C(34, 255, 255, 255), U.C(8, 255, 255, 255)) }; }
        static FrameworkElement Bolum(string ad) { var t = U.T(ad, 13.5, FontWeights.SemiBold, .95, true); return U.Yatay(new Border { Width = 3, Height = 13, CornerRadius = new CornerRadius(2), Background = U.Firca(Lamba), VerticalAlignment = VerticalAlignment.Center }.Pay(0, 1, 8), t); }

        public static FrameworkElement Kur(Panel p, IEnumerable<Uyg> sabitler)
        {
            var boyut = Boyut(); double GEN = boyut.Width, YUK = boyut.Height; Uygulamalar.Tazele(); var kok = new DockPanel { Width = GEN, Height = YUK, LastChildFill = true }; var d = p.Dispatcher; bool kapali = false; int surum = 0;
            var isik = new RadialGradientBrush(U.C(26, 255, 196, 107), U.C(0, 255, 196, 107)) { Center = new Point(.5, 0), GradientOrigin = new Point(.5, 0), RadiusX = .7, RadiusY = .45 }; isik.Freeze(); var zemin = new Grid(); zemin.Children.Add(new Border { Background = Cubuk.Gecis(U.C(96, 12, 14, 22), U.C(160, 10, 12, 19)) }); zemin.Children.Add(new Border { Background = isik }); zemin.Children.Add(kok);
            // arama kutusu
            var kutu = new TextBox { Background = Brushes.Transparent, Foreground = Brushes.White, CaretBrush = U.Firca(Lamba), BorderThickness = new Thickness(0), FontSize = 15.5, FontFamily = U.Yazi, VerticalContentAlignment = VerticalAlignment.Center, SelectionBrush = U.Firca(U.C(255, 255, 196, 107)), MaxLength = 200, FocusVisualStyle = null, Template = Bos }; System.Windows.Automation.AutomationProperties.SetName(kutu, "Ara");
            var ipucu = U.T("Uygulama, dosya, ayar ya da internet", 15.5, null, .5); ipucu.IsHitTestVisible = false; var kg = new Grid(); kg.Children.Add(ipucu.Pay(3)); kg.Children.Add(kutu); var ks = U.I("\uE721", 17, .85).Pay(18, 0, 12); var kd = new DockPanel(); DockPanel.SetDock(ks, Dock.Left); kd.Children.Add(ks); kd.Children.Add(kg); var kb = new Border { Height = 50, CornerRadius = new CornerRadius(17), Background = U.Zemin(.08), BorderBrush = U.Zemin(.14), BorderThickness = new Thickness(1.4), Margin = new Thickness(18, 18, 18, 14), Child = kd }; kb.MouseLeftButtonDown += (s, e) => kutu.Focus(); DockPanel.SetDock(kb, Dock.Top); kok.Children.Add(kb);
            kutu.GotKeyboardFocus += (s, e) => { kb.BorderBrush = U.Firca(U.Al(Lamba, .75)); kb.Background = U.Zemin(.12); ks.Foreground = U.Firca(Lamba); ks.Opacity = 1; }; kutu.LostKeyboardFocus += (s, e) => { kb.BorderBrush = U.Zemin(.14); kb.Background = U.Zemin(.08); ks.ClearValue(TextBlock.ForegroundProperty); ks.Opacity = .85; };
            var alt = Altlik(p); DockPanel.SetDock(alt, Dock.Bottom); kok.Children.Add(alt); var orta = new Grid { Margin = new Thickness(18, 0, 18, 0) }; kok.Children.Add(orta); FrameworkElement ev = null; var sonuclar = new List<Sonuc>(); var satirlar = new List<Dugme>(); int secili = 0; List<Sonuc> dosyalar = new List<Sonuc>();
            Action<Action> ac = f => { p.Kapa(); f(); };

            Action evKur = () => { U.Kat = Colors.White; ev = Ev(p, sabitler, ac, GEN - 36); if (kutu.Text.Trim() == "") { orta.Children.Clear(); orta.Children.Add(ev); } };
            Action<int> sec = i => { if (satirlar.Count == 0) return; secili = Math.Max(0, Math.Min(satirlar.Count - 1, i)); for (int k = 0; k < satirlar.Count; k++) { satirlar[k].Secili = k == secili; satirlar[k].BorderBrush = k == secili ? U.Firca(U.Al(Lamba, .8)) : Brushes.Transparent; } satirlar[secili].BringIntoView(); };
            Action goster = () =>
            {
                U.Kat = Colors.White; var ham = kutu.Text.Trim(); var q = Uygulamalar.Katla(ham); sonuclar.Clear(); satirlar.Clear(); var l = new List<Sonuc>();
                foreach (var u in Uygulamalar.Hepsi) { var x = u; double pu = Uygulamalar.Puan(u.Katli, q); if (pu > 0) l.Add(new Sonuc { Ad = u.Ad, Alt = "Uygulama", Tur = "Uygulamalar", P = pu + 5, U = u, Simge = () => SimgeKuyruk.Resim(x.Yol, 28), Ac = () => Kabuk.Ac(x.Yol) }); }
                foreach (var a in Ayarlar) { var b = a.Split('|'); double pu = Math.Max(Uygulamalar.Puan(Uygulamalar.Katla(b[0]), q), q.Length > 2 && b[1].Split(' ').Any(x => x.StartsWith(q)) ? 60 : 0); if (pu > 0) l.Add(new Sonuc { Ad = b[0], Alt = "Ayar", Tur = "Ayarlar", P = pu - 12, Simge = () => U.I(((char)Convert.ToInt32(b[3], 16)).ToString(), 18), Ac = () => Kabuk.Ac(b[2]) }); }
                double sayi; if (Hesap.Dene(ham, out sayi)) { var y = Math.Round(sayi, 10).ToString("#,0.##########", new CultureInfo("tr-TR")); l.Add(new Sonuc { Ad = y, Alt = ham + ", kopyalamak için seç", Tur = "Hesap", P = 200, Simge = () => U.I("\uE8EF", 18), Ac = () => { try { Clipboard.SetText(y); } catch { } } }); }
                try { var yol = Environment.ExpandEnvironmentVariables(ham.Trim('"')); if (yol.Length > 2 && Path.IsPathRooted(yol) && (File.Exists(yol) || Directory.Exists(yol))) l.Add(new Sonuc { Ad = yol, Alt = "Aç", Tur = "Dosyalar", P = 190, Yol = yol, Simge = () => SimgeKuyruk.Resim(yol, 28), Ac = () => Kabuk.Ac(yol) }); } catch { }
                var eni = l.OrderByDescending(x => x.P).ToList(); var sirali = eni.Take(1).ToList(); sirali.AddRange(eni.Skip(1).Where(x => x.Tur == "Uygulamalar").Take(6)); sirali.AddRange(eni.Skip(1).Where(x => x.Tur == "Ayarlar").Take(4)); sirali.AddRange(dosyalar.Take(7));
                var net = new Sonuc { Ad = "İnternette ara: " + ham, Alt = "Tarayıcıda açılır", Tur = "İnternet", Simge = () => U.I("\uE774", 18), Ac = () => Kabuk.Ac(AramaAdresi(ham)) }; bool adres = System.Text.RegularExpressions.Regex.IsMatch(ham, @"^(https?://)?([a-z0-9-]+\.)+[a-z]{2,}(/\S*)?$", System.Text.RegularExpressions.RegexOptions.IgnoreCase); if (adres) { net.Ad = ham; net.Alt = "Siteyi aç"; net.Ac = () => Kabuk.Ac(ham.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? ham : "https://" + ham); } if (adres && (sirali.Count == 0 || sirali[0].P < 100)) sirali.Insert(0, net); else sirali.Add(net);
                var sp = new StackPanel(); string tur = null; for (int i = 0; i < sirali.Count; i++)
                {
                    var s = sirali[i]; if (i == 0) sp.Children.Add(Bolum("En iyi sonuç").Pay(4, 2, 0, 8)); else if (s.Tur != tur) sp.Children.Add(Bolum(s.Tur).Pay(4, 12, 0, 6)); tur = i == 0 ? null : s.Tur;
                    var r = i == 0 ? EnIyi(p, s, ac, evKur) : Panel.Satir(s.Simge(), s.Ad, s.Tur == "Dosyalar" || s.Tur == "İnternet" ? s.Alt : null, s.Tur == "Dosyalar" || s.Tur == "İnternet" ? 48 : 40); r.BorderThickness = new Thickness(1.4); r.BorderBrush = Brushes.Transparent; r.On(() => ac(s.Ac)); if (s.U != null) SagTik(r, p, s.U, evKur); sp.Children.Add(r.Pay(0, 0, 8, i == 0 ? 0 : 2)); satirlar.Add(r); sonuclar.Add(s);
                }
                orta.Children.Clear(); orta.Children.Add(Panel.Kaydir(sp)); sec(0);
            };
            var bekle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(170) }; bekle.Tick += (s, e) => { bekle.Stop(); var q = kutu.Text.Trim(); int v = surum; double bos; if (q.Length < 2 || Hesap.Dene(q, out bos)) return; Task.Run(() => { var f = Dosyalar.Ara(q); d.BeginInvoke(new Action(() => { if (kapali || v != surum) return; dosyalar = f.Select(x => new Sonuc { Ad = Path.GetFileName(x), Alt = Path.GetDirectoryName(x), Tur = "Dosyalar", Yol = x, Simge = () => SimgeKuyruk.Resim(x, 26), Ac = () => Kabuk.Ac(x) }).ToList(); int k = secili; goster(); sec(k); })); }); };
            kutu.TextChanged += (s, e) => { surum++; ipucu.Visibility = kutu.Text == "" ? Visibility.Visible : Visibility.Hidden; sonArama = kutu.Text; bekle.Stop(); if (kutu.Text.Trim() == "") { dosyalar.Clear(); satirlar.Clear(); sonuclar.Clear(); orta.Children.Clear(); if (ev == null) evKur(); else orta.Children.Add(ev); return; } dosyalar.Clear(); goster(); bekle.Start(); };
            p.Tus = e => { if (e.Key == Key.Down) { sec(secili + 1); e.Handled = satirlar.Count > 0; } else if (e.Key == Key.Up) { sec(secili - 1); e.Handled = satirlar.Count > 0; } else if (e.Key == Key.Enter && satirlar.Count > 0) { e.Handled = true; var s = sonuclar[secili]; ac(s.Ac); } else if (e.Key == Key.Escape && kutu.Text != "") { e.Handled = true; kutu.Text = ""; } };
            Action degis = () => d.BeginInvoke(new Action(() => { if (kapali) return; if (kutu.Text.Trim() == "") evKur(); else { ev = null; goster(); } })); Uygulamalar.Degisti += degis; p.Kapaninca += () => { kapali = true; bekle.Stop(); Uygulamalar.Degisti -= degis; }; evKur();
            var buyu = new ScaleTransform(1, 1); zemin.RenderTransform = buyu; zemin.RenderTransformOrigin = new Point(.5, Kabuk.A.Get("cubuk.kenar", "alt") == "ust" ? 0 : 1); if (SystemParameters.ClientAreaAnimation) { var a = new System.Windows.Media.Animation.DoubleAnimation(.965, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = new System.Windows.Media.Animation.QuinticEase() }; buyu.BeginAnimation(ScaleTransform.ScaleXProperty, a); buyu.BeginAnimation(ScaleTransform.ScaleYProperty, a); }
            kok.Loaded += (s, e) => d.BeginInvoke(DispatcherPriority.Input, new Action(() => { kutu.Focus(); Keyboard.Focus(kutu); })); Kutu = kutu; return zemin;
        }
        /// <summary>En iyi eşleşme: büyük simge, ad ve hızlı eylemler.</summary>
        static Dugme EnIyi(Panel p, Sonuc s, Action<Action> ac, Action yenile)
        {
            var simge = s.U != null ? SimgeKuyruk.Resim(s.U.Yol, 40, 64) : s.Yol != null ? SimgeKuyruk.Resim(s.Yol, 40, 64) : s.Simge(); var yazi = simge as TextBlock; if (yazi != null) { yazi.FontSize = 26; yazi.Foreground = U.Firca(Lamba); }
            var kutu = new Grid { Width = 60, Height = 60 }; kutu.Children.Add(Cubuk.Karo(60, "hafif", 16, .5)); kutu.Children.Add(simge);
            var eylem = U.Yatay(); eylem.Pay(0, 9, 0, 0); Action<string, Action, bool> ekle = (ad, f, ana) => { var t = U.T(ad, 12.5, FontWeights.SemiBold); if (ana) t.Foreground = U.Firca(U.C(255, 30, 22, 10)); var b = new Dugme(t.Pay(14, 0, 14), 0, 30, 10, ana ? 0 : .1, ana ? 0 : .12).On(f); if (ana) b.Background = U.Firca(Lamba); eylem.Children.Add(b.Pay(0, 0, 8)); };
            ekle(s.Tur == "Hesap" ? "Kopyala" : "Aç", () => ac(s.Ac), true);
            if (s.U != null) { var u = s.U; ekle("Yönetici olarak", () => ac(() => Kabuk.Ac(u.Yol, null, "runas")), false); ekle("Çubuğa sabitle", () => Kabuk.Sabitle(u.Yol), false); }
            else if (s.Tur == "Dosyalar" && s.Yol != null) { var y = s.Yol; ekle("Klasörü aç", () => ac(() => Kabuk.Ac("explorer.exe", "/select,\"" + y + "\"")), false); }
            var metin = U.Dikey(U.T(s.Ad, 18, FontWeights.SemiBold, 1, true), U.T(s.Alt, 12, null, .65), eylem); metin.Margin = new Thickness(16, 0, 0, 0);
            var o = new DockPanel { Margin = new Thickness(14, 0, 14, 0) }; DockPanel.SetDock(kutu, Dock.Left); o.Children.Add(kutu); o.Children.Add(metin); var d = new Dugme(o, 0, 112, 18, .07, .07); System.Windows.Automation.AutomationProperties.SetName(d, s.Ad); return d;
        }
        /// <summary>Denemeler için açık panelin arama kutusu.</summary>
        public static TextBox Kutu;
        static readonly ControlTemplate Bos = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='TextBox'><ScrollViewer x:Name='PART_ContentHost' VerticalAlignment='Center' Background='Transparent'/></ControlTemplate>");
        static string AramaAdresi(string q) { var m = Kabuk.A.Get("baslat.motor", "google"); return (m == "bing" ? "https://www.bing.com/search?q=" : m == "duckduckgo" ? "https://duckduckgo.com/?q=" : "https://www.google.com/search?q=") + Uri.EscapeDataString(q); }

        // ---------------- Boşken görünen sayfa ----------------
        static List<string> Sabitler(IEnumerable<Uyg> cubuk)
        {
            if (Kabuk.A.Raw("baslat.pins") != null) return Kabuk.A.Liste("baslat.pins", ""); var h = Uygulamalar.Hepsi; if (h.Count == 0) return new List<string>(); var l = new List<string>(); foreach (var c in cubuk) { var ad = Uygulamalar.Katla(c.Ad); var u = h.FirstOrDefault(x => c.Kimlik != "" && string.Equals(x.Kimlik, c.Kimlik, StringComparison.OrdinalIgnoreCase)) ?? h.FirstOrDefault(x => x.Katli == ad); if (u != null && !l.Contains(u.Kimlik)) l.Add(u.Kimlik); }
            foreach (var a in new[] { "windows.immersivecontrolpanel", "Microsoft.WindowsCalculator", "Microsoft.WindowsStore", "Microsoft.Windows.Photos", "Microsoft.WindowsNotepad", "Microsoft.Paint", "Microsoft.ScreenSketch", "Microsoft.WindowsTerminal", "Microsoft.WindowsCamera", "MSEdge" }) { if (l.Count >= 15) break; var u = h.FirstOrDefault(x => x.Kimlik.StartsWith(a, StringComparison.OrdinalIgnoreCase)); if (u != null && !l.Contains(u.Kimlik)) l.Add(u.Kimlik); } return l;
        }
        static FrameworkElement Ev(Panel p, IEnumerable<Uyg> cubuk, Action<Action> ac, double en)
        {
            bool liste = Kabuk.A.Get("baslat.liste", true); int sutun = (int)Math.Max(3, Math.Min(8, Math.Round(Kabuk.A.Get("baslat.sutun", 5.0)))); double solEn = liste ? (en >= 700 ? 262 : 224) : 0;
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(solEn) }); g.ColumnDefinitions.Add(new ColumnDefinition()); Action yenile = () => p.Dispatcher.BeginInvoke(new Action(() => { if (Panel.Simdiki == p) { var k = g.Parent as Grid; if (k != null) { U.Kat = Colors.White; k.Children.Clear(); k.Children.Add(Ev(p, cubuk, ac, en)); } } }));
            if (liste)
            {
                var sol = new StackPanel(); var resimler = new List<Image>(); char harf = '\0'; foreach (var u in Uygulamalar.Hepsi) { var x = u; char h = char.ToUpper(u.Ad[0], new CultureInfo("tr-TR")); if (!char.IsLetter(h)) h = '#'; if (h != harf) { harf = h; var ht = U.T(h.ToString(), 12.5, FontWeights.Bold, 1, true); ht.Foreground = U.Firca(Lamba); sol.Children.Add(ht.Pay(14, sol.Children.Count == 0 ? 0 : 10, 0, 3)); } var im = new Image { Width = 24, Height = 24, Tag = u.Yol }; resimler.Add(im); var r = Panel.Satir(im, u.Ad, null, 38); r.On(() => ac(() => Kabuk.Ac(x.Yol))); SagTik(r, p, u, yenile); sol.Children.Add(r.Pay(0, 0, 3, 1)); }
                if (Uygulamalar.Hepsi.Count == 0) sol.Children.Add(U.T("Uygulamalar okunuyor", 13, null, .6).Pay(11, 6)); var ks = Panel.Kaydir(sol); ks.Margin = new Thickness(5, 0, 3, 0); var sd = new DockPanel(); var sb = Bolum("Tüm uygulamalar").Pay(14, 12, 0, 8); DockPanel.SetDock(sb, Dock.Top); sd.Children.Add(sb); sd.Children.Add(ks); var kart = Kart(sd); kart.Margin = new Thickness(0, 0, 14, 0); g.Children.Add(kart);
                Action gorunen = () => { foreach (var im in resimler) if (im.Tag != null && im.IsLoaded) { double y = im.TranslatePoint(new Point(), ks).Y; if (y > -80 && y < ks.ViewportHeight + 160) { RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); SimgeKuyruk.Iste((string)im.Tag, 64, im); im.Tag = null; } } }; ks.ScrollChanged += (s, e) => gorunen(); ks.Loaded += (s, e) => gorunen();
            }
            var sag = new StackPanel(); var sagKay = Panel.Kaydir(sag); Grid.SetColumn(sagKay, 1); g.Children.Add(sagKay); sag.Children.Add(Bolum("Sabitlenenler").Pay(4, 4, 0, 10)); double sagEn = en - solEn - 10, gen = Math.Floor(sagEn / sutun), karo = Math.Min(56, gen - 16); var w = new WrapPanel { Width = gen * sutun, HorizontalAlignment = HorizontalAlignment.Left }; sag.Children.Add(w); string stil = Kabuk.A.Get("cubuk.karo", "hafif");
            foreach (var k in Sabitler(cubuk).Take(sutun * 4)) { var u = Uygulamalar.Hepsi.FirstOrDefault(x => x.Kimlik == k); if (u == null) continue; var ad = U.T(u.Ad, 11.5, null, .92); ad.TextAlignment = TextAlignment.Center; ad.HorizontalAlignment = HorizontalAlignment.Center; ad.MaxWidth = gen - 8; ad.TextWrapping = TextWrapping.Wrap; ad.MaxHeight = 31; var kk = new Grid { Width = karo, Height = karo, HorizontalAlignment = HorizontalAlignment.Center }; var alt = Cubuk.Karo(karo, stil, karo * .28, .5); if (alt != null) kk.Children.Add(alt); kk.Children.Add(SimgeKuyruk.Resim(u.Yol, Math.Round(karo * (alt == null ? .72 : .62)), 64)); var ic = U.Dikey(kk, ad.Pay(0, 7)); ic.VerticalAlignment = VerticalAlignment.Top; ic.Pay(0, 8); var d = new Dugme(ic, gen, karo + 50, 16, 0, .1, u.Ad); d.On(() => ac(() => Kabuk.Ac(u.Yol))); SagTik(d, p, u, yenile); w.Children.Add(d); }
            if (Kabuk.A.Get("baslat.son", true)) { var l = Dosyalar.Son(6); if (l.Count > 0) { sag.Children.Add(Bolum("Son açılanlar").Pay(4, 14, 0, 8)); var s = new WrapPanel { Width = sagEn - 8 }; foreach (var f in l) { var q = f; var r = Panel.Satir(SimgeKuyruk.Resim(f, 24, 48), Path.GetFileNameWithoutExtension(f), null, 40); r.Width = Math.Floor((sagEn - 10) / 2); r.On(() => ac(() => Kabuk.Ac(q))); s.Children.Add(r); } var kart = Kart(s.Pay(3, 4, 0, 4), 16); kart.HorizontalAlignment = HorizontalAlignment.Left; sag.Children.Add(kart); } } return g;
        }
        static void SagTik(Dugme r, Panel p, UygBilgi u, Action yenile)
        {
            r.MouseRightButtonUp += (s, e) =>
            {
                e.Handled = true; var m = p.Menu(r); var l = Sabitler(Cubuk.SonSabitler); bool var_ = l.Contains(u.Kimlik); Cubuk.Ekle(m, "Aç", () => { p.Kapa(); Kabuk.Ac(u.Yol); }); Cubuk.Ekle(m, "Yönetici olarak çalıştır", () => { p.Kapa(); Kabuk.Ac(u.Yol, null, "runas"); }); Cubuk.Ayirac(m);
                Cubuk.Ekle(m, var_ ? "Başlattan kaldır" : "Başlata sabitle", () => { if (var_) l.Remove(u.Kimlik); else l.Add(u.Kimlik); Kabuk.A.Yaz("baslat.pins", l.Cast<object>().ToArray()); Kabuk.Istek("ayar:baslat.pins", l.ToArray()); yenile(); }); Cubuk.Ekle(m, "Çubuğa sabitle", () => Kabuk.Sabitle(u.Yol)); Cubuk.Ayirac(m); Cubuk.Ekle(m, "Kaldır ya da değiştir", () => { p.Kapa(); Kabuk.Ac("ms-settings:appsfeatures"); }); m.IsOpen = true;
            };
        }
        static FrameworkElement Altlik(Panel p)
        {
            var o = new DockPanel { Margin = new Thickness(18, 0, 18, 0), Height = 40 }; var guc = new Dugme(U.I("\uE7E8", 17), 40, 40, 14, .06, .14, "Güç"); guc.On(() => { var m = p.Menu(guc); GucMenusu(m, p.Kapa); m.IsOpen = true; }); DockPanel.SetDock(guc, Dock.Right); o.Children.Add(guc);
            foreach (var k in new[] { new[] { "\uE713", "Ayarlar", "ms-settings:" }, new[] { "\uE8B9", "Resimler", "shell:My Pictures" }, new[] { "\uE896", "İndirilenler", "shell:Downloads" }, new[] { "\uE8A5", "Belgeler", "shell:Personal" } }) { var q = k; var b = new Dugme(U.I(k[0], 17, .85), 40, 40, 14, 0, .14, k[1]).On(() => { p.Kapa(); Kabuk.Ac(q[2]); }); DockPanel.SetDock(b, Dock.Right); o.Children.Add(b.Pay(0, 0, 4)); }
            var ad = Environment.UserName; var bas = U.T(ad.Substring(0, 1).ToUpper(new CultureInfo("tr-TR")), 14, FontWeights.Bold); bas.HorizontalAlignment = HorizontalAlignment.Center; bas.Foreground = U.Firca(U.C(255, 30, 22, 10)); var kul = new Dugme(U.Yatay(new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = Cubuk.Gecis(U.C(255, 255, 214, 148), Lamba), Child = bas }.Pay(6, 0, 10), U.T(ad, 13, FontWeights.SemiBold).Pay(0, 0, 14)), 0, 40, 14, 0, .12, "Hesap ayarları").On(() => { p.Kapa(); Kabuk.Ac("ms-settings:yourinfo"); }); kul.HorizontalAlignment = HorizontalAlignment.Left; o.Children.Add(kul); return new Border { Child = o, BorderThickness = new Thickness(0, 1, 0, 0), BorderBrush = U.Firca(U.C(28, 255, 255, 255)), Background = U.Firca(U.C(40, 0, 0, 0)), Padding = new Thickness(0, 11, 0, 12), Margin = new Thickness(0, 12, 0, 0) };
        }
        public static void GucMenusu(ContextMenu m, Action once)
        {
            Cubuk.Ekle(m, "Kilitle", () => { once(); LockWorkStation(); }); Cubuk.Ekle(m, "Uyku", () => { once(); Task.Run(() => SetSuspendState(false, false, false)); }); Cubuk.Ekle(m, "Oturumu kapat", () => { once(); Kapanis("/l"); }); Cubuk.Ekle(m, "Yeniden başlat", () => { once(); Kapanis("/r /t 0"); }); Cubuk.Ekle(m, "Bilgisayarı kapat", () => { once(); Kapanis("/s /hybrid /t 0"); });
        }
        static void Kapanis(string a) { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), a) { UseShellExecute = false, CreateNoWindow = true }); } catch (Exception ex) { Log.Write("guc: " + ex.Message); } }
        [DllImport("user32.dll")] static extern bool LockWorkStation();
        [DllImport("powrprof.dll")] static extern bool SetSuspendState(bool h, bool f, bool w);
    }

    /// <summary>Dosya araması Windows Arama dizinini kullanır; Pervaz diski kendisi taramaz.</summary>
    static class Dosyalar
    {
        static bool kapali;
        public static List<string> Ara(string q)
        {
            var l = new List<string>(); if (kapali) return l; var k = System.Text.RegularExpressions.Regex.Split(q, @"[^\p{L}\p{N}_]+").Where(x => x != "").Take(5).ToList(); if (k.Count == 0) return l;
            try
            {
                using (var c = new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows'")) using (var m = c.CreateCommand())
                {
                    c.Open(); m.CommandTimeout = 4; m.CommandText = "SELECT TOP 40 System.ItemPathDisplay FROM SystemIndex WHERE scope='file:' AND " + string.Join(" AND ", k.Select(x => "CONTAINS(System.FileName, '\"" + x + "*\"')")) + " ORDER BY System.DateModified DESC"; // k yalnızca harf ve rakam içerir
                    using (var r = m.ExecuteReader()) while (r.Read() && l.Count < 8) { var y = r[0] as string; if (y != null && !y.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) && y.IndexOf("\\AppData\\", StringComparison.OrdinalIgnoreCase) < 0 && y.IndexOf("\\.") < 0 && y.IndexOf("\\node_modules\\", StringComparison.OrdinalIgnoreCase) < 0) l.Add(y); }
                }
            }
            catch (InvalidOperationException ex) { kapali = true; Log.Write("dosya aramasi yok: " + ex.Message); } catch (Exception ex) { Log.Write("dosya aramasi: " + ex.Message); }
            return l;
        }
        public static List<string> Son(int n) { try { return new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Recent)).GetFiles("*.lnk").Where(f => Path.GetFileNameWithoutExtension(f.Name).Contains(".")).OrderByDescending(f => f.LastWriteTimeUtc).Take(n).Select(f => f.FullName).ToList(); } catch { return new List<string>(); } }
    }

    /// <summary>Arama kutusuna yazılan dört işlemi hesaplar.</summary>
    static class Hesap
    {
        public static bool Dene(string s, out double r)
        {
            r = 0; if (s.Length < 3 || !System.Text.RegularExpressions.Regex.IsMatch(s, @"^[\d\s\.,+\-*/x×÷()%^]+$") || !System.Text.RegularExpressions.Regex.IsMatch(s, @"\d\s*[+\-*/x×÷%^]\s*[\d(.\-]")) return false; var t = s.Replace(" ", "").Replace(',', '.').Replace('x', '*').Replace('×', '*').Replace('÷', '/'); int i = 0; try { r = Topla(t, ref i); return i == t.Length && !double.IsNaN(r) && !double.IsInfinity(r); } catch { return false; }
        }
        static double Topla(string s, ref int i) { double v = Carp(s, ref i); while (i < s.Length && (s[i] == '+' || s[i] == '-')) { char o = s[i++]; double b = Carp(s, ref i); v = o == '+' ? v + b : v - b; } return v; }
        static double Carp(string s, ref int i) { double v = Us(s, ref i); while (i < s.Length && (s[i] == '*' || s[i] == '/' || s[i] == '%')) { char o = s[i++]; double b = Us(s, ref i); v = o == '*' ? v * b : o == '/' ? v / b : v % b; } return v; }
        static double Us(string s, ref int i) { double v = Tek(s, ref i); if (i < s.Length && s[i] == '^') { i++; v = Math.Pow(v, Us(s, ref i)); } return v; }
        static double Tek(string s, ref int i) { if (s[i] == '-') { i++; return -Tek(s, ref i); } if (s[i] == '(') { i++; double v = Topla(s, ref i); if (s[i] != ')') throw new FormatException(); i++; return v; } int b = i; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++; return double.Parse(s.Substring(b, i - b), CultureInfo.InvariantCulture); }
    }

    /// <summary>Saate basınca açılan aylık takvim.</summary>
    static class TakvimPaneli
    {
        public static FrameworkElement Kur(Panel p)
        {
            var tr = new CultureInfo("tr-TR"); const double H = 42; var kok = new StackPanel { Width = H * 7, Margin = new Thickness(18, 16, 18, 16) }; var ay = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); Action ciz = null; ciz = () =>
            {
                U.Kat = Colors.White; kok.Children.Clear(); kok.Children.Add(U.T(DateTime.Today.ToString("d MMMM dddd", tr), 19, FontWeights.SemiBold, 1, true).Pay(6, 0, 0, 10)); var b = new DockPanel { Margin = new Thickness(6, 0, 0, 6) }; var ile = new Dugme(U.I("\uE76C", 13), 34, 32, 10, 0, .14, "Sonraki ay").On(() => { ay = ay.AddMonths(1); ciz(); p.Boyutla(); }); var ger = new Dugme(U.I("\uE76B", 13), 34, 32, 10, 0, .14, "Önceki ay").On(() => { ay = ay.AddMonths(-1); ciz(); p.Boyutla(); }); DockPanel.SetDock(ile, Dock.Right); DockPanel.SetDock(ger, Dock.Right); b.Children.Add(ile); b.Children.Add(ger); b.Children.Add(U.T(ay.ToString("MMMM yyyy", tr), 14, FontWeights.SemiBold)); kok.Children.Add(b);
                var w = new WrapPanel(); kok.Children.Add(w); foreach (var g in new[] { "Pt", "Sa", "Ça", "Pe", "Cu", "Ct", "Pz" }) { var t = U.T(g, 11.5, null, .55); t.Width = H; t.TextAlignment = TextAlignment.Center; w.Children.Add(t.Pay(0, 0, 0, 4)); }
                var bas = ay.AddDays(-(((int)ay.DayOfWeek + 6) % 7)); int n = bas.AddDays(35) < ay.AddMonths(1) ? 42 : 35; for (int i = 0; i < n; i++) { var g = bas.AddDays(i); bool bu = g == DateTime.Today; var t = U.T(g.Day.ToString(), 13, bu ? FontWeights.Bold : FontWeights.Normal, g.Month == ay.Month ? 1 : .35); t.HorizontalAlignment = HorizontalAlignment.Center; var k = new Border { Width = H - 6, Height = 34, CornerRadius = new CornerRadius(12), Margin = new Thickness(3, 1, 3, 1), Child = t }; if (bu) { k.Background = U.Firca(Kabuk.Renk2); t.Foreground = U.Firca(U.C(255, 18, 20, 28)); } w.Children.Add(k); }
                kok.Children.Add(U.Yatay(Panel.Bag("Bildirimler", () => { p.Kapa(); Kabuk.WinTus(0x4E); }).Pay(0, 0, 8), Panel.Bag("Tarih ve saat ayarları", () => { p.Kapa(); Kabuk.Ac("ms-settings:dateandtime"); })).Pay(4, 12));
            }; ciz(); return kok;
        }
    }
}
