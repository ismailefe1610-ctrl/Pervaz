using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Pervaz
{
    using Dict = Dictionary<string, object>;

    static class Json
    {
        static JavaScriptSerializer S() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 64 }; }
        public static object Parse(string s) { return S().DeserializeObject(s); }
        public static string Write(object o) { return S().Serialize(o); }
    }

    /// <summary>Ayarlar ve kullanıcının duvar kağıtları. Diskteki tek doğru kaynak burası.</summary>
    static class Store
    {
        public static Dict Settings = new Dict();
        static readonly Regex SafeId = new Regex("^[a-z0-9-]{1,64}$");
        static readonly string[] MediaExt = { ".jpg", ".jpeg", ".png", ".webp", ".bmp", ".gif", ".mp4", ".webm", ".m4v", ".mov" };

        public static void Load()
        {
            Directory.CreateDirectory(Paths.Wallpapers); Directory.CreateDirectory(Paths.Media);
            foreach (var f in new[] { Paths.Settings, Paths.Settings + ".yedek" })
                try { if (File.Exists(f)) { Settings = (Dict)Json.Parse(File.ReadAllText(f)); return; } }
                catch (Exception ex) { Log.Write("ayar okunamadi " + f + ": " + ex.Message); }
        }

        public static void Save()
        {
            try
            {
                var tmp = Paths.Settings + ".yeni";
                File.WriteAllText(tmp, Json.Write(Settings), new UTF8Encoding(false));
                if (File.Exists(Paths.Settings)) File.Replace(tmp, Paths.Settings, Paths.Settings + ".yedek"); // yarım yazılmış dosya kalmasın
                else File.Move(tmp, Paths.Settings);
            }
            catch (Exception ex) { Log.Write("ayar yazilamadi: " + ex.Message); }
        }

        public static object Raw(string path) { return RawOf(Settings, path); }
        public static object RawOf(Dict root, string path)
        {
            object cur = root;
            foreach (var k in path.Split('.'))
            {
                var d = cur as Dict; object v;
                if (d == null || !d.TryGetValue(k, out v)) return null;
                cur = v;
            }
            return cur;
        }
        public static T Get<T>(string path, T def) { return GetOf(Settings, path, def); }
        public static T GetOf<T>(Dict root, string path, T def)
        {
            var v = RawOf(root, path); if (v == null) return def;
            try { return (T)Convert.ChangeType(v, typeof(T), System.Globalization.CultureInfo.InvariantCulture); } catch { return def; }
        }
        public static void Set(string path, object value) { SetOf(Settings, path, value); }
        public static void SetOf(Dict root, string path, object value)
        {
            var parts = path.Split('.'); var cur = root;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                object v; if (!cur.TryGetValue(parts[i], out v) || !(v is Dict)) cur[parts[i]] = v = new Dict();
                cur = (Dict)v;
            }
            cur[parts[parts.Length - 1]] = value;
        }

        // ---------------- Kullanıcı duvar kağıtları ----------------

        static string Folder(string id) { if (id == null || !SafeId.IsMatch(id)) throw new ArgumentException("gecersiz kimlik"); return Path.Combine(Paths.Wallpapers, id); }

        public static Dict Recipe(string id)
        {
            try { var f = Path.Combine(Folder(id), "tarif.json"); return File.Exists(f) ? (Dict)Json.Parse(File.ReadAllText(f)) : null; }
            catch (Exception ex) { Log.Write("tarif okunamadi " + id + ": " + ex.Message); return null; }
        }
        public static List<Dict> All()
        {
            return new DirectoryInfo(Paths.Wallpapers).GetDirectories().OrderByDescending(d => d.CreationTimeUtc)
                .Where(d => SafeId.IsMatch(d.Name)).Select(d => Recipe(d.Name)).Where(r => r != null).ToList();
        }

        public static string SaveWallpaper(Dict recipe, Dict files)
        {
            var id = recipe.ContainsKey("id") ? recipe["id"] as string : null;
            if (id == null || !SafeId.IsMatch(id) || !id.StartsWith("u-")) recipe["id"] = id = "u-" + Guid.NewGuid().ToString("N").Substring(0, 12);
            var dir = Folder(id); Directory.CreateDirectory(dir);
            if (files != null)
                foreach (var kv in files)
                {
                    if (kv.Key != "maske.png" && kv.Key != "kapak.jpg") continue;
                    var s = kv.Value as string; var target = Path.Combine(dir, kv.Key);
                    if (s == null) { if (File.Exists(target)) File.Delete(target); continue; }
                    File.WriteAllBytes(target, Convert.FromBase64String(s.Substring(s.IndexOf(',') + 1)));
                }
            File.WriteAllText(Path.Combine(dir, "tarif.json"), Json.Write(recipe), new UTF8Encoding(false));
            return id;
        }

        static string MediaOf(Dict r)
        {
            object b, s; if (r == null || !r.TryGetValue("base", out b) || !(b is Dict) || !((Dict)b).TryGetValue("src", out s)) return null;
            var src = s as string; if (src == null || !src.StartsWith("medya/")) return null;
            var name = src.Substring(6); return name == Path.GetFileName(name) ? name : null;
        }

        /// <summary>Sahneye eklenmiş resimlerin sözlükleri ("resim" nesnelerinin "o" bölümü).</summary>
        static IEnumerable<Dict> Stickers(Dict r)
        {
            object v; if (r == null || !r.TryGetValue("items", out v) || !(v is IEnumerable) || v is string) yield break;
            foreach (var x in (IEnumerable)v) { var it = x as Dict; object o, s; if (it != null && it.TryGetValue("o", out o) && o is Dict && ((Dict)o).TryGetValue("src", out s) && s is string) yield return (Dict)o; }
        }
        /// <summary>Slayt gösterisindeki diğer fotoğraflar.</summary>
        static List<object> Liste(Dict r) { object b, l; if (r == null || !r.TryGetValue("base", out b) || !(b is Dict) || !((Dict)b).TryGetValue("liste", out l) || !(l is IEnumerable) || l is string) return new List<object>(); return ((IEnumerable)l).Cast<object>().Take(60).ToList(); }
        static string SafeMedia(object src) { var s = src as string; if (s == null || !s.StartsWith("medya/")) return null; s = s.Substring(6); return s == Path.GetFileName(s) ? s : null; }
        static IEnumerable<string> AllMedia(Dict r) { return new[] { MediaOf(r) }.Concat(Liste(r).Select(SafeMedia)).Concat(Stickers(r).Select(o => SafeMedia(o["src"]))).Where(m => m != null).Distinct(); }
        static HashSet<string> UsedMedia() { var over = Raw("overrides") as Dict; return new HashSet<string>(All().Concat(over == null ? new Dict[0] : over.Values.OfType<Dict>()).SelectMany(AllMedia), StringComparer.OrdinalIgnoreCase); }

        public static void DeleteWallpaper(string id)
        {
            var media = AllMedia(Recipe(id)).ToList(); Directory.Delete(Folder(id), true); var used = UsedMedia();
            foreach (var m in media) if (!used.Contains(m)) TryDelete(Path.Combine(Paths.Media, m));
        }

        static void TryDelete(string f) { try { File.Delete(f); } catch (Exception ex) { Log.Write("silinemedi: " + ex.Message); } }

        /// <summary>Seçilen dosyayı uygulamanın klasörüne kopyalar; özgün dosya taşınsa da duvar kağıdı bozulmaz.</summary>
        public static string ImportMedia(string file)
        {
            var ext = Path.GetExtension(file).ToLowerInvariant();
            if (!MediaExt.Contains(ext)) throw new InvalidOperationException("Bu dosya türü desteklenmiyor: " + ext);
            var name = Guid.NewGuid().ToString("N") + ext;
            File.Copy(file, Path.Combine(Paths.Media, name));
            return "medya/" + name;
        }

        /// <summary>Kaydedilmemiş denemelerden kalan dosyaları temizler.</summary>
        public static void SweepMedia()
        {
            var used = UsedMedia();
            foreach (var f in Directory.GetFiles(Paths.Media))
                if (!used.Contains(Path.GetFileName(f)) && File.GetCreationTimeUtc(f) < DateTime.UtcNow.AddHours(-6)) TryDelete(f);
        }

        public static void Export(string id, string target)
        {
            var r = Recipe(id); if (r == null) throw new FileNotFoundException("Duvar kağıdı bulunamadı");
            if (File.Exists(target)) File.Delete(target);
            using (var z = ZipFile.Open(target, ZipArchiveMode.Create))
            {
                foreach (var f in Directory.GetFiles(Folder(id))) z.CreateEntryFromFile(f, Path.GetFileName(f));
                foreach (var m in AllMedia(r)) if (File.Exists(Path.Combine(Paths.Media, m))) z.CreateEntryFromFile(Path.Combine(Paths.Media, m), "medya/" + m, CompressionLevel.NoCompression);
            }
        }

        /// <summary>Başkasından gelen dosya güvenilmezdir: sadece bilinen adlar okunur, yollar yeniden üretilir.</summary>
        public static string Import(string file)
        {
            using (var z = ZipFile.OpenRead(file))
            {
                var e = z.GetEntry("tarif.json"); if (e == null || e.Length > 2000000) throw new InvalidDataException("Bu bir Pervaz dosyası değil.");
                Dict r; using (var sr = new StreamReader(e.Open(), Encoding.UTF8)) r = Json.Parse(sr.ReadToEnd()) as Dict;
                if (r == null) throw new InvalidDataException("Dosya bozuk.");
                var id = "u-" + Guid.NewGuid().ToString("N").Substring(0, 12); r["id"] = id;
                var media = MediaOf(r); var dir = Folder(id);
                object b; if (r.TryGetValue("base", out b) && b is Dict && ((Dict)b).ContainsKey("src"))
                {
                    var me = media == null ? null : z.GetEntry("medya/" + media); var ext = media == null ? "" : Path.GetExtension(media).ToLowerInvariant();
                    if (me == null || !MediaExt.Contains(ext) || me.Length > 2000000000L) throw new InvalidDataException("Dosyadaki görsel okunamadı.");
                    var name = Guid.NewGuid().ToString("N") + ext; me.ExtractToFile(Path.Combine(Paths.Media, name));
                    ((Dict)b)["src"] = "medya/" + name;
                }
                if (Liste(r).Count > 0)
                {
                    var yeni = new List<object>();
                    foreach (var s in Liste(r)) { var m = SafeMedia(s); var me = m == null ? null : z.GetEntry("medya/" + m); var ext = m == null ? "" : Path.GetExtension(m).ToLowerInvariant(); if (me == null || !MediaExt.Contains(ext) || me.Length > 100000000L) continue; var ad = Guid.NewGuid().ToString("N") + ext; me.ExtractToFile(Path.Combine(Paths.Media, ad)); yeni.Add("medya/" + ad); }
                    ((Dict)r["base"])["liste"] = yeni;
                }
                foreach (var o in Stickers(r).ToList())
                {
                    var m = SafeMedia(o["src"]); var me = m == null ? null : z.GetEntry("medya/" + m); var ext = m == null ? "" : Path.GetExtension(m).ToLowerInvariant();
                    if (me == null || !MediaExt.Contains(ext) || me.Length > 100000000L) { o["src"] = ""; continue; }
                    var name = Guid.NewGuid().ToString("N") + ext; me.ExtractToFile(Path.Combine(Paths.Media, name)); o["src"] = "medya/" + name;
                }
                Directory.CreateDirectory(dir);
                foreach (var n in new[] { "maske.png", "kapak.jpg" }) { var x = z.GetEntry(n); if (x != null && x.Length < 50000000) x.ExtractToFile(Path.Combine(dir, n)); }
                File.WriteAllText(Path.Combine(dir, "tarif.json"), Json.Write(r), new UTF8Encoding(false));
                return id;
            }
        }
    }
}
