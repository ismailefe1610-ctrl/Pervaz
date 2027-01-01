using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Pervaz
{
    using Dict = Dictionary<string, object>;

    /// <summary>GitHub Releases üzerinden yeni sürüm kontrolü ve otomatik kurulum.</summary>
    class Guncelle
    {
        const string ApiUrl = "https://api.github.com/repos/ismailefe1610-ctrl/Pervaz/releases/latest";
        static string TempDir { get { return Path.Combine(Path.GetTempPath(), "Pervaz-Guncelle"); } }

        readonly Action<object> notify;
        readonly Func<bool> inBackground;
        readonly Version current;
        DateTime next = DateTime.UtcNow.AddSeconds(20);
        bool busy;
        string state = "bosta", latest = "", notes = "", downloadUrl = "", error = "";
        int progress;

        public Guncelle(Action<object> notify, Func<bool> inBackground)
        {
            this.notify = notify;
            this.inBackground = inBackground;
            current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(1, 0, 0, 0);
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        public static void Temizle()
        {
            try
            {
                if (!Directory.Exists(TempDir)) return;
                foreach (var f in Directory.GetFiles(TempDir))
                {
                    try { File.Delete(f); } catch { }
                }
            }
            catch { }
        }

        public object Durum(bool bildir = false)
        {
            return new
            {
                t = "guncelle",
                durum = state,
                mevcut = current.ToString(3),
                yeni = latest,
                notlar = notes,
                yuzde = progress,
                hata = error,
                bildir
            };
        }

        void Emit(bool bildir = false) { notify(Durum(bildir)); }

        /// <summary>GuardTick içinden çağrılır; ek zamanlayıcı veya işlemci yükü oluşturmaz.</summary>
        public void Tick()
        {
            if (busy || DateTime.UtcNow < next) return;
            if (Environment.GetEnvironmentVariable("PERVAZ_DATA") != null) { next = DateTime.MaxValue; return; }
            if (!Store.Get("general.autoUpdate", true)) { next = DateTime.UtcNow.AddMinutes(5); return; }
            KontrolEt(false);
        }

        public async void KontrolEt(bool manual)
        {
            if (busy) return;
            busy = true;
            state = "kontrol";
            error = "";
            progress = 0;
            Emit(false);
            try
            {
                var json = await FetchString(ApiUrl);
                var d = Json.Parse(json) as Dict;
                if (d == null) throw new Exception("Geçersiz yanıt.");
                var tag = Str(d, "tag_name");
                Version remote;
                if (!TryParseVersion(tag, out remote)) throw new Exception("Sürüm bilgisi okunamadı.");
                var assetUrl = FindAssetUrl(d);
                next = DateTime.UtcNow.AddHours(6);

                if (CompareVer(remote, current) > 0 && !string.IsNullOrEmpty(assetUrl))
                {
                    latest = remote.ToString(3);
                    notes = TrimNotes(Str(d, "body"));
                    downloadUrl = assetUrl;
                    state = "var";
                    Emit(manual);
                    if (!manual && Store.Get("general.autoUpdate", true))
                    {
                        busy = false;
                        IndirVeKur(inBackground());
                        return;
                    }
                }
                else
                {
                    latest = "";
                    notes = "";
                    downloadUrl = "";
                    state = "guncel";
                    Emit(manual);
                }
            }
            catch (Exception ex)
            {
                Log.Write("guncelleme kontrol: " + ex.Message);
                next = DateTime.UtcNow.AddMinutes(30);
                state = manual ? "hata" : "bosta";
                error = manual ? "Güncelleme denetlenemedi. İnternet bağlantını kontrol et." : "";
                Emit(manual);
            }
            finally { busy = false; }
        }

        public async void IndirVeKur(bool arka)
        {
            if (busy || string.IsNullOrEmpty(downloadUrl)) return;
            busy = true;
            state = "indiriliyor";
            error = "";
            progress = 0;
            Emit(true);
            try
            {
                Directory.CreateDirectory(TempDir);
                var file = Path.Combine(TempDir, "Pervaz-Kurulum-" + (latest == "" ? "yeni" : latest) + ".exe");
                if (File.Exists(file)) try { File.Delete(file); } catch { }

                await DownloadFile(downloadUrl, file);
                if (!File.Exists(file) || new FileInfo(file).Length < 100000) throw new Exception("İndirilen kurulum dosyası eksik.");

                state = "kuruluyor";
                progress = 100;
                Emit(true);

                var dir = Path.GetDirectoryName(Application.ExecutablePath);
                var args = "--sessiz --guncelle --klasor \"" + dir + "\"" + (arka ? " --arka" : "");
                Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = false, WorkingDirectory = TempDir });
            }
            catch (Exception ex)
            {
                Log.Write("guncelleme kurulum: " + ex.Message);
                state = "hata";
                error = "Güncelleme indirilemedi veya başlatılamadı: " + ex.Message;
                Emit(true);
                busy = false;
            }
        }

        async Task<string> FetchString(string url)
        {
            using (var c = new WebClient { Encoding = Encoding.UTF8 })
            {
                c.Headers.Add("User-Agent", "Pervaz/" + current.ToString(3));
                c.Headers.Add("Accept", "application/vnd.github+json");
                var t = c.DownloadStringTaskAsync(url);
                if (await Task.WhenAny(t, Task.Delay(15000)) != t)
                {
                    c.CancelAsync();
                    var ignore = t.ContinueWith(x => x.Exception, TaskContinuationOptions.OnlyOnFaulted);
                    throw new TimeoutException("zaman asimi");
                }
                return await t;
            }
        }

        async Task DownloadFile(string url, string target)
        {
            using (var c = new WebClient())
            {
                c.Headers.Add("User-Agent", "Pervaz/" + current.ToString(3));
                int last = -1;
                c.DownloadProgressChanged += (s, e) =>
                {
                    int p = e.ProgressPercentage;
                    if (p >= last + 5 || p == 100)
                    {
                        last = p;
                        progress = p;
                        Emit(false);
                    }
                };
                var t = c.DownloadFileTaskAsync(new Uri(url), target);
                if (await Task.WhenAny(t, Task.Delay(120000)) != t)
                {
                    c.CancelAsync();
                    var ignore = t.ContinueWith(x => x.Exception, TaskContinuationOptions.OnlyOnFaulted);
                    throw new TimeoutException("indirme zaman asimi");
                }
                await t;
            }
        }

        static string FindAssetUrl(Dict release)
        {
            object raw;
            if (!release.TryGetValue("assets", out raw) || !(raw is object[])) return "";
            var assets = ((object[])raw).OfType<Dict>().ToList();
            var picked = assets.FirstOrDefault(a => string.Equals(Str(a, "name"), "Pervaz-Kurulum.exe", StringComparison.OrdinalIgnoreCase))
                ?? assets.FirstOrDefault(a => Str(a, "name").EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
            if (picked == null) return "";
            var url = Str(picked, "browser_download_url");
            if (!url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://objects.githubusercontent.com/", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://release-assets.githubusercontent.com/", StringComparison.OrdinalIgnoreCase)) return "";
            return url;
        }

        static bool TryParseVersion(string tag, out Version v)
        {
            v = null;
            if (string.IsNullOrWhiteSpace(tag)) return false;
            var s = tag.Trim().TrimStart('v', 'V');
            int dash = s.IndexOf('-');
            if (dash > 0) s = s.Substring(0, dash);
            return Version.TryParse(s, out v);
        }

        static int CompareVer(Version a, Version b)
        {
            var na = new Version(a.Major, Math.Max(0, a.Minor), Math.Max(0, a.Build), Math.Max(0, a.Revision));
            var nb = new Version(b.Major, Math.Max(0, b.Minor), Math.Max(0, b.Build), Math.Max(0, b.Revision));
            return na.CompareTo(nb);
        }

        static string TrimNotes(string s)
        {
            s = (s ?? "").Trim();
            return s.Length > 400 ? s.Substring(0, 400) + "…" : s;
        }

        static string Str(Dict d, string k)
        {
            object v;
            return d.TryGetValue(k, out v) ? v as string ?? "" : "";
        }
    }
}
