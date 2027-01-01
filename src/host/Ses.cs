using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Pervaz
{
    /// <summary>Ses aygıtları ve uygulama başına ses oturumları.</summary>
    static partial class Sistem
    {
        public class Aygit { public string Id, Ad; public bool Secili; }
        /// <summary>akis 0: hoparlörler, 1: mikrofonlar.</summary>
        public static List<Aygit> Aygitlar(int akis)
        {
            var l = new List<Aygit>(); IMMDeviceEnumerator en = null; IMMDeviceCollection c = null;
            try
            {
                en = Numaralayici(); string vars = ""; IMMDevice v = null; try { en.GetDefaultAudioEndpoint(akis, 1, out v); v.GetId(out vars); } catch (COMException) { } finally { if (v != null) Marshal.ReleaseComObject(v); }
                en.EnumAudioEndpoints(akis, 1, out c); uint n; c.GetCount(out n); for (uint i = 0; i < n; i++) { IMMDevice d; c.Item(i, out d); string id; d.GetId(out id); l.Add(new Aygit { Id = id, Ad = AygitAdi(d), Secili = id == vars }); Marshal.ReleaseComObject(d); }
            }
            catch (Exception ex) { Log.Write("ses aygitlari: " + ex.Message); } finally { if (c != null) Marshal.ReleaseComObject(c); if (en != null) Marshal.ReleaseComObject(en); }
            return l;
        }
        static string AygitAdi(IMMDevice d) { IDepo p = null; try { d.OpenPropertyStore(0, out p); var k = new Anahtar { fmt = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 }; Deger v; p.GetValue(ref k, out v); var s = v.vt == 31 ? Marshal.PtrToStringUni(v.p) : ""; PropVariantClear(ref v); return string.IsNullOrEmpty(s) ? "Ses aygıtı" : s; } catch { return "Ses aygıtı"; } finally { if (p != null) Marshal.ReleaseComObject(p); } }
        /// <summary>Windows'un varsayılan ses aygıtını değiştirir (Ses ayarlarındaki seçimle aynı).</summary>
        public static void AygitSec(string id) { object o = null; try { o = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9"))); var p = (IPolicyConfig)o; for (int r = 0; r < 3; r++) p.SetDefaultEndpoint(id, r); lock (gate) { if (volObj != null) Marshal.ReleaseComObject(volObj); volObj = null; } } catch (Exception ex) { Log.Write("aygit sec: " + ex.Message); } finally { if (o != null) Marshal.ReleaseComObject(o); } }

        static T Mik<T>(Func<IAudioEndpointVolume, T> f, T yok) { object o = null; try { o = Activate<IAudioEndpointVolume>(1); return f((IAudioEndpointVolume)o); } catch { return yok; } finally { if (o != null) Marshal.ReleaseComObject(o); } }
        /// <summary>Mikrofon düzeyi, mikrofon yoksa -1.</summary>
        public static float MikSes { get { return Mik(m => { float v; m.GetMasterVolumeLevelScalar(out v); return v; }, -1f); } set { Mik(m => { var g = Guid.Empty; m.SetMasterVolumeLevelScalar(Math.Max(0, Math.Min(1, value)), ref g); return 0; }, 0); } }
        public static bool MikSessiz { get { return Mik(m => { bool b; m.GetMute(out b); return b; }, false); } set { Mik(m => { var g = Guid.Empty; m.SetMute(value, ref g); return 0; }, 0); } }

        /// <summary>Ses çıkaran bir uygulama. Aynı programın bütün oturumları tek satırda birleşir.</summary>
        public class Oturum
        {
            public string Ad = "", Yol = "", Anahtar = ""; public bool SistemSesi; internal readonly List<object> Com = new List<object>();
            public float Ses { get { float v = 0; try { ((ISimpleAudioVolume)Com[0]).GetMasterVolume(out v); } catch { } return v; } set { var g = Guid.Empty; foreach (var c in Com) try { ((ISimpleAudioVolume)c).SetMasterVolume(Math.Max(0, Math.Min(1, value)), ref g); } catch { } } }
            public bool Sessiz { get { bool b = false; try { ((ISimpleAudioVolume)Com[0]).GetMute(out b); } catch { } return b; } set { var g = Guid.Empty; foreach (var c in Com) try { ((ISimpleAudioVolume)c).SetMute(value, ref g); } catch { } } }
            public float Tepe { get { float m = 0; foreach (var c in Com) try { float v; ((IAudioMeterInformation)c).GetPeakValue(out v); m = Math.Max(m, v); } catch { } return m; } }
            public void Birak() { foreach (var c in Com) try { Marshal.ReleaseComObject(c); } catch { } Com.Clear(); }
        }
        public static List<Oturum> Oturumlar()
        {
            var l = new List<Oturum>(); object mo = null, eo = null;
            try
            {
                var m = Activate<IAudioSessionManager2>(); mo = m; IAudioSessionEnumerator e; m.GetSessionEnumerator(out e); eo = e; int n; e.GetCount(out n);
                for (int i = 0; i < n; i++)
                {
                    IAudioSessionControl2 c; e.GetSession(i, out c); int durum; c.GetState(out durum); uint pid; c.GetProcessId(out pid); bool sis = c.IsSystemSoundsSession() == 0; if (durum == 2 || pid == 0 && !sis) { Marshal.ReleaseComObject(c); continue; }
                    var yol = sis ? "" : Pencereler.Yol(pid); var k = sis ? "sistem" : yol == "" ? "pid" + pid : yol.ToLowerInvariant(); var o = l.FirstOrDefault(x => x.Anahtar == k); if (o == null) l.Add(o = new Oturum { Anahtar = k, Yol = yol, SistemSesi = sis, Ad = sis ? "Sistem sesleri" : UygAdi(yol, pid) }); o.Com.Add(c);
                }
            }
            catch (Exception ex) { Log.Write("ses oturumlari: " + ex.Message); } finally { if (eo != null) Marshal.ReleaseComObject(eo); if (mo != null) Marshal.ReleaseComObject(mo); }
            return l.OrderBy(x => x.SistemSesi).ThenBy(x => x.Ad, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        static readonly Dictionary<string, string> adlar = new Dictionary<string, string>();
        static string UygAdi(string yol, uint pid) { string s; if (yol != "" && adlar.TryGetValue(yol, out s)) return s; s = ""; try { if (yol != "") { s = FileVersionInfo.GetVersionInfo(yol).FileDescription; if (string.IsNullOrWhiteSpace(s)) s = Path.GetFileNameWithoutExtension(yol); adlar[yol] = s = s.Trim(); } else s = Process.GetProcessById((int)pid).ProcessName; } catch { s = "Uygulama"; } return s; }
        public static float GenelTepe(ref object olcer) { try { if (olcer == null) olcer = Activate<IAudioMeterInformation>(); float v; ((IAudioMeterInformation)olcer).GetPeakValue(out v); return v; } catch { olcer = null; return 0; } }

        [StructLayout(LayoutKind.Sequential)] struct Anahtar { public Guid fmt; public uint pid; }
        [StructLayout(LayoutKind.Sequential)] struct Deger { public ushort vt, a, b, c; public IntPtr p, q; }
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref Deger v);
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDepo { void GetCount(out uint n); void GetAt(uint i, out Anahtar k); void GetValue(ref Anahtar k, out Deger v); }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMMDeviceCollection { void GetCount(out uint n); void Item(uint i, out IMMDevice d); }
        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAudioMeterInformation { void GetPeakValue(out float v); }
        [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPolicyConfig { void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); void i(); void j(); void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int rol); }
    }

    /// <summary>Ses karıştırıcı arayüzü; hem çubuğun panelinde hem adada kullanılır.</summary>
    static class Karistirici
    {
        class Sira { public Func<float> Al, Tepe; public Func<bool> Sus; public Surgu S; public TextBlock Y; public Border M; public FrameworkElement Sim; public TextBlock Gl; public double T; }

        public static FrameworkElement Kur(double gen, Color vurgu, bool genis, Action boyut)
        {
            var kat = U.Kat; Color cizgi = kat; var kok = new StackPanel { Width = gen }; var siralar = new List<Sira>(); var otur = new List<Sistem.Oturum>(); string anahtar = null; object olcer = null; var ustK = new StackPanel(); var uygK = new StackPanel(); kok.Children.Add(ustK); kok.Children.Add(uygK); int sayac = 0;
            Func<UIElement, TextBlock, string, Func<float>, Action<float>, Func<bool>, Action<bool>, Func<float>, FrameworkElement> sira = (sim, gl, ad, al, ver, sus, susver, tepe) =>
            {
                var s = new Sira { Al = al, Sus = sus, Tepe = tepe, Gl = gl, Sim = (FrameworkElement)sim, S = new Surgu(cizgi), Y = U.T("", 12.5, FontWeights.SemiBold, .85), M = new Border { Height = 2, CornerRadius = new CornerRadius(1), Background = U.Firca(vurgu), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 } }; siralar.Add(s); var g = new Grid { Height = 50 }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
                g.Children.Add(new Dugme(sim, 36, 36, 11, 0, .14, ad + ": sesi kapat ya da aç").On(() => { susver(!sus()); Yaz(s); })); var o = U.Dikey(U.T(ad, 12.5), s.S.Pay(0, 1, 0, 0), s.M); Grid.SetColumn(o, 1); g.Children.Add(o); s.Y.HorizontalAlignment = HorizontalAlignment.Right; Grid.SetColumn(s.Y, 2); g.Children.Add(s.Y);
                s.S.Degisti += (v, son) => { ver((float)v); if (sus() && v > 0) susver(false); s.Y.Text = Math.Round(v * 100).ToString(); }; (gl != null || ad == "Mikrofon" ? (FrameworkElement)g : s.S).MouseWheel += (a, e) => { e.Handled = true; ver(Math.Max(0, Math.Min(1, al() + (e.Delta > 0 ? .02f : -.02f)))); Yaz(s); }; Yaz(s); return g;
            };
            Action hepsi = null; Action ust = () =>
            {
                U.Kat = kat; siralar.Clear(); ustK.Children.Clear(); var gl = U.I("", 18); ustK.Children.Add(sira(gl, gl, "Genel ses", () => Math.Max(0, Sistem.Volume), v => Sistem.Volume = v, () => Sistem.Muted, v => Sistem.Muted = v, () => Sistem.GenelTepe(ref olcer)));
                if (genis) { var ay = Sistem.Aygitlar(0); if (ay.Count > 1) { ustK.Children.Add(Panel.Altbaslik("Çıkış").Pay(9, 8, 0, 4)); foreach (var a in ay) { var q = a; ustK.Children.Add(Aygit(a, "\uE7F5", () => { Sistem.AygitSec(q.Id); olcer = null; hepsi(); })); } } }
                if (Sistem.MikSes >= 0) { if (genis) { var mk = Sistem.Aygitlar(1); if (mk.Count > 1) { ustK.Children.Add(Panel.Altbaslik("Mikrofon").Pay(9, 10, 0, 4)); foreach (var a in mk) { var q = a; ustK.Children.Add(Aygit(a, "\uE720", () => { Sistem.AygitSec(q.Id); hepsi(); })); } } } var mg = U.I("\uE720", 17); ustK.Children.Add(sira(mg, null, "Mikrofon", () => Math.Max(0, Sistem.MikSes), v => Sistem.MikSes = v, () => Sistem.MikSessiz, v => Sistem.MikSessiz = v, null)); }
            };
            int ustN = 0; Action uyg = () =>
            {
                var y = Sistem.Oturumlar(); var k = string.Join("|", y.Select(x => x.Anahtar + x.Com.Count)); if (k == anahtar) { foreach (var x in y) x.Birak(); return; } anahtar = k; foreach (var x in otur) x.Birak(); otur = y; U.Kat = kat; if (siralar.Count > ustN) siralar.RemoveRange(ustN, siralar.Count - ustN); uygK.Children.Clear(); uygK.Children.Add(Panel.Altbaslik("Uygulamalar").Pay(9, 12, 0, 2)); var l = new StackPanel();
                foreach (var x in y) { var q = x; UIElement si = x.SistemSesi || x.Yol == "" ? (UIElement)U.I(x.SistemSesi ? "\uE770" : "\uE8D6", 18) : SimgeKuyruk.Resim(x.Yol, 24); l.Children.Add(sira(si, null, x.Ad, () => q.Ses, v => q.Ses = v, () => q.Sessiz, v => q.Sessiz = v, () => q.Tepe)); }
                if (y.Count == 0) l.Children.Add(U.T("Şu an ses çıkaran bir uygulama yok", 12.5, null, .65).Pay(9, 8, 0, 8)); uygK.Children.Add(Panel.Kaydir(l, genis ? 306 : 204)); if (boyut != null) boyut();
            };
            hepsi = () => { ust(); ustN = siralar.Count; anahtar = null; uyg(); }; hepsi(); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(66) };
            t.Tick += (a, e) => { sayac++; foreach (var s in siralar) if (s.Tepe != null) { double v = s.Sus() ? 0 : Math.Min(1, Math.Sqrt(s.Tepe())); s.T = Math.Max(v, s.T * .82); double w = Math.Round(s.T * s.S.ActualWidth); if (Math.Abs(w - s.M.Width) >= 1) s.M.Width = w; } if (sayac % 8 == 0) foreach (var s in siralar) Yaz(s); if (sayac % 15 == 0) uyg(); };
            bool kapali = false; kok.Loaded += (a, e) => { if (!kapali) t.Start(); }; kok.Unloaded += (a, e) => { t.Stop(); kapali = true; foreach (var x in otur) x.Birak(); otur.Clear(); siralar.Clear(); if (olcer != null) { Marshal.ReleaseComObject(olcer); olcer = null; } }; return kok;
        }
        static FrameworkElement Aygit(Sistem.Aygit a, string gl, Action sec) { var d = Panel.Satir(U.I(gl, 16, a.Secili ? 1 : .7), a.Ad, null, 38, a.Secili ? U.I("\uE73E", 14) : null); d.Secili = a.Secili; if (!a.Secili) d.On(sec); return d.Pay(0, 0, 0, 2); }
        static void Yaz(Sira s) { float v = s.Al(); bool m = s.Sus(); s.S.Deger = v; s.S.Opacity = m ? .4 : 1; s.Sim.Opacity = m ? .35 : 1; s.Y.Text = m ? "Kapalı" : Math.Round(v * 100).ToString(); s.Y.FontSize = m ? 11 : 12.5; if (s.Gl != null) s.Gl.Text = Glif(v, m); }
        public static string Glif(float v, bool m) { return v < 0 || m || v == 0 ? "\uE74F" : v < .34 ? "\uE993" : v < .67 ? "\uE994" : "\uE995"; }
    }
}
