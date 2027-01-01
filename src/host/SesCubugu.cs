using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Pervaz
{
    /// <summary>
    /// Çıkan sese göre hareket eden çubuk. Yalnızca görünürken ve ses varken çizer; sessizlikte uyur, yeni ses gelince Kabuk uyandırır.
    /// Biçimler: cubuk (ortadan açılan çubuklar), dalga (iki katlı yumuşak dalga), nokta (tepe noktalı çubuklar).
    /// </summary>
    class SesCubugu : FrameworkElement
    {
        static readonly List<SesCubugu> uyuyanlar = new List<SesCubugu>(); public static volatile bool Uyuyor;
        readonly int n; readonly string bicim; readonly double[] v, tepe, dusme; readonly Brush[] boya, soluk; readonly Brush dolgu, arka; long son; double faz, sessiz; bool bagli;
        // Ekran hızındaki çizim olayı yerine ortak zamanlayıcı: WPF iki çizim arasında gerçekten uyur.
        static readonly List<SesCubugu> canli = new List<SesCubugu>(); static System.Windows.Threading.DispatcherTimer zaman; static readonly System.Diagnostics.Stopwatch sure = System.Diagnostics.Stopwatch.StartNew();
        static void Vur(object s, EventArgs e) { var ara = Aralik; if (zaman.Interval != ara) zaman.Interval = ara; foreach (var x in canli.ToArray()) x.Kare(); if (canli.Count == 0) zaman.Stop(); }
        static TimeSpan Aralik { get { return TimeSpan.FromSeconds(PowerGuard.Yuk ? .14 : PowerGuard.Yogun ? Math.Max(.07, Kabuk.SesKare) : Math.Max(.016, Kabuk.SesKare)); } }

        public SesCubugu(double w, double h, int n, string bicim, Color a, Color b)
        {
            this.n = Math.Max(3, n); this.bicim = bicim; Width = w; Height = h; IsHitTestVisible = false; VerticalAlignment = VerticalAlignment.Center; SnapsToDevicePixels = false; n = this.n; v = new double[n]; tepe = new double[n]; dusme = new double[n]; boya = new Brush[n]; soluk = new Brush[n]; a = Acik(a); b = Acik(b);
            for (int i = 0; i < n; i++) { double u = i / (n - 1.0); var c = Color.FromRgb((byte)(a.R + (b.R - a.R) * u), (byte)(a.G + (b.G - a.G) * u), (byte)(a.B + (b.B - a.B) * u)); boya[i] = U.Firca(c); soluk[i] = U.Firca(U.Al(c, .55)); }
            dolgu = new LinearGradientBrush(U.Al(a, .95), U.Al(b, .95), 0); dolgu.Freeze(); arka = new LinearGradientBrush(U.Al(b, .38), U.Al(a, .38), 0); arka.Freeze();
            IsVisibleChanged += (s, e) => { if (IsVisible) Bagla(); else Coz(false); }; Loaded += (s, e) => { if (IsVisible) Bagla(); }; Unloaded += (s, e) => Coz(false);
        }
        /// <summary>Koyu kapak renkleri siyah adada kaybolmasın.</summary>
        static Color Acik(Color c) { double m = Math.Max(c.R, Math.Max(c.G, c.B)); if (U.Kat != Colors.White || m >= 170) return c; double k = 170 / Math.Max(40, m); return Color.FromRgb((byte)Math.Min(255, c.R * k + 12), (byte)Math.Min(255, c.G * k + 12), (byte)Math.Min(255, c.B * k + 12)); }

        void Bagla() { uyuyanlar.Remove(this); if (bagli) return; bagli = true; son = 0; sessiz = 0; canli.Add(this); if (zaman == null) { zaman = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Render); zaman.Tick += Vur; } if (!zaman.IsEnabled) { zaman.Interval = Aralik; zaman.Start(); } }
        void Coz(bool uyu) { if (bagli) { bagli = false; canli.Remove(this); } uyuyanlar.Remove(this); if (uyu) { uyuyanlar.Add(this); Uyuyor = true; } }
        public static void Uyandir() { foreach (var x in uyuyanlar.ToArray()) x.Bagla(); }

        void Kare()
        {
            long t = sure.ElapsedMilliseconds; double dt = son == 0 ? .016 : Math.Min(.1, (t - son) / 1000.0); son = t;
            var b = Kabuk.CanliBant; double top = 0; double hizli = 1 - Math.Exp(-dt * 30), yavas = 1 - Math.Exp(-dt * 8.5);
            for (int i = 0; i < n; i++)
            {
                double h = 0; if (b != null) { double u = i / (n - 1.0); if (bicim == "dalga") u = Math.Abs(u - .5) * 2; double q = u * 25; int k = (int)q; double f = q - k; h = b[k] * (1 - f) + b[Math.Min(31, k + 1)] * f; h = Math.Min(1, Math.Pow(h, 1.35) * 1.22); }
                v[i] += (h - v[i]) * (h > v[i] ? hizli : yavas); if (v[i] >= tepe[i]) { tepe[i] = v[i]; dusme[i] = 0; } else { dusme[i] += dt * 2.6; tepe[i] = Math.Max(v[i], tepe[i] - dusme[i] * dt); } top += v[i] + tepe[i];
            }
            faz += dt * (1.6 + top / n * 2.2); InvalidateVisual(); if (top < .02 * n) { sessiz += dt; if (sessiz > .6) Coz(true); } else sessiz = 0;
        }

        protected override void OnRender(DrawingContext d)
        {
            double W = Width, H = Height, orta = H / 2;
            if (bicim == "dalga") { d.DrawGeometry(arka, null, Egri(W, H, 1.0, faz * .8 + 2, .75)); d.DrawGeometry(dolgu, null, Egri(W, H, .72, -faz, 1)); return; }
            double adim = W / n, en = Math.Max(2, adim * .58);
            for (int i = 0; i < n; i++)
            {
                double x = i * adim + (adim - en) / 2;
                if (bicim == "nokta") { double y = Math.Max(en, v[i] * (H - en - 2)), ty = H - Math.Max(en, tepe[i] * (H - 2)) - 1; d.DrawRoundedRectangle(soluk[i], null, new Rect(x, H - y, en, y), en / 2, en / 2); d.DrawEllipse(boya[i], null, new Point(x + en / 2, Math.Max(en / 2, ty)), en / 2, en / 2); }
                else { double y = Math.Max(en, v[i] * H); d.DrawRoundedRectangle(boya[i], null, new Rect(x, orta - y / 2, en, y), en / 2, en / 2); }
            }
        }
        Geometry Egri(double W, double H, double kat, double f, double guc)
        {
            var g = new StreamGeometry(); int m = n; var y = new double[m]; for (int i = 0; i < m; i++) { double u = i / (m - 1.0), kenar = Math.Sin(Math.PI * u); y[i] = Math.Max(.6, H / 2 * v[i] * kat * guc * (0.35 + .65 * kenar) * (.82 + .18 * Math.Sin(f * 2 + i * .9))); } double a = W / (m - 1);
            using (var c = g.Open()) { c.BeginFigure(new Point(0, H / 2 - y[0]), true, true); for (int i = 1; i < m; i++) c.BezierTo(new Point((i - .5) * a, H / 2 - y[i - 1]), new Point((i - .5) * a, H / 2 - y[i]), new Point(i * a, H / 2 - y[i]), true, true); c.LineTo(new Point(W, H / 2 + y[m - 1]), true, true); for (int i = m - 1; i > 0; i--) c.BezierTo(new Point((i - .5) * a, H / 2 + y[i]), new Point((i - .5) * a, H / 2 + y[i - 1]), new Point((i - 1) * a, H / 2 + y[i - 1]), true, true); }
            g.Freeze(); return g;
        }
    }
}
