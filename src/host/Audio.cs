using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Pervaz
{
    /// <summary>Hoparlörden çıkan sesi dinleyip 32 frekans bandına çevirir. Ses kaydedilmez, hiçbir yere gönderilmez.</summary>
    class AudioSpectrum
    {
        const int N = 1024, Bands = 32;
        Thread thread; volatile bool run;
        readonly Action<float[]> onBands;
        public AudioSpectrum(Action<float[]> cb) { onBands = cb; }
        public bool Running { get { return run; } }

        public void Start() { if (run) return; run = true; thread = new Thread(Loop) { IsBackground = true, Name = "ses" }; thread.SetApartmentState(ApartmentState.MTA); thread.Start(); }
        public void Stop() { run = false; }

        void Loop()
        {
            while (run)
            {
                try { Capture(); } catch (Exception ex) { Log.Write("ses: " + ex.Message); }
                for (int i = 0; i < 20 && run; i++) Thread.Sleep(100); // aygıt değiştiyse yeniden bağlan
            }
        }

        void Capture()
        {
            var en = (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
            IMMDevice dev; en.GetDefaultAudioEndpoint(0, 1, out dev);
            var iid = typeof(IAudioClient).GUID; object o; dev.Activate(ref iid, 23, IntPtr.Zero, out o);
            var ac = (IAudioClient)o; IntPtr fmt; ac.GetMixFormat(out fmt);
            int channels = Marshal.ReadInt16(fmt, 2), rate = Marshal.ReadInt32(fmt, 4), bits = Marshal.ReadInt16(fmt, 14);
            if (bits != 32) { Marshal.FreeCoTaskMem(fmt); throw new NotSupportedException("beklenmeyen ses bicimi"); }
            ac.Initialize(0, 0x20000, 2000000, 0, fmt, IntPtr.Zero); Marshal.FreeCoTaskMem(fmt);
            iid = typeof(IAudioCaptureClient).GUID; ac.GetService(ref iid, out o); var cap = (IAudioCaptureClient)o;
            ac.Start();
            var ring = new float[N]; int pos = 0; var smooth = new float[Bands]; float[] buf = new float[0]; int silent = 0;
            try
            {
                while (run)
                {
                    Thread.Sleep(33);
                    int packet; bool any = false;
                    for (cap.GetNextPacketSize(out packet); packet > 0; cap.GetNextPacketSize(out packet))
                    {
                        IntPtr data; int frames, flags; long a, b; cap.GetBuffer(out data, out frames, out flags, out a, out b);
                        int len = frames * channels; if (buf.Length < len) buf = new float[len];
                        if ((flags & 2) == 0) { Marshal.Copy(data, buf, 0, len); any = true; } else Array.Clear(buf, 0, len);
                        for (int i = 0; i < frames; i++) { float s = 0; for (int c = 0; c < channels; c++) s += buf[i * channels + c]; ring[pos] = s / channels; pos = (pos + 1) % N; }
                        cap.ReleaseBuffer(frames);
                    }
                    if (any) { any = false; foreach (var v in ring) if (v > 1e-4f || v < -1e-4f) { any = true; break; } } // akış açık ama sessiz
                    if (!any) { silent++; Array.Clear(ring, 0, N); if (silent > 40) continue; } else silent = 0;
                    onBands(Analyse(ring, pos, rate, smooth));
                }
            }
            finally { ac.Stop(); Marshal.ReleaseComObject(cap); Marshal.ReleaseComObject(ac); Marshal.ReleaseComObject(dev); Marshal.ReleaseComObject(en); }
        }

        static readonly double[] reB = new double[N], imB = new double[N], pencere = Tablo(N, i => 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (N - 1))), cosB = Tablo(N / 2, i => Math.Cos(2 * Math.PI * i / N)), sinB = Tablo(N / 2, i => Math.Sin(2 * Math.PI * i / N));
        static double[] Tablo(int n, Func<int, double> f) { var t = new double[n]; for (int i = 0; i < n; i++) t[i] = f(i); return t; }

        static float[] Analyse(float[] ring, int pos, int rate, float[] smooth)
        {
            var re = reB; var im = imB; Array.Clear(im, 0, N);
            for (int i = 0; i < N; i++) re[i] = ring[(pos + i) % N] * pencere[i];
            for (int i = 1, j = 0; i < N; i++) { int bit = N >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit; if (i < j) { var t = re[i]; re[i] = re[j]; re[j] = t; } }
            for (int len = 2; len <= N; len <<= 1)
            {
                for (int i = 0; i < N; i += len) for (int k = 0; k < len / 2; k++)
                {
                    double c = cosB[k * (N / len)], s = -sinB[k * (N / len)]; int a = i + k, b = a + len / 2;
                    double xr = re[b] * c - im[b] * s, xi = re[b] * s + im[b] * c;
                    re[b] = re[a] - xr; im[b] = im[a] - xi; re[a] += xr; im[a] += xi;
                }
            }
            var outp = new float[Bands];
            for (int b = 0; b < Bands; b++)
            {
                double f0 = 40 * Math.Pow(350, b / (double)Bands), f1 = 40 * Math.Pow(350, (b + 1) / (double)Bands);
                int k0 = Math.Max(1, (int)(f0 * N / rate)), k1 = Math.Min(N / 2 - 1, Math.Max(k0, (int)(f1 * N / rate))); double m = 0;
                for (int k = k0; k <= k1; k++) m = Math.Max(m, Math.Sqrt(re[k] * re[k] + im[k] * im[k]));
                double db = 20 * Math.Log10(m / (N / 4.0) + 1e-9) + b * 0.45; // tizler doğal olarak zayıf, hafif yükselt
                float v = (float)Math.Max(0, Math.Min(1, (db + 62) / 56));
                smooth[b] = v > smooth[b] ? smooth[b] + (v - smooth[b]) * 0.65f : smooth[b] + (v - smooth[b]) * 0.22f;
                outp[b] = (float)Math.Round(smooth[b], 3);
            }
            return outp;
        }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator { void EnumAudioEndpoints(int a, int b, out IntPtr c); void GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice { void Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
        [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioClient
        {
            void Initialize(int mode, int flags, long dur, long period, IntPtr fmt, IntPtr session);
            void GetBufferSize(out int n); void GetStreamLatency(out long l); void GetCurrentPadding(out int n);
            [PreserveSig] int IsFormatSupported(int m, IntPtr f, out IntPtr c); void GetMixFormat(out IntPtr f); void GetDevicePeriod(out long a, out long b);
            void Start(); void Stop(); void Reset(); void SetEventHandle(IntPtr h); void GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        }
        [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioCaptureClient
        {
            void GetBuffer(out IntPtr data, out int frames, out int flags, out long pos, out long qpc);
            void ReleaseBuffer(int frames); void GetNextPacketSize(out int n);
        }
    }
}
