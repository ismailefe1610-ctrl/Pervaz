// Pervaz kurulum ve kaldırma programı. Yönetici izni istemez; yalnızca oturum açan kullanıcı için kurar.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;
using Path = System.IO.Path;

[assembly: AssemblyTitle("Pervaz Kurulumu")]
[assembly: AssemblyProduct("Pervaz")]
[assembly: AssemblyDescription("Pervaz canlı duvar kağıdı kurulumu")]
[assembly: AssemblyVersion("1.7.0.0")]
[assembly: AssemblyFileVersion("1.7.0.0")]

namespace PervazKurulum
{
    static class Program
    {
        [STAThread]
        static int Main(string[] a)
        {
            bool quiet = a.Contains("--sessiz"), remove = a.Contains("--kaldir"), update = a.Contains("--guncelle"); int i = Array.IndexOf(a, "--klasor");
            var dir = i >= 0 && i + 1 < a.Length ? Path.GetFullPath(a[i + 1]) : Isler.InstalledDir() ?? Isler.DefaultDir;
            try
            {
                if (quiet && remove) { Isler.Uninstall(Isler.InstalledDir() ?? AppDomain.CurrentDomain.BaseDirectory, a.Contains("--veriyi-sil"), null); return 0; }
                if (quiet && update) { Isler.Install(dir, Isler.HasDesktopLink(), Isler.Baslangic(), null); Thread.Sleep(500); Isler.Launch(dir, a.Contains("--arka") ? "--arka" : ""); return 0; }
                if (quiet) { Isler.Install(dir, a.Contains("--masaustu"), a.Contains("--baslangic"), null); return 0; }
            }
            catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
            new Application().Run(new Pencere(dir, remove)); return 0;
        }
    }

    static class Isler
    {
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Pervaz", RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", ListName = "kurulum-listesi.txt";
        static string Local { get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); } }
        public static string DefaultDir { get { return Path.Combine(Local, "Programs", "Pervaz"); } }
        public static string DataDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Pervaz"); } }
        static string StartLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Pervaz.lnk"); } }
        static string DeskLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Pervaz.lnk"); } }

        public static string InstalledDir()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(UninstallKey)) { var d = k == null ? null : k.GetValue("InstallLocation") as string; return d != null && File.Exists(Path.Combine(d, "Pervaz.exe")) ? d : null; }
        }

        public static bool HasWebView2()
        {
            const string id = @"Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";
            foreach (var p in new[] { @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\" + id, @"HKEY_LOCAL_MACHINE\SOFTWARE\" + id, @"HKEY_CURRENT_USER\Software\" + id })
            { var v = Registry.GetValue(p, "pv", null) as string; if (!string.IsNullOrEmpty(v) && v != "0.0.0.0") return true; }
            return false;
        }

        static void EnsureWebView2(Action<double, string> step)
        {
            if (HasWebView2()) return;
            if (step != null) step(.1, "Microsoft WebView2 indiriliyor");
            var tmp = Path.Combine(Path.GetTempPath(), "Pervaz-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(tmp); var f = Path.Combine(tmp, "MicrosoftEdgeWebview2Setup.exe");
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                using (var w = new WebClient()) w.DownloadFile("https://go.microsoft.com/fwlink/p/?LinkId=2124703", f);
                if (!Imza.Gecerli(f) || !System.Security.Cryptography.X509Certificates.X509Certificate.CreateFromSignedFile(f).Subject.Contains("O=Microsoft Corporation")) throw new Exception("imza doğrulanamadı");
                if (step != null) step(.3, "Microsoft WebView2 kuruluyor");
                using (var p = Process.Start(new ProcessStartInfo(f, "/silent /install") { UseShellExecute = false })) p.WaitForExit();
            }
            catch (Exception e) { throw new Exception("Microsoft WebView2 kurulamadı (" + e.Message + "). İnternet bağlantını denetleyip yeniden dene."); }
            finally { try { Directory.Delete(tmp, true); } catch { } }
            if (!HasWebView2()) throw new Exception("Microsoft WebView2 kurulamadı. Yeniden dene.");
        }

        static void CloseRunning(string dir)
        {
            var exe = Path.Combine(dir, "Pervaz.exe"); if (!File.Exists(exe)) return;
            Func<List<Process>> find = () => Process.GetProcessesByName("Pervaz").Where(p => { try { return string.Equals(p.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase); } catch { return false; } }).ToList();
            var run = find(); if (run.Count == 0) return;
            Process.Start(new ProcessStartInfo(exe, "--kapat") { UseShellExecute = false });
            foreach (var p in run) if (!p.WaitForExit(7000)) { try { p.Kill(); p.WaitForExit(3000); } catch { } }
            for (int i = 0; i < 20 && find().Count > 0; i++) Thread.Sleep(150);
        }

        /// <summary>Şu an Windows ile birlikte başlıyor mu? Soruyu uygulama ilk açılışta sorar.</summary>
        public static bool Baslangic() { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("Pervaz") != null; }
        public static bool HasDesktopLink() { return File.Exists(DeskLink); }
        public static void Install(string dir, bool desktop, bool autostart, Action<double, string> step)
        {
            if (step != null) step(.04, "Hazırlanıyor");
            EnsureWebView2(step);
            CloseRunning(dir); Directory.CreateDirectory(dir); var root = Path.GetFullPath(dir).TrimEnd('\\') + "\\"; var list = new List<string>();
            using (var zip = new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("yuk.zip"), ZipArchiveMode.Read))
            {
                int n = 0; foreach (var e in zip.Entries)
                {
                    n++; if (e.FullName.EndsWith("/") || e.FullName.EndsWith("\\")) continue;
                    var rel = e.FullName.Replace('/', '\\'); var target = Path.GetFullPath(root + rel); if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new Exception("Kurulum dosyası bozuk.");
                    Directory.CreateDirectory(Path.GetDirectoryName(target)); Retry(() => e.ExtractToFile(target, true)); list.Add(rel);
                    if (step != null) { step(.35 + .5 * n / zip.Entries.Count, "Dosyalar kopyalanıyor"); Thread.Sleep(6); }
                }
            }
            var self = Assembly.GetExecutingAssembly().Location; var remover = root + "Kaldir.exe"; if (!string.Equals(self, remover, StringComparison.OrdinalIgnoreCase)) Retry(() => File.Copy(self, remover, true)); list.Add("Kaldir.exe"); list.Add(ListName);
            // Eski sürümden kalan, artık kullanılmayan dosyalar
            foreach (var old in ReadList(root)) if (!list.Contains(old, StringComparer.OrdinalIgnoreCase)) TryDelete(root, old);
            File.WriteAllLines(root + ListName, list, Encoding.UTF8);

            if (step != null) step(.9, "Kısayollar ekleniyor");
            var exe = root + "Pervaz.exe"; Kisayol.Yaz(StartLink, exe, "Canlı duvar kağıdı"); if (desktop) Kisayol.Yaz(DeskLink, exe, "Canlı duvar kağıdı");
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) if (autostart) k.SetValue("Pervaz", "\"" + exe + "\" --arka"); else k.DeleteValue("Pervaz", false);
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\.pervaz")) k.SetValue("", "Pervaz.DuvarKagidi");
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Pervaz.DuvarKagidi")) { k.SetValue("", "Pervaz duvar kağıdı"); using (var i = k.CreateSubKey("DefaultIcon")) i.SetValue("", "\"" + exe + "\",0"); using (var c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + exe + "\" \"%1\""); }
            using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", "Pervaz"); k.SetValue("DisplayVersion", Assembly.GetExecutingAssembly().GetName().Version.ToString(3)); k.SetValue("Publisher", "Pervaz"); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", root.TrimEnd('\\'));
                k.SetValue("UninstallString", "\"" + remover + "\" --kaldir"); k.SetValue("QuietUninstallString", "\"" + remover + "\" --kaldir --sessiz"); k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                k.SetValue("EstimatedSize", (int)(list.Where(f => File.Exists(root + f)).Sum(f => new FileInfo(root + f).Length) / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
            if (step != null) step(1, "Bitti");
        }

        public static void Uninstall(string dir, bool data, Action<double, string> step)
        {
            var root = Path.GetFullPath(dir).TrimEnd('\\') + "\\"; if (!File.Exists(root + ListName)) throw new Exception("Bu klasörde kurulu bir Pervaz bulunamadı.");
            if (step != null) step(.1, "Pervaz kapatılıyor"); CloseRunning(root.TrimEnd('\\'));
            if (step != null) step(.4, "Dosyalar kaldırılıyor");
            // Yalnızca kurulumun kendi koyduğu dosyalar silinir; klasöre sonradan eklenen bir şey varsa yerinde kalır.
            var self = Assembly.GetExecutingAssembly().Location; var files = ReadList(root).ToList();
            foreach (var f in files) if (!string.Equals(root + f, self, StringComparison.OrdinalIgnoreCase)) TryDelete(root, f);
            if (self.StartsWith(root, StringComparison.OrdinalIgnoreCase)) // çalışan dosya silinemez ama geçici klasöre taşınabilir
                try { File.Move(self, Path.Combine(Path.GetTempPath(), "Pervaz-kaldirildi-" + DateTime.Now.Ticks + ".exe")); } catch { }
            foreach (var d in files.SelectMany(Parents).Distinct().OrderByDescending(x => x.Length)) RemoveIfEmpty(root + d); RemoveIfEmpty(root.TrimEnd('\\'));

            if (step != null) step(.7, "Kısayollar kaldırılıyor");
            foreach (var l in new[] { StartLink, DeskLink }) if (File.Exists(l) && string.Equals(Kisayol.Hedef(l), root + "Pervaz.exe", StringComparison.OrdinalIgnoreCase)) File.Delete(l);
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null) k.DeleteValue("Pervaz", false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\Pervaz.DuvarKagidi", false); Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\.pervaz", false); Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
            if (step != null) step(.85, "Önbellek temizleniyor");
            DeleteTree(Path.Combine(Local, "Pervaz")); if (data) DeleteTree(DataDir);
            if (step != null) step(1, "Bitti");
        }

        static IEnumerable<string> ReadList(string root) { var f = root + ListName; return File.Exists(f) ? File.ReadAllLines(f, Encoding.UTF8).Where(x => x != "" && !x.Contains("..") && !Path.IsPathRooted(x)).ToArray() : new string[0]; }
        static IEnumerable<string> Parents(string rel) { for (var d = Path.GetDirectoryName(rel); !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d)) yield return d; }
        static void TryDelete(string root, string rel) { try { if (File.Exists(root + rel)) Retry(() => File.Delete(root + rel)); } catch { } }
        static void RemoveIfEmpty(string d) { try { if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d); } catch { } }
        static void DeleteTree(string d) { for (int i = 0; i < 12 && Directory.Exists(d); i++) try { Directory.Delete(d, true); } catch { Thread.Sleep(300); } } // WebView2 süreçleri birkaç saniye geç kapanabilir
        static void Retry(Action a) { for (int i = 0; ; i++) try { a(); return; } catch (Exception e) when ((e is IOException || e is UnauthorizedAccessException) && i < 12) { Thread.Sleep(250); } }
        public static void Launch(string dir, string args = "") { Process.Start(new ProcessStartInfo(Path.Combine(dir, "Pervaz.exe"), args) { UseShellExecute = false, WorkingDirectory = dir }); }
        [DllImport("shell32.dll")] static extern void SHChangeNotify(int e, int f, IntPtr a, IntPtr b);
    }

    // ---------------- Pencere ----------------

    class Pencere : Window
    {
        static readonly Brush Amber = B("#FFC46B"), Ink = B("#ECEFF6"), Soft = B("#A9B1C3"), Koyu = B("#1B1405");
        static Brush B(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }
        readonly StackPanel body = new StackPanel { VerticalAlignment = VerticalAlignment.Top }; readonly StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        string dir; bool busy; CheckBox desk, start, launch, data;

        public Pencere(string dir, bool remove)
        {
            this.dir = dir; Title = remove ? "Pervaz'ı kaldır" : "Pervaz kurulumu"; Width = 640; Height = 560; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.CanMinimize; WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"); FontSize = 14; Foreground = Ink; UseLayoutRounding = true;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("pervaz.ico")) Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var art = new Grid { Height = 236, ClipToBounds = true }; BitmapImage pic = new BitmapImage(); pic.BeginInit(); pic.StreamSource = Assembly.GetExecutingAssembly().GetManifestResourceStream("kapak.jpg"); pic.CacheOption = BitmapCacheOption.OnLoad; pic.EndInit();
            art.Children.Add(new Image { Source = pic, Stretch = Stretch.UniformToFill, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center });
            art.Children.Add(Snow()); art.MouseLeftButtonDown += (s, e) => DragMove();
            var x = Btn("✕", false, () => { if (!busy) Close(); }); x.Width = 34; x.Height = 30; x.Padding = new Thickness(0); x.HorizontalAlignment = HorizontalAlignment.Right; x.VerticalAlignment = VerticalAlignment.Top; x.Margin = new Thickness(0, 10, 10, 0); System.Windows.Automation.AutomationProperties.SetName(x, "Kapat"); art.Children.Add(x);
            var sill = new Border { Height = 10, Background = Amber }; var g = new Grid(); foreach (var h in new[] { GridLength.Auto, GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto }) g.RowDefinitions.Add(new RowDefinition { Height = h });
            body.Margin = new Thickness(34, 22, 34, 0); buttons.Margin = new Thickness(34, 0, 34, 26); Grid.SetRow(sill, 1); Grid.SetRow(body, 2); Grid.SetRow(buttons, 3); g.Children.Add(art); g.Children.Add(sill); g.Children.Add(body); g.Children.Add(buttons);
            var card = new Border { Background = B("#14171F"), CornerRadius = new CornerRadius(14), Child = g }; card.SizeChanged += (s, e) => card.Clip = new RectangleGeometry(new Rect(0, 0, card.ActualWidth, card.ActualHeight), 14, 14);
            Content = new Border { Margin = new Thickness(18), Child = card, Effect = new DropShadowEffect { BlurRadius = 24, Opacity = .55, ShadowDepth = 4 } };
            KeyDown += (s, e) => { if (e.Key == Key.Escape && !busy) Close(); }; Closing += (s, e) => e.Cancel = busy;
            if (remove) RemovePage(); else Welcome();
        }

        static Canvas Snow()
        {
            var c = new Canvas { IsHitTestVisible = false }; var r = new Random(4);
            for (int i = 0; i < 46; i++)
            {
                double z = 1.6 + r.NextDouble() * 3.4, x = r.NextDouble() * 610, t = 5 + (5 - z) * 2.2 + r.NextDouble() * 3; var e = new Ellipse { Width = z, Height = z, Fill = Brushes.White, Opacity = .35 + z / 9 };
                Canvas.SetLeft(e, x); c.Children.Add(e); var from = TimeSpan.FromSeconds(-r.NextDouble() * t);
                e.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(-8, 244, TimeSpan.FromSeconds(t)) { RepeatBehavior = RepeatBehavior.Forever, BeginTime = from }); e.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(x, x + 26 * (r.NextDouble() - .3), TimeSpan.FromSeconds(t / 2)) { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = true, BeginTime = from, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
            }
            return c;
        }

        static Button Btn(string t, bool main, Action go)
        {
            var b = new Button { Content = t, Padding = new Thickness(20, 0, 20, 0), Height = 40, Margin = new Thickness(10, 0, 0, 0), Cursor = Cursors.Hand, FontWeight = FontWeights.SemiBold, Foreground = main ? Koyu : Ink, Background = main ? Amber : B("#262C39"), IsDefault = main, FocusVisualStyle = null };
            var tpl = new ControlTemplate(typeof(Button)); var f = new FrameworkElementFactory(typeof(Border), "k"); f.SetValue(Border.CornerRadiusProperty, new CornerRadius(8)); f.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty)); f.SetValue(Border.BorderThicknessProperty, new Thickness(2)); f.SetValue(Border.BorderBrushProperty, Brushes.Transparent); f.SetValue(Border.PaddingProperty, new TemplateBindingExtension(PaddingProperty));
            var p = new FrameworkElementFactory(typeof(ContentPresenter)); p.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center); p.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center); f.AppendChild(p); tpl.VisualTree = f;
            var hover = new Trigger { Property = IsMouseOverProperty, Value = true }; hover.Setters.Add(new Setter(OpacityProperty, .88)); var focus = new Trigger { Property = IsKeyboardFocusedProperty, Value = true }; focus.Setters.Add(new Setter(Border.BorderBrushProperty, Ink, "k")); var off = new Trigger { Property = IsEnabledProperty, Value = false }; off.Setters.Add(new Setter(OpacityProperty, .45)); tpl.Triggers.Add(hover); tpl.Triggers.Add(focus); tpl.Triggers.Add(off);
            b.Template = tpl; b.Click += (s, e) => go(); return b;
        }
        static TextBlock Txt(string t, double size = 14, Brush c = null, bool bold = false, double top = 0) { return new TextBlock { Text = t, FontSize = size, Foreground = c ?? Ink, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, top, 0, 0), LineHeight = size * 1.45 }; }

        static CheckBox Chk(string t, bool on)
        {
            var c = new CheckBox { IsChecked = on, Margin = new Thickness(0, 11, 0, 0), Cursor = Cursors.Hand, Foreground = Ink, Content = t }; var tpl = new ControlTemplate(typeof(CheckBox)); var row = new FrameworkElementFactory(typeof(StackPanel)); row.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal); row.SetValue(Panel.BackgroundProperty, Brushes.Transparent);
            var box = new FrameworkElementFactory(typeof(Border), "k"); box.SetValue(WidthProperty, 20.0); box.SetValue(HeightProperty, 20.0); box.SetValue(Border.CornerRadiusProperty, new CornerRadius(5)); box.SetValue(Border.BorderThicknessProperty, new Thickness(1.6)); box.SetValue(Border.BorderBrushProperty, B("#6A7489")); box.SetValue(MarginProperty, new Thickness(0, 0, 11, 0));
            var tick = new FrameworkElementFactory(typeof(System.Windows.Shapes.Path), "t"); tick.SetValue(System.Windows.Shapes.Path.DataProperty, Geometry.Parse("M4,8.5 L7.4,12 L13,5")); tick.SetValue(Shape.StrokeProperty, Koyu); tick.SetValue(Shape.StrokeThicknessProperty, 2.2); tick.SetValue(VisibilityProperty, Visibility.Collapsed); box.AppendChild(tick); row.AppendChild(box);
            var p = new FrameworkElementFactory(typeof(ContentPresenter)); p.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center); row.AppendChild(p); tpl.VisualTree = row;
            var chk = new Trigger { Property = CheckBox.IsCheckedProperty, Value = true }; chk.Setters.Add(new Setter(Border.BackgroundProperty, Amber, "k")); chk.Setters.Add(new Setter(Border.BorderBrushProperty, Amber, "k")); chk.Setters.Add(new Setter(VisibilityProperty, Visibility.Visible, "t")); tpl.Triggers.Add(chk);
            c.Template = tpl; return c;
        }

        void Page(UIElement[] items, params Button[] bs) { body.Children.Clear(); buttons.Children.Clear(); foreach (var i in items) body.Children.Add(i); foreach (var b in bs) buttons.Children.Add(b); body.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))); if (bs.Length > 0) bs[bs.Length - 1].Loaded += (s, e) => ((Button)s).Focus(); }

        void Welcome()
        {
            bool upd = Isler.InstalledDir() != null; desk = Chk("Masaüstüne kısayol koy", true);
            var where = new TextBlock { FontSize = 12.5, Foreground = Soft, Margin = new Thickness(0, 14, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis }; Action show = () => { where.Inlines.Clear(); where.Inlines.Add("Kurulacağı yer: " + dir + "  "); if (!upd) { var l = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("Değiştir")) { Foreground = Amber }; l.Click += (s, e) => { using (var d = new System.Windows.Forms.FolderBrowserDialog { Description = "Pervaz hangi klasöre kurulsun?" }) if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) { dir = Path.Combine(d.SelectedPath, "Pervaz"); where.ToolTip = dir; upd = false; Refresh(where); } }; where.Inlines.Add(l); } }; Refresh = _ => show(); show();
            var items = new List<UIElement> { Txt(upd ? "Pervaz’ı güncelle" : "Pervaz’ı kur", 25, null, true), Txt(upd ? "Duvar kağıtların ve ayarların olduğu gibi kalır." : "Masaüstüne kar yağsın, dallar sallansın, balinalar geçsin. Yönetici izni gerekmez.", 14, Soft, false, 2), desk, where };
            if (!Isler.HasWebView2()) items.Add(Txt("Bilgisayarında Microsoft WebView2 yok. Microsoft’un sitesinden indirilip birlikte kurulacak.", 12.5, Soft, false, 4));
            Page(items.ToArray(), Btn("Vazgeç", false, Close), Btn(upd ? "Güncelle" : "Kur", true, () => { bool d = desk.IsChecked == true, s = Isler.Baslangic(); Work("Kuruluyor", p => Isler.Install(dir, d, s, p), Done, Welcome); }));
        }
        Action<object> Refresh;

        void Work(string title, Action<Action<double, string>> job, Action ok, Action back)
        {
            busy = true; var t = Txt("Hazırlanıyor", 14, Soft, false, 4); var fill = new Border { Background = Amber, CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 }; var bar = new Border { Height = 8, CornerRadius = new CornerRadius(4), Background = B("#262C39"), Margin = new Thickness(0, 26, 0, 0), Child = fill };
            Page(new UIElement[] { Txt(title, 25, null, true), t, bar });
            Action<double, string> step = (v, s) => Dispatcher.BeginInvoke(new Action(() => { t.Text = s; fill.BeginAnimation(WidthProperty, new DoubleAnimation(Math.Max(8, bar.ActualWidth * v), TimeSpan.FromMilliseconds(260)) { EasingFunction = new QuadraticEase() }); }));
            Task.Run(() => { try { job(step); return null; } catch (Exception e) { return e; } }).ContinueWith(r => Dispatcher.BeginInvoke(new Action(async () => { if (r.Result == null) await Task.Delay(420); busy = false; if (r.Result == null) ok(); else Page(new UIElement[] { Txt("Tamamlanamadı", 25, null, true), Txt(r.Result.Message, 14, Soft, false, 4) }, Btn("Kapat", false, Close), Btn("Yeniden dene", true, back)); })));
        }

        void Done()
        {
            launch = Chk("Pervaz’ı şimdi başlat", true);
            Page(new UIElement[] { Txt("Hazır", 25, null, true), Txt("Pervaz kuruldu. Sağ alttaki simgesinden istediğin an açabilir, duraklatabilir ya da kapatabilirsin.", 14, Soft, false, 2), Txt("Ctrl+Shift+D hızlı kar, Ctrl+Shift+K kar küreyici.", 14, Soft, false, 8), launch }, Btn("Bitir", true, () => { if (launch.IsChecked == true) try { Isler.Launch(dir); } catch (Exception e) { MessageBox.Show(e.Message, "Pervaz"); } Close(); }));
        }

        void RemovePage()
        {
            data = Chk("Yaptığım duvar kağıtlarını ve ayarlarımı da sil", false);
            Page(new UIElement[] { Txt("Pervaz kaldırılsın mı?", 25, null, true), Txt("Windows’un kendi duvar kağıdı geri gelir. Yaptığın duvar kağıtları, aşağıdaki kutuyu işaretlemezsen bilgisayarında kalır.", 14, Soft, false, 2), data }, Btn("Vazgeç", false, Close),
                Btn("Kaldır", true, () => { bool d = data.IsChecked == true; Work("Kaldırılıyor", p => Isler.Uninstall(Isler.InstalledDir() ?? AppDomain.CurrentDomain.BaseDirectory, d, p), () => Page(new UIElement[] { Txt("Pervaz kaldırıldı", 25, null, true), Txt("Yine kar yağdırmak istersen kurulum dosyasını açman yeterli.", 14, Soft, false, 2) }, Btn("Kapat", true, Close)), RemovePage); }));
        }
    }

    // ---------------- Kabuk yardımcıları ----------------

    static class Kisayol
    {
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int n, IntPtr fd, uint flags); void GetIDList(out IntPtr p); void SetIDList(IntPtr p); void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s); void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s); void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s); void GetHotkey(out short k); void SetHotkey(short k); void GetShowCmd(out int c); void SetShowCmd(int c); void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n, out int i); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i); void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, int r); void Resolve(IntPtr h, int f); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
        }
        public static void Yaz(string lnk, string exe, string desc) { var l = (IShellLinkW)new ShellLink(); l.SetPath(exe); l.SetWorkingDirectory(Path.GetDirectoryName(exe)); l.SetDescription(desc); l.SetIconLocation(exe, 0); ((IPersistFile)l).Save(lnk, true); }
        public static string Hedef(string lnk) { try { var l = (IShellLinkW)new ShellLink(); ((IPersistFile)l).Load(lnk, 0); var s = new StringBuilder(1024); l.GetPath(s, s.Capacity, IntPtr.Zero, 0); return s.ToString(); } catch { return null; } }
    }

    static class Imza
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct FILEINFO { public int cb; public string path; public IntPtr file, subject; }
        [StructLayout(LayoutKind.Sequential)] struct DATA { public int cb; public IntPtr policy, sip; public int ui, revocation, choice; public IntPtr file; public int state; public IntPtr stateData, url; public int flags, context; public IntPtr sig; }
        [DllImport("wintrust.dll")] static extern int WinVerifyTrust(IntPtr h, [MarshalAs(UnmanagedType.LPStruct)] Guid action, ref DATA d);
        /// <summary>İndirilen Microsoft dosyasının dijital imzasını Windows'a doğrulatır.</summary>
        public static bool Gecerli(string f)
        {
            var i = new FILEINFO { path = f }; i.cb = Marshal.SizeOf(i); var p = Marshal.AllocHGlobal(i.cb); Marshal.StructureToPtr(i, p, false);
            try { var d = new DATA { ui = 2, choice = 1, file = p }; d.cb = Marshal.SizeOf(d); return WinVerifyTrust(new IntPtr(-1), new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"), ref d) == 0; } finally { Marshal.DestroyStructure(p, typeof(FILEINFO)); Marshal.FreeHGlobal(p); }
        }
    }
}
