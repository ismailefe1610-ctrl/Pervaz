using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Windows.Devices.Radios;

namespace Pervaz
{
    /// <summary>Kablosuz ağlar (wlanapi). Parola yalnızca Windows'un kendi ağ profiline yazılır; Pervaz saklamaz.</summary>
    static class Wifi
    {
        public class Ag { public string Ad, Profil; public int Guc, Yetki, Sifre; public bool Kilitli, Bagli; }
        public class Durum { public bool Kart, Izin = true; public List<Ag> Aglar = new List<Ag>(); }

        static T Ile<T>(Func<IntPtr, Guid, T> f, T yok)
        {
            IntPtr h = IntPtr.Zero, l = IntPtr.Zero; uint v; try { if (WlanOpenHandle(2, IntPtr.Zero, out v, out h) != 0) return yok; if (WlanEnumInterfaces(h, IntPtr.Zero, out l) != 0 || Marshal.ReadInt32(l) == 0) return yok; var g = (Guid)Marshal.PtrToStructure(IntPtr.Add(l, 8), typeof(Guid)); return f(h, g); }
            catch (DllNotFoundException) { return yok; } catch (Exception ex) { Log.Write("wifi: " + ex.Message); return yok; } finally { if (l != IntPtr.Zero) WlanFreeMemory(l); if (h != IntPtr.Zero) WlanCloseHandle(h, IntPtr.Zero); }
        }
        public static void Tara() { Ile((h, g) => WlanScan(h, ref g, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero), 0u); }
        public static Durum Oku()
        {
            return Ile((h, g) =>
            {
                var d = new Durum { Kart = true }; IntPtr p; uint r = WlanGetAvailableNetworkList(h, ref g, 0, IntPtr.Zero, out p); if (r != 0) { d.Izin = r != 5; return d; }
                try
                {
                    int n = Marshal.ReadInt32(p); for (int i = 0; i < n; i++)
                    {
                        var q = IntPtr.Add(p, 8 + i * 628); int uz = Marshal.ReadInt32(q, 512); if (uz <= 0 || uz > 32) continue; var b = new byte[uz]; Marshal.Copy(IntPtr.Add(q, 516), b, 0, uz); int bayrak = Marshal.ReadInt32(q, 620);
                        var a = new Ag { Ad = Encoding.UTF8.GetString(b), Profil = Marshal.PtrToStringUni(q), Guc = Marshal.ReadInt32(q, 604), Kilitli = Marshal.ReadInt32(q, 608) != 0, Yetki = Marshal.ReadInt32(q, 612), Sifre = Marshal.ReadInt32(q, 616), Bagli = (bayrak & 1) != 0 };
                        var e = d.Aglar.FirstOrDefault(x => x.Ad == a.Ad); if (e == null) d.Aglar.Add(a); else { e.Bagli |= a.Bagli; e.Guc = Math.Max(e.Guc, a.Guc); if (e.Profil == "") e.Profil = a.Profil; }
                    }
                }
                finally { WlanFreeMemory(p); }
                d.Aglar = d.Aglar.OrderByDescending(x => x.Bagli).ThenByDescending(x => x.Guc).ToList(); return d;
            }, new Durum());
        }
        public static bool Kes() { return Ile((h, g) => WlanDisconnect(h, ref g, IntPtr.Zero), 1u) == 0; }
        /// <summary>Kayıtlı ağa bağlanır; parola verilirse önce Windows profili oluşturur. Kurumsal ağlar desteklenmez.</summary>
        public static bool Baglan(Ag a, string parola)
        {
            return Ile((h, g) =>
            {
                var ad = a.Profil; if (parola != null || ad == "")
                {
                    string yetki = !a.Kilitli ? "open" : a.Yetki == 9 ? "WPA3SAE" : a.Yetki == 4 ? "WPAPSK" : "WPA2PSK", sifre = !a.Kilitli ? "none" : a.Sifre == 2 ? "TKIP" : "AES"; ad = a.Ad; var hex = string.Concat(Encoding.UTF8.GetBytes(a.Ad).Select(x => x.ToString("X2")));
                    var xml = "<?xml version=\"1.0\"?><WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\"><name>" + SecurityElement.Escape(ad) + "</name><SSIDConfig><SSID><hex>" + hex + "</hex></SSID></SSIDConfig><connectionType>ESS</connectionType><connectionMode>auto</connectionMode><MSM><security><authEncryption><authentication>" + yetki + "</authentication><encryption>" + sifre + "</encryption><useOneX>false</useOneX></authEncryption>" + (a.Kilitli ? "<sharedKey><keyType>passPhrase</keyType><protected>false</protected><keyMaterial>" + SecurityElement.Escape(parola) + "</keyMaterial></sharedKey>" : "") + "</security></MSM></WLANProfile>";
                    uint neden; uint s = WlanSetProfile(h, ref g, 2, xml, null, true, IntPtr.Zero, out neden); if (s != 0) s = WlanSetProfile(h, ref g, 0, xml, null, true, IntPtr.Zero, out neden); if (s != 0) { Log.Write("wifi profil: " + s + "/" + neden); return false; }
                }
                var p = new BAGLANTI { kip = 0, profil = ad, tur = 1 }; return WlanConnect(h, ref g, ref p, IntPtr.Zero) == 0;
            }, false);
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct BAGLANTI { public int kip; [MarshalAs(UnmanagedType.LPWStr)] public string profil; public IntPtr ssid, bss; public int tur; public uint bayrak; }
        [DllImport("wlanapi.dll")] static extern uint WlanOpenHandle(uint v, IntPtr r, out uint n, out IntPtr h);
        [DllImport("wlanapi.dll")] static extern uint WlanCloseHandle(IntPtr h, IntPtr r);
        [DllImport("wlanapi.dll")] static extern uint WlanEnumInterfaces(IntPtr h, IntPtr r, out IntPtr l);
        [DllImport("wlanapi.dll")] static extern uint WlanScan(IntPtr h, ref Guid g, IntPtr s, IntPtr i, IntPtr r);
        [DllImport("wlanapi.dll")] static extern uint WlanGetAvailableNetworkList(IntPtr h, ref Guid g, uint f, IntPtr r, out IntPtr l);
        [DllImport("wlanapi.dll")] static extern uint WlanConnect(IntPtr h, ref Guid g, ref BAGLANTI p, IntPtr r);
        [DllImport("wlanapi.dll")] static extern uint WlanDisconnect(IntPtr h, ref Guid g, IntPtr r);
        [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)] static extern uint WlanSetProfile(IntPtr h, ref Guid g, uint f, string xml, string sec, bool ustune, IntPtr r, out uint neden);
        [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr p);
    }

    /// <summary>İnternet paneli: bağlantı, hız, Wi-Fi ağları, Bluetooth.</summary>
    static class AgPaneli
    {
        class Bagl { public string Ad, Tur, Ip; public NetworkInterface N; }
        static Bagl Bul()
        {
            try
            {
                var n = NetworkInterface.GetAllNetworkInterfaces().Where(x => x.OperationalStatus == OperationalStatus.Up && x.NetworkInterfaceType != NetworkInterfaceType.Loopback && x.NetworkInterfaceType != NetworkInterfaceType.Tunnel && x.GetIPProperties().GatewayAddresses.Count > 0).OrderBy(x => x.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 1 : 0).FirstOrDefault(); if (n == null) return null; bool w = n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;
                var b = new Bagl { N = n, Tur = w ? "Wi-Fi" : "Kablolu", Ip = n.GetIPProperties().UnicastAddresses.Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork).Select(a => a.Address.ToString()).FirstOrDefault() ?? "" }; b.Ad = n.Name; return b;
            }
            catch (Exception ex) { Log.Write("ag: " + ex.Message); return null; }
        }
        static string Hiz(double b) { b = Math.Max(0, b) * 8 / 1000; return b < 1000 ? b.ToString("0") + " Kb/sn" : (b / 1000).ToString("0.0") + " Mb/sn"; }

        public static FrameworkElement Kur(Panel p, double gen)
        {
            double w = gen - 36; var kok = new StackPanel { Width = w, Margin = new Thickness(18, 16, 18, 16) }; var d = p.Dispatcher; bool kapali = false; p.Kapaninca += () => kapali = true; Action<Action> ui = f => d.BeginInvoke(new Action(() => { if (!kapali) { U.Kat = Colors.White; f(); p.Boyutla(); } }));
            kok.Children.Add(U.T("İnternet", 19, FontWeights.SemiBold, 1, true).Pay(4, 0, 0, 12)); var kart = new Border { CornerRadius = new CornerRadius(16), Background = U.Zemin(.08), Padding = new Thickness(16, 13, 16, 13) }; kok.Children.Add(kart); var tus = new UniformGrid2(w); kok.Children.Add(tus); var liste = new StackPanel(); kok.Children.Add(liste);
            // bağlantı ve canlı hız
            var b = Bul(); TextBlock inT = U.T("", 12.5, FontWeights.SemiBold), ukT = U.T("", 12.5, FontWeights.SemiBold); bool wifiVar = false;
            if (b == null) kart.Child = U.Yatay(U.I("\uF384", 24, .8).Pay(0, 0, 15), U.Dikey(U.T("Bağlı değil", 14.5, FontWeights.SemiBold), U.T("Kabloyu tak ya da bir ağ seç", 12, null, .65)));
            else
            {
                double hz = b.N.Speed / 1e6; var hiz = U.Dikey(U.Yatay(U.I("\uE74B", 11, .7).Pay(0, 0, 6), inT), U.Yatay(U.I("\uE74A", 11, .7).Pay(0, 0, 6), ukT).Pay(0, 4)); hiz.MinWidth = 88; DockPanel.SetDock(hiz, Dock.Right); var o = new DockPanel(); o.Children.Add(hiz); var ikon = U.I(b.Tur == "Wi-Fi" ? "\uE701" : "\uE839", 24).Pay(0, 0, 15); DockPanel.SetDock(ikon, Dock.Left); o.Children.Add(ikon); o.Children.Add(U.Dikey(U.T(b.Ad, 14.5, FontWeights.SemiBold), U.T(b.Tur + (hz > 0 && hz < 1e5 ? ", " + (hz >= 1000 ? (hz / 1000).ToString("0.#") + " Gb/sn" : hz.ToString("0") + " Mb/sn") : ""), 12, null, .7), U.T(b.Ip, 12, null, .7))); kart.Child = o;
                long g0 = 0, u0 = 0; DateTime t0 = DateTime.MinValue; var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; EventHandler oku = (s, e) => { try { var st = b.N.GetIPStatistics(); var n = DateTime.UtcNow; double sn = (n - t0).TotalSeconds; if (t0 != DateTime.MinValue) { inT.Text = Hiz((st.BytesReceived - g0) / sn); ukT.Text = Hiz((st.BytesSent - u0) / sn); } else inT.Text = ukT.Text = "…"; g0 = st.BytesReceived; u0 = st.BytesSent; t0 = n; } catch { } }; t.Tick += oku; oku(null, null); t.Start(); p.Kapaninca += t.Stop;
            }
            // Wi-Fi ve Bluetooth anahtarları
            Action radyolar = null; radyolar = () => Task.Run(() =>
            {
                List<Radio> l; try { l = MediaWatch.Wait(Radio.GetRadiosAsync()).Where(r => r.Kind == RadioKind.WiFi || r.Kind == RadioKind.Bluetooth).ToList(); } catch (Exception ex) { Log.Write("radyo: " + ex.Message); return; }
                ui(() => { tus.Bosalt(); foreach (var r in l) { var q = r; bool on = r.State == RadioState.On; bool wf = r.Kind == RadioKind.WiFi; tus.Ekle(Panel.Anahtar(wf ? "\uE701" : "\uE702", wf ? "Wi-Fi" : "Bluetooth", on ? "Açık" : "Kapalı", on, tus.Yari, () => Task.Run(() => { try { MediaWatch.Wait(q.SetStateAsync(on ? RadioState.Off : RadioState.On)); } catch (Exception ex) { Log.Write("radyo degistir: " + ex.Message); } Thread.Sleep(350); radyolar(); }))); } });
            }); radyolar();
            // ağ listesi
            string secili = null; string mesaj = null; Wifi.Durum son = null; Action ciz = null; ciz = () =>
            {
                liste.Children.Clear(); if (son == null || !son.Kart) return; wifiVar = true; liste.Children.Add(Panel.Altbaslik("Wi-Fi ağları").Pay(9, 14, 0, 6)); if (!son.Izin) { liste.Children.Add(new TextBlock { Text = "Windows, ağ listesini göstermek için konum iznini istiyor.", TextWrapping = TextWrapping.Wrap, FontFamily = U.Yazi, FontSize = 12.5, Opacity = .75, Margin = new Thickness(9, 0, 9, 9) }); liste.Children.Add(Panel.Bag("İzin sayfasını aç", () => { Kabuk.Ac("ms-settings:privacy-location"); p.Kapa(); })); return; }
                var ic = new StackPanel(); foreach (var a in son.Aglar.Where(x => x.Ad.Trim() != "").Take(20))
                {
                    var q = a; var si = U.I(a.Guc > 75 ? "\uE701" : a.Guc > 50 ? "\uE874" : a.Guc > 25 ? "\uE873" : "\uE872", 17); var st = Panel.Satir(si, a.Ad, a.Bagli ? "Bağlı" : a.Profil != "" ? "Kayıtlı" : a.Kilitli ? "Parola gerekli" : "Açık ağ", 46, a.Kilitli ? U.I("\uE72E", 12, .6) : null); st.Secili = a.Bagli; ic.Children.Add(st.Pay(0, 0, 0, 2)); st.On(() => { secili = secili == q.Ad ? null : q.Ad; mesaj = null; ciz(); p.Boyutla(); }); if (secili != a.Ad) continue;
                    var alt = new StackPanel { Margin = new Thickness(48, 4, 9, 10) }; bool kurum = a.Kilitli && a.Profil == "" && a.Yetki != 4 && a.Yetki != 7 && a.Yetki != 9; PasswordBox kutu = null; Action<bool, string> git = (kes, par) => { mesaj = kes ? "Bağlantı kesiliyor" : "Bağlanıyor"; ciz(); Task.Run(() => { bool ok = kes ? Wifi.Kes() : Wifi.Baglan(q, par); bool bag = false; for (int i = 0; ok && !kes && !bag && i < 16 && !kapali; i++) { Thread.Sleep(500); bag = Wifi.Oku().Aglar.Any(x => x.Ad == q.Ad && x.Bagli); } if (kes) Thread.Sleep(600); var y = Wifi.Oku(); ui(() => { son = y; mesaj = kes || bag ? null : par != null ? "Bağlanamadı. Parolayı kontrol et." : "Bağlanamadı."; if (kes || bag) secili = null; ciz(); }); }); };
                    if (!a.Bagli && a.Kilitli && a.Profil == "" && !kurum || mesaj != null && mesaj.Contains("Parola")) { kutu = new PasswordBox { Height = 36, MaxLength = 63, Background = U.Zemin(.1), Foreground = Brushes.White, CaretBrush = Brushes.White, BorderThickness = new Thickness(0), Padding = new Thickness(10, 8, 10, 0), FontSize = 13, Margin = new Thickness(0, 0, 0, 8) }; System.Windows.Automation.AutomationProperties.SetName(kutu, "Ağ parolası"); alt.Children.Add(kutu); var k = kutu; kutu.KeyDown += (s, e) => { if (e.Key == Key.Enter && k.Password.Length >= 8) git(false, k.Password); }; d.BeginInvoke(DispatcherPriority.Input, new Action(() => k.Focus())); }
                    if (mesaj != null) alt.Children.Add(U.T(mesaj, 12.5, null, .8).Pay(2, 0, 0, 8)); var kt = kutu; alt.Children.Add(kurum ? Panel.Bag("Windows ayarlarından bağlan", () => { Kabuk.Ac("ms-settings:network-wifi"); p.Kapa(); }) : Panel.Bag(a.Bagli ? "Bağlantıyı kes" : "Bağlan", () => { if (kt != null && kt.Password.Length < 8) { kt.Focus(); return; } git(q.Bagli, kt == null ? null : kt.Password); })); ic.Children.Add(alt);
                }
                if (ic.Children.Count == 0) ic.Children.Add(U.T("Ağ aranıyor", 12.5, null, .65).Pay(9, 4, 0, 8)); liste.Children.Add(Panel.Kaydir(ic, 300));
            };
            Task.Run(() => { var y = Wifi.Oku(); ui(() => { son = y; ciz(); }); if (!y.Kart) return; Wifi.Tara(); for (int i = 0; i < 40 && !kapali; i++) { Thread.Sleep(3500); if (kapali) return; y = Wifi.Oku(); ui(() => { if (secili == null) { son = y; ciz(); } }); if (i % 4 == 3) Wifi.Tara(); } });
            bool priz; int pil = Sistem.Battery(out priz); if (pil >= 0) kok.Children.Add(U.Yatay(U.I(priz ? "\uE83E" : "\uE83F", 17).Pay(9, 0, 11), U.T("Pil %" + pil + (priz ? ", şarj oluyor" : ""), 13)).Pay(0, 12));
            kok.Children.Add(U.Yatay(Panel.Bag("Ağ ayarları", () => { Kabuk.Ac(wifiVar ? "ms-settings:network-wifi" : "ms-settings:network"); p.Kapa(); }).Pay(0, 0, 8), Panel.Bag("Bluetooth aygıtları", () => { Kabuk.Ac("ms-settings:bluetooth"); p.Kapa(); })).Pay(0, 14)); return kok;
        }
        /// <summary>Yan yana iki düğmelik sıra.</summary>
        class UniformGrid2 : WrapPanel { public readonly double Yari; public UniformGrid2(double w) { Width = w; Yari = (w - 8.5) / 2; } public void Bosalt() { Children.Clear(); } public void Ekle(FrameworkElement e) { e.Margin = new Thickness(0, 8, Children.Count % 2 == 0 ? 8 : 0, 0); Children.Add(e); } }
    }
}
