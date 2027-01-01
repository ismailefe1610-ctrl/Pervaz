using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using static Pervaz.Native;

namespace Pervaz
{
    /// <summary>İçinde tek bir WebView2 olan pencere. Sayfa hazır olana kadar mesajları bekletir.</summary>
    abstract class WebForm : Form
    {
        public const string Origin = "https://uygulama.pervaz.example", DataOrigin = "https://veri.pervaz.example";
        static Task<CoreWebView2Environment> envTask;
        static readonly System.Threading.SemaphoreSlim openGate = new System.Threading.SemaphoreSlim(1, 1);
        protected CoreWebView2Controller Controller;
        readonly Queue<string> pending = new Queue<string>();
        bool pageReady;
        public event Action<WebForm, Dictionary<string, object>, CoreWebView2WebMessageReceivedEventArgs> Message;

        public static Task<CoreWebView2Environment> Env()
        {
            if (envTask == null)
                envTask = CoreWebView2Environment.CreateAsync(null, Paths.WebCache, new CoreWebView2EnvironmentOptions(
                    // Masaüstü penceresi hep "arkada" sayıldığı için Chromium'un arka plan kısıtlamaları kapatılır; duraklatmaya PowerGuard karar verir.
                    "--autoplay-policy=no-user-gesture-required --disable-background-timer-throttling --disable-renderer-backgrounding --disable-backgrounding-occluded-windows --disable-features=CalculateNativeWinOcclusion", "tr"));
            return envTask;
        }

        protected virtual Task<CoreWebView2Controller> CreateController(CoreWebView2Environment env) { return env.CreateCoreWebView2ControllerAsync(Handle); }

        public async Task Open(string page)
        {
            await openGate.WaitAsync();
            try
            {
                if (IsDisposed) return;
                for (int deneme = 0; ; deneme++)
                {
                    try
                    {
                        var env = await Env();
                        if (IsDisposed) return;
                        Controller = await CreateController(env);
                        break;
                    }
                    catch (COMException ex) when ((uint)ex.ErrorCode == 0x800700AA && deneme < 4)
                    {
                        envTask = null;
                        await Task.Delay(500 * (deneme + 1));
                        if (IsDisposed) return;
                    }
                }
            }
            finally { openGate.Release(); }
            if (IsDisposed) { try { Controller.Close(); } catch { } Controller = null; return; }
            try { Controller.Bounds = new Rectangle(Point.Empty, ClientSize); } catch { }
            var w = Controller.CoreWebView2;
            w.SetVirtualHostNameToFolderMapping("uygulama.pervaz.example", Paths.Web, CoreWebView2HostResourceAccessKind.DenyCors);
            w.SetVirtualHostNameToFolderMapping("veri.pervaz.example", Paths.Data, CoreWebView2HostResourceAccessKind.Allow);
            w.Settings.AreDefaultContextMenusEnabled = false;
            w.Settings.IsStatusBarEnabled = false;
            w.Settings.IsZoomControlEnabled = false;
            w.Settings.AreBrowserAcceleratorKeysEnabled = false;
            w.Settings.AreDevToolsEnabled = false;
            w.Settings.IsPasswordAutosaveEnabled = false;
            w.Settings.IsGeneralAutofillEnabled = false;
            w.NavigationStarting += (s, e) => { if (!e.Uri.StartsWith(Origin + "/")) e.Cancel = true; };
            w.NewWindowRequested += (s, e) => e.Handled = true;
            w.PermissionRequested += (s, e) => e.State = CoreWebView2PermissionState.Deny;
            w.ProcessFailed += (s, e) => { Log.Write("webview: " + e.ProcessFailedKind); if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited || e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessUnresponsive) { pageReady = false; w.Reload(); } else if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited) { envTask = null; App.Current.OnBrowserLost(); } };
            w.WebMessageReceived += (s, e) =>
            {
                Dictionary<string, object> d;
                try { d = Json.Parse(e.WebMessageAsJson) as Dictionary<string, object>; } catch { return; }
                if (d == null || !d.ContainsKey("t")) return;
                if ((d["t"] as string) == "ready") { pageReady = true; }
                try { if (Message != null) Message(this, d, e); }
                catch (Exception ex) { Log.Write("mesaj " + d["t"] + ": " + ex); Post(new { t = "error", text = ex is System.IO.InvalidDataException ? "Bu dosya bozuk ya da bir Pervaz duvar kağıdı değil." : ex.Message }); }
                if (pageReady) while (pending.Count > 0) w.PostWebMessageAsJson(pending.Dequeue());
            };
            w.Navigate(Origin + "/" + page);
            OnOpened();
        }
        protected virtual void OnOpened() { }

        public void Post(object o) { PostRaw(Json.Write(o)); }
        public void PostRaw(string json)
        {
            if (!pageReady || Controller == null) { if (pending.Count < 200) pending.Enqueue(json); return; }
            try { Controller.CoreWebView2.PostWebMessageAsJson(json); } catch (Exception ex) { Log.Write("post: " + ex.Message); }
        }

        public void SetLowMemory(bool low)
        {
            try { if (Controller != null) Controller.CoreWebView2.MemoryUsageTargetLevel = low ? CoreWebView2MemoryUsageTargetLevel.Low : CoreWebView2MemoryUsageTargetLevel.Normal; } catch { }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Controller != null && !IsDisposed && WindowState != FormWindowState.Minimized)
                try { Controller.Bounds = new Rectangle(Point.Empty, ClientSize); } catch { }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing && Controller != null) { try { Controller.Close(); } catch { } Controller = null; }
            base.Dispose(disposing);
        }
    }

    /// <summary>Masaüstü simgelerinin arkasındaki pencere (ekran başına bir tane).</summary>
    class WallpaperWindow : WebForm
    {
        public readonly Screen Target; public string PowerKey = "";
        public WallpaperWindow(Screen s)
        {
            Target = s; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            BackColor = Color.Black; AutoScaleMode = AutoScaleMode.None; Text = "Pervaz duvar kagidi"; Bounds = s.Bounds;
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE; return c; } }
        public bool Attach() { var ok = Desktop.Attach(Handle, Target.Bounds); if (!ok) Log.Write("masaustune yerlesilemedi"); return ok; }
        protected override void OnOpened() { Controller.DefaultBackgroundColor = Color.Black; }
    }

    /// <summary>Tüm pencerelerin önünde duran, fareyi geçiren saydam efekt katmanı.</summary>
    class OverlayWindow : WebForm
    {
        public readonly Screen Target; public string PowerKey = "";
        IDCompositionDevice dcomp; IDCompositionTarget target; object visual;
        public OverlayWindow(Screen s)
        {
            Target = s; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None; Text = "Pervaz efekt katmani"; Bounds = s.Bounds;
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOPMOST | WS_EX_NOREDIRECTIONBITMAP; return c; } }
        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override async Task<CoreWebView2Controller> CreateController(CoreWebView2Environment env)
        {
            var iid = typeof(IDCompositionDevice).GUID; object dev;
            Marshal.ThrowExceptionForHR(DCompositionCreateDevice2(IntPtr.Zero, ref iid, out dev));
            dcomp = (IDCompositionDevice)dev;
            dcomp.CreateTargetForHwnd(Handle, true, out target);
            dcomp.CreateVisual(out visual);
            target.SetRoot(visual);
            var c = await env.CreateCoreWebView2CompositionControllerAsync(Handle);
            c.RootVisualTarget = visual;
            c.DefaultBackgroundColor = Color.Transparent;
            dcomp.Commit();
            return c;
        }
        protected override void OnOpened() { Controller.IsVisible = true; dcomp.Commit(); }

        [DllImport("dcomp.dll")] static extern int DCompositionCreateDevice2(IntPtr dev, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [ComImport, Guid("C37EA93A-E7AA-450D-B16F-9746CB0407F3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDCompositionDevice
        {
            void Commit(); void WaitForCommitCompletion(); void GetFrameStatistics(IntPtr p);
            void CreateTargetForHwnd(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool topmost, out IDCompositionTarget t);
            void CreateVisual([MarshalAs(UnmanagedType.IUnknown)] out object v);
        }
        [ComImport, Guid("eacdd04c-117e-4e17-88f4-d1b12b0e3d89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDCompositionTarget { void SetRoot([MarshalAs(UnmanagedType.IUnknown)] object v); }
    }

    /// <summary>Ana uygulama penceresi: galeri, atölye, ayarlar.</summary>
    class MainWindow : WebForm
    {
        public MainWindow()
        {
            Text = "Pervaz"; Icon = App.AppIcon; BackColor = Color.FromArgb(0x14, 0x17, 0x1F); AutoScaleMode = AutoScaleMode.None; StartPosition = FormStartPosition.CenterScreen;
            var wa = Screen.PrimaryScreen.WorkingArea; float k = DeviceDpi / 96f;
            Size = new Size(Math.Min((int)(1240 * k), wa.Width), Math.Min((int)(800 * k), wa.Height)); MinimumSize = new Size((int)(880 * k), (int)(600 * k));
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int on = 1, cap = 0x1F1714, txt = 0xF2ECE8; // COLORREF: BGR
            DwmSetWindowAttribute(Handle, 20, ref on, 4); DwmSetWindowAttribute(Handle, 35, ref cap, 4); DwmSetWindowAttribute(Handle, 36, ref txt, 4);
        }
        FormWindowState before;
        /// <summary>Düzenleme ekranını görev çubuğu dahil bütün ekrana yayar.</summary>
        public void FullScreen(bool on)
        {
            if (on == (FormBorderStyle == FormBorderStyle.None)) return;
            if (on) { before = WindowState; WindowState = FormWindowState.Normal; FormBorderStyle = FormBorderStyle.None; WindowState = FormWindowState.Maximized; }
            else { FormBorderStyle = FormBorderStyle.Sizable; WindowState = before; }
        }
        protected override void OnOpened() { Controller.DefaultBackgroundColor = BackColor; Controller.MoveFocus(CoreWebView2MoveFocusReason.Programmatic); Controller.CoreWebView2.Settings.AreBrowserAcceleratorKeysEnabled = false; }
        protected override void OnActivated(EventArgs e) { base.OnActivated(e); if (Controller != null) try { Controller.MoveFocus(CoreWebView2MoveFocusReason.Programmatic); } catch { } }
        protected override void OnResize(EventArgs e) { base.OnResize(e); if (Controller != null) try { Controller.IsVisible = WindowState != FormWindowState.Minimized; } catch { } }
    }
}
