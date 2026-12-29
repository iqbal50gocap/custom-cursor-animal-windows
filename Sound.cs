using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Media;
using System.Reflection;
using System.Text;

namespace CatCursorFree
{
    // Synthesised pet sounds: every sample is generated in memory at start, no audio files. Each species
    // maps its call/wake/idle onto its own set; click, scroll, shake, and sleep stay shared.
    internal static class SoundFx
    {
        public const int Click = 0;
        public const int RightClick = 1;
        public const int MiddleClick = 2;
        public const int Scroll = 3;
        public const int Shake = 4;
        public const int SleepIn = 5;
        public const int Wake = 6;
        public const int Purr = 7;
        public const int MeowLoud = 8;
        public const int MeowSoft = 9;
        public const int SleepBreath = 10;
        public const int BarkLoud = 11;
        public const int BarkSoft = 12;
        public const int DogWake = 13;
        public const int DogPant = 14;
        public const int ThumpLoud = 15;
        public const int ThumpSoft = 16;
        public const int SqueakLoud = 17;
        public const int SqueakSoft = 18;
        public const int RabbitWake = 19;
        public const int HamsterWake = 20;
        public const int HamsterIdle = 21;
        public const int BirdLoud = 22;
        public const int BirdSoft = 23;
        public const int FrogLoud = 24;
        public const int FrogSoft = 25;
        public const int DeepLoud = 26;
        public const int DeepSoft = 27;
        public const int WaterLoud = 28;
        public const int WaterSoft = 29;
        public const int WaterIdle = 30;
        private const int Count = 31;
        private const int Rate = 22050;

        // Three separate levels under one master volume.
        private const int Taps = 0, Voices = 1, Sleeping = 2;
        public static float Volume = 0.8f;
        private static readonly float[] _share = new float[] { 1f, 1f, 1f };
        private static bool _stale;

        private static readonly SoundPlayer[] _players = new SoundPlayer[Count];
        private static readonly DateTime[] _last = new DateTime[Count];
        private static bool _packLoaded;
        private static Dictionary<string, short[]> _pack;
        private static readonly Dictionary<string, SoundPlayer> _packPlayers = new Dictionary<string, SoundPlayer>(StringComparer.Ordinal);
        private static readonly Dictionary<string, DateTime> _lastByKey = new Dictionary<string, DateTime>(StringComparer.Ordinal);
        private static DateTime _voiceUntil;
        private static DateTime _busyUntil;
        private static readonly double[] _fallbackSec = new double[Count];

        // Test seams: a virtual clock, and a trace that replaces the actual playback.
        public static Func<DateTime> Clock = delegate { return DateTime.UtcNow; };
        public static Action<string, double> Trace;
        private static readonly int[] _throttleMs = new int[] {
            170, 200, 200, 55, 300, 1800, 250, 1500, 650, 350, 2400, 500, 320, 250, 1400,
            700, 380, 650, 350, 260, 260, 1400,
            520, 320, 580, 340, 620, 380,
            580, 360, 1500
        };

        public static bool HasPackLoaded
        {
            get
            {
                LoadPackOnce();
                return _pack != null && _pack.Count > 0;
            }
        }

        public static int LoadedPackCount
        {
            get
            {
                LoadPackOnce();
                return _pack == null ? 0 : _pack.Count;
            }
        }

        public static string VoiceKey(Palette pal)
        {
            if (pal == null || string.IsNullOrEmpty(pal.Key)) return "cat";
            string k = pal.Key;
            if (k == "black" || k == "orange" || k == "white" || k == "gray" || k == "cream" || k == "chocolate")
                return "cat";
            return k;
        }

        public static void Apply(Config cfg)
        {
            float[] next = new float[] { cfg.ClickVolume / 100f, cfg.VoiceVolume / 100f, cfg.SleepVolume / 100f };
            float master = cfg.SoundVolume / 100f;
            if (master != Volume) _stale = true;
            for (int i = 0; i < next.Length; i++) if (next[i] != _share[i]) _stale = true;
            Volume = master;
            next.CopyTo(_share, 0);
        }

        public static float Level(int channel) { return Volume * _share[channel]; }

        private static int ChannelOf(int kind)
        {
            return kind <= Scroll ? Taps : kind == SleepIn || kind == SleepBreath ? Sleeping : Voices;
        }

        // Every sample is baked at its own level, so a volume change drops them all.
        private static void DropStale()
        {
            if (!_stale) return;
            _stale = false;
            ClearPackPlayers();
            for (int i = 0; i < Count; i++)
            {
                if (_players[i] != null) { _players[i].Dispose(); _players[i] = null; }
            }
        }

        public static void PlayClick() { PlayPack("ui_click", "base", 170, Click, Taps); }
        public static void PlayRightClick() { PlayPack("ui_rclick", "base", 200, RightClick, Taps); }
        public static void PlayMiddleClick() { PlayPack("ui_mclick", "base", 200, MiddleClick, Taps); }
        public static void PlayScroll() { PlayPack("ui_scroll", "base", 55, Scroll, Taps); }
        public static void PlayShake() { PlayPack("ui_shake", "base", 300, Shake, Voices); }
        public static void PlaySleepIn() { PlayPack("ui_sleep_in", "base", 1800, SleepIn, Sleeping); }
        public static void PlaySleepIn(Palette pal)
        {
            if (pal != null && pal.IsAquatic) { PlayPack("ui_water_bubble", "soft", 1800, WaterSoft, Sleeping); return; }
            PlaySleepIn();
        }
        // Only cats purr in their sleep; everything else breathes to match its size.
        public static void PlaySleepBreath(Palette pal)
        {
            if (pal != null && pal.IsAquatic) { PlayPack("ui_water_bubble", "idle", 2400, WaterIdle, Sleeping); return; }
            string vk = VoiceKey(pal);
            string key = vk == "cat" ? "ui_sleep_breath" : IsBigBreather(vk) ? "ui_breath_big" : "ui_breath_small";
            PlayPack(key, "base", 2400, SleepBreath, Sleeping);
        }

        private static bool IsBigBreather(string key)
        {
            switch (key)
            {
                case "bear": case "panda": case "koala": case "lion": case "tiger": case "cow": case "pig":
                case "sheep": case "deer": case "giraffe": case "zebra": case "elephant": case "capybara":
                    return true;
                default:
                    return false;
            }
        }

        // Seconds until the single output channel has finished what it is playing (0 = free).
        public static double BusyFor
        {
            get { return Math.Max(0.0, (_busyUntil - Clock()).TotalSeconds); }
        }

        private static int WakeFallback(Palette pal)
        {
            if (pal == null) return Wake;
            switch (pal.SoundGroup)
            {
                case 1: return DogWake;
                case 2: return RabbitWake;
                case 3: return HamsterWake;
                case 4: return BirdSoft;
                case 5: return FrogSoft;
                case 6: return DeepSoft;
                case 7: return WaterSoft;
                default: return Wake;
            }
        }

        private static int PurrFallback(Palette pal)
        {
            if (pal == null) return Purr;
            switch (pal.SoundGroup)
            {
                case 1: return DogPant;
                case 3: return HamsterIdle;
                case 4: return BirdSoft;
                case 5: return FrogSoft;
                case 6: return Purr;
                case 7: return WaterIdle;
                default: return Purr;
            }
        }

        private static int CallFallback(bool loud, Palette pal)
        {
            if (pal == null) return loud ? MeowLoud : MeowSoft;
            switch (pal.SoundGroup)
            {
                case 1: return loud ? BarkLoud : BarkSoft;
                case 2: return loud ? ThumpLoud : ThumpSoft;
                case 3: return loud ? SqueakLoud : SqueakSoft;
                case 4: return loud ? BirdLoud : BirdSoft;
                case 5: return loud ? FrogLoud : FrogSoft;
                case 6: return loud ? DeepLoud : DeepSoft;
                case 7: return loud ? WaterLoud : WaterSoft;
                default: return loud ? MeowLoud : MeowSoft;
            }
        }

        private static bool IsDeepVoice(string key)
        {
            switch (key)
            {
                case "lion": case "tiger": case "bear": case "cow":
                case "giraffe": case "elephant": case "koala":
                case "whale": case "shark":
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsQuietIdlePredator(string key)
        {
            switch (key)
            {
                case "lion": case "tiger": case "eagle":
                case "garuda": case "elephant": case "bear":
                    return true;
                default:
                    return false;
            }
        }

        public static void PlayWake(Palette pal)
        {
            if (pal != null && (pal.Key == "arowana" || pal.Key == "jellyfish" || pal.Key == "axolotl"))
            {
                PlayPack("ui_water_bubble", "wake", 260, WaterSoft, Voices);
                return;
            }
            string vk = VoiceKey(pal);
            string variant = IsDeepVoice(vk) ? "wake_deep" : "wake";
            PlayPack(vk, variant, 260, WakeFallback(pal), Voices);
        }
        public static void PlayPurr(Palette pal)
        {
            string vk = VoiceKey(pal);
            if (vk == "cat") PlayPack("ui_purr", "base", 1500, Purr, Voices);
            else if (vk == "dog") PlayPack("dog_pant", "base", 1400, DogPant, Voices);
            else if (pal != null && pal.IsAquatic) PlayPack("ui_water_bubble", "idle", 1500, WaterIdle, Voices);
            else if (IsQuietIdlePredator(vk)) PlayPack(vk, "idle_quiet", 1500, PurrFallback(pal), Voices);
            else PlayPack(vk, "idle", 1500, PurrFallback(pal), Voices);
        }
        public static void PlayMeow(bool loud, Palette pal)
        {
            PlayPack(VoiceKey(pal), loud ? "base" : "soft", loud ? 580 : 340, CallFallback(loud, pal), Voices);
        }
        // Water animals splash where the others tap on wood.
        public static void PlayPat(string side, Palette pal)
        {
            if (pal != null && pal.IsAquatic)
            {
                if (Clock() >= _voiceUntil) PlayPack("ui_water_bubble", "wake", 200, WaterSoft, Taps);
                return;
            }
            if (side == "both") PlayMiddleClick();
            else if (side == "right") PlayRightClick();
            else PlayClick();
        }

        // Load embedded ElevenLabs SFX pack and pre-cache UI clips before the first hook or tick needs them.
        public static void Prewarm()
        {
            try
            {
                LoadPackOnce();
                if (_pack != null && _pack.Count > 0)
                {
                    if (Volume <= 0.001f) return;
                    DropStale();
                    string[] uiKeys = new string[] {
                        "ui_click", "ui_rclick", "ui_mclick", "ui_scroll",
                        "ui_shake", "ui_sleep_in", "ui_sleep_breath", "ui_breath_small", "ui_breath_big", "ui_purr"
                    };
                    int[] channels = new int[] { Taps, Taps, Taps, Taps, Voices, Sleeping, Sleeping, Sleeping, Sleeping, Voices };
                    for (int i = 0; i < uiKeys.Length; i++)
                    {
                        string k = uiKeys[i];
                        if (_pack.ContainsKey(k)) EnsurePackPlayer(k, "base", channels[i]);
                    }
                }
                else
                {
                    BuildAll();
                }
            }
            catch (InvalidOperationException) { }
            catch (IOException) { }
        }

        private static void LoadPackOnce()
        {
            if (_packLoaded) return;
            _packLoaded = true;
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream res = asm.GetManifestResourceStream("sfxpack.bin"))
                {
                    if (res == null) { _pack = null; return; }
                    using (GZipStream gz = new GZipStream(res, CompressionMode.Decompress))
                    using (BinaryReader br = new BinaryReader(gz, Encoding.UTF8))
                    {
                        byte[] magic = br.ReadBytes(4);
                        if (magic.Length != 4 || magic[0] != (byte)'S' || magic[1] != (byte)'F' || magic[2] != (byte)'X' || magic[3] != (byte)'P')
                        {
                            _pack = null;
                            return;
                        }
                        int version = br.ReadInt32();
                        int rate = br.ReadInt32();
                        int count = br.ReadInt32();
                        if (version != 1 || rate != Rate || count <= 0 || count > 256)
                        {
                            _pack = null;
                            return;
                        }
                        Dictionary<string, short[]> map = new Dictionary<string, short[]>(count, StringComparer.Ordinal);
                        for (int i = 0; i < count; i++)
                        {
                            short nameLen = br.ReadInt16();
                            if (nameLen <= 0 || nameLen > 128) { _pack = null; return; }
                            byte[] nameBytes = br.ReadBytes(nameLen);
                            string name = Encoding.UTF8.GetString(nameBytes);
                            int sampleCount = br.ReadInt32();
                            if (sampleCount <= 0 || sampleCount > Rate * 10) { _pack = null; return; }
                            byte[] hi = br.ReadBytes(sampleCount);
                            byte[] lo = br.ReadBytes(sampleCount);
                            if (hi.Length != sampleCount || lo.Length != sampleCount) { _pack = null; return; }
                            short[] samples = new short[sampleCount];
                            short prev = 0;
                            for (int j = 0; j < sampleCount; j++)
                            {
                                short d = (short)((hi[j] << 8) | lo[j]);
                                prev = unchecked((short)(prev + d));
                                samples[j] = prev;
                            }
                            map[name] = samples;
                        }
                        _pack = map;
                    }
                }
            }
            catch (IOException) { _pack = null; }
            catch (InvalidDataException) { _pack = null; }
        }

        private static void ClearPackPlayers()
        {
            foreach (KeyValuePair<string, SoundPlayer> kv in _packPlayers)
            {
                if (kv.Value != null) kv.Value.Dispose();
            }
            _packPlayers.Clear();
        }

        private static SoundPlayer EnsurePackPlayer(string key, string variant, int channel)
        {
            string cacheKey = key + ":" + variant + ":" + channel;
            SoundPlayer sp;
            if (_packPlayers.TryGetValue(cacheKey, out sp) && sp != null)
                return sp;
            byte[] wav = BuildPackWav(_pack[key], variant, Level(channel) * 0.92f);
            sp = new SoundPlayer(new MemoryStream(wav));
            sp.Load();
            _packPlayers[cacheKey] = sp;
            return sp;
        }

        private static bool IsTap(string key)
        {
            return key == "ui_click" || key == "ui_rclick" || key == "ui_mclick" || key == "ui_scroll";
        }

        private static void PlayPack(string key, string variant, int throttleMs, int fallbackKind, int channel)
        {
            if (Level(channel) <= 0.001f) return;
            LoadPackOnce();
            if (_pack == null || !_pack.ContainsKey(key))
            {
                Play(fallbackKind);
                return;
            }
            string cacheKey = key + ":" + variant;
            DateTime now = Clock();
            DateTime last;
            if (_lastByKey.TryGetValue(cacheKey, out last) && (now - last).TotalMilliseconds < throttleMs)
                return;
            _lastByKey[cacheKey] = now;
            // one output channel: a click or wheel tick waits out the animal that is still speaking
            if (IsTap(key) && now < _voiceUntil) return;
            try
            {
                DropStale();
                double seconds = _pack[key].Length / (double)Rate / ResampleOf(variant);
                Emit(cacheKey, seconds, EnsurePackPlayer(key, variant, channel));
                if (IsTap(key)) return;
                _busyUntil = now.AddSeconds(seconds);
                // breathing and bubbles give way to a click; everything else is heard out
                bool yields = key == "ui_sleep_breath" || key == "ui_water_bubble" || key.StartsWith("ui_breath_", StringComparison.Ordinal);
                _voiceUntil = yields ? now : _busyUntil;
            }
            catch (InvalidOperationException) { }
            catch (IOException) { }
        }

        private static void Emit(string name, double seconds, SoundPlayer player)
        {
            if (Trace != null) Trace(name, seconds);
            else player.Play();
        }

        private static double ResampleOf(string variant)
        {
            switch (variant)
            {
                case "soft": return 1.07;
                case "wake": return 1.14;
                case "wake_deep": return 1.02;
                default: return 1.0;
            }
        }

        private static byte[] BuildPackWav(short[] raw, string variant, float gain)
        {
            double resample = ResampleOf(variant);
            double fadeInSec = 0.0;
            double fadeOutSec = 0.0;
            double amp = 1.0;
            if (variant == "soft")
            {
                fadeOutSec = 0.040;
                amp = 0.68;
            }
            else if (variant == "wake")
            {
                fadeInSec = 0.010;
                fadeOutSec = 0.040;
                amp = 0.60;
            }
            else if (variant == "wake_deep")
            {
                fadeInSec = 0.015;
                fadeOutSec = 0.080;
                amp = 0.52;
            }
            else if (variant == "idle")
            {
                fadeInSec = 0.020;
                fadeOutSec = 0.080;
                amp = 0.44;
            }
            else if (variant == "idle_quiet")
            {
                fadeInSec = 0.040;
                fadeOutSec = 0.120;
                amp = 0.34;
            }

            int srcLen = raw.Length;
            int outLen = resample == 1.0 ? srcLen : Math.Max(1, (int)Math.Floor((srcLen - 1) / resample));
            int fadeIn = fadeInSec > 0.0 ? Math.Min(outLen / 2, (int)Math.Round(fadeInSec * Rate)) : 0;
            int fadeOut = fadeOutSec > 0.0 ? Math.Min(outLen / 2, (int)Math.Round(fadeOutSec * Rate)) : 0;
            double scale = gain * amp;

            using (MemoryStream ms = new MemoryStream(44 + outLen * 2))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                int dataLen = outLen * 2;
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataLen);
                bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(Rate);
                bw.Write(Rate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write(dataLen);

                for (int i = 0; i < outLen; i++)
                {
                    double sample;
                    if (resample == 1.0)
                    {
                        sample = raw[i] / 32767.0;
                    }
                    else
                    {
                        double pos = i * resample;
                        int idx = (int)pos;
                        if (idx >= srcLen - 1)
                        {
                            sample = raw[srcLen - 1] / 32767.0;
                        }
                        else
                        {
                            double frac = pos - idx;
                            double a = raw[idx] / 32767.0;
                            double b = raw[idx + 1] / 32767.0;
                            sample = a + (b - a) * frac;
                        }
                    }
                    if (fadeIn > 0 && i < fadeIn)
                        sample *= 0.5 * (1.0 - Math.Cos(Math.PI * i / fadeIn));
                    if (fadeOut > 0 && i >= outLen - fadeOut)
                    {
                        int rem = outLen - 1 - i;
                        sample *= 0.5 * (1.0 - Math.Cos(Math.PI * rem / fadeOut));
                    }
                    double v = sample * scale;
                    if (v > 0.98) v = 0.98;
                    if (v < -0.98) v = -0.98;
                    bw.Write((short)Math.Round(v * 32767.0));
                }
                bw.Flush();
                return ms.ToArray();
            }
        }

        private static void Play(int kind)
        {
            if (Level(ChannelOf(kind)) <= 0.001f) return;
            DateTime now = Clock();
            if ((now - _last[kind]).TotalMilliseconds < _throttleMs[kind]) return;
            _last[kind] = now;
            try
            {
                DropStale();
                if (_players[kind] == null) BuildAll();
                bool tap = kind <= Scroll;
                if (tap && now < _voiceUntil) return;
                Emit("synth:" + kind, _fallbackSec[kind], _players[kind]);
                if (tap) return;
                _busyUntil = now.AddSeconds(_fallbackSec[kind]);
                _voiceUntil = kind == SleepBreath || kind == WaterSoft || kind == WaterIdle ? now : _busyUntil;
            }
            catch (InvalidOperationException) { }
            catch (IOException) { }
        }

        private static void BuildAll()
        {
            for (int i = 0; i < Count; i++)
            {
                if (_players[i] != null) { _players[i].Dispose(); _players[i] = null; }
            }
            for (int i = 0; i < Count; i++)
            {
                byte[] wav = BuildWav(i, Level(ChannelOf(i)) * 0.9f);
                _fallbackSec[i] = (wav.Length - 44) / 2.0 / Rate;
                SoundPlayer sp = new SoundPlayer(new MemoryStream(wav));
                sp.Load();
                _players[i] = sp;
            }
        }

        private static byte[] BuildWav(int kind, float gain)
        {
            double[] s;
            switch (kind)
            {
                case Click: s = PawTap(0.058, 520.0, 1080.0, 1840.0, 0.34, 0.78, 1, 0.0, 0x51A3C2u); break;
                case RightClick: s = PawTap(0.064, 430.0, 890.0, 1520.0, 0.40, 0.74, 1, 0.0, 0x9B27E1u); break;
                case MiddleClick: s = PawTap(0.135, 500.0, 1020.0, 1740.0, 0.34, 0.70, 2, 0.054, 0x7F4A19u); break;
                case Scroll: s = Tick(); break;
                case Shake: s = Dizzy(); break;
                case SleepIn: s = SleepSettle(); break;
                case Wake: s = Chirp(); break;
                case MeowLoud: s = Meow(0.46, 540, 470, -170, 27, 18, 1.40, 0.36); break;
                case MeowSoft: s = Meow(0.30, 450, 250, -100, 21, 10, 0.75, 0.24); break;
                case SleepBreath: s = SleepBreathWave(); break;
                case BarkLoud: s = Bark(0.19, 210.0, 390.0, 620.0, 0.42, 0x33A17Fu); break;
                case BarkSoft: s = Bark(0.13, 300.0, 490.0, 820.0, 0.28, 0x71C42Bu); break;
                case DogWake: s = DogWakeWave(); break;
                case DogPant: s = DogPantWave(); break;
                case ThumpLoud: s = Thump(0.34, 128.0, 54.0, 0.62); break;
                case ThumpSoft: s = Thump(0.15, 150.0, 68.0, 0.36); break;
                case SqueakLoud: s = SqueakWave(2, 0.11, 0.05, 1700.0, 3000.0, 0.27, 0x3C6EF372u); break;
                case SqueakSoft: s = Squeak(0.12, 1750.0, 2450.0, 0.22, 0x1F83D9ABu); break;
                case RabbitWake: s = RabbitWakeWave(); break;
                case HamsterWake: s = SqueakWave(2, 0.065, 0.03, 1950.0, 2900.0, 0.18, 0x5BE0CD19u); break;
                case HamsterIdle: s = SqueakWave(3, 0.052, 0.032, 1350.0, 1750.0, 0.12, 0x6A09E667u); break;
                case BirdLoud: s = BirdCallWave(2, 0.11, 0.04, 1180.0, 1920.0, 0.30, 0x41B72C1u); break;
                case BirdSoft: s = BirdCallWave(1, 0.10, 0.0, 1020.0, 1520.0, 0.22, 0x82D14F3u); break;
                case FrogLoud: s = FrogCroakWave(2, 0.13, 0.06, 175.0, 270.0, 0.38, 0x91C8E2Au); break;
                case FrogSoft: s = FrogCroakWave(1, 0.12, 0.0, 155.0, 235.0, 0.26, 0x3A5B7D9u); break;
                case DeepLoud: s = DeepRumbleWave(0.32, 135.0, 92.0, 0.42, 0x77A41D2u); break;
                case DeepSoft: s = DeepRumbleWave(0.20, 155.0, 112.0, 0.28, 0x54C98B1u); break;
                case WaterLoud: s = WaterSplashWave(0.38, 0.34, 0x1E9A4B3u); break;
                case WaterSoft: s = WaterBubbleWave(2, 0.10, 0.05, 360.0, 760.0, 0.26, 0x61C2F4Du); break;
                case WaterIdle: s = WaterBubbleWave(3, 0.08, 0.06, 280.0, 580.0, 0.18, 0x8F2B971u); break;
                default: s = PurrSound(); break;
            }

            int n = s.Length;
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                int dataLen = n * 2;
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataLen);
                bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(Rate);
                bw.Write(Rate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write(dataLen);
                for (int i = 0; i < n; i++)
                {
                    double v = s[i] * gain;
                    if (v > 0.98) v = 0.98;
                    if (v < -0.98) v = -0.98;
                    bw.Write((short)(v * 32767.0));
                }
                bw.Flush();
                return ms.ToArray();
            }
        }

        // Pitch glides up to a hump and falls off: the basic "mew".
        private static double[] Meow(double dur, double baseHz, double hump, double drift, double vibHz, double vibDepth, double bright, double amp)
        {
            int n = (int)(Rate * dur);
            double[] o = new double[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double f = baseHz + hump * Math.Sin(Math.PI * Math.Pow(t, 0.85)) + drift * t;
                f += Math.Sin(t * Math.PI * 2.0 * vibHz) * vibDepth * Math.Sin(Math.PI * t);
                phase += 2.0 * Math.PI * f / Rate;
                double env = Math.Min(1.0, t / 0.10) * Math.Min(1.0, (1.0 - t) / 0.30);
                if (env < 0) env = 0;
                double v = Math.Sin(phase) + 0.42 * bright * Math.Sin(phase * 2.0)
                    + 0.20 * bright * Math.Sin(phase * 3.0) + 0.08 * bright * Math.Sin(phase * 4.0);
                o[i] = v * env * amp;
            }
            return o;
        }

        private static double SS(double a, double b, double x)
        {
            x = (x - a) / (b - a);
            if (x < 0) x = 0;
            if (x > 1) x = 1;
            return x * x * (3.0 - 2.0 * x);
        }

        // Minimal RBJ biquad filter for shaping wood resonance and soft breath noise without static hiss.
        private struct Biquad
        {
            private double _b0, _b1, _b2, _a1, _a2, _z1, _z2;

            public static Biquad BandPass(double hz, double q)
            {
                double w0 = 2.0 * Math.PI * hz / Rate;
                double sw = Math.Sin(w0), cw = Math.Cos(w0);
                double alpha = sw / (2.0 * q);
                double a0 = 1.0 + alpha;
                Biquad f = new Biquad();
                f._b0 = (sw * 0.5) / a0;
                f._b1 = 0.0;
                f._b2 = (-sw * 0.5) / a0;
                f._a1 = (-2.0 * cw) / a0;
                f._a2 = (1.0 - alpha) / a0;
                return f;
            }

            public static Biquad LowPass(double hz, double q)
            {
                double w0 = 2.0 * Math.PI * hz / Rate;
                double sw = Math.Sin(w0), cw = Math.Cos(w0);
                double alpha = sw / (2.0 * q);
                double a0 = 1.0 + alpha;
                Biquad f = new Biquad();
                f._b0 = ((1.0 - cw) * 0.5) / a0;
                f._b1 = (1.0 - cw) / a0;
                f._b2 = ((1.0 - cw) * 0.5) / a0;
                f._a1 = (-2.0 * cw) / a0;
                f._a2 = (1.0 - alpha) / a0;
                return f;
            }

            public double Step(double x)
            {
                double y = _b0 * x + _z1;
                _z1 = _b1 * x - _a1 * y + _z2;
                _z2 = _b2 * x - _a2 * y;
                return y;
            }
        }

        private static double NextNoise(ref uint seed)
        {
            seed = seed * 1664525u + 1013904223u;
            return ((seed >> 8) & 0xFFFF) / 32768.0 - 1.0;
        }

        // Cat paw tapping a wooden desk: a brief impact exciter driving three heavily-damped wood modes,
        // soft bandpassed pad contact (~280 Hz), and a micro claw tick. Fast damping removes both bass drum
        // boom and lingering xylophone/sine ring. taps = 2 layers both paws with the second slightly softer/higher.
        private static double[] PawTap(double dur, double f1, double f2, double f3, double padAmt, double amp, int taps, double gap, uint seed)
        {
            int n = (int)(Rate * dur);
            double[] o = new double[n];
            Biquad padBp = Biquad.BandPass(280.0, 1.2);
            double hpPrev = 0.0, hpState = 0.0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double noise = NextNoise(ref seed);
                double padN = padBp.Step(noise);
                hpState = 0.55 * (hpState + noise - hpPrev);
                hpPrev = noise;

                double s = 0.0;
                for (int k = 0; k < taps; k++)
                {
                    double tt = t - k * gap;
                    if (tt < 0.0) continue;
                    double tapGain = k == 0 ? 1.0 : 0.84;
                    double pitch = k == 0 ? 1.0 : 1.07;

                    double exc = (tt < 0.0012 ? Math.Sin(Math.PI * tt / 0.0012) : 0.0) * 0.45
                        + noise * Math.Exp(-tt * 900.0) * 0.55;
                    double w1 = Math.Sin(2.0 * Math.PI * f1 * pitch * tt) * Math.Exp(-tt * 230.0) * 0.55;
                    double w2 = Math.Sin(2.0 * Math.PI * f2 * pitch * tt) * Math.Exp(-tt * 340.0) * 0.38;
                    double w3 = Math.Sin(2.0 * Math.PI * f3 * pitch * tt) * Math.Exp(-tt * 520.0) * 0.18;
                    double wood = (w1 + w2 + w3) * (0.65 + 0.55 * Math.Abs(exc));
                    double pad = padN * Math.Exp(-tt * 220.0) * padAmt * 2.2;
                    double claw = hpState * Math.Exp(-tt * 1400.0) * 0.12;
                    s += (wood + pad + claw) * tapGain;
                }
                double fadeIn = Math.Min(1.0, t / 0.0004);
                double fadeOut = Math.Min(1.0, (n - i) / (Rate * 0.008));
                o[i] = s * fadeIn * fadeOut * amp;
            }
            return o;
        }

        private static double[] Tick()
        {
            int n = (int)(Rate * 0.05);
            double[] o = new double[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double f = 1500 - 800 * t;
                phase += 2.0 * Math.PI * f / Rate;
                double env = Math.Exp(-t * 7.0) * Math.Min(1.0, t / 0.06);
                o[i] = Math.Sin(phase) * env * 0.30;
            }
            return o;
        }

        private static double[] Dizzy()
        {
            int n = (int)(Rate * 0.55);
            double[] o = new double[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double f = 560 - 170 * t + 55 * Math.Sin(2.0 * Math.PI * 8.5 * t);
                f += Math.Sin(2.0 * Math.PI * 28.0 * t) * 14;
                phase += 2.0 * Math.PI * f / Rate;
                double env = Math.Min(1.0, t / 0.08) * Math.Min(1.0, (1.0 - t) / 0.35);
                if (env < 0) env = 0;
                double v = Math.Sin(phase) + 0.38 * Math.Sin(phase * 2.0) + 0.16 * Math.Sin(phase * 3.0);
                o[i] = v * env * 0.32;
            }
            return o;
        }

        // Settling down to sleep: a gentle low-passed trill-sigh drifting down into a soft warm nasal exhale.
        private static double[] SleepSettle()
        {
            int n = (int)(Rate * 0.85);
            double[] o = new double[n];
            uint seed = 0xA53C9E1u;
            Biquad trillLp = Biquad.LowPass(750.0, 0.707);
            Biquad exhaleBp = Biquad.BandPass(440.0, 1.8);
            double phase = 0.0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double noise = NextNoise(ref seed);
                double u = Math.Min(1.0, t / 0.40);
                double f = 330.0 - 105.0 * u + Math.Sin(2.0 * Math.PI * 24.0 * t) * 5.0 * (1.0 - 0.5 * u);
                phase += 2.0 * Math.PI * f / Rate;
                double trillRaw = Math.Sin(phase) + 0.22 * Math.Sin(phase * 2.0) + 0.06 * Math.Sin(phase * 3.0);
                double trillEnv = SS(0.0, 0.06, t) * (1.0 - SS(0.18, 0.40, t));
                double trill = trillLp.Step(trillRaw) * trillEnv * 0.16;

                double exhEnv = SS(0.24, 0.42, t) * (1.0 - SS(0.52, 0.80, t));
                double exhale = exhaleBp.Step(noise) * exhEnv * 0.18;

                double fadeIn = Math.Min(1.0, t / 0.03);
                double fadeOut = Math.Min(1.0, (n - i) / (Rate * 0.06));
                o[i] = (trill + exhale) * fadeIn * fadeOut;
            }
            return o;
        }

        // Sleeping loop: whisper-soft warm purr-breath cycle (~2.65 s). Smooth sinusoidal modulation and
        // bandpassed breath avoid the harsh buzz, static wind and DC offset of the older generator.
        private static double[] SleepBreathWave()
        {
            int n = (int)(Rate * 2.65);
            double[] o = new double[n];
            uint seed = 0x6D2B79F5u;
            Biquad inBp = Biquad.BandPass(480.0, 2.0);
            Biquad exBp = Biquad.BandPass(360.0, 2.0);
            double purrLp = 0.0;
            double lpAlpha = 1.0 - Math.Exp(-2.0 * Math.PI * 210.0 / Rate);
            double ph50 = 0.0, ph75 = 0.0, ph100 = 0.0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double noise = NextNoise(ref seed);
                double inhale = SS(0.08, 0.55, t) * (1.0 - SS(0.88, 1.22, t));
                double exhale = SS(1.30, 1.68, t) * (1.0 - SS(2.15, 2.58, t));

                ph50 += 2.0 * Math.PI * 50.0 / Rate;
                ph75 += 2.0 * Math.PI * 75.0 / Rate;
                ph100 += 2.0 * Math.PI * 100.0 / Rate;
                double throat = 0.55 * Math.Sin(ph50) + 0.30 * Math.Sin(ph75) + 0.15 * Math.Sin(ph100);
                purrLp += (throat - purrLp) * lpAlpha;
                double mod = 0.58 + 0.42 * Math.Sin(2.0 * Math.PI * 24.5 * t);
                double purr = purrLp * mod * (inhale * 0.85 + exhale * 0.65) * 0.15;

                double breath = inBp.Step(noise) * inhale * 0.055 + exBp.Step(noise) * exhale * 0.065;

                double fadeIn = Math.Min(1.0, t / 0.06);
                double fadeOut = Math.Min(1.0, (n - i) / (Rate * 0.08));
                o[i] = (purr + breath) * fadeIn * fadeOut;
            }
            return o;
        }

        // Short warm trilled "mrrp" for waking up.
        private static double[] Chirp()
        {
            int n = (int)(Rate * 0.18);
            double[] o = new double[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double f = 480 + 360 * Math.Sin(Math.PI * t) - 80 * t;
                f += Math.Sin(2.0 * Math.PI * 36.0 * t) * 26;
                phase += 2.0 * Math.PI * f / Rate;
                double env = Math.Min(1.0, t / 0.10) * Math.Min(1.0, (1.0 - t) / 0.25);
                if (env < 0) env = 0;
                double v = Math.Sin(phase) + 0.22 * Math.Sin(phase * 2.0);
                o[i] = v * env * 0.24;
            }
            return o;
        }

        // Warm sitting purr: smooth 25.5 Hz modulation over low-passed 52/78/104 Hz harmonics plus faint breath.
        private static double[] PurrSound()
        {
            int n = (int)(Rate * 0.90);
            double[] o = new double[n];
            uint seed = 0x1234567u;
            Biquad breathBp = Biquad.BandPass(480.0, 1.8);
            double purrLp = 0.0;
            double lpAlpha = 1.0 - Math.Exp(-2.0 * Math.PI * 240.0 / Rate);
            double ph52 = 0.0, ph78 = 0.0, ph104 = 0.0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double noise = NextNoise(ref seed);
                ph52 += 2.0 * Math.PI * 52.0 / Rate;
                ph78 += 2.0 * Math.PI * 78.0 / Rate;
                ph104 += 2.0 * Math.PI * 104.0 / Rate;
                double throat = 0.55 * Math.Sin(ph52) + 0.30 * Math.Sin(ph78) + 0.15 * Math.Sin(ph104);
                purrLp += (throat - purrLp) * lpAlpha;
                double mod = 0.56 + 0.44 * Math.Sin(2.0 * Math.PI * 25.5 * t);
                double env = SS(0.0, 0.16, t) * (1.0 - SS(0.62, 0.90, t));
                double breath = breathBp.Step(noise) * 0.05;
                o[i] = (purrLp * mod * 0.28 + breath * mod) * env;
            }
            return o;
        }

        // Cute puppy bark ("woof!" / "arf!"): pitch sweeps sharply up then down through warm throat harmonics
        // and a brief breath burst shaped by bandpass + lowpass filters so it stays woody, never buzzy.
        private static double[] Bark(double dur, double baseHz, double peakHz, double formantHz, double amp, uint seed)
        {
            int n = (int)(Rate * dur);
            double[] o = new double[n];
            Biquad bp = Biquad.BandPass(formantHz, 1.4);
            Biquad lp = Biquad.LowPass(1400.0, 0.707);
            double phase = 0.0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double u = t / dur;
                double f;
                if (u < 0.25) f = baseHz + (peakHz - baseHz) * SS(0.0, 0.25, u);
                else f = peakHz + (baseHz * 0.72 - peakHz) * SS(0.25, 0.95, u);
                phase += 2.0 * Math.PI * f / Rate;
                double harm = Math.Sin(phase) + 0.55 * Math.Sin(phase * 2.0)
                    + 0.30 * Math.Sin(phase * 3.0) + 0.14 * Math.Sin(phase * 4.0);
                double burst = NextNoise(ref seed) * Math.Exp(-t * 48.0) * 0.22;
                double raw = harm * 0.55 + burst;
                double shaped = 0.42 * bp.Step(raw) + 0.58 * lp.Step(raw);
                double env = Math.Min(1.0, t / 0.012) * (1.0 - SS(0.45, 0.98, u));
                double fadeOut = Math.Min(1.0, (n - i) / (Rate * 0.015));
                o[i] = shaped * env * fadeOut * amp;
            }
            return o;
        }

        // Cheerful short puppy yip on waking up.
        private static double[] DogWakeWave()
        {
            int n = (int)(Rate * 0.14);
            double[] o = new double[n];
            Biquad lp = Biquad.LowPass(1600.0, 0.707);
            double phase = 0.0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double u = t / 0.14;
                double f = u < 0.45 ? (360.0 + 260.0 * SS(0.0, 0.45, u)) : (620.0 - 200.0 * SS(0.45, 1.0, u));
                phase += 2.0 * Math.PI * f / Rate;
                double raw = Math.Sin(phase) + 0.35 * Math.Sin(phase * 2.0) + 0.12 * Math.Sin(phase * 3.0);
                double env = Math.Min(1.0, t / 0.015) * (1.0 - SS(0.55, 1.0, u));
                o[i] = lp.Step(raw) * env * 0.25;
            }
            return o;
        }

        // Two gentle happy puppy pants while sitting idle.
        private static double[] DogPantWave()
        {
            int n = (int)(Rate * 0.56);
            double[] o = new double[n];
            uint seed = 0x5A2E9C1u;
            Biquad bp = Biquad.BandPass(720.0, 1.7);
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double noise = NextNoise(ref seed);
                double p1 = SS(0.01, 0.06, t) * (1.0 - SS(0.11, 0.20, t));
                double p2 = SS(0.27, 0.32, t) * (1.0 - SS(0.37, 0.47, t));
                double fade = Math.Min(1.0, t / 0.01) * Math.Min(1.0, (n - i) / (Rate * 0.03));
                o[i] = bp.Step(noise) * (p1 + p2 * 0.85) * 0.32 * fade;
            }
            return o;
        }

        // Rabbit hind-foot thump: a deep low sine dropping from startHz to endHz under a short filtered
        // earth thud. The loud call adds a softer rebound slap ~85 ms later so it reads as a double stamp.
        private static double[] Thump(double dur, double startHz, double endHz, double amp)
        {
            int n = (int)(Rate * dur);
            double[] o = new double[n];
            uint seed = 0x2F6E2B1u;
            Biquad thudBp = Biquad.BandPass(170.0, 1.1);
            Biquad bodyLp = Biquad.LowPass(420.0, 0.707);
            bool loud = dur > 0.2;
            double phase = 0.0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double u = t / dur;
                double f = startHz + (endHz - startHz) * SS(0.0, 0.55, u);
                phase += 2.0 * Math.PI * f / Rate;
                double noise = NextNoise(ref seed);
                double body = Math.Sin(phase) * Math.Exp(-t * (loud ? 9.0 : 22.0));
                double thud = bodyLp.Step(noise);
                double knock = thudBp.Step(noise);
                double s = body * 0.85 + thud * Math.Exp(-t * (loud ? 30.0 : 55.0)) * 0.55
                    + knock * Math.Exp(-t * (loud ? 42.0 : 80.0)) * 0.35;
                if (loud && t > 0.085)
                {
                    double tr = t - 0.085;
                    s += Math.Sin(2.0 * Math.PI * 66.0 * tr) * Math.Exp(-tr * 24.0) * 0.40
                        + knock * Math.Exp(-tr * 55.0) * 0.25;
                }
                double fadeIn = Math.Min(1.0, t / 0.003);
                double fadeOut = Math.Min(1.0, (n - i) / (Rate * 0.02));
                o[i] = s * fadeIn * fadeOut * amp;
            }
            return o;
        }

        // Hamster squeak: a high thin chirp that glides up then settles slightly downward, with a faint
        // breath edge and a slow 34 Hz flutter for a throaty trill. Used for calls, wake chips and idle chirrs.
        private static double[] Squeak(double dur, double baseHz, double peakHz, double amp, uint seed)
        {
            int n = (int)(Rate * dur);
            double[] o = new double[n];
            Biquad breathBp = Biquad.BandPass(peakHz * 0.8, 1.5);
            double phase = 0.0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double u = t / dur;
                double f;
                if (u < 0.30) f = baseHz + (peakHz - baseHz) * SS(0.0, 0.30, u);
                else f = peakHz - (peakHz - baseHz * 0.86) * SS(0.30, 1.0, u);
                f += Math.Sin(2.0 * Math.PI * 34.0 * t) * 16.0 * (1.0 - 0.5 * u);
                phase += 2.0 * Math.PI * f / Rate;
                double v = Math.Sin(phase) + 0.30 * Math.Sin(phase * 2.0) + 0.12 * Math.Sin(phase * 3.0);
                double breath = breathBp.Step(NextNoise(ref seed)) * 0.26;
                double env = Math.Min(1.0, t / 0.004) * (1.0 - SS(0.35, 1.0, u));
                double fadeOut = Math.Min(1.0, (n - i) / (Rate * 0.006));
                o[i] = (v + breath) * env * fadeOut * amp;
            }
            return o;
        }

        // A row of squeaks separated by small gaps; each chip lifts slightly and gets a hair softer so it
        // sounds like an excited chattering animal rather than a machine beep.
        private static double[] SqueakWave(int chips, double chipDur, double gap, double baseHz, double peakHz, double amp, uint seed)
        {
            double total = chips * chipDur + (chips - 1) * gap;
            int n = (int)(Rate * total);
            double[] o = new double[n];
            for (int c = 0; c < chips; c++)
            {
                double[] one = Squeak(chipDur, baseHz * (1.0 + c * 0.04), peakHz * (1.0 - c * 0.02),
                    amp * (c == 0 ? 1.0 : 0.82), seed + (uint)c * 0x9E37u);
                int start = (int)(Rate * (c * (chipDur + gap)));
                for (int i = 0; i < one.Length && start + i < n; i++) o[start + i] += one[i];
            }
            return o;
        }

        // Rabbit waking up: two quick soft nose sniffs (bandpassed air puffs) instead of a vocal chirp.
        private static double[] RabbitWakeWave()
        {
            int n = (int)(Rate * 0.26);
            double[] o = new double[n];
            uint seed = 0x7B1D4A3u;
            Biquad bp = Biquad.BandPass(2100.0, 1.6);
            Biquad lp = Biquad.LowPass(3600.0, 0.707);
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double noise = NextNoise(ref seed);
                double s1 = SS(0.01, 0.03, t) * (1.0 - SS(0.06, 0.10, t));
                double s2 = SS(0.13, 0.15, t) * (1.0 - SS(0.18, 0.23, t));
                double f = bp.Step(noise) * 0.7 + lp.Step(noise) * 0.3;
                double fade = Math.Min(1.0, (n - i) / (Rate * 0.02));
                o[i] = f * (s1 + s2 * 0.9) * 0.42 * fade;
            }
            return o;
        }

        // Cheerful bird warble/chirp for penguin, duck, chicken, and owl.
        private static double[] BirdCallWave(int notes, double noteDur, double gap, double f0, double f1, double amp, uint seed)
        {
            double total = notes * noteDur + Math.Max(0, notes - 1) * gap;
            int n = (int)(Rate * total);
            double[] o = new double[n];
            Biquad lp = Biquad.LowPass(3200.0, 0.707);
            for (int c = 0; c < notes; c++)
            {
                int start = (int)(Rate * c * (noteDur + gap));
                int len = (int)(Rate * noteDur);
                double ph = 0.0;
                double lo = f0 * (c == 0 ? 1.0 : 1.08), hi = f1 * (c == 0 ? 1.0 : 1.05);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    double t = i / (double)Rate, u = t / noteDur;
                    double f = u < 0.45 ? (lo + (hi - lo) * SS(0.0, 0.45, u)) : (hi - (hi - lo * 0.92) * SS(0.45, 1.0, u));
                    f += Math.Sin(2.0 * Math.PI * 28.0 * t) * 24.0;
                    ph += 2.0 * Math.PI * f / Rate;
                    double raw = Math.Sin(ph) + 0.25 * Math.Sin(ph * 2.0) + NextNoise(ref seed) * 0.05;
                    double env = Math.Min(1.0, t / 0.008) * (1.0 - SS(0.55, 1.0, u));
                    o[start + i] += lp.Step(raw) * env * amp * (c == 0 ? 1.0 : 0.88);
                }
            }
            return o;
        }

        // Biquad-filtered woody double frog croak ("ribbit").
        private static double[] FrogCroakWave(int pulses, double pulseDur, double gap, double f0, double f1, double amp, uint seed)
        {
            double total = pulses * pulseDur + Math.Max(0, pulses - 1) * gap;
            int n = (int)(Rate * total);
            double[] o = new double[n];
            Biquad bp = Biquad.BandPass(520.0, 1.8);
            for (int c = 0; c < pulses; c++)
            {
                int start = (int)(Rate * c * (pulseDur + gap));
                int len = (int)(Rate * pulseDur);
                double ph = 0.0;
                double a = f0 * (c == 0 ? 1.0 : 1.18), b = f1 * (c == 0 ? 1.0 : 1.12);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    double t = i / (double)Rate, u = t / pulseDur;
                    double f = a + (b - a) * SS(0.0, 0.70, u);
                    ph += 2.0 * Math.PI * f / Rate;
                    double trill = 0.55 + 0.45 * Math.Sin(2.0 * Math.PI * 46.0 * t);
                    double raw = (Math.Sin(ph) + 0.5 * Math.Sin(ph * 2.0) + 0.25 * Math.Sin(ph * 3.0)) * trill + NextNoise(ref seed) * 0.14;
                    double env = Math.Min(1.0, t / 0.010) * (1.0 - SS(0.60, 1.0, u));
                    o[start + i] += bp.Step(raw) * env * amp;
                }
            }
            return o;
        }

        // Warm gentle low rumble for bear, panda, koala, sheep, cow, pig, giraffe, and elephant.
        private static double[] DeepRumbleWave(double dur, double f0, double f1, double amp, uint seed)
        {
            int n = (int)(Rate * dur);
            double[] o = new double[n];
            Biquad lp = Biquad.LowPass(580.0, 0.75);
            double ph = 0.0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate, u = t / dur;
                double f = f0 + (f1 - f0) * SS(0.10, 0.90, u) + Math.Sin(2.0 * Math.PI * 19.0 * t) * 5.0;
                ph += 2.0 * Math.PI * f / Rate;
                double raw = Math.Sin(ph) + 0.48 * Math.Sin(ph * 2.0) + 0.22 * Math.Sin(ph * 3.0) + NextNoise(ref seed) * 0.09;
                double env = SS(0.0, 0.14, u) * (1.0 - SS(0.58, 1.0, u));
                double fadeOut = Math.Min(1.0, (n - i) / (Rate * 0.02));
                o[i] = lp.Step(raw) * env * fadeOut * amp;
            }
            return o;
        }

        // Underwater splash swoosh + gentle bubble tail fallback for aquatic animals.
        private static double[] WaterSplashWave(double dur, double amp, uint seed)
        {
            int n = (int)(Rate * dur);
            double[] o = new double[n];
            Biquad bp = Biquad.BandPass(540.0, 1.3);
            double ph = 0.0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate, u = t / dur;
                double noise = bp.Step(NextNoise(ref seed));
                double env = Math.Min(1.0, t / 0.025) * (1.0 - SS(0.30, 1.0, u));
                double f = 260.0 + 520.0 * SS(0.15, 0.85, u);
                ph += 2.0 * Math.PI * f / Rate;
                double bloop = Math.Sin(ph) * SS(0.10, 0.28, u) * (1.0 - SS(0.50, 0.95, u)) * 0.35;
                o[i] = (noise * env * 0.72 + bloop) * amp;
            }
            return o;
        }

        // Rising sinusoidal water bubble bloops fallback for aquatic wake/idle/sleep.
        private static double[] WaterBubbleWave(int bubbles, double bDur, double gap, double f0, double f1, double amp, uint seed)
        {
            double total = bubbles * bDur + Math.Max(0, bubbles - 1) * gap;
            int n = (int)(Rate * total);
            double[] o = new double[n];
            for (int b = 0; b < bubbles; b++)
            {
                int start = (int)(Rate * b * (bDur + gap));
                int len = (int)(Rate * bDur);
                double ph = 0.0;
                double lo = f0 * (1.0 + b * 0.14);
                double hi = f1 * (1.0 + b * 0.10);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    double t = i / (double)Rate, u = t / bDur;
                    double f = lo + (hi - lo) * Math.Pow(u, 0.72);
                    ph += 2.0 * Math.PI * f / Rate;
                    double env = Math.Min(1.0, t / 0.006) * (1.0 - SS(0.45, 1.0, u));
                    o[start + i] += Math.Sin(ph) * env * amp * (b == 0 ? 1.0 : 0.82);
                }
            }
            return o;
        }
    }

    // Turns clip changes into sounds. Settling down is a strict sequence on one output channel: the call,
    // then the settling sigh, then the breathing, each waiting for the previous one to finish.
    internal sealed class PetVoice
    {
        private const float SitDelayMs = 350f, SleepDelayMs = 150f;
        private const float SighWindowMs = 900f;   // a sigh later than this no longer matches the pose
        private string _prevState = "", _prevClip = "";
        private float _clipAtMs;
        private bool _callDue, _sighDue, _breathDue;

        public void Step(string state, string clip, float nowMs, Palette pal, bool audible)
        {
            bool entered = clip != _prevClip;
            if (entered)
            {
                _clipAtMs = nowMs;
                _callDue = clip == "sit";
                _sighDue = clip == "lieDown";
                _breathDue = clip == "sleep";
            }
            if (audible)
            {
                if ((state == "spinFall" || state == "purr360") && state != _prevState) SoundFx.PlayShake();
                if (entered && _prevClip == "sleep") SoundFx.PlayWake(pal);
                Settle(state, clip, nowMs - _clipAtMs, pal);
            }
            _prevState = state; _prevClip = clip;
        }

        private void Settle(string state, string clip, float elapsed, Palette pal)
        {
            if (SoundFx.BusyFor > 0.0) return;
            if (_callDue && state == "sit" && elapsed > SitDelayMs) { SoundFx.PlayPurr(pal); _callDue = false; }
            else if (_sighDue)
            {
                if (elapsed < SighWindowMs) SoundFx.PlaySleepIn(pal);
                _sighDue = false;
            }
            else if (_breathDue && elapsed > SleepDelayMs) { SoundFx.PlaySleepBreath(pal); _breathDue = false; }
        }
    }
}
