using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using static Pervaz.Native;

namespace Pervaz
{
    /// <summary>Ses düzeyi (genel ve uygulama başına), işlemci, bellek, ağ ve pil bilgisi.</summary>
    static partial class Sistem
    {
        // ---------------- Ses ----------------
        static object volObj; static DateTime volAt; static readonly object gate = new object();

        static IMMDeviceEnumerator Numaralayici() { return (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))); }
        static T Activate<T>(int akis = 0) where T : class
        {
            var en = Numaralayici(); IMMDevice dev = null;
            try { en.GetDefaultAudioEndpoint(akis, 1, out dev); var iid = typeof(T).GUID; object o; dev.Activate(ref iid, 23, IntPtr.Zero, out o); return (T)o; }
            finally { if (dev != null) Marshal.ReleaseComObject(dev); Marshal.ReleaseComObject(en); }
        }
        static IAudioEndpointVolume Vol() { if (volObj == null || DateTime.UtcNow - volAt > TimeSpan.FromSeconds(8)) { if (volObj != null) Marshal.ReleaseComObject(volObj); volObj = null; volObj = Activate<IAudioEndpointVolume>(); volAt = DateTime.UtcNow; } return (IAudioEndpointVolume)volObj; } // varsayılan aygıt değişmiş olabilir

        /// <summary>0..1; ses aygıtı yoksa -1.</summary>
        public static float Volume { get { lock (gate) try { float v; Vol().GetMasterVolumeLevelScalar(out v); return v; } catch { volObj = null; return -1; } } set { lock (gate) try { var g = Guid.Empty; Vol().SetMasterVolumeLevelScalar(Math.Max(0, Math.Min(1, value)), ref g); if (value > 0) Vol().SetMute(false, ref g); } catch { volObj = null; } } }
        public static bool Muted { get { lock (gate) try { bool m; Vol().GetMute(out m); return m; } catch { volObj = null; return false; } } set { lock (gate) try { var g = Guid.Empty; Vol().SetMute(value, ref g); } catch { volObj = null; } } }

        /// <summary>Yalnızca verilen süreçlerin sesini değiştirir. Yeni düzeyi, ses çıkaran oturum yoksa -1 döndürür.</summary>
        public static float NudgeApp(ICollection<uint> pids, float delta)
        {
            float result = -1;
            try
            {
                var m = Activate<IAudioSessionManager2>(); IAudioSessionEnumerator e; m.GetSessionEnumerator(out e); int n; e.GetCount(out n);
                for (int i = 0; i < n; i++)
                {
                    IAudioSessionControl2 c; e.GetSession(i, out c); uint pid; c.GetProcessId(out pid);
                    if (pids.Contains(pid)) { var v = (ISimpleAudioVolume)c; float x; v.GetMasterVolume(out x); if (result < 0) result = Math.Max(0, Math.Min(1, x + delta)); var g = Guid.Empty; v.SetMasterVolume(result, ref g); }
                    Marshal.ReleaseComObject(c);
                }
                Marshal.ReleaseComObject(e); Marshal.ReleaseComObject(m);
            }
            catch (Exception ex) { Log.Write("uygulama sesi: " + ex.Message); }
            return result;
        }

        // ---------------- İşlemci, bellek, pil, ağ ----------------
        static long idle0, total0; static double cpu;
        public static double Cpu()
        {
            long i, k, u; if (!GetSystemTimes(out i, out k, out u)) return cpu; long t = k + u, dt = t - total0, di = i - idle0; if (total0 != 0 && dt < 6000000L * Environment.ProcessorCount) return cpu; // 0,6 sn'den kısa aralık yanıltır
            if (total0 != 0 && dt > 0) cpu = Math.Max(0, Math.Min(1, 1 - di / (double)dt)); if (dt > 0) { total0 = t; idle0 = i; } return cpu;
        }
        public static double Ram(out double usedGb, out double totalGb)
        {
            var m = new MEMORYSTATUSEX { dwLength = 64 }; GlobalMemoryStatusEx(ref m); totalGb = m.ullTotalPhys / 1073741824.0; usedGb = totalGb - m.ullAvailPhys / 1073741824.0; return m.dwMemoryLoad / 100.0;
        }
        static double diskVal; static DateTime diskAt;
        public static double Disk()
        {
            if (DateTime.UtcNow - diskAt < TimeSpan.FromSeconds(30)) return diskVal;
            diskAt = DateTime.UtcNow;
            try { var d = new System.IO.DriveInfo(Environment.GetFolderPath(Environment.SpecialFolder.Windows).Substring(0, 1)); diskVal = 1 - d.AvailableFreeSpace / (double)d.TotalSize; } catch { }
            return diskVal;
        }
        /// <summary>Pil yüzdesi; pil yoksa -1.</summary>
        public static int Battery(out bool plugged) { SYSTEM_POWER_STATUS s; GetSystemPowerStatus(out s); plugged = s.ACLineStatus == 1; return (s.BatteryFlag & 128) != 0 || s.BatteryLifePercent > 100 ? -1 : s.BatteryLifePercent; }

        static string net = "yok"; static DateTime netAt;
        /// <summary>"wifi", "kablo" ya da "yok".</summary>
        public static string Net()
        {
            if (DateTime.UtcNow - netAt < TimeSpan.FromSeconds(6)) return net; netAt = DateTime.UtcNow;
            try { var up = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel && n.GetIPProperties().GatewayAddresses.Count > 0).ToList(); net = up.Count == 0 ? "yok" : up.Any(n => n.NetworkInterfaceType != NetworkInterfaceType.Wireless80211) ? "kablo" : "wifi"; } catch { }
            return net;
        }

        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX m);
        [StructLayout(LayoutKind.Sequential)] struct MEMORYSTATUSEX { public uint dwLength, dwMemoryLoad; public ulong ullTotalPhys, ullAvailPhys, a, b, c, d, e; }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator { void EnumAudioEndpoints(int a, int b, out IMMDeviceCollection c); void GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice { void Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); void OpenPropertyStore(int a, out IDepo p); void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioEndpointVolume
        {
            void RegisterControlChangeNotify(IntPtr p); void UnregisterControlChangeNotify(IntPtr p); void GetChannelCount(out int n);
            void SetMasterVolumeLevel(float db, ref Guid g); void SetMasterVolumeLevelScalar(float v, ref Guid g); void GetMasterVolumeLevel(out float db); void GetMasterVolumeLevelScalar(out float v);
            void SetChannelVolumeLevel(int c, float v, ref Guid g); void SetChannelVolumeLevelScalar(int c, float v, ref Guid g); void GetChannelVolumeLevel(int c, out float v); void GetChannelVolumeLevelScalar(int c, out float v);
            void SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); void GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
        }
        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionManager2 { void GetAudioSessionControl(IntPtr a, int b, out IntPtr c); void GetSimpleAudioVolume(IntPtr a, int b, out IntPtr c); void GetSessionEnumerator(out IAudioSessionEnumerator e); }
        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionEnumerator { void GetCount(out int n); void GetSession(int i, out IAudioSessionControl2 c); }
        [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionControl2
        {
            void GetState(out int s); void GetDisplayName(out IntPtr s); void SetDisplayName(IntPtr s, ref Guid g); void GetIconPath(out IntPtr s); void SetIconPath(IntPtr s, ref Guid g); void GetGroupingParam(out Guid g); void SetGroupingParam(ref Guid a, ref Guid b); void RegisterAudioSessionNotification(IntPtr p); void UnregisterAudioSessionNotification(IntPtr p);
            void GetSessionIdentifier(out IntPtr s); void GetSessionInstanceIdentifier(out IntPtr s); [PreserveSig] int GetProcessId(out uint pid); [PreserveSig] int IsSystemSoundsSession();
        }
        [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ISimpleAudioVolume { void SetMasterVolume(float v, ref Guid g); void GetMasterVolume(out float v); void SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); void GetMute([MarshalAs(UnmanagedType.Bool)] out bool m); }
    }
}
