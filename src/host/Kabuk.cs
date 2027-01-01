using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;
using System.Windows.Threading;
using static Pervaz.Native;

namespace Pervaz
{
    using Dict = Dictionary<string, object>;

    class Duvar { public string Id, Ad, Resim; }

    /// <summary>
    /// Dinamik ada ve cam çubuk. İkisi de tarayıcı motoru kullanmaz; kendi iş parçacığında, yalnızca bir şey değiştiğinde çizilir.
    /// Uygulamayla iletişim: Uygula/Haber ile içeri, Istek ile dışarı.
    /// </summary>
    static class Kabuk
    {
        static Thread thread; static Dispatcher disp; static Ada ada; static Cubuk cubuk; static bool kapandi;
        public static Action<string, object> Istek = (a, b) => { };
        // Yalnızca kabuk iş parçacığından okunur:
        public static Ayar A = new Ayar(new Dict()); public static Track Parca; public static HavaOzet Hava; public static List<Duvar> Duvarlar = new List<Duvar>(); public static string Secili = ""; public static Color Renk1 = Color.FromRgb(0x8A, 0xA4, 0xE0), Renk2 = Color.FromRgb(0xFF, 0xC4, 0x6B); public static bool Durdu;
        public static MediaWatch Medya; public static volatile float[] Bant; public static volatile HashSet<string> TamEkran = new HashSet<string>();
        public static bool Kapaniyor { get { return kapandi; } }
        /// <summary>Taze ses bantları; dinleme durduysa null.</summary>
        public static float[] CanliBant { get { return Bant != null && (sahte || unchecked(Environment.TickCount - bantAn) < 260) ? Bant : null; } } static volatile int bantAn;
        /// <summary>Ses çubuğunun iki çizimi arasındaki en kısa süre (saniye).</summary>
        public static double SesKare = .024;
        /// <summary>Müzik olsun olmasın, bir süredir ses çıkıyor mu?</summary>
        public static bool SesVar; static DispatcherTimer sesT; static object olcer; static int sesli, sesN; static DateTime sonSes;
        static void SesBak()
        {
            if (sahte) return; if (!SesGoster()) { if (SesVar) { SesVar = false; SesIster = false; } sesli = 0; return; } if (++sesN % 16 == 0 && olcer != null) { Marshal.ReleaseComObject(olcer); olcer = null; }
            if (Sistem.GenelTepe(ref olcer) > .004f) { sesli++; sonSes = DateTime.UtcNow; } else if ((DateTime.UtcNow - sonSes).TotalSeconds > 1.5) sesli = 0; bool v = sesli >= 2 || SesVar && (DateTime.UtcNow - sonSes).TotalSeconds < 4; if (v == SesVar) return; SesVar = v; SesTazele(); if (ada != null) ada.SesDurumu(); if (cubuk != null) cubuk.SesDurumu();
        }
        static bool SesGoster() { return ada != null && ada.IsVisible && A.Get("ada.ritim", true) || cubuk != null && cubuk.IsVisible && A.Get("cubuk.sesCubugu", true); }
        public static bool PanelVarsa(string ad) { if (cubuk == null) return false; cubuk.PanelAc(ad); return true; }
        public static void AdaAc() { if (ada != null) ada.Goster(); else Istek("ac", "ada"); }
        public static bool Calisiyor { get { return ada != null || cubuk != null; } }
        /// <summary>Ritim göstergesi için hoparlör dinlensin mi?</summary>
        public static volatile bool SesIster;

        static void Yap(Action f) { var d = disp; if (d == null) return; d.BeginInvoke(DispatcherPriority.Normal, new Action(() => { try { f(); } catch (Exception ex) { Log.Write("kabuk: " + ex); } })); }

        public static void Uygula(Dict kopya, string secili, List<Duvar> duvarlar, Color r1, Color r2)
        {
            var a = new Ayar(kopya); bool ister = a.Get("ada.on", true) || a.Get("cubuk.on", false) || Kose.Gerekli(a); if (kapandi || !ister && disp == null) return;
            if (disp == null)
            {
                var hazir = new ManualResetEventSlim(); thread = new Thread(() => { disp = Dispatcher.CurrentDispatcher; disp.UnhandledException += (s, e) => { Log.Write("kabuk: " + e.Exception); e.Handled = true; }; hazir.Set(); Dispatcher.Run(); }) { IsBackground = true, Name = "kabuk" };
                thread.SetApartmentState(ApartmentState.STA); thread.Start(); hazir.Wait();
            }
            Yap(() =>
            {
                A = a; Secili = secili; Duvarlar = duvarlar; Renk1 = r1; Renk2 = r2; CamMotoru.Fps = a.Get("power.profile", "balanced") == "eco" ? 8 : a.Get("power.profile", "balanced") == "quality" ? 30 : 16; { var pr = a.Get("power.profile", "balanced"); SesKare = pr == "quality" ? .004 : pr == "eco" ? .045 : .024; }
                if (A.Get("cubuk.on", false)) { if (cubuk == null) { cubuk = new Cubuk(); cubuk.Show(); } cubuk.Kur(); } else if (cubuk != null) { cubuk.Kapat(); cubuk = null; }
                if (A.Get("ada.on", true)) { if (ada == null) { ada = new Ada(); ada.Show(); } ada.Kur(); } else if (ada != null) { ada.Kapat(); ada = null; }
                SesTazele(); Kose.Ayarla(Kose.Gerekli(A)); if (sesT == null) { sesT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; sesT.Tick += (s, e) => SesBak(); } sesT.IsEnabled = ada != null || cubuk != null;
            });
        }
        /// <summary>Üst kenardaki cam çubuğun kapladığı yer (piksel); ada onun altına iner.</summary>
        public static int UstPay(string ekran) { return cubuk != null ? cubuk.UstPay(ekran) : 0; }
        public static void AdaYerlestir() { if (ada != null) ada.Yerlestir(); }

        static bool sahte; public static void ParcaGeldi(Track t) { if (sahte && t != null && t.At.Year != 2000) return; Yap(() => { var eski = Parca; Parca = t; bool ayni = eski != null && t != null && eski.Key == t.Key && eski.Playing == t.Playing && (eski.Cover == null) == (t.Cover == null) && Math.Abs(eski.Len - t.Len) < 1; if (ayni || eski == null && t == null) return; CamMotoru.Muzik = t != null && t.Playing; if (ada != null) ada.ParcaDegisti(eski); if (cubuk != null) cubuk.ParcaDegisti(); SesTazele(); }); }
        public static void HavaGeldi(Dict d) { Yap(() => { Hava = HavaOzet.Oku(d); if (ada != null) ada.Tazele(); if (cubuk != null) cubuk.Tazele(); }); }
        public static void Sicrat(float[] b) { if (sahte && b.Length != 33) return; Bant = b; bantAn = Environment.TickCount; CamMotoru.Bant = b; if (SesCubugu.Uyuyor && b.Max() > .04f) { SesCubugu.Uyuyor = false; Yap(SesCubugu.Uyandir); } }
        public static void Ekran(HashSet<string> tam, bool durdu) { if (tam.SetEquals(TamEkran) && durdu == Durdu) return; TamEkran = tam; Yap(() => { Durdu = durdu; if (ada != null) ada.Gorunurluk(); if (cubuk != null) cubuk.Gorunurluk(); SesTazele(); }); }
        public static void Bildir(string simge, string baslik, string alt) { Yap(() => { if (ada != null) ada.Bildir(simge, baslik, alt); }); }
        /// <summary>Başlat, ağ, ses, takvim ve simge panelleri. Her iş parçacığından çağrılabilir.</summary>
        public static void PanelIste(string ad) { Yap(() => { if (cubuk != null) cubuk.PanelAc(ad); }); }
        public static void Sabitle(string yol) { if (cubuk != null) cubuk.SabitleSona(yol); }
        public static void Yenile() { Yap(() => { if (cubuk != null) cubuk.Yerlestir(); if (ada != null) ada.Yerlestir(); }); }
        public static void SesTazele() { SesIster = SesVar && SesGoster() || Parca != null && Parca.Playing && (SesGoster() || cubuk != null && cubuk.IsVisible && A.Get("cubuk.isik", true)); }

        /// <summary>Geliştirme denemeleri: fareyi oynatmadan sayfa açar, görüntüsünü dosyaya yazar.</summary>
        static string arka;
        public static void Dene(string[] k)
        {
            Yap(() =>
            {
                if (k[0] == "ayar") { int say; Istek("ayar:" + k[1], k[2] == "true" ? true : k[2] == "false" ? false : int.TryParse(k[2], out say) ? (object)say : k[2]); return; } if (k[0] == "imlec") { Ada.DeneImlec = new Native.POINT { X = int.Parse(k[1]), Y = int.Parse(k[2]) }; return; } if (k[0] == "adadurum") { Log.Write("ada durum " + k[1] + ": " + ada.Durum); return; } if (k[0] == "sesac") { if (cubuk != null) cubuk.SesAc(k[1] == "true"); return; } if (k[0] == "sesdene") { var ben = System.Windows.Forms.Application.ExecutablePath; foreach (var o in Sistem.Oturumlar()) { if (string.Equals(o.Yol, ben, StringComparison.OrdinalIgnoreCase)) { float e = o.Ses; o.Ses = .42f; float y = o.Ses; o.Sessiz = true; bool m = o.Sessiz; o.Sessiz = false; o.Ses = e; Log.Write("ses deneme: " + e + " -> " + y + " -> " + o.Ses + " sessiz=" + m + "/" + o.Sessiz); } o.Birak(); } return; } if (k[0] == "panel") { Panel.Sessiz = true; if (k[1] == "kapa") Panel.KapatHepsi(); else if (k[1] == "yaz") { if (BaslatPaneli.Kutu != null) BaslatPaneli.Kutu.Text = k[2]; } else if (cubuk != null) cubuk.PanelAc(k[1]); return; } if (k[0] == "odak") { Istek("odak", k[1] == "true"); return; } if (k[0] == "ada" && ada != null) ada.DeneSayfa(k[1]); else if (k[0] == "bildir") ada.Bildir("\uE8D6", k[1], k[2]); else if (k[0] == "buyut" && cubuk != null) cubuk.DeneBuyut(int.Parse(k[1]));
                else if (k[0] == "arka") { arka = k[1]; using (var im = System.Drawing.Image.FromFile(arka)) using (var b = new System.Drawing.Bitmap(im, 1920, 1080)) { var d = b.LockBits(new System.Drawing.Rectangle(0, 0, 1920, 1080), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb); var q = new int[1920 * 1080]; Marshal.Copy(d.Scan0, q, 0, q.Length); b.UnlockBits(d); CamMotoru.Ornek1 = q; } }
                else if (k[0] == "sar") { sahte = true; var tt = new Track { Title = k[1], Artist = k[2], App = "Spotify", Key = k[1], Playing = true, CanSeek = true, CanNext = true, CanPrev = true, Pos = 71, Len = 214, At = new DateTime(2000, 1, 1), Cover = System.IO.File.ReadAllBytes(k[3]) }; System.Drawing.Color c1, c2; Renk.Dominant(tt.Cover, out c1, out c2); tt.A = c1; tt.B = c2; ParcaGeldi(tt); Yap(() => tt.At = DateTime.UtcNow); var bb = new float[33]; for (int i = 0; i < 32; i++) bb[i] = (float)(.25 + .6 * Math.Abs(Math.Sin(i * .7)) * Math.Exp(-i / 16.0)); Sicrat(bb); }
                else if (k[0] == "cek") { var w = k[1] == "ada" ? (System.Windows.Window)ada : k[1] == "panel" ? Panel.Simdiki : cubuk; if (w == null) { Log.Write("dene: " + k[1] + " yok"); return; } int W = (int)w.ActualWidth, H = (int)w.ActualHeight; var bg = new System.Drawing.Bitmap(W, H); using (var g = System.Drawing.Graphics.FromImage(bg)) using (var im = System.Drawing.Image.FromFile(arka)) g.DrawImage(im, new System.Drawing.Rectangle(-(int)w.Left, -(int)w.Top, 1920, 1080)); var rt = new System.Windows.Media.Imaging.RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32); rt.Render((Visual)w.Content); var en = new System.Windows.Media.Imaging.PngBitmapEncoder(); en.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rt)); var ms = new System.IO.MemoryStream(); en.Save(ms); using (var ust = new System.Drawing.Bitmap(ms)) using (var g = System.Drawing.Graphics.FromImage(bg)) g.DrawImage(ust, 0, 0, W, H); bg.Save(k[2]); Log.Write("dene cam: " + CamMotoru.Tani()); }
            });
        }

        public static void Kapat()
        {
            kapandi = true; if (disp == null) return; var d = disp; 
            try { d.Invoke(DispatcherPriority.Send, TimeSpan.FromSeconds(3), new Action(() => { if (sesT != null) sesT.Stop(); Kose.Ayarla(false); Panel.KapatHepsi(); if (cubuk != null) cubuk.Kapat(); if (ada != null) ada.Kapat(); cubuk = null; ada = null; })); } catch (Exception ex) { Log.Write("kabuk kapanis: " + ex.Message); }
            d.BeginInvokeShutdown(DispatcherPriority.Normal);
        }

        // ---------------- Pencere yardımcıları ----------------
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr h, uint a);
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte sc, uint f, UIntPtr x);
        /// <summary>Windows kısayolu gönderir: Win, Win+A, Win+N gibi.</summary>
        public static void WinTus(params byte[] k) { keybd_event(0x5B, 0, 1, UIntPtr.Zero); foreach (var x in k) keybd_event(x, 0, 0, UIntPtr.Zero); foreach (var x in k) keybd_event(x, 0, 2, UIntPtr.Zero); keybd_event(0x5B, 0, 3, UIntPtr.Zero); }
        public static System.Windows.Forms.Screen EkranBul(string ad) { return System.Windows.Forms.Screen.AllScreens.FirstOrDefault(s => s.DeviceName == ad) ?? System.Windows.Forms.Screen.PrimaryScreen; }
        public static void Ac(string yol, string arg = null, string fiil = null)
        {
            try { if (fiil == null && yol.StartsWith("shell:", StringComparison.OrdinalIgnoreCase)) { arg = "\"" + yol + "\""; yol = "explorer.exe"; } System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(yol, arg ?? "") { UseShellExecute = true, Verb = fiil ?? "", WorkingDirectory = System.IO.Path.IsPathRooted(yol) && System.IO.File.Exists(yol) ? System.IO.Path.GetDirectoryName(yol) : "" }); }
            catch (System.ComponentModel.Win32Exception ex) { if (ex.NativeErrorCode != 1223) Bildir("\uE783", "Açılamadı", System.IO.Path.GetFileName(yol)); } // 1223: kullanıcı vazgeçti
            catch (Exception ex) { Log.Write("ac: " + ex.Message); Bildir("\uE783", "Açılamadı", System.IO.Path.GetFileName(yol)); }
        }
    }
}
