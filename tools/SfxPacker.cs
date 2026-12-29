using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

namespace SfxPackerTool
{
    internal static class Program
    {
        private const int Rate = 22050;
        private const int MF_VERSION = 0x00020070;
        private const int MF_SOURCE_READER_FIRST_AUDIO_STREAM = unchecked((int)0xFFFFFFFD);
        private const int MF_SOURCE_READER_ALL_STREAMS = unchecked((int)0xFFFFFFFE);
        private const int MF_SOURCE_READERF_ENDOFSTREAM = 0x00000002;

        private static readonly Guid MF_MT_MAJOR_TYPE = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        private static readonly Guid MF_MT_SUBTYPE = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static readonly Guid MFMediaType_Audio = new Guid("73647561-0000-0010-8000-00aa00389b71");
        private static readonly Guid MFAudioFormat_PCM = new Guid("00000001-0000-0010-8000-00aa00389b71");
        private static readonly Guid MF_MT_AUDIO_NUM_CHANNELS = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        private static readonly Guid MF_MT_AUDIO_SAMPLES_PER_SECOND = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
        private static readonly Guid MF_MT_AUDIO_BITS_PER_SAMPLE = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");

        [DllImport("mfplat.dll", ExactSpelling = true)]
        private static extern int MFStartup(int version, int dwFlags);

        [DllImport("mfplat.dll", ExactSpelling = true)]
        private static extern int MFShutdown();

        [DllImport("mfplat.dll", ExactSpelling = true)]
        private static extern int MFCreateMediaType(out IMFMediaType ppMFType);

        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int MFCreateSourceReaderFromURL(string pwszURL, IntPtr pAttributes, out IMFSourceReader ppSourceReader);

        private static void CheckHr(int hr, string where)
        {
            if (hr < 0)
                throw new InvalidOperationException(where + " failed with HRESULT 0x" + hr.ToString("X8"));
        }

        private static int Main(string[] args)
        {
            try
            {
                if (args.Length == 3 && args[0] == "--decode-mp3")
                {
                    DecodeToPcm(args[1], args[2]);
                    return 0;
                }
                if (args.Length == 3 && args[0] == "--pack")
                {
                    return PackDir(args[1], args[2], false);
                }
                if (args.Length == 4 && args[0] == "--pack" && args[3] == "stereo")
                {
                    return PackDir(args[1], args[2], true);
                }
                Console.Error.WriteLine("Usage:");
                Console.Error.WriteLine("  SfxPacker.exe --decode-mp3 <in.mp3> <out.pcm>");
                Console.Error.WriteLine("  SfxPacker.exe --pack <rawDir> <outBin> [stereo]");
                return 2;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("ERROR: " + ex.Message);
                return 1;
            }
        }

        private static void DecodeToPcm(string inPath, string outPath)
        {
            string fullIn = Path.GetFullPath(inPath);
            string fullOut = Path.GetFullPath(outPath);
            string outDir = Path.GetDirectoryName(fullOut);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            CheckHr(MFStartup(MF_VERSION, 0), "MFStartup");
            IMFSourceReader reader = null;
            IMFMediaType outType = null;
            try
            {
                CheckHr(MFCreateSourceReaderFromURL(fullIn, IntPtr.Zero, out reader), "MFCreateSourceReaderFromURL");
                CheckHr(reader.SetStreamSelection(MF_SOURCE_READER_ALL_STREAMS, false), "SetStreamSelection(ALL=false)");
                CheckHr(reader.SetStreamSelection(MF_SOURCE_READER_FIRST_AUDIO_STREAM, true), "SetStreamSelection(AUDIO=true)");

                CheckHr(MFCreateMediaType(out outType), "MFCreateMediaType");
                Guid mtMajor = MF_MT_MAJOR_TYPE;
                Guid mtSub = MF_MT_SUBTYPE;
                Guid mtCh = MF_MT_AUDIO_NUM_CHANNELS;
                Guid mtSr = MF_MT_AUDIO_SAMPLES_PER_SECOND;
                Guid mtBps = MF_MT_AUDIO_BITS_PER_SAMPLE;
                Guid major = MFMediaType_Audio;
                Guid sub = MFAudioFormat_PCM;
                CheckHr(outType.SetGUID(ref mtMajor, ref major), "SetGUID(MAJOR)");
                CheckHr(outType.SetGUID(ref mtSub, ref sub), "SetGUID(SUBTYPE)");
                CheckHr(outType.SetUINT32(ref mtCh, 1), "SetUINT32(CH=1)");
                CheckHr(outType.SetUINT32(ref mtSr, Rate), "SetUINT32(SR=22050)");
                CheckHr(outType.SetUINT32(ref mtBps, 16), "SetUINT32(BPS=16)");
                CheckHr(reader.SetCurrentMediaType(MF_SOURCE_READER_FIRST_AUDIO_STREAM, IntPtr.Zero, outType), "SetCurrentMediaType");

                long totalBytes = 0;
                using (FileStream fs = new FileStream(fullOut, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    while (true)
                    {
                        int actualIndex;
                        int streamFlags;
                        long timestamp;
                        IMFSample sample;
                        CheckHr(reader.ReadSample(MF_SOURCE_READER_FIRST_AUDIO_STREAM, 0, out actualIndex, out streamFlags, out timestamp, out sample), "ReadSample");
                        if (sample != null)
                        {
                            IMFMediaBuffer buf = null;
                            try
                            {
                                CheckHr(sample.ConvertToContiguousBuffer(out buf), "ConvertToContiguousBuffer");
                                IntPtr ptr;
                                int maxLen;
                                int curLen;
                                CheckHr(buf.Lock(out ptr, out maxLen, out curLen), "Buffer.Lock");
                                try
                                {
                                    if (curLen > 0)
                                    {
                                        byte[] chunk = new byte[curLen];
                                        Marshal.Copy(ptr, chunk, 0, curLen);
                                        fs.Write(chunk, 0, curLen);
                                        totalBytes += curLen;
                                    }
                                }
                                finally
                                {
                                    buf.Unlock();
                                }
                            }
                            finally
                            {
                                if (buf != null) Marshal.ReleaseComObject(buf);
                                Marshal.ReleaseComObject(sample);
                            }
                        }
                        if ((streamFlags & MF_SOURCE_READERF_ENDOFSTREAM) != 0)
                            break;
                    }
                }
                if (totalBytes == 0)
                    throw new InvalidOperationException("Decoded 0 bytes from " + fullIn);
                Console.WriteLine("DECODED: " + Path.GetFileName(fullIn) + " -> " + Path.GetFileName(fullOut) + " bytes=" + totalBytes);
            }
            finally
            {
                if (outType != null) Marshal.ReleaseComObject(outType);
                if (reader != null) Marshal.ReleaseComObject(reader);
                MFShutdown();
            }
        }

        private static double GetMaxDuration(string key)
        {
            if (key == "ui_scroll") return 0.12;
            if (key == "ui_click" || key == "ui_rclick") return 0.35;
            if (key == "ui_mclick") return 0.45;
            if (key == "ui_sleep_in") return 0.90;
            if (IsBreath(key)) return 2.75;
            if (key == "ui_purr") return 1.20;
            if (key == "ui_water_bubble") return 1.15;
            if (key == "dog_pant") return 0.85;
            if (key == "ui_shake") return 0.85;
            return 1.25;
        }

        private static bool IsBreath(string key)
        {
            return key == "ui_sleep_breath" || key == "ui_breath_small" || key == "ui_breath_big";
        }

        // Taps and transients are levelled by peak; everything that sustains is levelled by loudness so no
        // animal is several times louder than another.
        private static double GetTargetPeak(string key)
        {
            if (key == "ui_click" || key == "ui_rclick" || key == "ui_mclick" || key == "ui_scroll") return 0.62;
            return 0.0;
        }

        private static double GetTargetLoudness(string key)
        {
            if (IsBreath(key)) return 0.075;
            if (key == "ui_purr" || key == "dog_pant" || key == "ui_water_bubble") return 0.11;
            if (key == "ui_sleep_in" || key == "ui_shake") return 0.15;
            return 0.23;
        }

        // RMS of the 20 ms windows that actually carry sound, so pauses do not count.
        private static double ActiveRms(double[] x)
        {
            const int window = Rate / 50;
            double[] energy = new double[(x.Length + window - 1) / window];
            double max = 0.0;
            for (int i = 0; i < x.Length; i++) energy[i / window] += x[i] * x[i] / window;
            for (int k = 0; k < energy.Length; k++) if (energy[k] > max) max = energy[k];
            double sum = 0.0;
            int count = 0;
            for (int k = 0; k < energy.Length; k++)
                if (energy[k] > max * 0.0144) { sum += energy[k]; count++; }
            return Math.Sqrt(sum / Math.Max(1, count));
        }

        // Laptop speakers reproduce almost nothing under 250 Hz. A clip that lives down there gets harmonics
        // of its low band added on top, which the ear reads as the same pitch.
        private static void AddSmallSpeakerHarmonics(string key, double[] x)
        {
            double lpA = 1.0 - Math.Exp(-2.0 * Math.PI * 250.0 / Rate);
            double[] low = new double[x.Length];
            double state = 0.0, lowEnergy = 0.0, total = 0.0, peak = 0.0;
            for (int i = 0; i < x.Length; i++)
            {
                state += (x[i] - state) * lpA;
                low[i] = state;
                lowEnergy += state * state;
                total += x[i] * x[i];
                if (Math.Abs(state) > peak) peak = Math.Abs(state);
            }
            if (peak <= 0.0 || lowEnergy < 0.5 * total) return;
            double hpA = Math.Exp(-2.0 * Math.PI * 180.0 / Rate);
            double prevIn = 0.0, out1 = 0.0, out2 = 0.0, prevMid = 0.0;
            for (int i = 0; i < x.Length; i++)
            {
                double u = low[i] / peak;
                double shaped = (Math.Tanh(4.0 * u) + 0.6 * Math.Abs(u)) * peak;
                out1 = hpA * (out1 + shaped - prevIn);
                prevIn = shaped;
                out2 = hpA * (out2 + out1 - prevMid);
                prevMid = out1;
                x[i] += 0.9 * out2;
            }
            // the sub-bass nobody can hear would only eat the headroom the harmonics need
            double cut = Math.Exp(-2.0 * Math.PI * 110.0 / Rate);
            double in1 = 0.0, y1 = 0.0;
            for (int i = 0; i < x.Length; i++)
            {
                y1 = cut * (y1 + x[i] - in1);
                in1 = x[i];
                x[i] = y1;
            }
            Console.WriteLine("HARMONICS: " + key + " low-band share=" + (lowEnergy / total).ToString("F2"));
        }

        private static double SoftLimit(double v)
        {
            const double knee = 0.70, ceiling = 0.95;
            double a = Math.Abs(v);
            if (a <= knee) return v;
            return Math.Sign(v) * (knee + (ceiling - knee) * Math.Tanh((a - knee) / (ceiling - knee)));
        }

        private static double GetFadeOutSeconds(string key)
        {
            if (IsBreath(key) || key == "ui_purr") return 0.120;
            if (key == "ui_water_bubble") return 0.100;
            return 0.035;
        }

        private static int PackDir(string rawDir, string outBin, bool stereo)
        {
            string fullRaw = Path.GetFullPath(rawDir);
            string fullOut = Path.GetFullPath(outBin);
            if (!Directory.Exists(fullRaw))
                throw new DirectoryNotFoundException("Raw directory not found: " + fullRaw);

            string[] files = Directory.GetFiles(fullRaw, "*.pcm");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            if (files.Length == 0)
                throw new InvalidOperationException("No .pcm files found in " + fullRaw);

            string outDir = Path.GetDirectoryName(fullOut);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            long rawPayloadBytes = 0;
            using (MemoryStream rawPack = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(rawPack, Encoding.UTF8))
            {
                bw.Write(Encoding.ASCII.GetBytes("SFXP"));
                bw.Write(1);
                bw.Write(Rate);
                bw.Write(files.Length);

                for (int f = 0; f < files.Length; f++)
                {
                    string key = Path.GetFileNameWithoutExtension(files[f]);
                    byte[] pcmBytes = File.ReadAllBytes(files[f]);
                    int totalSamples = stereo ? (pcmBytes.Length / 4) : (pcmBytes.Length / 2);
                    if (totalSamples < 64)
                    {
                        Console.Error.WriteLine("FAIL: " + key + " too short (" + totalSamples + " samples)");
                        return 1;
                    }

                    double[] samples = new double[totalSamples];
                    double sum = 0.0;
                    if (stereo)
                    {
                        for (int i = 0; i < totalSamples; i++)
                        {
                            short l = (short)(pcmBytes[i * 4] | (pcmBytes[i * 4 + 1] << 8));
                            short r = (short)(pcmBytes[i * 4 + 2] | (pcmBytes[i * 4 + 3] << 8));
                            double d = (l + r) * 0.5 / 32768.0;
                            samples[i] = d;
                            sum += d;
                        }
                    }
                    else
                    {
                        for (int i = 0; i < totalSamples; i++)
                        {
                            short s = (short)(pcmBytes[i * 2] | (pcmBytes[i * 2 + 1] << 8));
                            double d = s / 32768.0;
                            samples[i] = d;
                            sum += d;
                        }
                    }

                    double dc = sum / totalSamples;
                    double peak = 0.0;
                    for (int i = 0; i < totalSamples; i++)
                    {
                        double v = samples[i] - dc;
                        samples[i] = v;
                        double av = Math.Abs(v);
                        if (av > peak) peak = av;
                    }

                    if (peak < 0.015)
                    {
                        Console.Error.WriteLine("FAIL: " + key + " peak too low (" + peak.ToString("F4") + ")");
                        return 1;
                    }
                    if (peak < 0.08)
                    {
                        Console.WriteLine("WARN: " + key + " weak raw peak=" + peak.ToString("F4"));
                    }

                    double thresh = 0.014 * peak;
                    int first = 0;
                    while (first < totalSamples && Math.Abs(samples[first]) < thresh) first++;
                    int last = totalSamples - 1;
                    while (last > first && Math.Abs(samples[last]) < thresh) last--;

                    int leadPad = (int)(Rate * 0.012); // 264 samples
                    int tailPad = (int)(Rate * 0.035); // 772 samples
                    int start = Math.Max(0, first - leadPad);
                    int end = Math.Min(totalSamples - 1, last + tailPad);
                    int len = end - start + 1;

                    int maxSamples = (int)Math.Round(GetMaxDuration(key) * Rate);
                    if (len > maxSamples) len = maxSamples;
                    if (len < 64)
                    {
                        Console.Error.WriteLine("FAIL: " + key + " trimmed too short (" + len + " samples)");
                        return 1;
                    }

                    double[] trimmed = new double[len];
                    Array.Copy(samples, start, trimmed, 0, len);
                    AddSmallSpeakerHarmonics(key, trimmed);

                    int fadeIn = Math.Min(len / 2, (int)Math.Round(Rate * 0.008));
                    int fadeOut = Math.Min(len / 2, (int)Math.Round(Rate * GetFadeOutSeconds(key)));
                    for (int i = 0; i < fadeIn; i++)
                    {
                        double w = 0.5 * (1.0 - Math.Cos(Math.PI * i / Math.Max(1, fadeIn)));
                        trimmed[i] *= w;
                    }
                    for (int i = 0; i < fadeOut; i++)
                    {
                        double w = 0.5 * (1.0 - Math.Cos(Math.PI * i / Math.Max(1, fadeOut)));
                        trimmed[len - 1 - i] *= w;
                    }

                    double postPeak = 0.0;
                    for (int i = 0; i < len; i++)
                    {
                        double av = Math.Abs(trimmed[i]);
                        if (av > postPeak) postPeak = av;
                    }
                    if (postPeak < 0.001)
                    {
                        Console.Error.WriteLine("FAIL: " + key + " post-trim peak too low");
                        return 1;
                    }

                    double targetPeak = GetTargetPeak(key);
                    // the gain cap keeps the soft limiter from squashing a spiky clip flat
                    double scale = targetPeak > 0.0 ? targetPeak / postPeak
                        : Math.Min(GetTargetLoudness(key) / ActiveRms(trimmed), 2.2 / postPeak);
                    short[] q = new short[len];
                    double sumSq = 0.0;
                    double outPeak = 0.0;
                    double outSum = 0.0;
                    for (int i = 0; i < len; i++)
                    {
                        double v = SoftLimit(trimmed[i] * scale);
                        long qi = (long)Math.Round(v * 32767.0);
                        if (qi > 32767) qi = 32767;
                        if (qi < -32767) qi = -32767;
                        q[i] = (short)qi;
                        double qd = q[i] / 32767.0;
                        sumSq += qd * qd;
                        outSum += qd;
                        double aqd = Math.Abs(qd);
                        if (aqd > outPeak) outPeak = aqd;
                    }

                    byte[] nameBytes = Encoding.UTF8.GetBytes(key);
                    bw.Write((short)nameBytes.Length);
                    bw.Write(nameBytes);
                    bw.Write(len);

                    byte[] hi = new byte[len];
                    byte[] lo = new byte[len];
                    short prev = 0;
                    for (int i = 0; i < len; i++)
                    {
                        short d = unchecked((short)(q[i] - prev));
                        prev = q[i];
                        hi[i] = (byte)((d >> 8) & 0xFF);
                        lo[i] = (byte)(d & 0xFF);
                    }
                    bw.Write(hi);
                    bw.Write(lo);

                    double sec = len / (double)Rate;
                    double rms = Math.Sqrt(sumSq / len);
                    double outDc = outSum / len;
                    Console.WriteLine(string.Format("CLIP: {0,-16} sec={1:F3} rms={2:F3} peak={3:F3} dc={4:F5}", key, sec, rms, outPeak, outDc));
                }
                bw.Flush();
                byte[] rawBytes = rawPack.ToArray();
                rawPayloadBytes = rawBytes.Length;

                using (FileStream fs = new FileStream(fullOut, FileMode.Create, FileAccess.Write, FileShare.None))
                using (GZipStream gz = new GZipStream(fs, CompressionMode.Compress, true))
                {
                    gz.Write(rawBytes, 0, rawBytes.Length);
                }
            }

            long gzBytes = new FileInfo(fullOut).Length;
            Console.WriteLine(string.Format("PACKED: count={0} rawBytes={1} gzBytes={2}", files.Length, rawPayloadBytes, gzBytes));
            return 0;
        }
    }

    [ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMFAttributes
    {
        int GetItem(ref Guid guidKey, IntPtr pValue);
        int GetItemType(ref Guid guidKey, out int pType);
        int CompareItem(ref Guid guidKey, IntPtr Value, out bool pbResult);
        int Compare(IMFAttributes pTheirs, int MatchType, out bool pbResult);
        int GetUINT32(ref Guid guidKey, out uint punValue);
        int GetUINT64(ref Guid guidKey, out ulong punValue);
        int GetDouble(ref Guid guidKey, out double pfValue);
        int GetGUID(ref Guid guidKey, out Guid pguidValue);
        int GetStringLength(ref Guid guidKey, out uint pcchLength);
        int GetString(ref Guid guidKey, StringBuilder pwszValue, uint cchBufSize, out uint pcchLength);
        int GetAllocatedString(ref Guid guidKey, out IntPtr ppwszValue, out uint pcchLength);
        int GetBlobSize(ref Guid guidKey, out uint pcbBlobSize);
        int GetBlob(ref Guid guidKey, [Out] byte[] pBuf, uint cbBufSize, out uint pcbBlobSize);
        int GetAllocatedBlob(ref Guid guidKey, out IntPtr ppBuf, out uint pcbSize);
        int GetUnknown(ref Guid guidKey, ref Guid riid, out IntPtr ppv);
        int SetItem(ref Guid guidKey, IntPtr Value);
        int DeleteItem(ref Guid guidKey);
        int DeleteAllItems();
        int SetUINT32(ref Guid guidKey, uint unValue);
        int SetUINT64(ref Guid guidKey, ulong unValue);
        int SetDouble(ref Guid guidKey, double fValue);
        int SetGUID(ref Guid guidKey, ref Guid guidValue);
        int SetString(ref Guid guidKey, [MarshalAs(UnmanagedType.LPWStr)] string wszValue);
        int SetBlob(ref Guid guidKey, byte[] pBuf, uint cbBufSize);
        int SetUnknown(ref Guid guidKey, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
        int LockStore();
        int UnlockStore();
        int GetCount(out uint pcItems);
        int GetItemByIndex(uint unIndex, out Guid pguidKey, IntPtr pValue);
        int CopyAllItems(IMFAttributes pDest);
    }

    [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMFMediaType
    {
        // IMFAttributes (30 methods)
        int GetItem(ref Guid guidKey, IntPtr pValue);
        int GetItemType(ref Guid guidKey, out int pType);
        int CompareItem(ref Guid guidKey, IntPtr Value, out bool pbResult);
        int Compare(IMFAttributes pTheirs, int MatchType, out bool pbResult);
        int GetUINT32(ref Guid guidKey, out uint punValue);
        int GetUINT64(ref Guid guidKey, out ulong punValue);
        int GetDouble(ref Guid guidKey, out double pfValue);
        int GetGUID(ref Guid guidKey, out Guid pguidValue);
        int GetStringLength(ref Guid guidKey, out uint pcchLength);
        int GetString(ref Guid guidKey, StringBuilder pwszValue, uint cchBufSize, out uint pcchLength);
        int GetAllocatedString(ref Guid guidKey, out IntPtr ppwszValue, out uint pcchLength);
        int GetBlobSize(ref Guid guidKey, out uint pcbBlobSize);
        int GetBlob(ref Guid guidKey, [Out] byte[] pBuf, uint cbBufSize, out uint pcbBlobSize);
        int GetAllocatedBlob(ref Guid guidKey, out IntPtr ppBuf, out uint pcbSize);
        int GetUnknown(ref Guid guidKey, ref Guid riid, out IntPtr ppv);
        int SetItem(ref Guid guidKey, IntPtr Value);
        int DeleteItem(ref Guid guidKey);
        int DeleteAllItems();
        int SetUINT32(ref Guid guidKey, uint unValue);
        int SetUINT64(ref Guid guidKey, ulong unValue);
        int SetDouble(ref Guid guidKey, double fValue);
        int SetGUID(ref Guid guidKey, ref Guid guidValue);
        int SetString(ref Guid guidKey, [MarshalAs(UnmanagedType.LPWStr)] string wszValue);
        int SetBlob(ref Guid guidKey, byte[] pBuf, uint cbBufSize);
        int SetUnknown(ref Guid guidKey, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
        int LockStore();
        int UnlockStore();
        int GetCount(out uint pcItems);
        int GetItemByIndex(uint unIndex, out Guid pguidKey, IntPtr pValue);
        int CopyAllItems(IMFAttributes pDest);
        // IMFMediaType (5 methods)
        int GetMajorType(out Guid pguidMajorType);
        int IsCompressedFormat([MarshalAs(UnmanagedType.Bool)] out bool pfCompressed);
        int IsEqual(IMFMediaType pIMediaType, out uint pdwFlags);
        int GetRepresentation(Guid guidRepresentation, out IntPtr ppvRepresentation);
        int FreeRepresentation(Guid guidRepresentation, IntPtr pvRepresentation);
    }

    [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMFSample
    {
        // IMFAttributes (30 methods)
        int GetItem(ref Guid guidKey, IntPtr pValue);
        int GetItemType(ref Guid guidKey, out int pType);
        int CompareItem(ref Guid guidKey, IntPtr Value, out bool pbResult);
        int Compare(IMFAttributes pTheirs, int MatchType, out bool pbResult);
        int GetUINT32(ref Guid guidKey, out uint punValue);
        int GetUINT64(ref Guid guidKey, out ulong punValue);
        int GetDouble(ref Guid guidKey, out double pfValue);
        int GetGUID(ref Guid guidKey, out Guid pguidValue);
        int GetStringLength(ref Guid guidKey, out uint pcchLength);
        int GetString(ref Guid guidKey, StringBuilder pwszValue, uint cchBufSize, out uint pcchLength);
        int GetAllocatedString(ref Guid guidKey, out IntPtr ppwszValue, out uint pcchLength);
        int GetBlobSize(ref Guid guidKey, out uint pcbBlobSize);
        int GetBlob(ref Guid guidKey, [Out] byte[] pBuf, uint cbBufSize, out uint pcbBlobSize);
        int GetAllocatedBlob(ref Guid guidKey, out IntPtr ppBuf, out uint pcbSize);
        int GetUnknown(ref Guid guidKey, ref Guid riid, out IntPtr ppv);
        int SetItem(ref Guid guidKey, IntPtr Value);
        int DeleteItem(ref Guid guidKey);
        int DeleteAllItems();
        int SetUINT32(ref Guid guidKey, uint unValue);
        int SetUINT64(ref Guid guidKey, ulong unValue);
        int SetDouble(ref Guid guidKey, double fValue);
        int SetGUID(ref Guid guidKey, ref Guid guidValue);
        int SetString(ref Guid guidKey, [MarshalAs(UnmanagedType.LPWStr)] string wszValue);
        int SetBlob(ref Guid guidKey, byte[] pBuf, uint cbBufSize);
        int SetUnknown(ref Guid guidKey, [MarshalAs(UnmanagedType.IUnknown)] object pUnknown);
        int LockStore();
        int UnlockStore();
        int GetCount(out uint pcItems);
        int GetItemByIndex(uint unIndex, out Guid pguidKey, IntPtr pValue);
        int CopyAllItems(IMFAttributes pDest);
        // IMFSample
        int GetSampleFlags(out uint pdwSampleFlags);
        int SetSampleFlags(uint dwSampleFlags);
        int GetSampleTime(out long phnsSampleTime);
        int SetSampleTime(long hnsSampleTime);
        int GetSampleDuration(out long phnsSampleDuration);
        int SetSampleDuration(long hnsSampleDuration);
        int GetBufferCount(out uint pdwBufferCount);
        int GetBufferByIndex(uint dwIndex, out IMFMediaBuffer ppBuffer);
        int ConvertToContiguousBuffer(out IMFMediaBuffer ppBuffer);
        int AddBuffer(IMFMediaBuffer pBuffer);
        int RemoveBufferByIndex(uint dwIndex);
        int RemoveAllBuffers();
        int GetTotalLength(out uint pcbTotalLength);
        int CopyToBuffer(IMFMediaBuffer pBuffer);
    }

    [ComImport, Guid("045fa593-8799-42b8-bc8d-8968c6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMFMediaBuffer
    {
        int Lock(out IntPtr ppbBuffer, out int pcbMaxLength, out int pcbCurrentLength);
        int Unlock();
        int GetCurrentLength(out int pcbCurrentLength);
        int SetCurrentLength(int cbCurrentLength);
        int GetMaxLength(out int pcbMaxLength);
    }

    [ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMFSourceReader
    {
        int GetStreamSelection(int dwStreamIndex, [MarshalAs(UnmanagedType.Bool)] out bool pfSelected);
        int SetStreamSelection(int dwStreamIndex, [MarshalAs(UnmanagedType.Bool)] bool fSelected);
        int GetNativeMediaType(int dwStreamIndex, int dwMediaTypeIndex, out IMFMediaType ppMediaType);
        int GetCurrentMediaType(int dwStreamIndex, out IMFMediaType ppMediaType);
        int SetCurrentMediaType(int dwStreamIndex, IntPtr pdwReserved, IMFMediaType pMediaType);
        int SetCurrentPosition(ref Guid guidTimeFormat, IntPtr varPosition);
        int ReadSample(int dwStreamIndex, int dwControlFlags, out int pdwActualStreamIndex, out int pdwStreamFlags, out long pllTimestamp, out IMFSample ppSample);
        int Flush(int dwStreamIndex);
        int GetServiceForStream(int dwStreamIndex, ref Guid guidService, ref Guid riid, out IntPtr ppvObject);
        int GetPresentationAttribute(int dwStreamIndex, ref Guid guidAttribute, IntPtr pvarAttribute);
    }
}
