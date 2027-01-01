using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Pervaz
{
    using Dict = Dictionary<string, object>;

    /// <summary>Hava durumu. Kullanıcı bir şehir seçmediyse internete hiç çıkmaz. Kaynak: Open-Meteo.</summary>
    class Weather
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static string CacheFile { get { return Path.Combine(Paths.Data, "hava.json"); } }
        readonly Action<Dict> changed; DateTime next = DateTime.MinValue, taken; bool busy; string key = ""; Dict data;

        public Weather(Action<Dict> changed) { this.changed = changed; ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }
        /// <summary>Altı saatten eski bilgi gösterilmez.</summary>
        public Dict Data { get { return data != null && DateTime.UtcNow - taken < TimeSpan.FromHours(6) ? data : null; } }

        static string Key() { var c = Store.Raw("weather.city") as Dict; return c == null || !c.ContainsKey("lat") || !c.ContainsKey("lon") ? "" : Num(c["lat"]) + "," + Num(c["lon"]); }
        static string Num(object v) { return Math.Round(Convert.ToDouble(v, Inv), 2).ToString("0.00", Inv); } // yaklaşık konum yeter

        public void CityChanged()
        {
            string k; try { k = Key(); } catch (Exception ex) { Log.Write("hava sehri: " + ex.Message); k = ""; }
            if (k == key) return; key = k; data = null; next = DateTime.MinValue;
            if (k == "") { try { File.Delete(CacheFile); } catch { } }
            else try { var c = File.Exists(CacheFile) ? Json.Parse(File.ReadAllText(CacheFile)) as Dict : null; if (c != null && (string)c["key"] == k) { data = (Dict)c["data"]; taken = DateTime.Parse((string)c["at"], Inv, DateTimeStyles.RoundtripKind); next = taken.AddMinutes(30); } } catch (Exception ex) { Log.Write("hava onbellegi: " + ex.Message); }
            changed(Data);
        }

        public async void Tick()
        {
            if (busy || key == "" || DateTime.UtcNow < next) return;
            busy = true; var k = key; var p = k.Split(',');
            try
            {
                var d = (Dict)Json.Parse(await Fetch("https://api.open-meteo.com/v1/forecast?latitude=" + p[0] + "&longitude=" + p[1] + "&current=temperature_2m,apparent_temperature,relative_humidity_2m,weather_code,wind_speed_10m,is_day&hourly=temperature_2m,weather_code,is_day&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=5"));
                if (k != key) return;
                d["sehir"] = Store.Get("weather.city.ad", ""); data = d; taken = DateTime.UtcNow; next = taken.AddMinutes(30);
                File.WriteAllText(CacheFile, Json.Write(new { key = k, at = taken.ToString("o", Inv), data = d }), new UTF8Encoding(false)); changed(Data);
            }
            catch (Exception ex) { Log.Write("hava alinamadi: " + ex.Message); next = DateTime.UtcNow.AddMinutes(5); }
            finally { busy = false; }
        }

        public static async Task<object[]> Find(string q)
        {
            q = q.Trim(); if (q.Length < 2) return new object[0]; if (q.Length > 60) q = q.Substring(0, 60);
            var d = (Dict)Json.Parse(await Fetch("https://geocoding-api.open-meteo.com/v1/search?count=6&language=tr&format=json&name=" + Uri.EscapeDataString(q))); object r;
            if (!d.TryGetValue("results", out r) || !(r is object[])) return new object[0];
            return ((object[])r).OfType<Dict>().Select(x => (object)new { ad = S(x, "name"), yer = string.Join(", ", new[] { S(x, "admin1"), S(x, "country") }.Where(s => s != "")), lat = Math.Round(Convert.ToDouble(x["latitude"], Inv), 2), lon = Math.Round(Convert.ToDouble(x["longitude"], Inv), 2) }).ToArray();
        }
        static string S(Dict d, string k) { object v; return d.TryGetValue(k, out v) ? v as string ?? "" : ""; }

        static async Task<string> Fetch(string url)
        {
            using (var c = new WebClient { Encoding = Encoding.UTF8 })
            {
                var t = c.DownloadStringTaskAsync(url);
                if (await Task.WhenAny(t, Task.Delay(15000)) != t) { c.CancelAsync(); var ignore = t.ContinueWith(x => x.Exception, TaskContinuationOptions.OnlyOnFaulted); throw new TimeoutException("zaman asimi"); }
                return await t;
            }
        }
    }
}
