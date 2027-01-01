using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using static Pervaz.Native;

namespace Pervaz
{
    /// <summary>
    /// Bildirim alanı simgeleri. Uygulamalar simgelerini "Shell_TrayWnd" sınıflı pencereye yollar; burada aynı adla bir pencere açılır,
    /// simge kaydedilir ve ileti olduğu gibi Windows'un kendi çubuğuna aktarılır. Pervaz kapanınca Windows hiçbir şey kaybetmez.
    /// </summary>
    static class Tepsi
    {
        public class Simge { public IntPtr H; public uint Id, Ileti, Surum; public Guid G; public string Ad = ""; public BitmapSource Im; public bool Gizli; }
        static readonly List<Simge> simgeler = new List<Simge>(); static Thread t; static IntPtr pencere; static uint tid; static WndProc islev; public static DateTime Yayin = DateTime.MinValue; public static event Action Degisti;
        public static List<Simge> Liste() { lock (simgeler) { simgeler.RemoveAll(s => !IsWindow(s.H)); return simgeler.Where(s => !s.Gizli && s.Im != null).ToList(); } }

        /// <summary>Windows'un asıl görev çubuğu (bizim aynı adlı penceremiz değil).</summary>
        public static IntPtr Asil() { for (var h = IntPtr.Zero; (h = FindWindowEx(IntPtr.Zero, h, "Shell_TrayWnd", null)) != IntPtr.Zero;) { uint p; GetWindowThreadProcessId(h, out p); if (p != (uint)System.Diagnostics.Process.GetCurrentProcess().Id) return h; } return IntPtr.Zero; }

        public static void Baslat()
        {
            if (t != null) return; var hazir = new ManualResetEventSlim(); t = new Thread(() =>
            {
                try
                {
                    tid = GetCurrentThreadId(); islev = Isle; var c = new WNDCLASS { lpfnWndProc = islev, hInstance = GetModuleHandle(null), lpszClassName = "Shell_TrayWnd" }; RegisterClass(ref c); pencere = CreateWindowEx(WS_EX_TOOLWINDOW | WS_EX_TOPMOST | WS_EX_NOACTIVATE, "Shell_TrayWnd", "", WS_POPUP, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, c.hInstance, IntPtr.Zero);
                    if (pencere != IntPtr.Zero) { SetWindowPos(pencere, new IntPtr(-1), 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE); Yayin = DateTime.UtcNow; SendNotifyMessage(new IntPtr(0xFFFF), RegisterWindowMessage("TaskbarCreated"), IntPtr.Zero, IntPtr.Zero); } // uygulamalar simgelerini yeniden yollar
                    else Log.Write("tepsi penceresi acilamadi: " + Marshal.GetLastWin32Error());
                }
                finally { hazir.Set(); }
                MSG m; while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { TranslateMessage(ref m); DispatchMessage(ref m); } if (pencere != IntPtr.Zero) { DestroyWindow(pencere); pencere = IntPtr.Zero; } UnregisterClass("Shell_TrayWnd", GetModuleHandle(null));
            }) { IsBackground = true, Name = "tepsi" }; t.SetApartmentState(ApartmentState.STA); t.Start(); hazir.Wait(2000);
        }
        public static void Dur() { var x = t; if (x == null) return; t = null; PostThreadMessage(tid, 0x12, IntPtr.Zero, IntPtr.Zero); x.Join(1500); lock (simgeler) simgeler.Clear(); }
        /// <summary>Explorer kendi çubuğunu öne alırsa sıra yine bizde olsun.</summary>
        public static void Tazele() { if (pencere != IntPtr.Zero && FindWindow("Shell_TrayWnd", null) != pencere) SetWindowPos(pencere, new IntPtr(-1), 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE); }

        static IntPtr Isle(IntPtr h, uint m, IntPtr w, IntPtr l)
        {
            if (m == WM_COPYDATA)
            {
                bool bizim = false; try { var c = (COPYDATASTRUCT)Marshal.PtrToStructure(l, typeof(COPYDATASTRUCT)); if (c.dwData == new IntPtr(1)) bizim = Oku(c); } catch (Exception ex) { Log.Write("tepsi: " + ex.Message); }
                var r = Aktar(m, w, l); return bizim ? new IntPtr(1) : r;
            }
            if (m >= 0x400 || m == 0x111) return Aktar(m, w, l); return DefWindowProc(h, m, w, l);
        }
        static IntPtr Aktar(uint m, IntPtr w, IntPtr l) { var a = Asil(); IntPtr r; if (a == IntPtr.Zero) return IntPtr.Zero; SendMessageTimeout(a, m, w, l, 2, 2000, out r); return r; }

        /// <summary>NOTIFYICONDATA'nın 32 bitlik aktarım biçimini çözer.</summary>
        static bool Oku(COPYDATASTRUCT c)
        {
            if (c.cbData < 8 + 288 || Marshal.ReadInt32(c.lpData) != 0x34753423) return false; int is_ = Marshal.ReadInt32(c.lpData, 4); var p = IntPtr.Add(c.lpData, 8); var hw = new IntPtr(Marshal.ReadInt32(p, 4)); uint id = (uint)Marshal.ReadInt32(p, 8), f = (uint)Marshal.ReadInt32(p, 12); var g = (f & 32) != 0 && c.cbData >= 8 + 952 ? (Guid)Marshal.PtrToStructure(IntPtr.Add(p, 936), typeof(Guid)) : Guid.Empty;
            lock (simgeler)
            {
                var s = simgeler.FirstOrDefault(x => g != Guid.Empty ? x.G == g : x.H == hw && x.Id == id); if (is_ == 2) { if (s != null) simgeler.Remove(s); } else if (is_ == 4) { if (s != null) s.Surum = (uint)Marshal.ReadInt32(p, 800); return s != null; }
                else if (is_ == 0 || is_ == 1)
                {
                    if (s == null) { if (is_ == 1 && (f & 2) == 0) return false; simgeler.Add(s = new Simge { H = hw, Id = id, G = g }); } s.H = hw; s.Id = id; if ((f & 1) != 0) s.Ileti = (uint)Marshal.ReadInt32(p, 16); if ((f & 4) != 0) { var ad = Marshal.PtrToStringUni(IntPtr.Add(p, 24), 128); int son = ad.IndexOf('\0'); s.Ad = son >= 0 ? ad.Substring(0, son) : ad; }
                    if ((f & 2) != 0) { var ic = new IntPtr(Marshal.ReadInt32(p, 20)); if (ic != IntPtr.Zero) { var b = Cevir(ic); if (b != null) s.Im = b; } } if ((f & 8) != 0 && (Marshal.ReadInt32(p, 284) & 1) != 0) s.Gizli = (Marshal.ReadInt32(p, 280) & 1) != 0;
                }
                else return false;
            }
            var d = Degisti; if (d != null) d(); return true;
        }

        /// <summary>Başka bir uygulamanın simgesini 32x32 resme çizer. Çizim, simgenin renk derinliğinden bağımsız çalışır.</summary>
        static BitmapSource Cevir(IntPtr ic)
        {
            try
            {
                    int[] kara = Ciz(ic, 0), ak = Ciz(ic, 0xFFFFFF); if (kara == null || ak == null) return null; var c = new int[1024]; bool dolu = false; // siyah ve beyaz üstüne çizip saydamlığı farktan bulur
                    for (int i = 0; i < 1024; i++) { int kr = kara[i] >> 16 & 255, kg = kara[i] >> 8 & 255, kb = kara[i] & 255, ag = ak[i] >> 8 & 255; int al = 255 - Math.Max(0, Math.Min(255, ag - kg)); if (al > 0) dolu = true; c[i] = al << 24 | Math.Min(al, kr) << 16 | Math.Min(al, kg) << 8 | Math.Min(al, kb); } if (!dolu) return null;
                    var s = BitmapSource.Create(32, 32, 96, 96, System.Windows.Media.PixelFormats.Pbgra32, null, c, 128); s.Freeze(); return s;
            }
            catch (Exception ex) { Log.Write("tepsi simgesi: " + ex.Message); return null; }
        }
        static int[] Ciz(IntPtr ic, int zemin)
        {
            var dc = CreateCompatibleDC(IntPtr.Zero); var bi = new int[] { 40, 32, -32, 1 | 32 << 16, 0, 0, 0, 0, 0, 0 }; IntPtr bits; var bm = CreateDIBSection(dc, bi, 0, out bits, IntPtr.Zero, 0); var eski = SelectObject(dc, bm); try { var r = new int[1024]; for (int i = 0; i < 1024; i++) r[i] = zemin; Marshal.Copy(r, 0, bits, 1024); if (!DrawIconEx(dc, 0, 0, ic, 32, 32, 0, IntPtr.Zero, 3)) return null; GdiFlush(); Marshal.Copy(bits, r, 0, 1024); return r; } finally { SelectObject(dc, eski); DeleteObject(bm); DeleteDC(dc); }
        }
        [DllImport("user32.dll", SetLastError = true)] static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr ic, int w, int h, uint s, IntPtr b, uint f);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr d, int[] b, uint u, out IntPtr bits, IntPtr s, uint o);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d);
        [DllImport("gdi32.dll")] static extern bool GdiFlush();

        /// <summary>Tıklamayı simgenin sahibine, Windows'un yaptığı gibi iletir.</summary>
        static void Tikla(Simge s, int tus, int kez)
        {
            uint pid; GetWindowThreadProcessId(s.H, out pid); AllowSetForegroundWindow((int)pid); POINT q; GetCursorPos(out q); Action<int> yolla = m => { if (s.Surum >= 4) PostMessage(s.H, s.Ileti, new IntPtr((q.Y & 0xFFFF) << 16 | q.X & 0xFFFF), new IntPtr((int)(s.Id & 0xFFFF) << 16 | m)); else PostMessage(s.H, s.Ileti, new IntPtr((int)s.Id), new IntPtr(m)); };
            if (tus == 0) { if (kez == 2) { yolla(0x203); yolla(0x202); return; } yolla(0x201); yolla(0x202); if (s.Surum >= 3) yolla(0x400); } else { yolla(0x204); yolla(0x205); if (s.Surum >= 3) yolla(0x7B); }
        }
        public static FrameworkElement Kur(Panel p)
        {
            var kok = new StackPanel { Margin = new Thickness(16) }; Action ciz = () =>
            {
                kok.Children.Clear(); U.Kat = System.Windows.Media.Colors.White; var l = Liste(); if (l.Count == 0) { kok.Children.Add(U.T("Simge yok", 13, null, .7).Pay(6)); return; } var w = new WrapPanel(); kok.Children.Add(w);
                foreach (var s in l)
                {
                    var q = s; var im = new Image { Source = s.Im, Width = 20, Height = 20, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; System.Windows.Media.RenderOptions.SetBitmapScalingMode(im, System.Windows.Media.BitmapScalingMode.HighQuality); var d = new Dugme(im, 44, 44, 12, 0, .15, s.Ad == "" ? "Simge" : s.Ad); DateTime son = DateTime.MinValue;
                    d.On(() => { bool cift = (DateTime.UtcNow - son).TotalMilliseconds < 450; son = DateTime.UtcNow; Tikla(q, 0, cift ? 2 : 1); }); d.MouseRightButtonUp += (a, e) => { e.Handled = true; Tikla(q, 1, 1); }; w.Children.Add(d);
                }
            };
            ciz(); Action degis = () => p.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, new Action(() => { if (Panel.Simdiki == p) { ciz(); p.Boyutla(); } })); Degisti += degis; p.Kapaninca += () => Degisti -= degis; return kok;
        }

        delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct WNDCLASS { public uint style; public WndProc lpfnWndProc; public int cbClsExtra, cbWndExtra; public IntPtr hInstance, hIcon, hCursor, hbrBackground; public string lpszMenuName, lpszClassName; }
        [StructLayout(LayoutKind.Sequential)] public struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public POINT p; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern ushort RegisterClass(ref WNDCLASS c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool UnregisterClass(string s, IntPtr i);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateWindowEx(int ex, string c, string t, int s, int x, int y, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
        [DllImport("user32.dll")] static extern bool TranslateMessage(ref MSG m);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SendNotifyMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool PostThreadMessage(uint t, uint m, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string s);
    }

    /// <summary>
    /// Tek başına basılan Windows tuşunu Pervaz'ın başlat menüsüne yönlendirir. Yalnızca Windows tuşuna ve onunla basılan S, Q, A harflerine bakar;
    /// başka hiçbir tuş okunmaz, kaydedilmez. Win+E, Win+D gibi kısayollar Windows'a olduğu gibi geçer.
    /// </summary>
    static class WinTusu
    {
        static Thread t; static uint tid; static HookProc islev; static IntPtr kanca; static bool basili, yalniz, yutuldu; static DateTime bas; static readonly IntPtr IZ = new IntPtr(0x505A56);
        public static void Ayarla(bool on)
        {
            if (on == (t != null)) return; if (!on) { t = null; PostThreadMessage(tid, 0x12); return; }
            var hazir = new ManualResetEventSlim(); t = new Thread(() => { tid = Tepsi.GetCurrentThreadId(); islev = Isle; kanca = SetWindowsHookEx(13, islev, Tepsi.GetModuleHandle(null), 0); if (kanca == IntPtr.Zero) Log.Write("windows tusu: " + Marshal.GetLastWin32Error()); hazir.Set(); Tepsi.MSG m; while (Tepsi.GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { } UnhookWindowsHookEx(kanca); }) { IsBackground = true, Name = "wintusu", Priority = ThreadPriority.Highest }; t.Start(); hazir.Wait(2000);
        }
        static void PostThreadMessage(uint a, uint m) { Tepsi.PostThreadMessage(a, m, IntPtr.Zero, IntPtr.Zero); }
        static IntPtr Isle(int kod, IntPtr w, IntPtr l)
        {
            if (kod >= 0)
            {
                uint vk = (uint)Marshal.ReadInt32(l); var iz = Marshal.ReadIntPtr(l, 16); bool asagi = w == new IntPtr(0x100) || w == new IntPtr(0x104);
                if (iz != IZ)
                {
                    if (vk == 0x5B || vk == 0x5C)
                    {
                        if (asagi) { if (!basili || (DateTime.UtcNow - bas).TotalSeconds > 1.2) { basili = true; yutuldu = false; yalniz = !Basik(0x10) && !Basik(0x11) && !Basik(0x12); } bas = DateTime.UtcNow; }
                        else { bool ac = basili && yalniz, tut = ac || basili && yutuldu; basili = false; if (tut) { Yolla(0xE8, 0); Yolla(0xE8, 2); Yolla((byte)vk, 3); if (ac) Kabuk.PanelIste("baslat"); return new IntPtr(1); } } // araya boş tuş: Windows kendi menüsünü açmaz
                    }
                    else if (basili && asagi)
                    {
                        if (!Basik(0x5B) && !Basik(0x5C)) basili = false; else { yalniz = false; if (!Basik(0x10) && !Basik(0x11) && !Basik(0x12)) { if (vk == 0x53 || vk == 0x51) { yutuldu = true; Kabuk.PanelIste("ara"); return new IntPtr(1); } if (vk == 0x41) { yutuldu = true; Kabuk.PanelIste("ag"); return new IntPtr(1); } } }
                    }
                }
            }
            return CallNextHookEx(kanca, kod, w, l);
        }
        static bool Basik(int k) { return (GetAsyncKeyState(k) & 0x8000) != 0; }
        static void Yolla(byte vk, uint f) { keybd_event(vk, 0, f, IZ); }
        delegate IntPtr HookProc(int c, IntPtr w, IntPtr l);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr m, uint t);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte sc, uint f, IntPtr x);
    }
}
