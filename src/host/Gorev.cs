using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using static Pervaz.Native;

namespace Pervaz
{
    /// <summary>
    /// Windows görev çubuğunu gizler ve geri getirir. Gizliyken bir bekçi süreç uygulamayı izler:
    /// Pervaz beklenmedik biçimde kapanırsa çubuğu o geri getirir.
    /// </summary>
    static class Gorev
    {
        static string Iz { get { return Path.Combine(Paths.Data, "gorev-gizli.txt"); } }
        public static bool Gizli { get; private set; }

        static List<IntPtr> Cubuklar() { var l = new List<IntPtr>(); var h = Tepsi.Asil(); if (h != IntPtr.Zero) l.Add(h); for (var s = IntPtr.Zero; (s = FindWindowEx(IntPtr.Zero, s, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero;) l.Add(s); return l; }
        static int Durum() { var d = new APPBARDATA { cbSize = Marshal.SizeOf(typeof(APPBARDATA)) }; return (int)SHAppBarMessage(4, ref d); }
        static void DurumYaz(int s) { var d = new APPBARDATA { cbSize = Marshal.SizeOf(typeof(APPBARDATA)), hWnd = Tepsi.Asil(), lParam = new IntPtr(s) }; SHAppBarMessage(10, ref d); }

        public static void Gizle()
        {
            if (!Gizli)
            {
                if (!File.Exists(Iz)) File.WriteAllText(Iz, Durum().ToString()); // önceki çökmeden kalan iz varsa asıl durum odur
                Gizli = true; try { Process.Start(new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath, "--bekci " + Process.GetCurrentProcess().Id) { UseShellExecute = false }); } catch (Exception ex) { Log.Write("bekci: " + ex.Message); }
                DurumYaz(1); // kendiliğinden gizlenme açık: ayrılan yer boşalır
            }
            foreach (var h in Cubuklar()) if (IsWindowVisible(h)) ShowWindow(h, 0);
        }

        public static void GeriGetir()
        {
            try { int s = 0; bool iz = File.Exists(Iz); if (iz) int.TryParse(File.ReadAllText(Iz), out s); if (!iz && !Gizli) return; Gizli = false; DurumYaz(s); foreach (var h in Cubuklar()) ShowWindow(h, 8); if (iz) File.Delete(Iz); } catch (Exception ex) { Log.Write("gorev cubugu geri: " + ex.Message); }
        }
        /// <summary>--bekci süreci: ana uygulama kapanınca hâlâ iz varsa çubuğu geri getirir.</summary>
        public static void Bekci(int pid)
        {
            try { using (var p = Process.GetProcessById(pid)) { EmptyWorkingSet(Process.GetCurrentProcess().Handle); p.WaitForExit(); } } catch (ArgumentException) { }
            System.Threading.Thread.Sleep(300); if (File.Exists(Iz)) GeriGetir();
        }

        // ---------------- Ekranda yer ayırma ----------------
        /// <summary>Büyütülen pencereler çubuğun altına girmesin diye kenarda yer ayırır. kalinlik 0: bırak.</summary>
        public static void YerAyir(IntPtr h, ref bool kayitli, string kenar, System.Drawing.Rectangle ekran, int kalinlik)
        {
            var d = new APPBARDATA { cbSize = Marshal.SizeOf(typeof(APPBARDATA)), hWnd = h, uCallbackMessage = 0x8001 }; if (kalinlik <= 0) { if (kayitli) { SHAppBarMessage(1, ref d); kayitli = false; } return; }
            if (!kayitli) { SHAppBarMessage(0, ref d); kayitli = true; } d.uEdge = kenar == "sol" ? 0 : kenar == "ust" ? 1 : kenar == "sag" ? 2 : 3; var r = new RECT { Left = ekran.Left, Top = ekran.Top, Right = ekran.Right, Bottom = ekran.Bottom };
            if (d.uEdge == 0) r.Right = r.Left + kalinlik; else if (d.uEdge == 1) r.Bottom = r.Top + kalinlik; else if (d.uEdge == 2) r.Left = r.Right - kalinlik; else r.Top = r.Bottom - kalinlik; d.rc = r; SHAppBarMessage(2, ref d);
            if (d.uEdge == 0) d.rc.Right = d.rc.Left + kalinlik; else if (d.uEdge == 1) d.rc.Bottom = d.rc.Top + kalinlik; else if (d.uEdge == 2) d.rc.Left = d.rc.Right - kalinlik; else d.rc.Top = d.rc.Bottom - kalinlik; SHAppBarMessage(3, ref d);
        }

        [StructLayout(LayoutKind.Sequential)] struct APPBARDATA { public int cbSize; public IntPtr hWnd; public uint uCallbackMessage; public int uEdge; public RECT rc; public IntPtr lParam; }
        [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(uint m, ref APPBARDATA d);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr p);
    }

    /// <summary>Çubuktaki bir uygulama: sabitlenmiş kısayol ve/veya açık pencereleri.</summary>
    class Uyg { public string Kimlik = "", Exe = "", Yol = "", Ad = ""; public bool Sabit; public List<IntPtr> Pencere = new List<IntPtr>(); public HashSet<uint> Pid = new HashSet<uint>(); public string Anahtar { get { return Kimlik != "" ? Kimlik.ToLowerInvariant() : Exe.ToLowerInvariant(); } } }

    /// <summary>Açık pencereleri Windows görev çubuğunun kurallarıyla listeler.</summary>
    static class Pencereler
    {
        static readonly Dictionary<IntPtr, string[]> bilgi = new Dictionary<IntPtr, string[]>();

        public static List<Uyg> Acik()
        {
            var l = new List<Uyg>(); var gorulen = new HashSet<IntPtr>(); uint ben = (uint)Process.GetCurrentProcess().Id;
            EnumWindows((h, _) =>
            {
                if (!IsWindowVisible(h) || GetWindowTextLength(h) == 0) return true; int ex = GetWindowLong(h, GWL_EXSTYLE); bool app = (ex & 0x40000) != 0; if ((ex & WS_EX_TOOLWINDOW) != 0 && !app || (ex & WS_EX_NOACTIVATE) != 0 && !app || GetWindow(h, 4) != IntPtr.Zero && !app) return true;
                int cl; if (DwmGetWindowAttribute(h, 14, out cl, 4) == 0 && cl != 0) return true; var cls = ClassOf(h); if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd") return true; uint pid; GetWindowThreadProcessId(h, out pid);
                string[] b; if (!bilgi.TryGetValue(h, out b)) { b = new[] { Kimlik(h, pid, cls), Yol(pid) }; bilgi[h] = b; } gorulen.Add(h); if (b[1] == "" && b[0] == "") return true;
                var y = new Uyg { Kimlik = b[0], Exe = b[1] }; var v = l.FirstOrDefault(x => x.Anahtar == y.Anahtar); if (v == null) l.Add(v = y); v.Pencere.Add(h); v.Pid.Add(pid); return true;
            }, IntPtr.Zero);
            foreach (var k in bilgi.Keys.Where(k => !gorulen.Contains(k)).ToList()) bilgi.Remove(k); l.Reverse(); return l;
        }
        public static string Yol(uint pid) { var p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return ""; try { var s = new StringBuilder(1000); int n = 1000; return QueryFullProcessImageName(p, 0, s, ref n) ? s.ToString() : ""; } finally { CloseHandle(p); } }
        static string Kimlik(IntPtr h, uint pid, string cls)
        {
            object o = null; try { var iid = typeof(IPropertyStore).GUID; if (SHGetPropertyStoreForWindow(h, ref iid, out o) == 0) { var s = Oku((IPropertyStore)o); if (s != "") return s; } } catch { } finally { if (o != null) Marshal.ReleaseComObject(o); }
            if (cls == "ApplicationFrameWindow") { var c = FindWindowEx(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null); if (c != IntPtr.Zero) GetWindowThreadProcessId(c, out pid); }
            var p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return ""; try { int n = 260; var s = new StringBuilder(n); return GetApplicationUserModelId(p, ref n, s) == 0 ? s.ToString() : ""; } finally { CloseHandle(p); }
        }
        static string Oku(IPropertyStore s) { var k = new PROPERTYKEY { fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5 }; PROPVARIANT v; if (s.GetValue(ref k, out v) != 0) return ""; try { return v.vt == 31 ? Marshal.PtrToStringUni(v.p) ?? "" : ""; } finally { PropVariantClear(ref v); } }

        /// <summary>Kısayolun gösterdiği programı ve uygulama kimliğini bulur.</summary>
        public static Uyg Kisayol(string yol)
        {
            var u = new Uyg { Yol = yol, Sabit = true, Ad = Path.GetFileNameWithoutExtension(yol) }; if (yol.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase)) { u.Kimlik = yol.Substring(17); return u; }
            if (yol.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { u.Exe = yol; try { var f = FileVersionInfo.GetVersionInfo(yol).FileDescription; if (!string.IsNullOrWhiteSpace(f)) u.Ad = f.Trim(); } catch { } return u; }
            if (!yol.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) { u.Exe = yol; return u; } // klasör, internet kısayolu
            object o = null; try { var iid = typeof(IPropertyStore).GUID; if (SHGetPropertyStoreFromParsingName(yol, IntPtr.Zero, 0, ref iid, out o) == 0) u.Kimlik = Oku((IPropertyStore)o); } catch { } finally { if (o != null) Marshal.ReleaseComObject(o); }
            object w = null; try { w = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic q = ((dynamic)w).CreateShortcut(yol); u.Exe = (string)q.TargetPath ?? ""; if (((string)q.Arguments ?? "") != "" && u.Exe.EndsWith("Update.exe", StringComparison.OrdinalIgnoreCase)) u.Exe = Squirrel(u.Exe, (string)q.Arguments); } catch (Exception ex) { Log.Write("kisayol: " + ex.Message); } finally { if (w != null) Marshal.ReleaseComObject(w); }
            if (u.Kimlik == "Microsoft.Windows.Explorer" || u.Exe == "" && u.Kimlik == "" && u.Ad.IndexOf("Explorer", StringComparison.OrdinalIgnoreCase) >= 0) u.Exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"); return u;
        }
        /// <summary>Discord gibi uygulamalar "Update.exe --processStart X.exe" ile açılır; asıl adı eşleştirmek için bulur.</summary>
        static string Squirrel(string upd, string arg) { var m = System.Text.RegularExpressions.Regex.Match(arg, "--processStart\\s+\"?([^\"\\s]+)"); return m.Success ? Path.Combine(Path.GetDirectoryName(upd), "*", m.Groups[1].Value) : upd; }
        public static bool Ayni(Uyg sabit, Uyg acik)
        {
            if (sabit.Kimlik != "" && acik.Kimlik != "" && string.Equals(sabit.Kimlik, acik.Kimlik, StringComparison.OrdinalIgnoreCase)) return true; if (sabit.Exe == "" || acik.Exe == "") return false; if (acik.Exe.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) return false;
            if (sabit.Exe.Contains("*")) return acik.Exe.StartsWith(sabit.Exe.Substring(0, sabit.Exe.IndexOf('*')), StringComparison.OrdinalIgnoreCase) && string.Equals(Path.GetFileName(sabit.Exe.Substring(sabit.Exe.LastIndexOf('\\') + 1)), Path.GetFileName(acik.Exe), StringComparison.OrdinalIgnoreCase);
            if (acik.Kimlik != "" && sabit.Kimlik == "" && WebUyg(acik.Kimlik)) return false; return string.Equals(sabit.Exe, acik.Exe, StringComparison.OrdinalIgnoreCase) && (sabit.Kimlik == "" || !WebUyg(sabit.Kimlik));
        }
        /// <summary>Tarayıcıdan kurulan uygulamalar (WhatsApp Web gibi) tarayıcının kendisiyle karışmasın.</summary>
        static bool WebUyg(string k) { return k.IndexOf("_crx_", StringComparison.OrdinalIgnoreCase) >= 0 || k.IndexOf("._app", StringComparison.OrdinalIgnoreCase) >= 0; }
        /// <summary>Ekranın verilen parçasının üstünde bir uygulama penceresi var mı?</summary>
        public static bool Orter(System.Drawing.Rectangle alan)
        {
            bool var_ = false; uint ben = (uint)Process.GetCurrentProcess().Id; EnumWindows((h, _) =>
            {
                if (!IsWindowVisible(h) || IsIconic(h)) return true; int ex = GetWindowLong(h, GWL_EXSTYLE); if ((ex & (WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW)) != 0 || (ex & WS_EX_NOACTIVATE) != 0 && (ex & 0x40000) == 0) return true; RECT r; if (DwmGetWindowAttribute(h, 9, out r, 16) != 0 && !GetWindowRect(h, out r)) return true; var q = r.ToRectangle(); if (q.Width < 120 || q.Height < 60 || !q.IntersectsWith(alan)) return true;
                int cl; if (DwmGetWindowAttribute(h, 14, out cl, 4) == 0 && cl != 0) return true; uint pid; GetWindowThreadProcessId(h, out pid); if (pid == ben && (GetWindowLong(h, GWL_STYLE) & 0xC00000) != 0xC00000) return true; if (PowerGuard.ShellClasses.Contains(ClassOf(h))) return true; var_ = true; return false;
            }, IntPtr.Zero); return var_;
        }
        public static string Baslik(IntPtr h) { var s = new StringBuilder(260); GetWindowText(h, s, 260); return s.ToString(); }
        public static void One(IntPtr h) { if (IsIconic(h)) Gorev.ShowWindow(h, 9); keybd_event(0xE8, 0, 0, UIntPtr.Zero); keybd_event(0xE8, 0, 2, UIntPtr.Zero); SetForegroundWindow(h); } // boş tuş: Windows öne getirme iznini böyle verir

        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte sc, uint f, UIntPtr x);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr p, ref int n, StringBuilder s);
        [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetPropertyStoreFromParsingName(string p, IntPtr bc, int f, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT v);
        [StructLayout(LayoutKind.Sequential)] struct PROPERTYKEY { public Guid fmtid; public uint pid; }
        [StructLayout(LayoutKind.Sequential)] struct PROPVARIANT { public ushort vt, a, b, c; public IntPtr p, q; }
        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore { [PreserveSig] int GetCount(out uint n); [PreserveSig] int GetAt(uint i, out PROPERTYKEY k); [PreserveSig] int GetValue(ref PROPERTYKEY k, out PROPVARIANT v); }
    }
}
