using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using static Pervaz.Native;

[assembly: AssemblyTitle("Pervaz")]
[assembly: AssemblyProduct("Pervaz")]
[assembly: AssemblyDescription("Canlı duvar kağıdı")]
[assembly: AssemblyVersion("1.7.0.0")]
[assembly: AssemblyFileVersion("1.7.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace Pervaz
{
    using Dict = Dictionary<string, object>;
    using Timer = System.Windows.Forms.Timer;

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            int bek; if (args.Length == 2 && args[0] == "--bekci" && int.TryParse(args[1], out bek)) { Gorev.Bekci(bek); return; }
            bool first; var suffix = Environment.GetEnvironmentVariable("PERVAZ_DATA") != null ? "Test" : "";
            using (var mutex = new Mutex(true, "Pervaz.TekKopya" + suffix, out first))
            {
                if (!first) { MessageWindow.SendToRunning(args.Length == 0 ? "--ac" : string.Join("\n", args)); return; }
                if (args.Contains("--kapat")) return; // zaten kapalı
                AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Write("HATA " + e.ExceptionObject);
                Application.ThreadException += (s, e) => Log.Write("HATA " + e.Exception);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.EnableVisualStyles();
                try { CoreWebView2Environment.GetAvailableBrowserVersionString(); }
                catch (WebView2RuntimeNotFoundException)
                {
                    if (MessageBox.Show("Pervaz'ın çalışması için Microsoft'un ücretsiz WebView2 bileşeni gerekiyor.\n\nİndirme sayfası açılsın mı?", "Pervaz", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        Process.Start("https://go.microsoft.com/fwlink/p/?LinkId=2124703");
                    return;
                }
                Application.Run(new App(args));
            }
        }
    }

    /// <summary>Görünmez pencere: kısayollar, güç olayları, ikinci kopyadan gelen mesajlar.</summary>
    class MessageWindow : NativeWindow
    {
        static readonly string Title = "PervazMesaj" + (Environment.GetEnvironmentVariable("PERVAZ_DATA") != null ? "Test" : "");
        static readonly uint TaskbarCreated = RegisterWindowMessage("TaskbarCreated");
        static Guid displayState = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
        public event Action<int> Hotkey; public event Action<string> Command; public event Action ExplorerRestarted; public event Action<bool> DisplayOff;
        public MessageWindow() { CreateHandle(new CreateParams { Caption = Title }); RegisterPowerSettingNotification(Handle, ref displayState, 0); }

        public static void SendToRunning(string s)
        {
            var h = FindWindow(null, Title); if (h == IntPtr.Zero) return;
            uint pid; GetWindowThreadProcessId(h, out pid); AllowSetForegroundWindow((int)pid);
            var p = Marshal.StringToHGlobalUni(s); var c = new COPYDATASTRUCT { dwData = new IntPtr(0x5056), cbData = s.Length * 2, lpData = p };
            SendMessage(h, WM_COPYDATA, IntPtr.Zero, ref c); Marshal.FreeHGlobal(p);
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && Hotkey != null) Hotkey(m.WParam.ToInt32());
            else if (m.Msg == WM_COPYDATA)
            {
                var c = (COPYDATASTRUCT)Marshal.PtrToStructure(m.LParam, typeof(COPYDATASTRUCT));
                if (c.dwData.ToInt64() == 0x5056 && c.cbData < 65536 && Command != null) Command(Marshal.PtrToStringUni(c.lpData, c.cbData / 2));
                m.Result = new IntPtr(1); return;
            }
            else if (m.Msg == TaskbarCreated && ExplorerRestarted != null) ExplorerRestarted();
            else if (m.Msg == WM_POWERBROADCAST && m.WParam.ToInt64() == 0x8013)
            {
                var s = (POWERBROADCAST_SETTING)Marshal.PtrToStructure(m.LParam, typeof(POWERBROADCAST_SETTING));
                if (s.PowerSetting == displayState && DisplayOff != null) DisplayOff(s.Data == 0);
            }
            base.WndProc(ref m);
        }
    }

    class App : ApplicationContext
    {
        public static App Current; public static Icon AppIcon;
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        readonly MessageWindow msg = new MessageWindow();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly List<WallpaperWindow> walls = new List<WallpaperWindow>();
        readonly List<OverlayWindow> overlays = new List<OverlayWindow>();
        readonly Timer guard = new Timer { Interval = 700 }, cursor = new Timer { Interval = 40 }, rebuild = new Timer { Interval = 800 };
        readonly HashSet<WebForm> audioUsers = new HashSet<WebForm>(), mediaUsers = new HashSet<WebForm>(), sysUsers = new HashSet<WebForm>(); MediaWatch medya; string coverSent = "";
        Weather weather; readonly Guncelle guncelle; readonly AudioSpectrum audio; readonly SynchronizationContext ui;
        MainWindow main; ToolStripMenuItem pauseItem; int tick; int buildRound; string envKey = ""; Point lastCursor; bool lastDown; DateTime nextSwitch = DateTime.MaxValue; string lastSeason; bool quitting, ortuldu;

        public App(string[] args)
        {
            Current = this; ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            AppIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Store.Load(); FirstTheme();
            System.Threading.Tasks.Task.Run(() => { try { Store.SweepMedia(); Guncelle.Temizle(); } catch { } });
            audio = new AudioSpectrum(b => { Kabuk.Sicrat(b); if (audioUsers.Count > 0) ui.Post(_ => { var j = "{\"t\":\"audio\",\"b\":" + Json.Write(b) + "}"; foreach (var w in audioUsers.ToList()) if (!w.IsDisposed) w.PostRaw(j); }, null); });
            medya = Kabuk.Medya = new MediaWatch(t => { Kabuk.ParcaGeldi(t); ui.Post(_ => SendMedia(null), null); });
            Kabuk.Istek = (n, v) => ui.Post(_ => { try { KabukIstegi(n, v); } catch (Exception ex) { Log.Write("istek " + n + ": " + ex); } }, null);

            BuildTray();
            msg.Hotkey += id => { if (id == 1) Broadcast(new { t = "action", name = "burst" }); else if (id == 2) Broadcast(new { t = "action", name = "special" }); else if (id == 3) TogglePause(); else if (id == 4) NextWallpaper(); else if (id == 5) GorevGeri(); };
            msg.Command += OnCommand;
            msg.ExplorerRestarted += () => { if (DateTime.UtcNow - Tepsi.Yayin < TimeSpan.FromSeconds(4)) return; // bunu biz yayınladık, Explorer yeniden başlamadı
                tray.Visible = false; tray.Visible = true; Schedule(); Kabuk.Yenile(); };
            msg.DisplayOff += off => { PowerGuard.DisplayOff = off; GuardTick(); };
            SystemEvents.SessionSwitch += (s, e) => ui.Post(_ => { if (e.Reason == SessionSwitchReason.SessionLock) PowerGuard.Locked = true; else if (e.Reason == SessionSwitchReason.SessionUnlock) PowerGuard.Locked = false; GuardTick(); }, null);
            SystemEvents.DisplaySettingsChanged += (s, e) => ui.Post(_ => { Schedule(); Kabuk.Yenile(); }, null);
            Application.ApplicationExit += (s, e) => { tray.Visible = false; };

            guard.Tick += (s, e) => GuardTick(); cursor.Tick += (s, e) => CursorTick();
            rebuild.Tick += (s, e) => { rebuild.Stop(); BuildWindows(); };
            weather = new Weather(w => { foreach (var s in walls.ToList()) if (!s.IsDisposed) SendWeather(s); Kabuk.HavaGeldi(w); if (main != null) SendWeather(main); });
            guncelle = new Guncelle(d => ui.Post(_ => { if (main != null) main.Post(d); }, null), () => main == null);
            if (Store.Get("kabukSurum", 0) < 2) // 1.3: ada ve çubuk uygulamaların altında kalır, çubuk Windows çubuğunun yerine geçer
            {
                if (Store.Get("ada.sakla", "yok") == "yok") Store.Set("ada.sakla", "akilli"); if (Store.Get("cubuk.sakla", "yok") == "yok") Store.Set("cubuk.sakla", "akilli"); Store.Set("cubuk.gorevGizle", true);
                var sf = Store.Raw("ada.sayfalar") as System.Collections.IEnumerable; if (sf != null) { var l = sf.Cast<object>().ToList(); if (!l.Contains("ses")) l.Insert(Math.Min(2, l.Count), "ses"); Store.Set("ada.sayfalar", l.ToArray()); } Store.Set("kabukSurum", 2); Store.Save();
            }
            if (Store.Get("kabukSurum", 0) < 3) { if (Store.Get("ada.acilis", "tikla") != "bekle") Store.Set("ada.acilis", "bekle"); Store.Set("kabukSurum", 3); Store.Save(); } // 1.3.1: ada biraz bekleyince açılır
            ApplySettings(true);
            if (!Store.Get("cubuk.on", false)) Gorev.GeriGetir();
            guard.Start();
            bool arkaBasla = args.Contains("--arka");
            var baslaArg = args.Length == 0 ? "--ac" : string.Join("\n", args);
            ui.Post(async _ =>
            {
                if (quitting) return;
                BuildWindows();
                if (!arkaBasla) OnCommand(baslaArg);
                await System.Threading.Tasks.Task.Delay(350);
                if (quitting) return;
                ShellUpdate();
                if (Kabuk.Medya != null) Kabuk.HavaGeldi(weather.Data);
            }, null);
        }

        // ---------------- Pencereler ----------------

        void Schedule() { rebuild.Stop(); rebuild.Start(); }
        public void OnBrowserLost() { ui.Post(_ => { if (main != null) main.Close(); Schedule(); }, null); }

        async void BuildWindows()
        {
            if (quitting) return;
            foreach (var w in walls) w.Dispose(); walls.Clear();
            foreach (var o in overlays) o.Dispose(); overlays.Clear(); audioUsers.Clear(); mediaUsers.Clear(); sysUsers.Clear(); envKey = ""; int round = ++buildRound;
            if (Store.Get("general.enabled", true))
                foreach (var s in Screen.AllScreens)
                {
                    var w = new WallpaperWindow(s); w.Message += OnMessage; walls.Add(w);
                    var h = w.Handle; if (!w.Attach()) { walls.Remove(w); w.Dispose(); Schedule(); return; } // Explorer henüz hazır değil
                    w.Show(); w.Attach();
                    try { await w.Open("duvar.html"); } catch (Exception ex) { Log.Write("duvar acilamadi: " + ex); }
                    if (round != buildRound || quitting) return; // bu sırada ekran düzeni yeniden değişti
                }
            BuildOverlays(); GuardTick();
        }

        async void BuildOverlays()
        {
            bool want = Store.Get("desktop.overlay", false) && Store.Get("general.enabled", true);
            if (want == overlays.Count > 0) return;
            foreach (var o in overlays) o.Dispose(); overlays.Clear();
            if (!want) return;
            foreach (var s in Screen.AllScreens)
            {
                var o = new OverlayWindow(s); o.Message += OnMessage; overlays.Add(o); o.Show();
                try { await o.Open("duvar.html?katman=1"); } catch (Exception ex) { Log.Write("katman acilamadi: " + ex); }
            }
        }

        IEnumerable<WebForm> Surfaces { get { return walls.Cast<WebForm>().Concat(overlays).Where(w => !w.IsDisposed); } }
        void Broadcast(object o) { var j = Json.Write(o); foreach (var w in Surfaces.ToList()) w.PostRaw(j); }

        string WallpaperFor(Screen s)
        {
            if (Store.Get("desktop.perMonitor", false)) { var map = Store.Raw("desktop.assign") as Dict; object v; if (map != null && map.TryGetValue(s.DeviceName, out v) && v is string) return (string)v; }
            return Store.Get("desktop.current", "yilbasi");
        }

        void SendConfig(WebForm w)
        {
            var s = w is WallpaperWindow ? ((WallpaperWindow)w).Target : ((OverlayWindow)w).Target;
            var id = WallpaperFor(s); var recipe = id.StartsWith("u-") ? Store.Recipe(id) : null;
            if (id.StartsWith("u-") && recipe == null) id = "yilbasi";
            var over = Store.Raw("overrides") as Dict; object ov = null; if (over != null) over.TryGetValue(id, out ov);
            w.Post(new { t = "config", id, recipe, over = ov, settings = new { desktop = Store.Raw("desktop"), widgets = Store.Raw("widgets"), weather = Store.Raw("weather"), sound = Store.Raw("sound"), power = Store.Raw("power"), general = Store.Raw("general") }, primary = s.Primary });
        }
        void SendWeather(WebForm w) { w.Post(new { t = "weather", data = weather.Data }); }
        void SendConfigs() { envKey = ""; foreach (var w in Surfaces.ToList()) SendConfig(w); }

        // ---------------- Döngüler ----------------

        void GuardTick()
        {
            if (quitting) return;
            var own = new HashSet<IntPtr>(walls.Select(w => w.Handle).Concat(overlays.Where(o => !o.IsDisposed).Select(o => o.Handle)));
            PowerGuard.Scan(own); tick++;
            Kabuk.Ekran(new HashSet<string>(Screen.AllScreens.Where(x => PowerGuard.Locked || PowerGuard.DisplayOff || PowerGuard.FullscreenInFront(x.Bounds)).Select(x => x.DeviceName)), PowerGuard.UserPaused);
            bool anyLive = false;
            foreach (var w in walls) { var st = PowerGuard.Decide(w.Target, false); anyLive |= !st.Paused; if (w.PowerKey != st.Key) { w.PowerKey = st.Key; SendPower(w, st); } }
            foreach (var o in overlays) { var st = PowerGuard.Decide(o.Target, true); if (o.PowerKey != st.Key) { o.PowerKey = st.Key; SendPower(o, st); } }
            if (tick % 10 == 0 && walls.Any(w => !Desktop.IsAttached(w.Handle))) { Schedule(); return; }
            foreach (var w in walls) if (Desktop.Covered(w.Handle)) { if (!ortuldu) Log.Write("duvar kağıdı Windows katmanının altında kalmıştı, öne alındı"); ortuldu = true; Desktop.Place(w.Handle, w.Target.Bounds); }
            if (anyLive && (tick % 15 == 1 || envKey == "")) SendEnv();
            if (overlays.Count > 0) SendOverlayEnv();
            cursor.Enabled = anyLive && Store.Get("desktop.mouse", true);
            if (audioUsers.Count > 0 && anyLive || Kabuk.SesIster) audio.Start(); else audio.Stop();
            if (tick % 40 == 0) CheckSeason();
            if (anyLive || main != null || Kabuk.Calisiyor) weather.Tick();
            guncelle.Tick();
            if (sysUsers.Count > 0 && anyLive && tick % 3 == 0) SendSystem();
            if (DateTime.Now >= nextSwitch) NextWallpaper();
            if (main != null && tick % 3 == 0) SendStatus();
        }

        void SendPower(WebForm w, PowerState st) { w.Post(new { t = "power", paused = st.Paused, reason = st.Reason, fps = st.Fps, scale = st.Scale }); w.SetLowMemory(st.Paused); }

        void SendEnv()
        {
            var icons = Store.Get("desktop.iconSnow", true) ? Desktop.GetIconRects() : new List<Rectangle>();
            var key = string.Join(";", icons.Select(r => r.X + "," + r.Y + "," + r.Width)) + "|" + string.Join(";", Screen.AllScreens.Select(s => s.WorkingArea.ToString()));
            if (key == envKey) return; envKey = key;
            foreach (var w in walls)
            {
                var b = w.Target.Bounds; var wa = w.Target.WorkingArea;
                var list = icons.Where(r => b.IntersectsWith(r)).Select(r => new object[] { "s" + r.X + "_" + r.Y, r.X - b.X, r.Y - b.Y, r.Width }).ToArray();
                w.Post(new { t = "env", w = b.Width, h = b.Height, ground = wa.Bottom - b.Y, surfaces = list });
            }
        }

        /// <summary>Ön katmanda kar, açık pencerelerin görünen üst kenarlarına birikir.</summary>
        void SendOverlayEnv()
        {
            foreach (var o in overlays)
            {
                if (o.IsDisposed) continue; var b = o.Target.Bounds; var list = new List<object[]>();
                for (int i = 0; i < PowerGuard.Windows.Count && list.Count < 24; i++)
                {
                    var r = PowerGuard.Windows[i].Rect; if (PowerGuard.Windows[i].Zoomed || r.Top <= b.Top + 8 || !b.IntersectsWith(r)) continue;
                    int start = -1; // üstteki pencerelerin kapattığı bölümleri çıkar
                    for (int x = r.Left; ; x = Math.Min(x + 8, r.Right))
                    {
                        bool open = x < r.Right; for (int k = 0; open && k < i; k++) if (PowerGuard.Windows[k].Rect.Contains(x, r.Top)) open = false;
                        if (open && start < 0) start = x;
                        if (!open && start >= 0) { if (x - start > 40) list.Add(new object[] { "p" + PowerGuard.Windows[i].Handle + "_" + start + "_" + r.Top, start - b.X, r.Top - b.Y, x - start }); start = -1; }
                        if (x >= r.Right) break;
                    }
                }
                o.Post(new { t = "env", w = b.Width, h = b.Height, ground = o.Target.WorkingArea.Bottom - b.Y, surfaces = list.ToArray() });
            }
        }

        void CursorTick()
        {
            POINT p; if (!GetCursorPos(out p)) return;
            bool down = (GetAsyncKeyState(1) & 0x8000) != 0; var c = new Point(p.X, p.Y);
            if (c == lastCursor && down == lastDown) return;
            bool click = down && !lastDown && Desktop.IsDesktopWindow(WindowFromPoint(p));
            lastCursor = c; lastDown = down;
            foreach (var w in walls) if (w.Target.Bounds.Contains(c)) w.PostRaw("{\"t\":\"cursor\",\"x\":" + (c.X - w.Target.Bounds.X) + ",\"y\":" + (c.Y - w.Target.Bounds.Y) + ",\"click\":" + (click ? "true" : "false") + "}");
        }

        // ---------------- Çalma listesi ve mevsim ----------------

        void ArmPlaylist() { nextSwitch = Store.Get("playlist.enabled", false) ? DateTime.Now.AddMinutes(Math.Max(1, Store.Get("playlist.minutes", 30))) : DateTime.MaxValue; }

        void NextWallpaper()
        {
            ArmPlaylist();
            var src = Store.Raw("playlist.items") as IEnumerable; var items = src == null ? new List<string>() : src.Cast<object>().Select(x => x as string).Where(x => x != null).ToList();
            if (items.Count == 0) items = Store.Raw("general.themeIds") is IEnumerable ? ((IEnumerable)Store.Raw("general.themeIds")).Cast<string>().ToList() : new List<string> { "yilbasi", "kuzey", "uzay" };
            var cur = Store.Get("desktop.current", ""); int i = items.IndexOf(cur);
            string next = items[(i + 1) % items.Count];
            if (Store.Get("playlist.shuffle", false) && items.Count > 1) { var rest = items.Where(x => x != cur).ToList(); next = rest[new Random().Next(rest.Count)]; }
            Apply(next, null);
        }

        /// <summary>İlk açılışta, takvimdeki güne uygun temayla başlar.</summary>
        static void FirstTheme() { if (Store.Get("desktop.current", "") == "") Store.Set("desktop.current", SeasonTheme(DateTime.Now)); }

        public static string SeasonTheme(DateTime d)
        {
            int md = d.Month * 100 + d.Day;
            if (md >= 1215 || md <= 106) return "yilbasi";
            try { if (new System.Globalization.UmAlQuraCalendar().GetMonth(d) == 9) return "ramazan"; } catch { }
            if (md >= 208 && md <= 215) return "ask";
            if (md >= 1018 && md <= 1031) return "cadilar";
            if (md >= 915 && md <= 1130) return "sonbahar";
            if (md >= 315 && md <= 531) return "sakura";
            if (md >= 601 && md <= 914) return "gunbatimi";
            return "kuzey";
        }
        void CheckSeason()
        {
            if (!Store.Get("general.seasonal", false)) { lastSeason = null; return; }
            var s = SeasonTheme(DateTime.Now); if (s == lastSeason) return;
            lastSeason = s; if (Store.Get("desktop.current", "") != s) Apply(s, null);
        }

        void Apply(string id, string monitor)
        {
            if (monitor != null && Store.Get("desktop.perMonitor", false)) { if (!(Store.Raw("desktop.assign") is Dict)) Store.Set("desktop.assign", new Dict()); ((Dict)Store.Raw("desktop.assign"))[monitor] = id; }
            else { Store.Set("desktop.current", id); if (Store.Raw("desktop.assign") is Dict) Store.Set("desktop.assign", new Dict()); }
            Store.Save(); SendConfigs(); ShellUpdate(); if (main != null) main.Post(new { t = "settings", settings = Store.Settings });
        }

        // ---------------- Ayarlar ----------------

        void ApplySettings(bool startup)
        {
            RegisterHotkeys(); ArmPlaylist(); CheckSeason(); weather.CityChanged();
            if (startup) return; ShellUpdate();
            if (Environment.GetEnvironmentVariable("PERVAZ_DATA") == null)
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                    if (Store.Get("general.autostart", true)) k.SetValue("Pervaz", "\"" + Application.ExecutablePath + "\" --arka"); else k.DeleteValue("Pervaz", false);
            if (Store.Get("general.enabled", true) == (walls.Count == 0)) { BuildWindows(); if (walls.Count == 0) Desktop.RestoreWindowsWallpaper(); } else BuildOverlays();
            SendConfigs(); GuardTick();
        }

        void RegisterHotkeys()
        {
            var failed = new List<string>(); var names = new[] { "burst", "special", "pause", "next" }; var defs = new[] { "Ctrl+Shift+D", "Ctrl+Shift+K", "Ctrl+Shift+P", "" }; UnregisterHotKey(msg.Handle, 5); if (Store.Get("cubuk.on", false) && Store.Get("cubuk.gorevGizle", true)) RegisterHotKey(msg.Handle, 5, 0x4007, 0x52); // Ctrl+Alt+Shift+R: Windows çubuğu geri gelsin
            for (int i = 0; i < names.Length; i++)
            {
                UnregisterHotKey(msg.Handle, i + 1);
                var s = Store.Get("general.hotkeys." + names[i], defs[i]); uint mods = 0x4000, vk = 0;
                foreach (var part in s.Split('+'))
                    switch (part.Trim()) { case "Ctrl": mods |= 2; break; case "Shift": mods |= 4; break; case "Alt": mods |= 1; break; case "": break; default: Keys k; if (Enum.TryParse(part.Trim().Length == 1 && char.IsDigit(part.Trim()[0]) ? "D" + part.Trim() : part.Trim(), true, out k)) vk = (uint)k; break; }
                if (vk != 0 && (mods & 7) != 0 && !RegisterHotKey(msg.Handle, i + 1, mods, vk)) failed.Add(s);
            }
            if (failed.Count > 0 && main != null) main.Post(new { t = "toast", text = "Bu kısayolu başka bir uygulama kullanıyor: " + string.Join(", ", failed) });
        }

        // ---------------- Sayfalardan gelen mesajlar ----------------

        void OnMessage(WebForm from, Dict d, CoreWebView2WebMessageReceivedEventArgs e)
        {
            Func<string, string> str = k => { object v; return d.TryGetValue(k, out v) ? v as string : null; };
            Func<string, Dict> obj = k => { object v; return d.TryGetValue(k, out v) ? v as Dict : null; };
            switch ((string)d["t"])
            {
                case "ready":
                    if (from is MainWindow) { SendInit(); SendStatus(); SendWeather(from); from.Post(guncelle.Durum()); }
                    else { if (from is WallpaperWindow) { SendWeather(from); SendNote(from); if (odak) from.Post(new { t = "odak", on = true }); } SendConfig(from); if (from is WallpaperWindow) ((WallpaperWindow)from).PowerKey = ""; else ((OverlayWindow)from).PowerKey = ""; envKey = ""; ui.Post(_ => GuardTick(), null); }
                    break;
                case "need": if (d.ContainsKey("audio") && (bool)d["audio"]) audioUsers.Add(from); else audioUsers.Remove(from);
                    if (d.ContainsKey("media") && (bool)d["media"]) { if (mediaUsers.Add(from)) { MediaSwitch(); SendMedia(from); } } else if (mediaUsers.Remove(from)) MediaSwitch();
                    if (d.ContainsKey("sistem") && (bool)d["sistem"]) { sysUsers.Add(from); SendSystem(); } else sysUsers.Remove(from); break;
                case "medya": medya.Command(str("c")); break;
                case "gorevGeri": GorevGeri(); break;
                case "log": Log.Write("sayfa: " + str("text")); break;
                case "save": Store.Settings = obj("settings") ?? Store.Settings; Store.Save(); ApplySettings(false); break;
                case "apply": lastSeason = SeasonTheme(DateTime.Now); Apply(str("id"), str("monitor")); break;
                case "action": Broadcast(new { t = "action", name = str("name") }); break;
                case "pause": TogglePause(); break;
                case "next": NextWallpaper(); break;
                case "pick": Pick(str("kind")); break;
                case "city": FindCity(str("q")); break;
                case "tamEkran": if (main != null) main.FullScreen(d.ContainsKey("on") && (bool)d["on"]); break;
                case "drop":
                    var f = e.AdditionalObjects.OfType<CoreWebView2File>().FirstOrDefault(); if (f == null) break;
                    if (f.Path.EndsWith(".pervaz", StringComparison.OrdinalIgnoreCase)) ImportFile(f.Path); else Picked(f.Path, false, true);
                    break;
                case "saveWallpaper":
                    var id = Store.SaveWallpaper(obj("recipe"), obj("files"));
                    main.Post(new { t = "saved", id, wallpapers = Store.All() });
                    if (d.ContainsKey("apply") && (bool)d["apply"]) Apply(id, null); else { SendConfigs(); ShellUpdate(); }
                    break;
                case "delete":
                    var del = str("id"); Store.DeleteWallpaper(del); if (Store.Get("desktop.current", "") == del) Store.Set("desktop.current", "yilbasi");
                    Store.Save(); SendConfigs(); ShellUpdate(); SendInit(); break;
                case "export":
                    using (var dlg = new System.Windows.Forms.SaveFileDialog { Filter = "Pervaz duvar kağıdı|*.pervaz", FileName = Safe(str("name")) + ".pervaz" })
                        if (dlg.ShowDialog(main) == DialogResult.OK) { Store.Export(str("id"), dlg.FileName); main.Post(new { t = "toast", text = "Kaydedildi: " + Path.GetFileName(dlg.FileName) }); }
                    break;
                case "import":
                    using (var dlg = new System.Windows.Forms.OpenFileDialog { Filter = "Pervaz duvar kağıdı|*.pervaz" }) if (dlg.ShowDialog(main) == DialogResult.OK) ImportFile(dlg.FileName);
                    break;
                case "reset": Store.Settings = new Dict(); FirstTheme(); Store.Save(); ApplySettings(false); SendInit(); break;
                case "openData": Process.Start("explorer.exe", "\"" + Paths.Data + "\""); break;
                case "guncelleKontrol": guncelle.KontrolEt(true); break;
                case "guncelleKur": guncelle.IndirVeKur(false); break;
                case "quit": Quit("pencere"); break;
            }
        }
        static string Safe(string s) { s = string.Concat((s ?? "duvar").Split(Path.GetInvalidFileNameChars())).Trim(); return s == "" ? "duvar" : s; }

        void ImportFile(string file) { var id = Store.Import(file); ShowMain(); main.Post(new { t = "saved", id, wallpapers = Store.All(), imported = true }); }

        void Pick(string kind)
        {
            using (var dlg = new System.Windows.Forms.OpenFileDialog { Filter = kind == "video" ? "Video|*.mp4;*.webm;*.m4v;*.mov" : "Resim|*.jpg;*.jpeg;*.png;*.webp;*.bmp;*.gif", Multiselect = kind == "slayt" })
                if (dlg.ShowDialog(main) == DialogResult.OK) { if (kind == "slayt") main.Post(new { t = "slayt", srcs = dlg.FileNames.OrderBy(f => f).Take(60).Select(Store.ImportMedia).ToArray(), name = Path.GetFileNameWithoutExtension(dlg.FileName) }); else Picked(dlg.FileName, kind == "sticker", false); }
        }
        async void FindCity(string q)
        {
            object list = null; string error = null;
            try { list = await Weather.Find(q ?? ""); } catch (Exception ex) { Log.Write("sehir: " + ex.Message); error = "Şehir aranamadı. İnternet bağlantını kontrol et."; }
            if (main != null) main.Post(new { t = "cities", list, error });
        }
        void Picked(string file, bool sticker, bool drop)
        {
            var ext = Path.GetExtension(file).ToLowerInvariant();
            main.Post(new { t = "picked", src = Store.ImportMedia(file), kind = ext == ".mp4" || ext == ".webm" || ext == ".m4v" || ext == ".mov" ? "video" : "image", name = Path.GetFileNameWithoutExtension(file), sticker, drop });
        }

        void SendInit()
        {
            if (main == null) return;
            // Başlangıç anahtarı kurulumda ya da Görev Yöneticisi'nde değişmiş olabilir; gerçek durumu göster.
            if (Environment.GetEnvironmentVariable("PERVAZ_DATA") == null) using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) Store.Set("general.autostart", k != null && k.GetValue("Pervaz") != null);
            main.Post(new { t = "init", settings = Store.Settings, wallpapers = Store.All(), season = SeasonTheme(DateTime.Now), version = Assembly.GetExecutingAssembly().GetName().Version.ToString(3), laptop = SystemInformation.PowerStatus.BatteryChargeStatus != BatteryChargeStatus.NoSystemBattery,
                monitors = Screen.AllScreens.Select((s, i) => new { id = s.DeviceName, name = "Ekran " + (i + 1), w = s.Bounds.Width, h = s.Bounds.Height, primary = s.Primary }).ToArray() });
        }

        // Gerçek tüketimi gösterir: uygulamanın kendisi + WebView2 süreçleri.
        readonly Dictionary<int, TimeSpan> cpuPrev = new Dictionary<int, TimeSpan>(); DateTime cpuAt;
        async void SendStatus()
        {
            var env = await WebForm.Env(); var now = DateTime.UtcNow; double cpu = 0; long mem = 0; var span = (now - cpuAt).TotalSeconds;
            foreach (var pid in env.GetProcessInfos().Select(p => p.ProcessId).Concat(new[] { Process.GetCurrentProcess().Id }))
                try { using (var p = Process.GetProcessById(pid)) { var t = p.TotalProcessorTime; TimeSpan old; if (cpuPrev.TryGetValue(pid, out old)) cpu += (t - old).TotalSeconds; cpuPrev[pid] = t; mem += p.PrivateMemorySize64; } } catch { }
            cpuAt = now; if (main == null || walls.Count == 0 && overlays.Count == 0 && span > 1000) return;
            var st = walls.Count > 0 ? PowerGuard.Decide(walls[0].Target, false) : new PowerState { Paused = true, Reason = "Kapalı" };
            if (main != null) main.Post(new { t = "status", cpu = span > 60 ? 0 : Math.Round(cpu / span / Environment.ProcessorCount * 100, 1), mem = mem / 1048576, paused = st.Paused, reason = st.Reason, fps = st.Fps, scale = st.Scale, userPaused = PowerGuard.UserPaused });
        }

        // ---------------- Ada, cam çubuk, müzik ----------------

        static readonly string[,] Temalar = { { "yilbasi", "Yılbaşı Gecesi" }, { "ipek", "İpek" }, { "kuzey", "Kuzey Işıkları" }, { "sonbahar", "Sonbahar Ormanı" }, { "sakura", "Sakura Baharı" }, { "cadilar", "Cadılar Bayramı" }, { "yagmur", "Yağmurlu Şehir" }, { "gunbatimi", "Gün Batımı" }, { "uzay", "Derin Uzay" }, { "derin", "Derin Deniz" }, { "atesbocegi", "Ateş Böcekleri" }, { "ramazan", "Ramazan Geceleri" }, { "ask", "Sevgililer Günü" } };
        bool odak; string renkId = ""; Color renkA, renkB;

        void MediaSwitch() { if (mediaUsers.Count > 0 || Store.Get("ada.on", true) || Store.Get("cubuk.on", false)) medya.Start(); else medya.Stop(); }

        void ShellUpdate()
        {
            if (quitting) return; MediaSwitch(); var id = WallpaperFor(Screen.PrimaryScreen);
            var list = new List<Duvar>(); for (int i = 0; i < Temalar.GetLength(0); i++) list.Add(new Duvar { Id = Temalar[i, 0], Ad = Temalar[i, 1], Resim = Path.Combine(Paths.Web, "thumbs", Temalar[i, 0] + ".jpg") });
            list.InsertRange(0, Store.All().Take(24).Select(r => new Duvar { Id = r["id"] as string, Ad = r.ContainsKey("name") ? r["name"] as string ?? "" : "", Resim = Path.Combine(Paths.Wallpapers, (string)r["id"], "kapak.jpg") }));
            var d = list.FirstOrDefault(x => x.Id == id); if (d != null && renkId != id) { renkId = id; byte[] b = null; try { b = File.ReadAllBytes(d.Resim); } catch { } if (b != null) Renk.Dominant(b, out renkA, out renkB); else { renkA = Color.FromArgb(0x8A, 0xA4, 0xE0); renkB = Color.FromArgb(0xFF, 0xC4, 0x6B); } }
            Kabuk.Uygula((Dict)Json.Parse(Json.Write(Store.Settings)), id, list, U.M(renkA), U.M(renkB));
        }
        void GorevGeri() { Store.Set("cubuk.gorevGizle", false); Gorev.GeriGetir(); Store.Save(); RegisterHotkeys(); ShellUpdate(); if (main != null) main.Post(new { t = "settings", settings = Store.Settings, yenile = true }); }

        void KabukIstegi(string n, object v)
        {
            if (quitting) return;
            if (n.StartsWith("ayar:")) { Store.Set(n.Substring(5), v); Store.Save(); if (n != "ayar:ada.raf") { RegisterHotkeys(); ShellUpdate(); } if (main != null) main.Post(new { t = "settings", settings = Store.Settings, yenile = true }); return; }
            switch (n)
            {
                case "action": Broadcast(new { t = "action", name = (string)v }); break;
                case "uygula": lastSeason = SeasonTheme(DateTime.Now); Apply((string)v, null); break;
                case "sonraki": NextWallpaper(); break;
                case "duraklat": TogglePause(); break;
                case "odak": odak = (bool)v; foreach (var w in walls) w.Post(new { t = "odak", on = odak }); break;
                case "not": foreach (var w in walls) SendNote(w); break;
                case "ac": ShowMain(); main.Post(new { t = "git", sayfa = (string)v }); break;
            }
        }
        void SendMedia(WebForm one)
        {
            var t = medya.Current; bool yeni = t != null && (one != null || coverSent != t.Key + (t.Cover != null)); if (one == null) coverSent = t == null ? "" : t.Key + (t.Cover != null);
            foreach (var w in one != null ? new[] { one } : mediaUsers.ToArray()) if (!w.IsDisposed) w.Post(new { t = "media", d = t == null ? null : new { ad = t.Title, sanatci = t.Artist, uyg = t.App, caliyor = t.Playing, konum = t.Now, sure = t.Len, a = Renk.Hex(t.A), b = Renk.Hex(t.B), kapak = yeni ? (t.Cover == null ? "" : "data:image/jpeg;base64," + Convert.ToBase64String(t.Cover)) : null } });
        }
        void SendSystem() { double u, g; var ram = Sistem.Ram(out u, out g); bool p; int pil = Sistem.Battery(out p); var j = Json.Write(new { t = "sistem", cpu = Sistem.Cpu(), ram, kullanilan = u, toplam = g, disk = Sistem.Disk(), pil, priz = p }); foreach (var w in sysUsers) if (!w.IsDisposed) w.PostRaw(j); }
        void SendNote(WebForm w) { try { var f = Path.Combine(Paths.Data, "not.txt"); w.Post(new { t = "not", metin = File.Exists(f) ? File.ReadAllText(f) : "" }); } catch (Exception ex) { Log.Write("not: " + ex.Message); } }

        // ---------------- Tepsi ve ana pencere ----------------

        void BuildTray()
        {
            var m = new ContextMenuStrip();
            m.Items.Add("Pervaz'ı aç", null, (s, e) => ShowMain()).Font = new Font(m.Font, FontStyle.Bold);
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Hızlı yağış", null, (s, e) => Broadcast(new { t = "action", name = "burst" }));
            m.Items.Add("Tema sürprizi (küreyici, cadı, balina…)", null, (s, e) => Broadcast(new { t = "action", name = "special" }));
            m.Items.Add("Sonraki duvar kağıdı", null, (s, e) => NextWallpaper());
            pauseItem = (ToolStripMenuItem)m.Items.Add("Duraklat", null, (s, e) => TogglePause());
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Windows görev çubuğunu geri getir", null, (s, e) => GorevGeri());
            m.Items.Add("Çıkış", null, (s, e) => Quit("simge"));
            tray.Icon = AppIcon; tray.Text = "Pervaz"; tray.ContextMenuStrip = m; tray.Visible = true;
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) ShowMain(); };
        }

        void TogglePause() { PowerGuard.UserPaused = !PowerGuard.UserPaused; pauseItem.Text = PowerGuard.UserPaused ? "Devam et" : "Duraklat"; GuardTick(); if (main != null) SendStatus(); }

        void OnCommand(string s)
        {
            if (s == "--kapat") { Quit("komut"); return; }
            if (s == "--arka") return;
            if (s.StartsWith("--dene\n") && Environment.GetEnvironmentVariable("PERVAZ_DATA") != null) { Kabuk.Dene(s.Substring(7).Split('\n')); return; } // yalnızca deneme kopyasında
            ShowMain();
            var f = s.Split('\n').FirstOrDefault(x => x.EndsWith(".pervaz", StringComparison.OrdinalIgnoreCase) && File.Exists(x));
            if (f != null) try { ImportFile(f); } catch (Exception ex) { Log.Write("ice aktar: " + ex); main.Post(new { t = "error", text = ex.Message }); }
        }

        async void ShowMain()
        {
            if (main != null) { if (main.WindowState == FormWindowState.Minimized) main.WindowState = FormWindowState.Normal; main.Activate(); SetForegroundWindow(main.Handle); return; }
            main = new MainWindow(); main.Message += OnMessage;
            main.FormClosed += (s, e) => { main.Dispose(); main = null; cpuPrev.Clear(); };
            main.Show(); SetForegroundWindow(main.Handle);
            try { await main.Open("index.html"); } catch (Exception ex) { Log.Write("pencere acilamadi: " + ex); }
        }

        void Quit(string neden)
        {
            if (quitting) return; quitting = true; Log.Write("kapanıyor: " + neden);
            guard.Stop(); cursor.Stop(); audio.Stop(); tray.Visible = false;
            Kabuk.Kapat(); medya.Stop(); for (int i = 1; i <= 5; i++) UnregisterHotKey(msg.Handle, i);
            foreach (var w in Surfaces.ToList()) w.Dispose(); if (main != null) main.Dispose();
            Desktop.RestoreWindowsWallpaper(); ExitThread();
        }
    }
}
