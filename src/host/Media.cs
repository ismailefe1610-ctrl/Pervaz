using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace Pervaz
{
    /// <summary>O an çalan parça. Bilgi Windows'un kendi medya denetiminden gelir, internete çıkılmaz.</summary>
    class Track
    {
        public string Title = "", Artist = "", App = "", Key = "";
        public bool Playing, CanSeek, CanNext, CanPrev; public double Pos, Len; public DateTime At;
        public byte[] Cover; public Color A = Color.FromArgb(0x5D, 0x7F, 0xC4), B = Color.FromArgb(0xFF, 0xC4, 0x6B);
        public double Now { get { var p = Playing ? Pos + (DateTime.UtcNow - At).TotalSeconds : Pos; return Len > 0 ? Math.Max(0, Math.Min(Len, p)) : Math.Max(0, p); } }
    }

    /// <summary>Spotify, tarayıcı, Windows Medya gibi uygulamaların çaldığı parçayı izler ve denetler.</summary>
    class MediaWatch
    {
        readonly Action<Track> changed; readonly AutoResetEvent wake = new AutoResetEvent(false); readonly Queue<Action> jobs = new Queue<Action>();
        volatile bool run; Thread thread; GlobalSystemMediaTransportControlsSessionManager mgr; GlobalSystemMediaTransportControlsSession session; string coverKey = ""; byte[] cover; Color a, b; int coverTries;
        readonly Dictionary<string, Action> unhook = new Dictionary<string, Action>();
        public Track Current { get; private set; }

        public MediaWatch(Action<Track> cb) { changed = cb; }
        public void Start() { if (run) return; run = true; thread = new Thread(Loop) { IsBackground = true, Name = "medya" }; thread.SetApartmentState(ApartmentState.MTA); thread.Start(); }
        public void Stop() { run = false; wake.Set(); }

        internal static T Wait<T>(IAsyncOperation<T> op)
        {
            for (int i = 0; op.Status == AsyncStatus.Started; i++) { if (i > 600) { op.Cancel(); throw new TimeoutException(); } Thread.Sleep(5); }
            return op.GetResults();
        }

        void Loop()
        {
            try
            {
                mgr = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
                mgr.SessionsChanged += (s, e) => wake.Set(); mgr.CurrentSessionChanged += (s, e) => wake.Set();
            }
            catch (Exception ex) { Log.Write("medya acilamadi: " + ex.Message); run = false; return; } // Windows 10 1809 öncesi
            while (run)
            {
                Action j = null; lock (jobs) if (jobs.Count > 0) j = jobs.Dequeue();
                if (j != null) { try { j(); } catch (Exception ex) { Log.Write("medya komutu: " + ex.Message); } continue; }
                try { Read(); } catch (Exception ex) { Log.Write("medya: " + ex.Message); }
                wake.WaitOne(Current != null && Current.Playing ? 5000 : 15000); if (run) Thread.Sleep(60); // art arda gelen olayları birleştir
            }
            foreach (var u in unhook.Values.ToList()) try { u(); } catch { }
            unhook.Clear();
        }

        void Hook(IReadOnlyList<GlobalSystemMediaTransportControlsSession> all)
        {
            foreach (var s in all)
            {
                var id = s.SourceAppUserModelId; if (unhook.ContainsKey(id)) continue; var q = s;
                TypedEventHandler<GlobalSystemMediaTransportControlsSession, MediaPropertiesChangedEventArgs> m = (x, e) => wake.Set();
                TypedEventHandler<GlobalSystemMediaTransportControlsSession, PlaybackInfoChangedEventArgs> p = (x, e) => wake.Set();
                TypedEventHandler<GlobalSystemMediaTransportControlsSession, TimelinePropertiesChangedEventArgs> t = (x, e) => wake.Set();
                q.MediaPropertiesChanged += m; q.PlaybackInfoChanged += p; q.TimelinePropertiesChanged += t;
                unhook[id] = () => { q.MediaPropertiesChanged -= m; q.PlaybackInfoChanged -= p; q.TimelinePropertiesChanged -= t; };
            }
            foreach (var id in unhook.Keys.Where(k => all.All(s => s.SourceAppUserModelId != k)).ToList()) { try { unhook[id](); } catch { } unhook.Remove(id); }
        }

        void Read()
        {
            var all = mgr.GetSessions().Where(s => (s.SourceAppUserModelId ?? "").IndexOf("WindowsAlarms", StringComparison.OrdinalIgnoreCase) < 0).ToList(); Hook(all); // Saat uygulamasının alarmı müzik değildir
            Func<GlobalSystemMediaTransportControlsSession, bool> plays = s => { try { return s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; } catch { return false; } };
            session = all.FirstOrDefault(plays) ?? all.FirstOrDefault(s => s.SourceAppUserModelId == (mgr.GetCurrentSession() == null ? null : mgr.GetCurrentSession().SourceAppUserModelId)) ?? all.FirstOrDefault();
            if (session == null) { Publish(null); return; }
            var info = session.GetPlaybackInfo(); var tl = session.GetTimelineProperties(); var mp = Wait(session.TryGetMediaPropertiesAsync());
            var t = new Track { Title = mp.Title ?? "", Artist = mp.Artist ?? "", App = Name(session.SourceAppUserModelId) };
            if (t.Title == "") { Publish(null); return; }
            t.Playing = info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            var c = info.Controls; t.CanSeek = c.IsPlaybackPositionEnabled; t.CanNext = c.IsNextEnabled; t.CanPrev = c.IsPreviousEnabled;
            t.Len = (tl.EndTime - tl.StartTime).TotalSeconds; t.Pos = tl.Position.TotalSeconds; t.At = tl.LastUpdatedTime.UtcDateTime;
            if (t.At < DateTime.UtcNow.AddDays(-1) || t.At > DateTime.UtcNow.AddMinutes(1)) t.At = DateTime.UtcNow;
            t.Key = t.App + "|" + t.Title + "|" + t.Artist;
            if (t.Key != coverKey) { coverKey = t.Key; cover = null; coverTries = 0; }
            if (cover == null && coverTries++ < 4)
            {
                try { cover = ReadCover(mp.Thumbnail); } catch (Exception ex) { Log.Write("kapak: " + ex.Message); }
                if (cover != null) Renk.Dominant(cover, out a, out b); else if (t.Playing) wake.Set(); // kapak bazen parçadan biraz sonra gelir
                if (cover == null) Thread.Sleep(250);
            }
            t.Cover = cover; if (cover != null) { t.A = a; t.B = b; }
            Publish(t);
        }
        void Publish(Track t) { if (t == null && Current == null) return; Current = t; changed(t); }

        static byte[] ReadCover(IRandomAccessStreamReference r)
        {
            if (r == null) return null;
            using (var s = Wait(r.OpenReadAsync()))
            {
                uint n = (uint)Math.Min(s.Size, 8000000UL); if (n == 0) return null;
                using (var dr = new DataReader(s)) { var op = dr.LoadAsync(n); while (op.Status == AsyncStatus.Started) Thread.Sleep(4); op.GetResults(); var raw = new byte[dr.UnconsumedBufferLength]; dr.ReadBytes(raw); return Shrink(raw); }
            }
        }
        /// <summary>Kapağı 300 piksele indirir; hem bellek hem masaüstüne gönderilen veri küçük kalır.</summary>
        static byte[] Shrink(byte[] raw)
        {
            using (var src = Image.FromStream(new MemoryStream(raw)))
            {
                int side = Math.Min(src.Width, src.Height); // geniş video kapaklarını ortadan kare al
                using (var bmp = new Bitmap(300, 300, PixelFormat.Format24bppRgb)) using (var g = Graphics.FromImage(bmp)) using (var ms = new MemoryStream())
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(src, new Rectangle(0, 0, 300, 300), new Rectangle((src.Width - side) / 2, (src.Height - side) / 2, side, side), GraphicsUnit.Pixel);
                    var enc = ImageCodecInfo.GetImageEncoders().First(x => x.MimeType == "image/jpeg"); var pr = new EncoderParameters(1); pr.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 85L);
                    bmp.Save(ms, enc, pr); return ms.ToArray();
                }
            }
        }
        static string Name(string id)
        {
            if (string.IsNullOrEmpty(id)) return ""; var l = id.ToLowerInvariant();
            foreach (var k in new[] { "Spotify", "Chrome", "Firefox", "Edge", "Opera", "Brave", "Vivaldi", "Helium", "VLC", "YouTube", "Deezer", "Tidal", "iTunes", "AIMP", "foobar2000" }) if (l.Contains(k.ToLowerInvariant())) return k;
            if (l.Contains("zunemusic")) return "Medya Oynatıcı"; id = id.Split('!')[0].Split('_')[0]; return Path.GetFileNameWithoutExtension(id);
        }

        void Do(Action<GlobalSystemMediaTransportControlsSession> f) { lock (jobs) jobs.Enqueue(() => { var s = session; if (s != null) f(s); }); wake.Set(); }
        public void Toggle() { Do(s => Wait(s.TryTogglePlayPauseAsync())); }
        public void Next() { Do(s => Wait(s.TrySkipNextAsync())); }
        public void Prev() { Do(s => Wait(s.TrySkipPreviousAsync())); }
        public void Seek(double sec) { Do(s => Wait(s.TryChangePlaybackPositionAsync((long)(sec * 1e7)))); }
        public void Command(string c) { if (c == "oynat") Toggle(); else if (c == "sonraki") Next(); else if (c == "onceki") Prev(); }
    }

    static class Renk
    {
        /// <summary>Bir resmin en canlı iki rengini bulur (şarkı kapağı ya da duvar kağıdı).</summary>
        public static void Dominant(byte[] img, out Color a, out Color b)
        {
            a = Color.FromArgb(0x8A, 0xA4, 0xE0); b = Color.FromArgb(0xFF, 0xC4, 0x6B);
            try
            {
                using (var src = Image.FromStream(new MemoryStream(img))) using (var s = new Bitmap(src, 36, 36))
                {
                    var w = new double[24]; var r = new double[24]; var g = new double[24]; var bl = new double[24]; double gr = 0, n = 0;
                    for (int y = 0; y < 36; y++) for (int x = 0; x < 36; x++)
                    {
                        var c = s.GetPixel(x, y); double sat = c.GetSaturation(), li = c.GetBrightness(), k = sat * (1 - Math.Abs(li - .55) * 1.6); gr += li; n++;
                        if (k <= .06) continue; int h = (int)(c.GetHue() / 15) % 24; k *= k; w[h] += k; r[h] += c.R * k; g[h] += c.G * k; bl[h] += c.B * k;
                    }
                    int i = Array.IndexOf(w, w.Max()); if (w[i] < 1.2) { int v = (int)(150 + 90 * gr / n); a = Color.FromArgb(v, v, Math.Min(255, v + 12)); b = Color.FromArgb(v * 3 / 4, v * 3 / 4, Math.Min(255, v * 7 / 8)); return; }
                    int j = -1; for (int q = 0; q < 24; q++) { int d = Math.Abs(q - i); d = Math.Min(d, 24 - d); if (d >= 3 && w[q] > w[i] * .06 && (j < 0 || w[q] > w[j])) j = q; }
                    a = Lift(r[i] / w[i], g[i] / w[i], bl[i] / w[i]); b = j < 0 ? Lift(r[i] / w[i] * .6 + 90, g[i] / w[i] * .6 + 90, bl[i] / w[i] * .6 + 100) : Lift(r[j] / w[j], g[j] / w[j], bl[j] / w[j]);
                }
            }
            catch (Exception ex) { Log.Write("renk: " + ex.Message); }
        }
        static Color Lift(double r, double g, double b) { double m = Math.Max(r, Math.Max(g, b)), k = m < 200 ? 200 / Math.Max(1, m) : 1; return Color.FromArgb((int)Math.Min(255, r * k), (int)Math.Min(255, g * k), (int)Math.Min(255, b * k)); }
        public static string Hex(Color c) { return "#" + c.R.ToString("x2") + c.G.ToString("x2") + c.B.ToString("x2"); }
    }
}
