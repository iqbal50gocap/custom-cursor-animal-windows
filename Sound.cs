using System;
using System.IO;
using System.Media;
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
        private const int Count = 28;
        private const int Rate = 22050;

        public static float Volume = 0.8f;

        private static readonly SoundPlayer[] _players = new SoundPlayer[Count];
        private static readonly DateTime[] _last = new DateTime[Count];
        private static readonly int[] _throttleMs = new int[] {
            170, 200, 200, 55, 300, 1800, 250, 1500, 650, 350, 2400, 500, 320, 250, 1400,
            700, 380, 650, 350, 260, 260, 1400,
            520, 320, 580, 340, 620, 380
        };
        private static float _builtVolume = -1f;

        public static void SetVolume(int percent)
        {
            if (percent < 0) percent = 0;
            if (percent > 100) percent = 100;
            Volume = percent / 100f;
        }

        public static void PlayClick() { Play(Click); }
        public static void PlayRightClick() { Play(RightClick); }
        public static void PlayMiddleClick() { Play(MiddleClick); }
        public static void PlayScroll() { Play(Scroll); }
        public static void PlayShake() { Play(Shake); }
        public static void PlaySleepIn() { Play(SleepIn); }
        public static void PlaySleepBreath() { Play(SleepBreath); }
        public static void PlayWake(Palette pal)
        {
            if (pal == null) { Play(Wake); return; }
            switch (pal.SoundGroup)
            {
                case 1: Play(DogWake); break;
                case 2: Play(RabbitWake); break;
                case 3: Play(HamsterWake); break;
                case 4: Play(BirdSoft); break;
                case 5: Play(FrogSoft); break;
                case 6: Play(DeepSoft); break;
                default: Play(Wake); break;
            }
        }
        public static void PlayWake(int species)
        {
            if (species == Species.Dog) Play(DogWake);
            else if (species == Species.Rabbit) Play(RabbitWake);
            else if (species == Species.Hamster) Play(HamsterWake);
            else if (species == Species.Bird) Play(BirdSoft);
            else if (species == Species.Frog) Play(FrogSoft);
            else if (species == Species.Bear || species == Species.Giraffe) Play(DeepSoft);
            else Play(Wake);
        }
        public static void PlayPurr(Palette pal)
        {
            if (pal == null) { Play(Purr); return; }
            switch (pal.SoundGroup)
            {
                case 1: Play(DogPant); break;
                case 3: Play(HamsterIdle); break;
                case 4: Play(BirdSoft); break;
                case 5: Play(FrogSoft); break;
                case 6: Play(Purr); break;
                default: Play(Purr); break;
            }
        }
        public static void PlayPurr(int species)
        {
            if (species == Species.Dog) Play(DogPant);
            else if (species == Species.Hamster) Play(HamsterIdle);
            else if (species == Species.Bird) Play(BirdSoft);
            else Play(Purr);
        }
        public static void PlayMeow(bool loud, Palette pal)
        {
            if (pal == null) { Play(loud ? MeowLoud : MeowSoft); return; }
            switch (pal.SoundGroup)
            {
                case 1: Play(loud ? BarkLoud : BarkSoft); break;
                case 2: Play(loud ? ThumpLoud : ThumpSoft); break;
                case 3: Play(loud ? SqueakLoud : SqueakSoft); break;
                case 4: Play(loud ? BirdLoud : BirdSoft); break;
                case 5: Play(loud ? FrogLoud : FrogSoft); break;
                case 6: Play(loud ? DeepLoud : DeepSoft); break;
                default: Play(loud ? MeowLoud : MeowSoft); break;
            }
        }
        public static void PlayMeow(bool loud, int species)
        {
            if (species == Species.Dog) Play(loud ? BarkLoud : BarkSoft);
            else if (species == Species.Rabbit) Play(loud ? ThumpLoud : ThumpSoft);
            else if (species == Species.Hamster) Play(loud ? SqueakLoud : SqueakSoft);
            else if (species == Species.Bird) Play(loud ? BirdLoud : BirdSoft);
            else if (species == Species.Frog) Play(loud ? FrogLoud : FrogSoft);
            else if (species == Species.Bear || species == Species.Giraffe) Play(loud ? DeepLoud : DeepSoft);
            else Play(loud ? MeowLoud : MeowSoft);
        }
        public static void PlayPat(string side)
        {
            if (side == "both") Play(MiddleClick);
            else if (side == "right") Play(RightClick);
            else Play(Click);
        }

        // Synthesise the WAVs before the first hook or tick needs them, so input handling never pays the build cost.
        public static void Prewarm()
        {
            try { BuildAll(); }
            catch (InvalidOperationException) { }
            catch (IOException) { }
        }

        private static void Play(int kind)
        {
            if (Volume <= 0.001f) return;
            DateTime now = DateTime.UtcNow;
            if ((now - _last[kind]).TotalMilliseconds < _throttleMs[kind]) return;
            _last[kind] = now;
            try
            {
                if (_players[kind] == null || Math.Abs(_builtVolume - Volume) > 0.01f)
                    BuildAll();
                _players[kind].Play();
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
            float gain = Volume * 0.9f;
            for (int i = 0; i < Count; i++)
            {
                byte[] wav = BuildWav(i, gain);
                SoundPlayer sp = new SoundPlayer(new MemoryStream(wav));
                sp.Load();
                _players[i] = sp;
            }
            _builtVolume = Volume;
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
    }
}
