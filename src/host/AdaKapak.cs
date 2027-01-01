using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace Pervaz
{
    /// <summary>Bulanıklaştırma efekti kullanmayan yumuşak gölge: iç içe birkaç saydam yuvarlak dikdörtgen.</summary>
    class AdaGolge : FrameworkElement
    {
        const int N = 8; Rect alan; double yaricap, yayilma, guc;
        public AdaGolge() { IsHitTestVisible = false; }
        public void Ayarla(Rect a, double r, double y, double g) { if (a == alan && r == yaricap && y == yayilma && g == guc) return; alan = a; yaricap = r; yayilma = y; guc = g; InvalidateVisual(); }
        protected override void OnRender(DrawingContext d)
        {
            if (guc <= .01 || alan.Width <= 0) return; var f = U.Firca(Color.FromArgb((byte)Math.Min(255, guc * 17), 0, 0, 0));
            for (int i = N; i >= 1; i--)
            {
                double e = yayilma * i / N - yayilma * .35, w = alan.Width + 2 * e, h = alan.Height + 2 * e; if (w <= 0 || h <= 0) continue; double r = Math.Max(1, yaricap + e);
                d.DrawRoundedRectangle(f, null, new Rect(alan.X - e, alan.Y - e + yayilma * .3, w, h), r, r);
            }
        }
    }

    /// <summary>Şarkı kapağı: sürekli köşeler, gölge, kapağın renginden ışık, parça değişince geçiş, duraklayınca küçülme, istenirse dönen plak.</summary>
    class AdaKapak : Canvas
    {
        class Iz { public string Key; public Brush Boya; public double Olcek; }
        static readonly Dictionary<string, Iz> izler = new Dictionary<string, Iz>();
        static double donukAci;
        readonly RotateTransform don; readonly bool caliyor; readonly int kareHizi; bool donuyor;

        public AdaKapak(Track t, double s, double r, string bicim, double isik, bool kucult, string yuva)
        {
            Width = Height = s; VerticalAlignment = VerticalAlignment.Center; caliyor = t != null && t.Playing;
            var c1 = t != null && t.Cover != null ? U.M(t.A) : Kabuk.Renk1; var c2 = t != null && t.Cover != null ? U.M(t.B) : Kabuk.Renk2;
            var resim = t == null ? null : Coz(t.Cover, s > 40 ? 300 : 96);
            Brush boya; if (resim != null) { var ib = new ImageBrush(resim) { Stretch = Stretch.UniformToFill }; ib.Freeze(); boya = ib; } else { var lg = new LinearGradientBrush(Koyu(c1, .62), Koyu(c2, .34), 55); lg.Freeze(); boya = lg; }
            if (isik > .01 && t != null)
            {
                var rg = new RadialGradientBrush(); rg.GradientStops.Add(new GradientStop(U.Al(c1, .62 * isik), 0)); rg.GradientStops.Add(new GradientStop(U.Al(c1, .5 * isik), .42)); rg.GradientStops.Add(new GradientStop(U.Al(c2, .18 * isik), .68)); rg.GradientStops.Add(new GradientStop(U.Al(c2, 0), 1)); rg.Freeze();
                Koy(this, new Ellipse { Width = s * 2, Height = s * 2, Fill = rg, IsHitTestVisible = false, Opacity = caliyor ? 1 : .55 }, -s / 2, -s / 2 + s * .06);
            }
            var ic = new Canvas { Width = s, Height = s }; Koy(this, ic, 0, 0);
            bool plak = bicim == "plak"; if (bicim == "yuvarlak" || plak) r = s / 2;
            var go = new AdaGolge { Width = s, Height = s }; go.Ayarla(new Rect(0, 0, s, s), r, Math.Max(3, s * .1), .85); Koy(ic, go, 0, 0);
            var govde = new Canvas { Width = s, Height = s }; Koy(ic, govde, 0, 0);
            Geometry sekil = bicim == "yuvarlak" || plak ? Daire(s / 2, s / 2) : Surekli(s, s, r);
            Iz iz; izler.TryGetValue(yuva, out iz); var key = (t == null ? "" : t.Key) + (resim == null ? "-" : "+") + bicim; bool yeni = iz != null && iz.Key != key;
            var kenar = U.Firca(U.C(34, 255, 255, 255)); double yazi = s * (plak ? .26 : .4); Point merkez = new Point(s / 2, s / 2);
            if (plak)
            {
                don = new RotateTransform(Aci(), s / 2, s / 2); govde.RenderTransform = don; kareHizi = s > 40 ? 30 : 12;
                Koy(govde, new Path { Data = sekil, Fill = U.Firca(U.C(255, 17, 18, 22)), Stroke = kenar, StrokeThickness = 1 }, 0, 0);
                if (s > 40) foreach (var k in new[] { .91, .82, .74 }) Koy(govde, new Path { Data = Daire(s / 2, s / 2 * k), Stroke = U.Firca(U.C(20, 255, 255, 255)), StrokeThickness = 1 }, 0, 0);
                double et = s / 2 * (s > 40 ? .63 : .72); Koy(govde, new Path { Data = Daire(s / 2, et), Fill = boya }, 0, 0);
                if (resim == null) Nota(govde, s, yazi);
                Koy(govde, new Path { Data = Daire(s / 2, Math.Max(1.2, s * .028)), Fill = U.Firca(U.C(255, 12, 13, 16)) }, 0, 0);
                IsVisibleChanged += (q, e) => Donus(); Loaded += (q, e) => Donus(); Unloaded += (q, e) => Dur();
            }
            else
            {
                Koy(govde, new Path { Data = sekil, Fill = boya }, 0, 0);
                if (resim == null) Nota(govde, s, yazi);
                Koy(govde, new Path { Data = sekil, Stroke = kenar, StrokeThickness = 1 }, 0, 0);
            }
            double hedef = caliyor || !kucult || t == null ? 1 : .9; var sc = new ScaleTransform(hedef, hedef, merkez.X, merkez.Y); ic.RenderTransform = sc;
            if (SystemParameters.ClientAreaAnimation && iz != null)
            {
                var ez = new QuinticEase { EasingMode = EasingMode.EaseOut };
                if (yeni)
                {
                    var eski = new Path { Data = sekil, Fill = iz.Boya, IsHitTestVisible = false }; Koy(ic, eski, 0, 0); eski.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(380)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });
                }
                double ilk = yeni ? hedef * .88 : iz.Olcek; if (Math.Abs(ilk - hedef) > .001) { var an = new DoubleAnimation(ilk, hedef, TimeSpan.FromMilliseconds(460)) { EasingFunction = ez }; sc.BeginAnimation(ScaleTransform.ScaleXProperty, an); sc.BeginAnimation(ScaleTransform.ScaleYProperty, an); }
            }
            izler[yuva] = new Iz { Key = key, Boya = boya, Olcek = hedef };
        }
        double Aci() { if (caliyor) donukAci = DateTime.UtcNow.TimeOfDay.TotalSeconds * 45 % 360; return donukAci; }
        void Donus()
        {
            bool v = caliyor && IsVisible && SystemParameters.ClientAreaAnimation; if (!v) { Dur(); return; } if (donuyor) return; donuyor = true;
            double a = Aci(); var an = new DoubleAnimation(a, a + 360, TimeSpan.FromSeconds(8)) { RepeatBehavior = RepeatBehavior.Forever }; Timeline.SetDesiredFrameRate(an, kareHizi); don.BeginAnimation(RotateTransform.AngleProperty, an);
        }
        void Dur() { if (!donuyor) return; donuyor = false; double a = Aci(); don.BeginAnimation(RotateTransform.AngleProperty, null); don.Angle = a; }

        static void Koy(Canvas c, UIElement e, double x, double y) { SetLeft(e, x); SetTop(e, y); c.Children.Add(e); }
        static void Nota(Canvas c, double s, double boy) { var n = U.I("\uE8D6", boy, .9); n.Width = s; n.Foreground = Brushes.White; Koy(c, n, 0, (s - boy) / 2); }
        static Color Koyu(Color c, double k) { return Color.FromRgb((byte)(c.R * k), (byte)(c.G * k), (byte)(c.B * k)); }
        static Geometry Daire(double m, double r) { var g = new EllipseGeometry(new Point(m, m), r, r); g.Freeze(); return g; }
        /// <summary>Köşesi düz kenara yumuşakça bağlanan (sürekli eğrilikli) dikdörtgen.</summary>
        public static Geometry Surekli(double w, double h, double r)
        {
            double a = Math.Min(r * 1.35, Math.Min(w, h) / 2), c = a * .25; var g = new StreamGeometry();
            using (var x = g.Open())
            {
                x.BeginFigure(new Point(a, 0), true, true); x.LineTo(new Point(w - a, 0), true, false); x.BezierTo(new Point(w - c, 0), new Point(w, c), new Point(w, a), true, false);
                x.LineTo(new Point(w, h - a), true, false); x.BezierTo(new Point(w, h - c), new Point(w - c, h), new Point(w - a, h), true, false);
                x.LineTo(new Point(a, h), true, false); x.BezierTo(new Point(c, h), new Point(0, h - c), new Point(0, h - a), true, false);
                x.LineTo(new Point(0, a), true, false); x.BezierTo(new Point(0, c), new Point(c, 0), new Point(a, 0), true, false);
            }
            g.Freeze(); return g;
        }

        // ---------------- Önbellekler ----------------
        static readonly Dictionary<int, KeyValuePair<byte[], BitmapSource>> cozulen = new Dictionary<int, KeyValuePair<byte[], BitmapSource>>();
        static BitmapSource Coz(byte[] b, int px)
        {
            if (b == null) return null; KeyValuePair<byte[], BitmapSource> v; if (cozulen.TryGetValue(px, out v) && v.Key == b) return v.Value;
            var i = Oku(b, px); cozulen[px] = new KeyValuePair<byte[], BitmapSource>(b, i); return i;
        }
        static BitmapImage Oku(byte[] b, int px) { try { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = px; i.StreamSource = new MemoryStream(b); i.EndInit(); i.Freeze(); return i; } catch { return null; } }

        static byte[] arkaKapak; static bool arkaBeyaz; static Brush arka;
        /// <summary>Kapağın 32 piksellik kopyasını bir kez bulanıklaştırır; büyütülünce yumuşak bir zemin olur.</summary>
        public static Brush Bulanik(byte[] kapak, bool beyaz)
        {
            if (kapak == null) return null; if (kapak == arkaKapak && beyaz == arkaBeyaz) return arka;
            arkaKapak = kapak; arkaBeyaz = beyaz; arka = null; var src = Oku(kapak, 32); if (src == null) return null;
            try
            {
                var f = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0); int w = f.PixelWidth, h = f.PixelHeight, st = w * 4; var p = new byte[st * h]; f.CopyPixels(p, st, 0); var q = new byte[p.Length];
                for (int tur = 0; tur < 3; tur++) { Kutu(p, q, w, h, 4, st, 4); Kutu(q, p, h, w, st, 4, 4); }
                for (int i = 0; i < p.Length; i += 4) { for (int k = 0; k < 3; k++) p[i + k] = (byte)(beyaz ? p[i + k] * .28 + 255 * .72 : p[i + k] * .4); p[i + 3] = 255; }
                var s = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, p, st); s.Freeze(); var ib = new ImageBrush(s) { Stretch = Stretch.UniformToFill }; ib.Freeze(); arka = ib;
            }
            catch (Exception ex) { Log.Write("kapak zemini: " + ex.Message); }
            return arka;
        }
        static void Kutu(byte[] a, byte[] b, int uzun, int satir, int adim, int satirAdim, int r)
        {
            for (int y = 0; y < satir; y++) for (int x = 0; x < uzun; x++) for (int k = 0; k < 4; k++)
            {
                int top = 0; for (int d = -r; d <= r; d++) top += a[y * satirAdim + Math.Max(0, Math.Min(uzun - 1, x + d)) * adim + k];
                b[y * satirAdim + x * adim + k] = (byte)(top / (2 * r + 1));
            }
        }

        static readonly Dictionary<string, KeyValuePair<DateTime, ImageSource>> kucukler = new Dictionary<string, KeyValuePair<DateTime, ImageSource>>();
        /// <summary>Duvar kağıdı küçük resimleri her sayfa açılışında yeniden çözülmesin.</summary>
        public static ImageSource Kucuk(string yol, int px)
        {
            if (string.IsNullOrEmpty(yol)) return null; DateTime t; try { t = File.GetLastWriteTimeUtc(yol); } catch { t = DateTime.MinValue; }
            KeyValuePair<DateTime, ImageSource> v; if (kucukler.TryGetValue(yol, out v) && v.Key == t) return v.Value;
            var i = U.Resim(yol, px); if (kucukler.Count > 120) kucukler.Clear(); kucukler[yol] = new KeyValuePair<DateTime, ImageSource>(t, i); return i;
        }
    }
}
