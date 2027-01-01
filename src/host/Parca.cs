using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Pervaz
{
    using Dict = Dictionary<string, object>;

    /// <summary>Ayarların bir andaki kopyası. Ada ve çubuk kendi iş parçacığında çalıştığı için ortak sözlüğe dokunmaz.</summary>
    class Ayar
    {
        readonly Dict d; public Ayar(Dict d) { this.d = d; }
        public object Raw(string p) { return Store.RawOf(d, p); }
        public T Get<T>(string p, T def) { return Store.GetOf(d, p, def); }
        public void Yaz(string p, object v) { Store.SetOf(d, p, v); }
        public List<string> Liste(string p, string def) { var v = Raw(p) as System.Collections.IEnumerable; return v == null || v is string ? def.Split(',').ToList() : v.Cast<object>().OfType<string>().ToList(); }
    }

    /// <summary>Ada ve çubuğun küçük arayüz yapı taşları.</summary>
    static class U
    {
        public static readonly FontFamily Yazi = new FontFamily("Segoe UI Variable Text, Segoe UI"), Baslik = new FontFamily("Segoe UI Variable Display, Segoe UI"), Simge = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        /// <summary>Düğme ve kart zeminlerinin rengi: koyu adada beyaz, beyaz adada siyah.</summary>
        public static Color Kat = Colors.White; public static SolidColorBrush Zemin(double a) { return Firca(Al(Kat, a)); }
        static readonly Dictionary<uint, SolidColorBrush> brushes = new Dictionary<uint, SolidColorBrush>();
        public static SolidColorBrush Firca(Color c) { uint k = (uint)(c.A << 24 | c.R << 16 | c.G << 8 | c.B); SolidColorBrush b; lock (brushes) if (!brushes.TryGetValue(k, out b)) { b = new SolidColorBrush(c); b.Freeze(); if (brushes.Count > 600) brushes.Clear(); brushes[k] = b; } return b; }
        public static Color C(byte a, byte r, byte g, byte b) { return Color.FromArgb(a, r, g, b); }
        public static Color Al(Color c, double a) { return Color.FromArgb((byte)(255 * a), c.R, c.G, c.B); }
        public static Color M(System.Drawing.Color c) { return Color.FromRgb(c.R, c.G, c.B); }

        public static TextBlock T(string s, double size, FontWeight? w = null, double op = 1, bool baslik = false) { return new TextBlock { Text = s, FontSize = size, FontFamily = baslik ? Baslik : Yazi, FontWeight = w ?? FontWeights.Normal, Opacity = op, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }; }
        public static TextBlock I(string glyph, double size, double op = 1) { return new TextBlock { Text = glyph, FontSize = size, FontFamily = Simge, Opacity = op, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center }; }
        public static StackPanel Yatay(params UIElement[] k) { return Panel(Orientation.Horizontal, k); }
        public static StackPanel Dikey(params UIElement[] k) { return Panel(Orientation.Vertical, k); }
        static StackPanel Panel(Orientation o, UIElement[] k) { var p = new StackPanel { Orientation = o, VerticalAlignment = VerticalAlignment.Center }; foreach (var x in k) if (x != null) p.Children.Add(x); return p; }
        public static E Pay<E>(this E e, double l, double t = 0, double r = 0, double b = 0) where E : FrameworkElement { e.Margin = new Thickness(l, t, r, b); return e; }

        public static BitmapImage Resim(byte[] b) { if (b == null) return null; try { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.StreamSource = new MemoryStream(b); i.EndInit(); i.Freeze(); return i; } catch { return null; } }
        public static BitmapImage Resim(string f, int w) { try { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.CreateOptions = BitmapCreateOptions.IgnoreImageCache; i.DecodePixelWidth = w; i.UriSource = new Uri(f); i.EndInit(); i.Freeze(); return i; } catch { return null; } }
        public static Border Kapak(ImageSource src, double s, double r) { var b = new Border { Width = s, Height = s, CornerRadius = new CornerRadius(r), VerticalAlignment = VerticalAlignment.Center }; if (src != null) b.Background = new ImageBrush(src) { Stretch = Stretch.UniformToFill }; else { b.Background = Zemin(.22); b.Child = I("\uE8D6", s * .46, .9); } return b; }

        public static void Belir(UIElement e, double from, double dx, double ms = 320) { if (!SystemParameters.ClientAreaAnimation) return; var tt = new TranslateTransform(dx, 0); e.RenderTransform = tt; var ez = new QuinticEase { EasingMode = EasingMode.EaseOut }; e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(from, 1, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ez }); tt.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(dx, 0, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ez }); }
    }

    /// <summary>Basınca hafifçe küçülen düğme.</summary>
    class Dugme : Border
    {
        readonly SolidColorBrush zem = new SolidColorBrush(); readonly ScaleTransform sc = new ScaleTransform(1, 1); readonly Color kat = U.Kat; readonly double taban, uz; bool sec; public event Action Tik; bool basili;
        public Dugme(UIElement icerik, double w, double h, double r, double bg = 0, double hover = .16, string ipucu = null)
        {
            Child = icerik; if (w > 0) Width = w; Height = h; CornerRadius = new CornerRadius(r); taban = bg; uz = hover; zem.Color = U.Al(kat, bg); Background = zem; RenderTransformOrigin = new Point(.5, .5); RenderTransform = sc; VerticalAlignment = VerticalAlignment.Center; Cursor = Cursors.Hand;
            if (ipucu != null) { ToolTip = U.T(ipucu, 12); ToolTipService.SetInitialShowDelay(this, 700); System.Windows.Automation.AutomationProperties.SetName(this, ipucu); }
            MouseEnter += (s, e) => Boya(true); MouseLeave += (s, e) => { basili = false; Olc(1); Boya(false); };
            MouseLeftButtonDown += (s, e) => { basili = true; Olc(.92); e.Handled = true; }; MouseLeftButtonUp += (s, e) => { if (!basili) return; basili = false; Olc(1); e.Handled = true; if (Tik != null) Tik(); };
        }
        public Dugme On(Action f) { Tik += f; return this; }
        public Dugme SagTik(Action<UIElement> f) { MouseRightButtonUp += (s, e) => { e.Handled = true; f(this); }; return this; }
        void Boya(bool on) { var c = U.Al(kat, on ? Math.Min(1, taban + uz) : sec ? .2 : taban); if (IsLoaded && SystemParameters.ClientAreaAnimation) zem.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(c, TimeSpan.FromMilliseconds(on ? 90 : 200))); else { zem.BeginAnimation(SolidColorBrush.ColorProperty, null); zem.Color = c; } }
        public bool Secili { get { return sec; } set { sec = value; Boya(IsMouseOver); } }
        void Olc(double v) { if (!SystemParameters.ClientAreaAnimation) return; var a = new DoubleAnimation(v, TimeSpan.FromMilliseconds(v < 1 ? 90 : 260)) { EasingFunction = v < 1 ? new CubicEase { EasingMode = EasingMode.EaseOut } : (EasingFunctionBase)new BackEase { Amplitude = .6, EasingMode = EasingMode.EaseOut } }; sc.BeginAnimation(ScaleTransform.ScaleXProperty, a); sc.BeginAnimation(ScaleTransform.ScaleYProperty, a); }
    }

    /// <summary>Sürüklenebilen ince çubuk: şarkı konumu ve ses düzeyi.</summary>
    class Surgu : Grid
    {
        readonly Border dolu = new Border { HorizontalAlignment = HorizontalAlignment.Left, Height = 5, CornerRadius = new CornerRadius(3) }; readonly Border iz = new Border { Height = 5, CornerRadius = new CornerRadius(3), Background = U.Zemin(.22) }; double v; bool tut; public event Action<double, bool> Degisti;
        public Surgu(Color c) { Height = 18; Background = Brushes.Transparent; Cursor = Cursors.Hand; dolu.Background = U.Firca(c); Children.Add(iz); Children.Add(dolu); iz.VerticalAlignment = dolu.VerticalAlignment = VerticalAlignment.Center; SizeChanged += (s, e) => Yaz(); MouseEnter += (s, e) => Kalin(8); MouseLeave += (s, e) => { if (!tut) Kalin(5); };
            MouseLeftButtonDown += (s, e) => { tut = true; CaptureMouse(); Git(e, false); e.Handled = true; }; MouseMove += (s, e) => { if (tut) Git(e, false); }; MouseLeftButtonUp += (s, e) => { if (!tut) return; tut = false; Git(e, true); ReleaseMouseCapture(); if (!IsMouseOver) Kalin(5); e.Handled = true; }; LostMouseCapture += (s, e) => tut = false; }
        void Git(MouseEventArgs e, bool son) { v = Math.Max(0, Math.Min(1, e.GetPosition(this).X / Math.Max(1, ActualWidth))); Yaz(); if (Degisti != null) Degisti(v, son); }
        void Yaz(bool yumusak = false) { double w = Math.Max(v > 0 ? 5 : 0, ActualWidth * v); if (yumusak && IsLoaded && SystemParameters.ClientAreaAnimation) dolu.BeginAnimation(WidthProperty, new DoubleAnimation(dolu.ActualWidth, w, TimeSpan.FromMilliseconds(160)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); else { dolu.BeginAnimation(WidthProperty, null); dolu.Width = w; } }
        void Kalin(double y) { if (!SystemParameters.ClientAreaAnimation) return; var a = new DoubleAnimation(y, TimeSpan.FromMilliseconds(150)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }; iz.CornerRadius = dolu.CornerRadius = new CornerRadius(4); iz.BeginAnimation(HeightProperty, a); dolu.BeginAnimation(HeightProperty, a); }
        public bool Tutuluyor { get { return tut; } }
        public double Deger { get { return v; } set { if (tut || Math.Abs(value - v) < .0005) return; v = value; Yaz(true); } }
        public Color Rengi { set { dolu.Background = U.Firca(value); } }
    }

    /// <summary>Yay gibi davranan sayı: hedefi değişince hızını koruyarak yön değiştirir.</summary>
    class Yay
    {
        public double X, V, Hedef; double k, c; public void Ayarla(double sert, double sonum) { k = sert; c = sonum; } public Yay(double x, double sert = 260, double sonum = 25) { X = Hedef = x; k = sert; c = sonum; }
        public bool Adim(double dt) { for (int i = 0; i < 4; i++) { double h = dt / 4; V += (-k * (X - Hedef) - c * V) * h; X += V * h; } if (Math.Abs(X - Hedef) < .02 && Math.Abs(V) < .4) { X = Hedef; V = 0; return false; } return true; }
        public void Atla(double x) { X = Hedef = x; V = 0; }
    }

    /// <summary>Hava durumu özeti.</summary>
    class HavaOzet
    {
        public string Sehir, Ne; public int T, Ust, Alt, Kod; public bool Gunduz; static readonly CultureInfo I = CultureInfo.InvariantCulture;
        public static HavaOzet Oku(Dict d)
        {
            try { if (d == null) return null; var c = (Dict)d["current"]; var g = (Dict)d["daily"]; Func<object, int> n = v => (int)Math.Round(Convert.ToDouble(v, I)); var o = new HavaOzet { Sehir = d.ContainsKey("sehir") ? d["sehir"] as string : "", T = n(c["temperature_2m"]), Kod = n(c["weather_code"]), Gunduz = n(c["is_day"]) == 1, Ust = n(((System.Collections.IList)g["temperature_2m_max"])[0]), Alt = n(((System.Collections.IList)g["temperature_2m_min"])[0]) }; o.Ne = Ad(o.Kod); return o; }
            catch (Exception ex) { Log.Write("hava ozeti: " + ex.Message); return null; }
        }
        static string Ad(int k) { return k == 0 ? "Açık" : k <= 2 ? "Parçalı bulutlu" : k == 3 ? "Bulutlu" : k <= 48 ? "Sisli" : k <= 57 ? "Çisenti" : k <= 67 ? "Yağmurlu" : k <= 77 ? "Karlı" : k <= 82 ? "Sağanak" : k <= 86 ? "Kar sağanağı" : "Gök gürültülü"; }
        static readonly Geometry Bulut = Geometry.Parse("M14,40 a11,11 0 0 1 -1,-22 a15,15 0 0 1 28,-4 a12,12 0 0 1 10,26 z");
        /// <summary>64 birimlik karede renkli hava simgesi.</summary>
        public static UIElement Simge(int kod, bool gunduz, double boy)
        {
            var g = new DrawingGroup(); Brush sari = U.Firca(U.C(255, 255, 200, 61)), ak = U.Firca(U.C(255, 233, 238, 248)), gri = U.Firca(U.C(255, 184, 196, 218)), mavi = U.Firca(U.C(255, 106, 184, 255)); g.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 64, 64))));
            Action<double, double, double> gun = (x, y, r) => { g.Children.Add(new GeometryDrawing(sari, null, new EllipseGeometry(new Point(x, y), r, r))); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; g.Children.Add(new GeometryDrawing(null, new Pen(sari, 3.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, new LineGeometry(new Point(x + Math.Cos(a) * r * 1.4, y + Math.Sin(a) * r * 1.4), new Point(x + Math.Cos(a) * r * 1.7, y + Math.Sin(a) * r * 1.7)))); } };
            Action<double, double, double> ay = (x, y, r) => g.Children.Add(new GeometryDrawing(U.Firca(U.C(255, 255, 233, 168)), null, new CombinedGeometry(GeometryCombineMode.Exclude, new EllipseGeometry(new Point(x, y), r, r), new EllipseGeometry(new Point(x + r * .5, y - r * .35), r * .85, r * .85))));
            Action<double, double, double, Brush> bulut = (x, y, s, f) => { var q = Bulut.Clone(); q.Transform = new MatrixTransform(s, 0, 0, s, x, y); g.Children.Add(new GeometryDrawing(f, null, q)); };
            Action<double, double, double, double, Brush, double> cizgi = (a, b, c, d, f, w) => g.Children.Add(new GeometryDrawing(null, new Pen(f, w) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, new LineGeometry(new Point(a, b), new Point(c, d))));
            if (kod == 0) { if (gunduz) gun(32, 32, 14); else ay(32, 32, 18); } else if (kod <= 2) { if (gunduz) gun(41, 22, 10); else ay(44, 20, 12); bulut(3, 16, .92, ak); } else if (kod == 3) { bulut(16, 6, .78, gri); bulut(2, 16, .95, ak); }
            else if (kod <= 48) { bulut(5, 2, .9, gri); for (int i = 0; i < 3; i++) cizgi(10 + i * 4, 46 + i * 7, 54 - i * 3, 46 + i * 7, ak, 3.6); } else if (kod >= 71 && kod <= 77 || kod == 85 || kod == 86) { bulut(4, 2, .94, ak); foreach (var p in new[] { new Point(17, 50), new Point(32, 55), new Point(46, 49) }) for (int i = 0; i < 3; i++) { double a = i * Math.PI / 3; cizgi(p.X - Math.Cos(a) * 5, p.Y - Math.Sin(a) * 5, p.X + Math.Cos(a) * 5, p.Y + Math.Sin(a) * 5, Brushes.White, 2.2); } }
            else if (kod >= 95) { bulut(4, 2, .94, gri); g.Children.Add(new GeometryDrawing(sari, null, Geometry.Parse("M34,38 l-11,14 h8 l-4,11 l13,-16 h-8 l5,-9 z"))); } else { bulut(4, 2, .94, ak); cizgi(18, 46, 14, 57, mavi, 3.6); cizgi(31, 49, 27, 60, mavi, 3.6); cizgi(44, 46, 40, 57, mavi, 3.6); }
            var im = new DrawingImage(g); im.Freeze(); return new Image { Source = im, Width = boy, Height = boy, VerticalAlignment = VerticalAlignment.Center };
        }
    }

    /// <summary>Dosya ve uygulama simgeleri.</summary>
    static class Simgeler
    {
        static readonly Dictionary<string, ImageSource> cache = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);
        /// <summary>yol: dosya yolu ya da "shell:AppsFolder\kimlik".</summary>
        public static ImageSource Al(string yol, int px = 96)
        {
            ImageSource r; var key = yol + "|" + px; lock (cache) if (cache.TryGetValue(key, out r)) return r; IntPtr hb = IntPtr.Zero; object o = null;
            try
            {
                var iid = typeof(IShellItemImageFactory).GUID; if (SHCreateItemFromParsingName(yol, IntPtr.Zero, ref iid, out o) == 0 && o != null)
                {
                    if (((IShellItemImageFactory)o).GetImage(new SIZE { cx = px, cy = px }, 4 | 1, out hb) == 0) r = Cevir(hb);
                }
            }
            catch (Exception ex) { Log.Write("simge: " + ex.Message); }
            finally { if (hb != IntPtr.Zero) DeleteObject(hb); if (o != null) Marshal.ReleaseComObject(o); }
            lock (cache) { if (cache.Count > 700) cache.Clear(); cache[key] = r; } return r;
        }
        public static ImageSource Hazir(string yol, int px) { ImageSource r; lock (cache) return cache.TryGetValue(yol + "|" + px, out r) ? r : null; }
        public static bool Var(string yol) { object o = null; try { var iid = typeof(IShellItemImageFactory).GUID; return SHCreateItemFromParsingName(yol, IntPtr.Zero, ref iid, out o) == 0 && o != null; } catch { return false; } finally { if (o != null) Marshal.ReleaseComObject(o); } }
        static ImageSource Cevir(IntPtr hb)
        {
            BITMAP b; if (GetObject(hb, Marshal.SizeOf(typeof(BITMAP)), out b) == 0 || b.bmBitsPixel != 32 || b.bmBits == IntPtr.Zero) { var s0 = Imaging.CreateBitmapSourceFromHBitmap(hb, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s0.Freeze(); return s0; }
            int st = b.bmWidth * 4, n = st * b.bmHeight; var raw = new byte[n]; Marshal.Copy(b.bmBits, raw, 0, n); var img = new byte[n]; for (int y = 0; y < b.bmHeight; y++) Buffer.BlockCopy(raw, (b.bmHeight - 1 - y) * st, img, y * st, st); // DIB alttan üste
            bool alfa = false; for (int i = 3; i < n; i += 4) if (img[i] != 0) { alfa = true; break; } if (!alfa) for (int i = 3; i < n; i += 4) img[i] = 255;
            var s = BitmapSource.Create(b.bmWidth, b.bmHeight, 96, 96, PixelFormats.Pbgra32, null, img, st); s.Freeze(); return s;
        }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential)] struct BITMAP { public int bmType, bmWidth, bmHeight, bmWidthBytes; public short bmPlanes, bmBitsPixel; public IntPtr bmBits; }
        [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int n, out BITMAP b);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string p, IntPtr bc, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE s, int flags, out IntPtr hbm); }
    }
}
