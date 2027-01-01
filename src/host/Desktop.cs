using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using static Pervaz.Native;

namespace Pervaz
{
    /// <summary>Explorer masaüstüyle ilgili her şey: simgelerin arkasına yerleşme ve simge konumları.</summary>
    static class Desktop
    {
        static IntPtr progman, workerW, defView;
        static bool raised;

        public static bool Locate()
        {
            progman = FindWindow("Progman", null);
            if (progman == IntPtr.Zero) return false;
            IntPtr res;
            // Explorer'dan duvar kağıdını ayrı katmana almasını ister (belgelenmemiş ama yaygın yöntem).
            SendMessageTimeout(progman, 0x052C, new IntPtr(0xD), new IntPtr(1), 0, 1000, out res);

            // Windows 11 24H2 ve sonrası: simgeler ve WorkerW, Progman'ın çocuğudur.
            raised = (GetWindowLong(progman, GWL_EXSTYLE) & WS_EX_NOREDIRECTIONBITMAP) != 0;
            defView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            workerW = IntPtr.Zero;
            if (raised)
                workerW = FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
            else
                EnumWindows((h, l) =>
                {
                    var dv = FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null);
                    if (dv != IntPtr.Zero) { defView = dv; workerW = FindWindowEx(IntPtr.Zero, h, "WorkerW", null); }
                    return true;
                }, IntPtr.Zero);
            return raised ? defView != IntPtr.Zero : workerW != IntPtr.Zero || defView != IntPtr.Zero;
        }

        static IntPtr Host { get { return raised || workerW == IntPtr.Zero ? progman : workerW; } }

        public static bool Attach(IntPtr hwnd, Rectangle screen)
        {
            if (!Locate()) return false;
            SetWindowLong(hwnd, GWL_STYLE, (GetWindowLong(hwnd, GWL_STYLE) & ~WS_POPUP) | WS_CHILD);
            if (raised)
            {
                SetWindowLong(hwnd, GWL_EXSTYLE, GetWindowLong(hwnd, GWL_EXSTYLE) | WS_EX_LAYERED);
                SetLayeredWindowAttributes(hwnd, 0, 255, 2);
            }
            SetParent(hwnd, Host);
            return Place(hwnd, screen);
        }

        public static bool Place(IntPtr hwnd, Rectangle screen)
        {
            var p = new POINT { X = screen.X, Y = screen.Y };
            MapWindowPoints(IntPtr.Zero, Host, ref p, 1);
            bool ok = SetWindowPos(hwnd, raised ? defView : IntPtr.Zero, p.X, p.Y, screen.Width, screen.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
            if (raised) // Windows'un kendi resmi en altta kalsın
            {
                var l = new List<IntPtr>(); for (var h = IntPtr.Zero; (h = FindWindowEx(progman, h, "WorkerW", null)) != IntPtr.Zero;) l.Add(h);
                foreach (var h in l) SetWindowPos(h, new IntPtr(1), 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
            return ok;
        }

        /// <summary>Windows'un kendi duvar kağıdı katmanı bizimkinin üstüne çıkmış mı? Explorer ya da slayt gösterisi sırayı değiştirebiliyor.</summary>
        public static bool Covered(IntPtr hwnd) { if (raised) for (var h = GetWindow(hwnd, 3); h != IntPtr.Zero; h = GetWindow(h, 3)) if (ClassOf(h) == "WorkerW") return true; return false; }
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
        [DllImport("user32.dll")] static extern bool RedrawWindow(IntPtr h, IntPtr r, IntPtr g, uint f);

        public static bool IsAttached(IntPtr hwnd)
        {
            return IsWindow(hwnd) && IsWindow(Host) && GetAncestor(hwnd, 1) == Host;
        }

        /// <summary>Uygulama kapanınca normal Windows duvar kağıdını geri çizer.</summary>
        public static void RestoreWindowsWallpaper()
        {
            // Yeni Windows'ta resim kendi katmanında durur, pencere kapanınca görünür. Eskisinde yeniden çizdirmek gerekir; slayt gösterisinde ayara dokunmak gösteriyi durdurur.
            if (!raised) { object t = null; try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Wallpapers")) t = k == null ? null : k.GetValue("BackgroundType"); } catch { } if (!(t is int) || (int)t < 2) SystemParametersInfo(0x14, 0, null, 0); }
            RedrawWindow(progman, IntPtr.Zero, IntPtr.Zero, 0x85);
        }

        public static bool IsDesktopWindow(IntPtr h)
        {
            var c = ClassOf(GetAncestor(h, 2));
            return c == "Progman" || c == "WorkerW";
        }

        // ---------------- Simge konumları (IFolderView) ----------------

        public static List<Rectangle> GetIconRects()
        {
            var list = new List<Rectangle>();
            object sw = null, disp = null, browser = null, view = null;
            try
            {
                sw = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
                object loc = 0, root = null; int hwnd;
                disp = ((IShellWindows)sw).FindWindowSW(ref loc, ref root, 8, out hwnd, 1);
                var sp = disp as IServiceProviderCom;
                if (sp == null) return list;
                var sid = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"); var iid = typeof(IShellBrowser).GUID;
                sp.QueryService(ref sid, ref iid, out browser);
                ((IShellBrowser)browser).QueryActiveShellView(out view);
                var fv = (IFolderView2)view;
                int mode, size, n;
                fv.GetViewModeAndIconSize(out mode, out size);
                fv.ItemCount(2, out n);
                var lv = FindWindowEx(defView, IntPtr.Zero, "SysListView32", null);
                if (lv == IntPtr.Zero || !IsWindowVisible(lv)) return list; // simgeler gizli
                for (int i = 0; i < n && i < 400; i++)
                {
                    IntPtr pidl; fv.Item(i, out pidl);
                    if (pidl == IntPtr.Zero) continue;
                    try
                    {
                        POINT p; fv.GetItemPosition(pidl, out p);
                        MapWindowPoints(lv, IntPtr.Zero, ref p, 1);
                        list.Add(new Rectangle(p.X, p.Y + size * 7 / 48, size, size)); // hücrenin üstündeki boşluğu atla
                    }
                    finally { Marshal.FreeCoTaskMem(pidl); }
                }
            }
            catch (Exception ex) { Log.Write("simge okuma: " + ex.Message); }
            finally
            {
                foreach (var o in new[] { view, browser, disp, sw })
                    if (o != null && Marshal.IsComObject(o)) try { Marshal.ReleaseComObject(o); } catch { }
            }
            return list;
        }

        [ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
        interface IShellWindows
        {
            int Count { get; }
            [return: MarshalAs(UnmanagedType.IDispatch)] object Item([MarshalAs(UnmanagedType.Struct)] object index);
            [return: MarshalAs(UnmanagedType.IUnknown)] object _NewEnum();
            void Register([MarshalAs(UnmanagedType.IDispatch)] object pid, int hwnd, int swClass, out int cookie);
            void RegisterPending(int tid, ref object loc, ref object root, int swClass, out int cookie);
            void Revoke(int cookie);
            void OnNavigate(int cookie, ref object loc);
            void OnActivated(int cookie, bool active);
            [return: MarshalAs(UnmanagedType.IDispatch)] object FindWindowSW(ref object loc, ref object root, int swClass, out int hwnd, int options);
        }
        [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IServiceProviderCom { void QueryService(ref Guid sid, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
        [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellBrowser
        {
            void _0(); void _1(); void _2(); void _3(); void _4(); void _5(); void _6(); void _7(); void _8(); void _9(); void _10(); void _11();
            void QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object view);
        }
        [ComImport, Guid("1AF3A467-214F-4298-908E-06B03E0B39F9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFolderView2
        {
            void GetCurrentViewMode(out uint mode);
            void SetCurrentViewMode(uint mode);
            void GetFolder(ref Guid iid, out IntPtr ppv);
            void Item(int i, out IntPtr pidl);
            void ItemCount(uint flags, out int n);
            void Items(uint flags, ref Guid iid, out IntPtr ppv);
            void GetSelectionMarkedItem(out int i);
            void GetFocusedItem(out int i);
            void GetItemPosition(IntPtr pidl, out POINT p);
            void GetSpacing(ref POINT p);
            void GetDefaultSpacing(out POINT p);
            void GetAutoArrange();
            void SelectItem(int i, uint f);
            void SelectAndPositionItems(uint n, IntPtr a, IntPtr b, uint f);
            void SetGroupBy(IntPtr k, bool a); void GetGroupBy(IntPtr k, IntPtr a);
            void SetViewProperty(IntPtr a, IntPtr b, IntPtr c); void GetViewProperty(IntPtr a, IntPtr b, IntPtr c);
            void SetTileViewProperties(IntPtr a, IntPtr b); void SetExtendedTileViewProperties(IntPtr a, IntPtr b);
            void SetText(int a, IntPtr b);
            void SetCurrentFolderFlags(uint a, uint b); void GetCurrentFolderFlags(out uint a);
            void GetSortColumnCount(out int a); void SetSortColumns(IntPtr a, int b); void GetSortColumns(IntPtr a, int b);
            void GetItem(int i, ref Guid iid, out IntPtr ppv);
            void GetVisibleItem(int a, bool b, out int c); void GetSelectedItem(int a, out int b);
            void GetSelection(bool a, out IntPtr b); void GetSelectionState(IntPtr a, out uint b);
            void InvokeVerbOnSelection(IntPtr a);
            void SetViewModeAndIconSize(int mode, int size);
            void GetViewModeAndIconSize(out int mode, out int size);
        }
    }
}
