using System;
using System.IO;

namespace Pervaz
{
    static class Paths
    {
        public static readonly string AppDir = AppDomain.CurrentDomain.BaseDirectory;
        public static readonly string Web = Path.Combine(AppDir, "web");
        public static readonly string Data = Environment.GetEnvironmentVariable("PERVAZ_DATA") ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Pervaz");
        public static readonly string Wallpapers = Path.Combine(Data, "duvar-kagitlari");
        public static readonly string Media = Path.Combine(Data, "medya");
        public static readonly string Settings = Path.Combine(Data, "ayarlar.json");
        public static readonly string WebCache = Environment.GetEnvironmentVariable("PERVAZ_DATA") != null ? Path.Combine(Data, "WebView") :
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Pervaz", "WebView");
    }

    static class Log
    {
        static readonly object gate = new object();
        public static void Write(string s)
        {
            try
            {
                lock (gate)
                {
                    var f = Path.Combine(Paths.Data, "pervaz.log");
                    Directory.CreateDirectory(Paths.Data);
                    if (File.Exists(f) && new FileInfo(f).Length > 512 * 1024) File.Delete(f);
                    File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + s + "\r\n");
                }
            }
            catch { }
        }
    }
}
