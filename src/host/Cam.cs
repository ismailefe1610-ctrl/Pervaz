using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Pervaz
{
    /// <summary>Cam malzemesi: bulanıklık, kenar kırılması, renk.</summary>
    class Malzeme
    {
        public string Ad; public int Blur; public double Refr, Sat, Tint, Luma; public byte R, G, B; public bool Yakala = true, TemaRengi;
        public static readonly Dictionary<string, Malzeme> Hepsi = new Dictionary<string, Malzeme>
        {
            { "sivi", new Malzeme { Ad = "Sıvı cam", Blur = 5, Refr = .62, Sat = 1.4, Tint = .10, Luma = .34, R = 10, G = 14, B = 26 } },
            { "berrak", new Malzeme { Ad = "Berrak cam", Blur = 1, Refr = .8, Sat = 1.2, Tint = .04, Luma = .42, R = 8, G = 12, B = 20 } },
            { "buzlu", new Malzeme { Ad = "Buzlu cam", Blur = 18, Refr = .2, Sat = 1.25, Tint = .26, Luma = .3, R = 44, G = 52, B = 74 } },
            { "duman", new Malzeme { Ad = "Füme cam", Blur = 12, Refr = .3, Sat = 1.1, Tint = .58, Luma = .18, R = 10, G = 12, B = 20 } },
            { "renkli", new Malzeme { Ad = "Temanın rengi", Blur = 12, Refr = .4, Sat = 1.3, Tint = .34, Luma = .22, TemaRengi = true } },
            { "lagun", new Malzeme { Ad = "Lagün", Blur = 8, Refr = .5, Sat = 1.3, Tint = .36, Luma = .2, R = 6, G = 86, B = 96 } },
            { "gul", new Malzeme { Ad = "Gül", Blur = 8, Refr = .5, Sat = 1.25, Tint = .36, Luma = .2, R = 128, G = 44, B = 78 } },
            { "kobalt", new Malzeme { Ad = "Kobalt", Blur = 8, Refr = .5, Sat = 1.3, Tint = .38, Luma = .2, R = 20, G = 52, B = 150 } },
            { "mor", new Malzeme { Ad = "Mor", Blur = 8, Refr = .5, Sat = 1.3, Tint = .38, Luma = .2, R = 78, G = 34, B = 140 } },
            { "duz", new Malzeme { Ad = "Düz (en az güç)", Blur = 0, Refr = 0, Sat = 1, Tint = 1, Luma = 0, R = 20, G = 23, B = 31, Yakala = false } }
        };
        public static Malzeme Bul(string k) { Malzeme m; return k != null && Hepsi.TryGetValue(k, out m) ? m : Hepsi["sivi"]; }
    }

    /// <summary>Camın o anki yeri ve biçimi (ekran pikseli). Değişmez; iş parçacıkları arasında güvenle paylaşılır.</summary>
    class CamBicim { public int X, Y, W, H, R; public bool Kir = true, Ust; public Malzeme M; public Color Tema, A, B; public double Isik; }

    /// <summary>
    /// Arkasındaki görüntüyü okuyup kırarak çizen yüzey. Görüntü yalnızca bellekte kalır, kaydedilmez.
    /// Arkası değişmiyorsa çizim yapılmaz; güç harcamasının büyük kısmı buradan kazanılır.
    /// </summary>
    class CamYuzey
    {
        public volatile CamBicim Bicim; public volatile bool Gorunur; public readonly System.Windows.Controls.Image Gorsel = new System.Windows.Controls.Image { Stretch = Stretch.Fill, IsHitTestVisible = false };
        internal WriteableBitmap Bmp; internal volatile bool Bekliyor; internal long Sonraki; internal int Durgun, RefN; internal uint[] Ref = new uint[0], Yeni = new uint[0]; internal string SonHal = ""; internal double Luma = -1;
        internal int[] Harita; internal byte[] Kenar; internal string HaritaKey = ""; internal byte[] Kucuk = new byte[0], Gecici = new byte[0], Cikti = new byte[0]; internal double[] Dalga = new double[0];
        public Action Cizildi;
    }

    static unsafe class CamMotoru
    {
        static readonly List<CamYuzey> yuzeyler = new List<CamYuzey>(); static Thread thread; static volatile bool run; public static volatile int Fps = 15; public static volatile float[] Bant; public static volatile bool Muzik;
        static readonly AutoResetEvent dur = new AutoResetEvent(false); static readonly System.Diagnostics.Stopwatch sure = System.Diagnostics.Stopwatch.StartNew();

        public static void Ekle(CamYuzey y) { lock (yuzeyler) if (!yuzeyler.Contains(y)) yuzeyler.Add(y); if (!run) { run = true; thread = new Thread(Loop) { IsBackground = true, Name = "cam", Priority = ThreadPriority.BelowNormal }; thread.Start(); } dur.Set(); }
        public static void Cikar(CamYuzey y) { lock (yuzeyler) { yuzeyler.Remove(y); if (yuzeyler.Count == 0) { run = false; dur.Set(); } } }
        /// <summary>Biçim değişti: bir sonraki turu bekleme.</summary>
        public static void Uyandir() { dur.Set(); }

        /// <summary>Denemelerde ekran yerine kullanılan 1920x1080 örnek görüntü.</summary>
        public static volatile int[] Ornek1;
        public static string Tani() { lock (yuzeyler) return "run=" + run + " " + string.Join(" / ", yuzeyler.Select(y => "gor=" + y.Gorunur + " bekl=" + y.Bekliyor + " durgun=" + y.Durgun + " bmp=" + (y.Bmp == null ? "yok" : y.Bmp.PixelWidth + "x" + y.Bmp.PixelHeight) + " luma=" + y.Luma.ToString("0.00") + " img=" + y.Gorsel.ActualWidth + "x" + y.Gorsel.ActualHeight + " " + (y.Bicim == null ? "bicim yok" : y.Bicim.W + "x" + y.Bicim.H + "@" + y.Bicim.X + "," + y.Bicim.Y))); }
        static void Loop()
        {
            IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), dib = IntPtr.Zero, old = IntPtr.Zero; byte* bits = null; int bw = 0, bh = 0; var me = Thread.CurrentThread;
            try
            {
                while (run && thread == me)
                {
                    CamYuzey[] list; lock (yuzeyler) list = yuzeyler.Where(y => y.Gorunur && y.Bicim != null).ToArray();
                    int bekle = 400; double bos = PowerGuard.IdleSeconds(); bool yuk = PowerGuard.Yuk, yogun = PowerGuard.Yogun || yuk;
                    foreach (var y in list)
                    {
                        var f = y.Bicim; if (f.W < 8 || f.H < 8 || f.W > 8000 || f.H > 3000) continue; if (y.Bekliyor) { bekle = Math.Min(bekle, 15); continue; }
                        bool muzik = Muzik && !yuk && f.Isik > 0 && Bant != null; var hal = f.X + "," + f.Y + "," + f.W + "," + f.H + "," + f.R + "," + f.Kir + "," + f.M.Ad + f.Tema + f.A + f.B + f.Isik + muzik; bool yeni = hal != y.SonHal;
                        if (!yeni && !muzik && !f.M.Yakala) continue;
                        long an = sure.ElapsedMilliseconds; if (!yeni && an < y.Sonraki - 12) { bekle = Math.Min(bekle, (int)(y.Sonraki - an)); continue; }
                        if (f.W > bw || f.H > bh)
                        {
                            bw = Math.Max(bw, f.W); bh = Math.Max(bh, f.H); if (dib != IntPtr.Zero) { SelectObject(mem, old); DeleteObject(dib); }
                            var bi = new BITMAPINFO { biSize = 40, biWidth = bw, biHeight = -bh, biPlanes = 1, biBitCount = 32 }; IntPtr p; dib = CreateDIBSection(screen, ref bi, 0, out p, IntPtr.Zero, 0); if (dib == IntPtr.Zero) { bw = bh = 0; continue; }
                            bits = (byte*)p; old = SelectObject(mem, dib);
                        }
                        if (f.M.Yakala) { if (Ornek1 != null) { for (int j = 0; j < f.H; j++) for (int i = 0; i < f.W; i++) ((int*)(bits + (long)j * bw * 4))[i] = Ornek1[Math.Min(1079, Math.Max(0, f.Y + j)) * 1920 + Math.Min(1919, Math.Max(0, f.X + i))]; } else if (!BitBlt(mem, 0, 0, f.W, f.H, screen, f.X, f.Y, 0xCC0020)) { y.Sonraki = an + 200; bekle = Math.Min(bekle, 200); continue; } GdiFlush(); }
                        int n = 0, fark = f.M.Yakala ? Fark(y, f, bits, bw * 4, out n) : 0; y.Durgun = fark == 0 ? y.Durgun + 1 : 0;
                        int ara = Aralik(f, fark, y.Durgun, muzik, yogun, bos); y.Sonraki = an + ara; bekle = Math.Min(bekle, ara);
                        if (fark == 0 && !yeni && !muzik) continue;
                        if (f.M.Yakala) { var t = y.Ref; y.Ref = y.Yeni; y.Yeni = t; y.RefN = n; } // karşılaştırma hep son çizilen görüntüyle: yavaş değişim birikir
                        y.SonHal = hal; Isle(y, f, bits, bw * 4, muzik); y.Bekliyor = true; var gy = y; var gf = f;
                        y.Gorsel.Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() => Yukle(gy, gf)));
                    }
                    dur.WaitOne(Math.Max(8, bekle - 8));
                }
            }
            catch (Exception ex) { Log.Write("cam: " + ex); }
            finally { if (dib != IntPtr.Zero) { SelectObject(mem, old); DeleteObject(dib); } DeleteDC(mem); ReleaseDC(IntPtr.Zero, screen); if (thread == me) run = false; }
        }

        /// <summary>Seyrek örneklerle değişim ölçüsü. 0: aynı, 1: hafif, 2: büyük.</summary>
        static int Fark(CamYuzey y, CamBicim f, byte* src, int stride, out int n)
        {
            int en = ((f.W + 8) / 9) * ((f.H + 3) / 6 + 1); if (y.Yeni.Length < en) y.Yeni = new uint[en]; n = 0;
            for (int j = 2; j < f.H; j += 6) { uint* r = (uint*)(src + (long)j * stride); for (int i = (j * 3) % 9; i < f.W && n < en; i += 9) y.Yeni[n++] = r[i] & 0xFFFFFF; }
            if (n == 0 || n != y.RefN) return 2; long toplam = 0; int sayi = 0;
            for (int k = 0; k < n; k++)
            {
                uint a = y.Yeni[k], b = y.Ref[k]; if (a == b) continue; int d0 = Math.Abs((int)(a & 255) - (int)(b & 255)), d1 = Math.Abs((int)(a >> 8 & 255) - (int)(b >> 8 & 255)), d2 = Math.Abs((int)(a >> 16 & 255) - (int)(b >> 16 & 255)); toplam += d0 + d1 + d2; if (d0 > 10 || d1 > 10 || d2 > 10) sayi++;
            }
            return toplam > 9L * n || sayi > n / 12 ? 2 : sayi > 0 || toplam * 2 > 3L * n ? 1 : 0;
        }

        /// <summary>Bir sonraki yakalamaya kadar beklenecek süre (ms). Arkası yavaşsa, oyun ya da büyük pencere öndeyse, kullanıcı başında değilse seyrekleşir.</summary>
        static int Aralik(CamBicim f, int fark, int durgun, bool muzik, bool yogun, double bos)
        {
            int taban = 1000 / Math.Max(4, Fps), ara = muzik ? (Fps > 16 ? taban : taban + 22) : fark == 2 ? taban : durgun > 8 ? 330 : Math.Max(taban, 160);
            if (!muzik && f.W * f.H > 200000) ara = Math.Max(ara, fark == 2 ? 100 : 160);
            if (yogun) ara = Math.Max(ara, muzik ? 170 : 250);
            if (!muzik && bos > 60) ara = Math.Max(ara, 330);
            return ara;
        }

        static void Yukle(CamYuzey y, CamBicim f)
        {
            try
            {
                if (y.Bmp == null || y.Bmp.PixelWidth != f.W || y.Bmp.PixelHeight != f.H) { y.Bmp = new WriteableBitmap(f.W, f.H, 96, 96, PixelFormats.Bgr32, null); y.Gorsel.Source = y.Bmp; }
                y.Bmp.WritePixels(new System.Windows.Int32Rect(0, 0, f.W, f.H), y.Cikti, f.W * 4, 0); if (y.Cizildi != null) y.Cizildi();
            }
            catch (Exception ex) { Log.Write("cam yukle: " + ex.Message); }
            finally { y.Bekliyor = false; }
        }

        static void Isle(CamYuzey y, CamBicim f, byte* src, int stride, bool muzik)
        {
            int w = f.W, h = f.H, s = f.M.Blur <= 1 ? 1 : 2, sw = (w + s - 1) / s, sh = (h + s - 1) / s; int need = sw * sh * 4; if (y.Kucuk.Length != need) { y.Kucuk = new byte[need]; y.Gecici = new byte[need]; }
            if (y.Cikti.Length != w * h * 4) y.Cikti = new byte[w * h * 4]; var m = f.M; double lumaSum = 0;
            byte cr = m.TemaRengi ? (byte)(f.Tema.R * .55) : m.R, cg = m.TemaRengi ? (byte)(f.Tema.G * .55) : m.G, cb = m.TemaRengi ? (byte)(f.Tema.B * .55) : m.B;
            fixed (byte* kk = y.Kucuk, gg = y.Gecici, o = y.Cikti)
            {
                if (m.Yakala)
                {
                    for (int j = 0; j < sh; j++)
                    {
                        byte* d = kk + j * sw * 4, a = src + (long)Math.Min(h - 1, j * s) * stride, b = src + (long)Math.Min(h - 1, j * s + s - 1) * stride;
                        for (int i = 0; i < sw; i++, d += 4) { int x0 = Math.Min(w - 1, i * s) * 4, x1 = Math.Min(w - 1, i * s + s - 1) * 4; d[0] = (byte)((a[x0] + a[x1] + b[x0] + b[x1]) >> 2); d[1] = (byte)((a[x0 + 1] + a[x1 + 1] + b[x0 + 1] + b[x1 + 1]) >> 2); d[2] = (byte)((a[x0 + 2] + a[x1 + 2] + b[x0 + 2] + b[x1 + 2]) >> 2); }
                    }
                    int rad = Math.Min(m.Blur / s, Math.Min(sw, sh) / 2 - 1); if (rad >= 1) for (int k = 0; k < 2; k++) { BlurH(kk, gg, sw, sh, rad); BlurV(gg, kk, sw, sh, rad); }
                    int n = 0; for (int i = 0; i < need; i += 52) { lumaSum += kk[i] * .11 + kk[i + 1] * .59 + kk[i + 2] * .3; n++; } double L = lumaSum / Math.Max(1, n) / 255; y.Luma = y.Luma < 0 || Math.Abs(L - y.Luma) > .3 ? L : y.Luma + (L - y.Luma) * .25;
                }
                HaritaKur(y, f, s, sw, sh);
                double tint = m.Yakala ? Math.Min(.85, m.Tint + m.Luma * Math.Max(0, y.Luma - .18) * 1.25) : 1; int T = (int)(tint * 256), S = (int)(m.Sat * 256), tb = cb * T, tg = cg * T, tr = cr * T, IT = 256 - T;
                fixed (int* mp = y.Harita) fixed (byte* kn = y.Kenar)
                {
                    int swb = sw * 4; int* q = mp; byte* e = kn; byte* d = o;
                    for (int j = 0; j < h; j++) for (int i = 0; i < w; i++, q += 2, e++, d += 4)
                    {
                        int B, G, R;
                        if (!m.Yakala) { B = cb; G = cg; R = cr; }
                        else
                        {
                            int X = q[0], Y = q[1]; Ornek(kk, swb, sw, sh, X, Y, out B, out G, out R);
                            if (*e > 12) { int gx = (i * 16 / s - X) * *e >> 11, gy = (j * 16 / s - Y) * *e >> 11, t1, t2, t3; Ornek(kk, swb, sw, sh, X + gx, Y + gy, out t1, out t2, out t3); R = t3; Ornek(kk, swb, sw, sh, X - gx, Y - gy, out t1, out t2, out t3); B = t1; } // kenarda renk ayrışması
                            int gray = (B * 28 + G * 151 + R * 77) >> 8; B = gray + ((B - gray) * S >> 8); G = gray + ((G - gray) * S >> 8); R = gray + ((R - gray) * S >> 8);
                            B = (B * IT + tb) >> 8; G = (G * IT + tg) >> 8; R = (R * IT + tr) >> 8; int add = *e >> 3; B += add; G += add; R += add;
                        }
                        d[0] = (byte)(B < 0 ? 0 : B > 255 ? 255 : B); d[1] = (byte)(G < 0 ? 0 : G > 255 ? 255 : G); d[2] = (byte)(R < 0 ? 0 : R > 255 ? 255 : R); d[3] = 255;
                    }
                }
                if (muzik) Dalgalar(y, f, o);
            }
        }

        static void Ornek(byte* k, int swb, int sw, int sh, int X, int Y, out int B, out int G, out int R)
        {
            int x = X >> 4, y = Y >> 4, fx = X & 15, fy = Y & 15; if (x < 0) { x = 0; fx = 0; } else if (x >= sw - 1) { x = sw - 1; fx = 0; } if (y < 0) { y = 0; fy = 0; } else if (y >= sh - 1) { y = sh - 1; fy = 0; }
            byte* a = k + y * swb + x * 4, b = fx > 0 ? a + 4 : a, c = fy > 0 ? a + swb : a, d = fy > 0 ? b + swb : b; int w0 = (16 - fx) * (16 - fy), w1 = fx * (16 - fy), w2 = (16 - fx) * fy, w3 = fx * fy;
            B = (a[0] * w0 + b[0] * w1 + c[0] * w2 + d[0] * w3) >> 8; G = (a[1] * w0 + b[1] * w1 + c[1] * w2 + d[1] * w3) >> 8; R = (a[2] * w0 + b[2] * w1 + c[2] * w2 + d[2] * w3) >> 8;
        }

        /// <summary>Her piksel için camın hangi noktayı göstereceği. Biçim değişmedikçe yeniden hesaplanmaz.</summary>
        static void HaritaKur(CamYuzey y, CamBicim f, int s, int sw, int sh)
        {
            var key = f.W + "," + f.H + "," + f.R + "," + f.Kir + "," + f.M.Ad + f.Ust; if (key == y.HaritaKey) return; y.HaritaKey = key; int w = f.W, h = f.H; if (y.Harita == null || y.Harita.Length < w * h * 2) { y.Harita = new int[w * h * 2 + 4096]; y.Kenar = new byte[w * h + 2048]; } // canlandırmada her karede yeni dizi ayrılmasın
            double r = Math.Min(f.R, Math.Min(w, h) / 2.0), band = Math.Min(Math.Min(w, h) * .42, 46), guc = f.Kir ? f.M.Refr * band * 1.35 : 0;
            for (int j = 0, n = 0; j < h; j++) for (int i = 0; i < w; i++, n++)
            {
                double px = i + .5 - w / 2.0, py = j + .5 - h / 2.0, qx = Math.Abs(px) - (w / 2.0 - r), qy = Math.Abs(py) - (h / 2.0 - r); if (f.Ust && py < 0) { qy = -1e3; if (qx < 0) qx = Math.Abs(px) - (w / 2.0 - r); }
                double ox = Math.Max(qx, 0), oy = Math.Max(qy, 0), len = Math.Sqrt(ox * ox + oy * oy), d = -(len + Math.Min(Math.Max(qx, qy), 0) - r), nx, ny;
                if (len > .001) { nx = ox / len * Math.Sign(px); ny = oy / len * Math.Sign(py); } else if (qx > qy) { nx = Math.Sign(px); ny = 0; } else { nx = 0; ny = Math.Sign(py); }
                double t = Math.Max(0, Math.Min(1, 1 - d / band)), k = guc * (1 - Math.Sqrt(Math.Max(0, 1 - t * t)));
                y.Harita[n * 2] = (int)((i - nx * k) * 16 / s); y.Harita[n * 2 + 1] = (int)((j - ny * k) * 16 / s);
                y.Kenar[n] = (byte)(f.Kir && f.M.Yakala ? Math.Min(255, Math.Pow(t, 3) * 190 * (.55 + .45 * Math.Max(0, -(nx * .5 + ny * .86)))) : 0);
            }
        }

        /// <summary>Şarkının kapağındaki renkler, ritimle birlikte camın içinden yükselir.</summary>
        static void Dalgalar(CamYuzey y, CamBicim f, byte* o)
        {
            var b = Bant; int w = f.W, h = f.H; bool dik = h > w * 1.4; int L = dik ? h : w, K = dik ? w : h; if (y.Dalga.Length != L) y.Dalga = new double[L];
            for (int i = 0; i < L; i++) { double p = Math.Abs(i - L / 2.0) / (L / 2.0) * 21, fr = p - Math.Floor(p); int a = Math.Min(b.Length - 1, (int)p), c = Math.Min(b.Length - 1, a + 1); fr = fr * fr * (3 - 2 * fr); double v = b[a] * (1 - fr) + b[c] * fr; y.Dalga[i] += (v - y.Dalga[i]) * .55; }
            for (int i = 0; i < L; i++)
            {
                double e = y.Dalga[i] * f.Isik, u = i / (double)L; int R = (int)(f.A.R + (f.B.R - f.A.R) * u), G = (int)(f.A.G + (f.B.G - f.A.G) * u), B = (int)(f.A.B + (f.B.B - f.A.B) * u); int top = (int)(K * Math.Min(1, e * 1.25 + .12));
                for (int j = 0; j < top; j++)
                {
                    double q = 1 - j / (double)top; int k = (int)(q * q * (90 + 130 * e)); if (k > 210) k = 210; byte* d = dik ? o + (i * w + j) * 4 : o + ((h - 1 - j) * w + i) * 4;
                    d[0] = (byte)(d[0] + ((255 - d[0]) * B * k >> 16)); d[1] = (byte)(d[1] + ((255 - d[1]) * G * k >> 16)); d[2] = (byte)(d[2] + ((255 - d[2]) * R * k >> 16));
                }
            }
        }

        static void BlurH(byte* s, byte* d, int w, int h, int r)
        {
            int n = 2 * r + 1, mul = 65536 / n; for (int y = 0; y < h; y++) { byte* a = s + y * w * 4, o = d + y * w * 4; int b = 0, g = 0, q = 0; for (int i = -r; i <= r; i++) { byte* p = a + Math.Max(0, Math.Min(w - 1, i)) * 4; b += p[0]; g += p[1]; q += p[2]; }
                for (int x = 0; x < w; x++) { o[x * 4] = (byte)(b * mul >> 16); o[x * 4 + 1] = (byte)(g * mul >> 16); o[x * 4 + 2] = (byte)(q * mul >> 16); byte* i = a + Math.Min(w - 1, x + r + 1) * 4, u = a + Math.Max(0, x - r) * 4; b += i[0] - u[0]; g += i[1] - u[1]; q += i[2] - u[2]; } }
        }
        static void BlurV(byte* s, byte* d, int w, int h, int r)
        {
            int n = 2 * r + 1, mul = 65536 / n, st = w * 4; int* t = stackalloc int[Math.Min(w, 4100) * 3]; if (w > 4100) return; for (int x = 0; x < w * 3; x++) t[x] = 0;
            for (int i = -r; i <= r; i++) { byte* p = s + Math.Max(0, Math.Min(h - 1, i)) * st; for (int x = 0; x < w; x++) { t[x * 3] += p[x * 4]; t[x * 3 + 1] += p[x * 4 + 1]; t[x * 3 + 2] += p[x * 4 + 2]; } }
            for (int y = 0; y < h; y++) { byte* o = d + y * st, i = s + Math.Min(h - 1, y + r + 1) * st, u = s + Math.Max(0, y - r) * st; for (int x = 0; x < w; x++) { int* q = t + x * 3; o[x * 4] = (byte)(q[0] * mul >> 16); o[x * 4 + 1] = (byte)(q[1] * mul >> 16); o[x * 4 + 2] = (byte)(q[2] * mul >> 16); q[0] += i[x * 4] - u[x * 4]; q[1] += i[x * 4 + 1] - u[x * 4 + 1]; q[2] += i[x * 4 + 2] - u[x * 4 + 2]; } }
        }

        [StructLayout(LayoutKind.Sequential)] struct BITMAPINFO { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPels, biYPels, biClrUsed, biClrImportant, c0; }
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO bi, uint u, out IntPtr bits, IntPtr sec, uint off);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint r);
        [DllImport("gdi32.dll")] static extern bool GdiFlush();
    }
}
