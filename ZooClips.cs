using System;

namespace CatCursorFree
{
    // Archetype clips for the zoo collection: Bear (chunky lumbering quadruped: bear/panda/koala/sheep),
    // Giraffe (tall upright neck), Bird (bipedal waddling bird with wing targets in FL/FR: penguin/duck/
    // chicken/owl), and Frog (squat saltatorial hopper with wide hind legs).
    internal static partial class Clips
    {
        private const float BearReachZ = 34.5f;
        private const float GiraffeReachZ = 38.0f;
        private const float BirdReachZ = 24.0f;
        private const float FrogReachZ = 29.0f;

        // ================================================================ BEAR

        private static Pose BearBase()
        {
            Pose p = new Pose();
            p.PelX = 0f; p.PelY = 24f; p.PelZ = -13.5f; p.PelRoll = 0f;
            p.CheX = 0f; p.CheY = 26.5f; p.CheZ = 11.5f; p.CheRoll = 0f;
            p.HeadX = 0f; p.HeadY = 44f; p.HeadZ = 18.5f; p.HeadPitch = 0.04f;
            p.FLx = 10.5f; p.FLy = 0f; p.FLz = 14.5f; p.FLc = 0.05f;
            p.FRx = -10.5f; p.FRy = 0f; p.FRz = 14.5f; p.FRc = 0.05f;
            p.BLx = 11.0f; p.BLy = 0f; p.BLz = -14.0f; p.BLc = 0.05f;
            p.BRx = -11.0f; p.BRy = 0f; p.BRz = -14.0f; p.BRc = 0.05f;
            p.EarLPitch = 6f * DEG; p.EarRPitch = 6f * DEG;
            p.EarLSplay = 0.14f; p.EarRSplay = 0.14f;
            p.TailLift = 20f * DEG; p.TailGround = 1f;
            p.EyeOpen = 1f;
            return p;
        }

        public static Pose BearIdle(float t)
        {
            Pose p = BearBase();
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.PelY += 0.4f * br; p.CheY += 0.6f * br; p.HeadY += 0.45f * br;
            p.HeadYaw += 5f * DEG * Bump(t, 0.58f, 0.20f);
            p.HeadRoll += 3f * DEG * Bump(t, 0.58f, 0.22f);
            p.EarLPitch += 12f * DEG * Bump(t, 0.42f, 0.03f);
            p.EyeOpen = 1f - Bump(t, 0.24f, 0.035f);
            return p;
        }

        public static Pose BearWalk(float t)
        {
            Pose p = BearBase();
            float z, y, c;
            const float stride = 34f;
            Foot(t - 0.00f, stride, 0.64f, 7.5f, out z, out y, out c); p.BLz = -14.0f + z; p.BLy = y; p.BLc = c;
            Foot(t - 0.25f, stride, 0.64f, 8.0f, out z, out y, out c); p.FLz = 14.5f + z; p.FLy = y; p.FLc = c;
            Foot(t - 0.50f, stride, 0.64f, 7.5f, out z, out y, out c); p.BRz = -14.0f + z; p.BRy = y; p.BRc = c;
            Foot(t - 0.75f, stride, 0.64f, 8.0f, out z, out y, out c); p.FRz = 14.5f + z; p.FRy = y; p.FRc = c;
            float b = S(2f * TAU * t);
            p.PelY = 24.0f + 0.9f * b; p.CheY = 26.5f + 0.8f * S(2f * TAU * t - 0.7f);
            p.PelRoll = 9f * DEG * C(TAU * t);
            p.CheRoll = 8f * DEG * C(TAU * t - 0.4f);
            p.CheX = 1.6f * S(TAU * t);
            p.HeadY = 44.0f + 0.6f * b;
            p.HeadRoll = -4f * DEG * C(TAU * t);
            return p;
        }

        public static Pose BearRun(float t)
        {
            Pose p = BearBase();
            float z, y, c;
            const float stride = 76f;
            Foot(t - 0.00f, stride, 0.34f, 10f, out z, out y, out c); p.BLz = -14.0f + z; p.BLy = y; p.BLc = c;
            Foot(t - 0.10f, stride, 0.34f, 10f, out z, out y, out c); p.BRz = -14.0f + z; p.BRy = y; p.BRc = c;
            Foot(t - 0.46f, stride, 0.34f, 11f, out z, out y, out c); p.FRz = 14.5f + z; p.FRy = y; p.FRc = c;
            Foot(t - 0.56f, stride, 0.34f, 11f, out z, out y, out c); p.FLz = 14.5f + z; p.FLy = y; p.FLc = c;
            float air = 0.5f + 0.5f * C(2f * TAU * t - 0.7f * TAU);
            p.RootY = 5.5f * air;
            p.ShadowScale = 1f - 0.12f * air;
            p.PelRoll = 7f * DEG * C(TAU * t);
            p.CheRoll = 6f * DEG * C(TAU * t - 0.35f);
            p.HeadY = 43.0f + 1.5f * air; p.HeadPitch = 0.08f;
            return p;
        }

        private static Pose BearSitBase()
        {
            Pose p = new Pose();
            p.PelY = 16.0f; p.PelZ = -5.5f;
            p.CheY = 30.5f; p.CheZ = 2.0f;
            p.HeadY = 49.0f; p.HeadZ = 7.0f; p.HeadYaw = 0.36f; p.HeadRoll = 0.08f;
            p.FLx = 9.0f; p.FLy = 6.5f; p.FLz = 11.5f; p.FLc = 0.35f;
            p.FRx = -9.0f; p.FRy = 6.5f; p.FRz = 11.5f; p.FRc = 0.35f;
            p.BLx = 12.5f; p.BLy = 0f; p.BLz = -5.0f; p.BLc = 0.25f;
            p.BRx = -12.5f; p.BRy = 0f; p.BRz = -5.0f; p.BRc = 0.25f;
            p.EarLPitch = p.EarRPitch = 4f * DEG;
            p.EarLSplay = p.EarRSplay = 0.14f;
            p.TailLift = -30f * DEG; p.TailCurlUp = 0f; p.TailGround = 1f;
            return p;
        }

        public static Pose BearSit(float t)
        {
            Pose p = BearSitBase();
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.CheY += 0.5f * br; p.HeadY += 0.4f * br;
            p.HeadRoll += 2.5f * DEG * S(TAU * t);
            return p;
        }

        public static Pose BearLoading(float t)
        {
            Pose p = BearSit(t);
            float a = Win(t, 0.12f, 0.46f, 0.09f), b = Win(t, 0.58f, 0.92f, 0.09f);
            p.HeadRoll += 9f * DEG * a - 9f * DEG * b;
            p.EyeOpen = 0.92f; p.SpinnerAlpha = 1f; p.SpinnerPhase = Frac(t * 3f);
            return p;
        }

        private static Pose BearSleepBase()
        {
            Pose p = new Pose();
            p.RootSquash = 0.92f;
            p.PelY = 14.0f; p.PelZ = -11.5f; p.PelRoll = 0.08f;
            p.CheY = 14.5f; p.CheZ = 6.5f;
            p.HeadX = 3.0f; p.HeadY = 16.5f; p.HeadZ = 18.0f; p.HeadYaw = 0.62f; p.HeadPitch = 0.20f; p.HeadRoll = 0.14f;
            p.FLx = 8.5f; p.FLy = 1.0f; p.FLz = 16.0f; p.FLc = 0.65f;
            p.FRx = -8.5f; p.FRy = 1.0f; p.FRz = 16.0f; p.FRc = 0.65f;
            p.BLx = 11.0f; p.BLy = 0f; p.BLz = -10.5f; p.BLc = 0.65f;
            p.BRx = -11.0f; p.BRy = 0f; p.BRz = -10.5f; p.BRc = 0.65f;
            p.TailLift = -30f * DEG; p.TailCurlUp = 0f; p.TailGround = 1f;
            p.EyeOpen = 0f; p.FxZzz = 0.85f;
            return p;
        }

        public static Pose BearSleep(float t)
        {
            Pose p = BearSleepBase();
            float br = 0.5f - 0.5f * C(TAU * t);
            p.CheY += 0.6f * br; p.PelY += 0.35f * br; p.HeadY += 0.25f * br;
            return p;
        }

        public static Pose BearLieDown(float t)
        {
            Pose p = Blend(BearSit(0f), BearSleepBase(), SS(0.06f, 0.88f, t));
            p.EyeOpen = 1f - SS(0.25f, 0.85f, t);
            p.FxZzz = SS(0.75f, 1f, t) * 0.85f; p.FxPhase = t;
            return p;
        }

        public static Pose BearWake(float t)
        {
            Pose sleep = BearSleepBase(), idle = BearIdle(0f);
            Pose perk = sleep.Clone();
            perk.HeadY = 25f; perk.HeadYaw = 0.25f; perk.EyeOpen = 0.65f; perk.FxZzz = 0f;
            Pose p = Blend(sleep, perk, SS(0.04f, 0.26f, t));
            p.EyeOpen = SS(0.05f, 0.28f, t); p.FxZzz = (1f - SS(0.02f, 0.16f, t)) * 0.85f;
            return Blend(p, idle, SS(0.26f, 0.72f, t));
        }

        public static Pose BearPaw(string side, float t, float heading)
        {
            int mode = side == "pawLeft" ? 1 : side == "pawRight" ? -1 : 0;
            Pose p = BearBase();
            float raise = Bump(t, 0.22f, 0.26f), hit = Win(t, 0.16f, 0.88f, 0.2f);
            p.CheY -= 2.5f * hit; p.HeadY -= 5.0f * hit; p.HeadPitch += 0.20f * hit;
            if (mode >= 0) { p.FLy = 18f * raise * (1f - 0.85f * hit); p.FLz = Mix(14f, BearReachZ, hit); p.FLc = 0.2f * raise; }
            if (mode <= 0) { p.FRy = 18f * raise * (1f - 0.85f * hit); p.FRz = Mix(14f, BearReachZ, hit); p.FRc = 0.2f * raise; }
            if (mode == 0) p.RootY += 3.5f * raise;
            return p;
        }

        public static Pose BearStretchAt(float t, float h)
        {
            float u = Clamp(h / 28f, 0f, 1f);
            Pose p = BearBase();
            p.PelY = 21f; p.PelZ = -15.5f;
            p.CheY = 16.5f + 6f * u; p.CheZ = 10.5f;
            p.HeadY = 28f + 14f * u; p.HeadZ = 20f;
            p.FLx = 8f; p.FLy = h; p.FLz = BearReachZ; p.FRx = -8f; p.FRy = h; p.FRz = BearReachZ;
            p.EyeHappy = 0.35f;
            return p;
        }

        public static Pose BearRoll(float t)
        {
            Pose p = new Pose();
            p.RootPivotY = 21f;
            p.PelY = 18f; p.PelZ = -7f; p.CheY = 23f; p.CheZ = 2f;
            p.HeadY = 20f; p.HeadZ = 12f; p.HeadPitch = 0.45f;
            p.FLx = 7f; p.FLy = 4f; p.FLz = 6f; p.FLc = 1f; p.FRx = -7f; p.FRy = 4f; p.FRz = 6f; p.FRc = 1f;
            p.BLx = 9f; p.BLy = 3f; p.BLz = -3f; p.BLc = 1f; p.BRx = -9f; p.BRy = 3f; p.BRz = -3f; p.BRc = 1f;
            p.TailLift = -30f * DEG; p.TailCurlUp = 0f; p.TailGround = 1f;
            p.EyeOpen = 0.55f; p.EyeHappy = 0.65f;
            p.RootPitch = TAU * t;
            return p;
        }

        public static Pose BearPurr360(float t)
        {
            Pose p = BearSitBase();
            float e = Win(t, 0.06f, 0.94f, 0.10f), u = Clamp((t - 0.08f) / 0.82f, 0f, 1f);
            p.RootYaw = t >= 0.90f ? TAU : TAU * u;
            p.RootY = 4.5f * (float)Math.Abs(S(3f * (float)Math.PI * u)) * e;
            p.RootRoll = 5f * DEG * e * S(u * TAU * 3f);
            p.HeadYaw = 0f; p.EyeHappy = 0.9f * e; p.FxHearts = e; p.FxPurr = e; p.FxPhase = Frac(t * 3f);
            return p;
        }

        private static Pose[] _bearFall;
        public static Pose BearSpinFall(float t)
        {
            if (_bearFall == null)
            {
                Pose idle = BearBase();
                Pose wind = idle.Clone(); wind.CheY = 22f; wind.HeadY = 40f;
                Pose spin = idle.Clone(); spin.CheY = 26f; spin.FLx = 13f; spin.FRx = -13f;
                Pose teeter = spin.Clone(); teeter.RootRoll = -24f * DEG;
                Pose back = idle.Clone();
                back.RootRoll = -128f * DEG; back.RootYaw = -0.78f; back.RootY = 6f; back.RootZ = 2f;
                back.PelY = 21f; back.PelZ = -12f; back.CheY = 22f; back.CheZ = 9f;
                back.HeadY = 31f; back.HeadZ = 16f; back.HeadPitch = 0.88f; back.HeadYaw = 0f; back.HeadRoll = 0f;
                back.FLx = 13f; back.FLy = 3f; back.FLz = 12f; back.FRx = -13f; back.FRy = 0f; back.FRz = 11f;
                back.BLx = 14f; back.BLy = 2f; back.BLz = -12f; back.BRx = -14f; back.BRy = -1f; back.BRz = -11f;
                back.EyeDizzy = 1f; back.EyeOpen = 1f;
                Pose backB = back.Clone(); backB.RootRoll = -124f * DEG; backB.RootY = 5f;
                Pose getup = idle.Clone(); getup.RootRoll = -28f * DEG; getup.RootY = 2f;
                _bearFall = new Pose[] { idle, wind, spin, spin, teeter, back, backB, back, getup, idle, idle };
            }
            Pose p = Keys(t, SmallFallT, _bearFall);
            float u = Clamp((t - 0.10f) / 0.30f, 0f, 1f);
            p.RootYaw += TAU * 2.5f * (u * u * (3f - 2f * u));
            p.EyeDizzy = SS(0.12f, 0.20f, t) * (1f - SS(0.87f, 0.91f, t));
            p.EyePhase = t < 0.92f ? 3f * t : 0f;
            p.FxStars = SS(0.50f, 0.58f, t) * (1f - SS(0.84f, 0.90f, t));
            p.FxPhase = t < 0.95f ? Frac(t * 3f) : 0f;
            return p;
        }

        public static Pose BearMeow(float t)
        {
            Pose p = BearBase();
            float e = SS(0.03f, 0.17f, t) * (1f - SS(0.72f, 0.95f, t));
            p.CheY += 3f * e; p.HeadY += 5f * e; p.HeadPitch -= 0.26f * e;
            p.MouthOpen = e * 0.9f; p.EyeHappy = SS(0.3f, 0.7f, e); p.FxMeow = e; p.FxLoud = 1f;
            return p;
        }

        private static Pose BearPose(string name, float t, float heading)
        {
            switch (name)
            {
                case "idle": return BearIdle(t); case "walk": return BearWalk(t); case "run": return BearRun(t);
                case "sit": return BearSit(t); case "loading": return BearLoading(t); case "lieDown": return BearLieDown(t);
                case "sleep": return BearSleep(t); case "wake": return BearWake(t);
                case "pawLeft": return BearPaw("pawLeft", t, heading); case "pawRight": return BearPaw("pawRight", t, heading);
                case "pawBoth": return BearPaw("pawBoth", t, heading); case "spinFall": return BearSpinFall(t);
                case "purr360": return BearPurr360(t); case "stretch": return BearStretchAt(t, 0f);
                case "meow": return BearMeow(t); case "roll": return BearRoll(t);
            }
            return BearIdle(t);
        }

        // ================================================================ GIRAFFE

        private static Pose GiraffeBase()
        {
            Pose p = new Pose();
            p.PelX = 0f; p.PelY = 33f; p.PelZ = -14.5f;
            p.CheX = 0f; p.CheY = 36f; p.CheZ = 12.5f;
            p.HeadX = 0f; p.HeadY = 85f; p.HeadZ = 24f; p.HeadPitch = 0.05f;
            p.FLx = 8.0f; p.FLy = 0f; p.FLz = 15.0f;
            p.FRx = -8.0f; p.FRy = 0f; p.FRz = 15.0f;
            p.BLx = 8.5f; p.BLy = 0f; p.BLz = -15.0f;
            p.BRx = -8.5f; p.BRy = 0f; p.BRz = -15.0f;
            p.EarLPitch = 4f * DEG; p.EarRPitch = 4f * DEG;
            p.EarLSplay = 0.35f; p.EarRSplay = 0.35f;
            p.TailLift = -30f * DEG; p.TailCurlUp = 0f; p.TailWave = 0.14f; p.TailGround = 1f;
            p.EyeOpen = 1f;
            return p;
        }

        public static Pose GiraffeIdle(float t)
        {
            Pose p = GiraffeBase();
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.CheY += 0.45f * br; p.HeadY += 0.6f * br;
            p.HeadYaw += 7f * DEG * S(TAU * t);
            p.TailWave = 0.18f; p.TailPhase = TAU * 2f * t;
            p.EyeOpen = 1f - Bump(t, 0.25f, 0.035f);
            return p;
        }

        public static Pose GiraffeWalk(float t)
        {
            Pose p = GiraffeBase();
            float z, y, c;
            const float stride = 46f;
            Foot(t - 0.00f, stride, 0.60f, 9f, out z, out y, out c); p.BLz = -15.0f + z; p.BLy = y; p.BLc = c;
            Foot(t - 0.12f, stride, 0.60f, 10f, out z, out y, out c); p.FLz = 15.0f + z; p.FLy = y; p.FLc = c;
            Foot(t - 0.50f, stride, 0.60f, 9f, out z, out y, out c); p.BRz = -15.0f + z; p.BRy = y; p.BRc = c;
            Foot(t - 0.62f, stride, 0.60f, 10f, out z, out y, out c); p.FRz = 15.0f + z; p.FRy = y; p.FRc = c;
            float b = S(2f * TAU * t);
            p.CheY = 36f + 0.9f * b; p.PelY = 33f + 0.8f * b;
            p.HeadZ = 24f + 2.8f * S(TAU * t);
            p.HeadY = 85f + 1.2f * b;
            p.HeadPitch = 0.05f + 0.05f * S(TAU * t);
            p.TailWave = 0.26f; p.TailPhase = TAU * 2f * t;
            return p;
        }

        public static Pose GiraffeRun(float t)
        {
            Pose p = GiraffeBase();
            float z, y, c;
            const float stride = 96f;
            Foot(t - 0.00f, stride, 0.30f, 12f, out z, out y, out c); p.BLz = -15.0f + z; p.BLy = y; p.BLc = c;
            Foot(t - 0.08f, stride, 0.30f, 12f, out z, out y, out c); p.BRz = -15.0f + z; p.BRy = y; p.BRc = c;
            Foot(t - 0.45f, stride, 0.30f, 13f, out z, out y, out c); p.FRz = 15.0f + z; p.FRy = y; p.FRc = c;
            Foot(t - 0.53f, stride, 0.30f, 13f, out z, out y, out c); p.FLz = 15.0f + z; p.FLy = y; p.FLc = c;
            float air = 0.5f + 0.5f * C(2f * TAU * t - 0.72f * TAU);
            p.RootY = 4.5f * air;
            p.CheY = 36f; p.PelY = 33f;
            p.HeadZ = 27f; p.HeadY = 82f + 1.8f * air; p.HeadPitch = 0.13f;
            p.TailLift = -15f * DEG; p.TailCurlUp = 0f; p.TailWave = 0.35f; p.TailPhase = TAU * 2f * t;
            return p;
        }

        public static Pose GiraffeSit(float t)
        {
            Pose p = GiraffeBase();
            p.PelY = 18f; p.CheY = 24f; p.HeadY = 72f; p.HeadZ = 17f; p.HeadYaw = 0.35f;
            p.FLz = 14f; p.FRz = 14f; p.FLc = 0.6f; p.FRc = 0.6f; p.BLc = 0.6f; p.BRc = 0.6f;
            p.HeadRoll = 3f * DEG * S(TAU * t);
            return p;
        }

        public static Pose GiraffeLoading(float t)
        {
            Pose p = GiraffeSit(t);
            float a = Win(t, 0.12f, 0.46f, 0.09f), b = Win(t, 0.58f, 0.92f, 0.09f);
            p.HeadRoll += 10f * DEG * a - 10f * DEG * b;
            p.SpinnerAlpha = 1f; p.SpinnerPhase = Frac(t * 3f);
            return p;
        }

        private static Pose GiraffeSleepBase()
        {
            Pose p = new Pose();
            p.PelY = 14f; p.PelZ = -12f;
            p.CheY = 16f; p.CheZ = 7f;
            p.HeadX = 7f; p.HeadY = 28f; p.HeadZ = 18f; p.HeadYaw = 0.65f; p.HeadPitch = 0.22f; p.HeadRoll = 0.14f;
            p.FLx = 8f; p.FLz = 14f; p.FLc = 0.7f; p.FRx = -8f; p.FRz = 14f; p.FRc = 0.7f;
            p.BLx = 9.5f; p.BLz = -10f; p.BLc = 0.7f; p.BRx = -9.5f; p.BRz = -10f; p.BRc = 0.7f;
            p.TailLift = -30f * DEG; p.TailCurlUp = 0f; p.TailGround = 1f;
            p.EyeOpen = 0f; p.FxZzz = 0.85f;
            return p;
        }

        public static Pose GiraffeSleep(float t) { Pose p = GiraffeSleepBase(); p.CheY += 0.5f * (0.5f - 0.5f * C(TAU * t)); return p; }
        public static Pose GiraffeLieDown(float t) { Pose p = Blend(GiraffeSit(0f), GiraffeSleepBase(), SS(0.06f, 0.88f, t)); p.EyeOpen = 1f - SS(0.25f, 0.85f, t); p.FxZzz = SS(0.75f, 1f, t) * 0.85f; return p; }
        public static Pose GiraffeWake(float t) { Pose p = Blend(GiraffeSleepBase(), GiraffeIdle(0f), SS(0.15f, 0.85f, t)); p.EyeOpen = SS(0.05f, 0.30f, t); return p; }

        public static Pose GiraffePaw(string side, float t, float heading)
        {
            int mode = side == "pawLeft" ? 1 : side == "pawRight" ? -1 : 0;
            Pose p = GiraffeBase();
            float raise = Bump(t, 0.22f, 0.26f), hit = Win(t, 0.16f, 0.88f, 0.2f);
            p.HeadY -= 14f * hit; p.HeadZ += 5f * hit; p.HeadPitch += 0.24f * hit;
            if (mode >= 0) { p.FLy = 20f * raise * (1f - 0.82f * hit); p.FLz = Mix(15f, GiraffeReachZ, hit); p.FLc = 0.25f * raise; }
            if (mode <= 0) { p.FRy = 20f * raise * (1f - 0.82f * hit); p.FRz = Mix(15f, GiraffeReachZ, hit); p.FRc = 0.25f * raise; }
            if (mode == 0) p.RootY += 4.5f * raise;
            return p;
        }

        public static Pose GiraffeStretchAt(float t, float h)
        {
            Pose p = GiraffeBase();
            p.CheY = 22f + h * 0.3f; p.HeadY = 56f + h * 0.5f; p.HeadZ = 26f;
            p.FLx = 6f; p.FLy = h; p.FLz = GiraffeReachZ; p.FRx = -6f; p.FRy = h; p.FRz = GiraffeReachZ;
            p.EyeHappy = 0.35f;
            return p;
        }

        public static Pose GiraffeRoll(float t)
        {
            Pose p = new Pose();
            p.RootPivotY = 24f;
            p.PelY = 18f; p.PelZ = -7f; p.CheY = 23f; p.CheZ = 2f;
            p.HeadY = 30f; p.HeadZ = 10f; p.HeadPitch = 0.55f;
            p.FLx = 6f; p.FLy = 4f; p.FLz = 6f; p.FLc = 1f; p.FRx = -6f; p.FRy = 4f; p.FRz = 6f; p.FRc = 1f;
            p.BLx = 7f; p.BLy = 3f; p.BLz = -4f; p.BLc = 1f; p.BRx = -7f; p.BRy = 3f; p.BRz = -4f; p.BRc = 1f;
            p.TailLift = -35f * DEG; p.TailCurlUp = 0f; p.TailGround = 1f;
            p.EyeOpen = 0.55f; p.EyeHappy = 0.65f;
            p.RootPitch = TAU * t;
            return p;
        }

        public static Pose GiraffePurr360(float t)
        {
            Pose p = GiraffeBase();
            float e = Win(t, 0.06f, 0.94f, 0.10f), u = Clamp((t - 0.08f) / 0.82f, 0f, 1f);
            p.RootYaw = t >= 0.90f ? TAU : TAU * u;
            p.RootY = 4f * (float)Math.Abs(S(3f * (float)Math.PI * u)) * e;
            p.EyeHappy = 0.9f * e; p.FxHearts = e; p.FxPurr = e; p.FxPhase = Frac(t * 3f);
            return p;
        }

        private static Pose[] _giraffeFall;
        public static Pose GiraffeSpinFall(float t)
        {
            if (_giraffeFall == null)
            {
                Pose idle = GiraffeBase();
                Pose wind = idle.Clone(); wind.CheY = 31f; wind.HeadY = 74f;
                Pose spin = idle.Clone(); spin.CheY = 34f; spin.FLx = 12f; spin.FRx = -12f;
                Pose teeter = spin.Clone(); teeter.RootRoll = -24f * DEG;
                Pose back = idle.Clone();
                back.RootRoll = -128f * DEG; back.RootYaw = -0.78f; back.RootY = 6f; back.RootZ = 2f;
                back.PelY = 22f; back.PelZ = -12f; back.CheY = 24f; back.CheZ = 9f;
                back.HeadY = 44f; back.HeadZ = 19f; back.HeadPitch = 0.86f; back.HeadYaw = 0f; back.HeadRoll = 0f;
                back.FLx = 11f; back.FLy = 4f; back.FLz = 12f; back.FRx = -11f; back.FRy = 1f; back.FRz = 11f;
                back.BLx = 12f; back.BLy = 2f; back.BLz = -12f; back.BRx = -12f; back.BRy = -1f; back.BRz = -11f;
                back.TailLift = -30f * DEG; back.TailCurlUp = 0f;
                back.EyeDizzy = 1f; back.EyeOpen = 1f;
                Pose backB = back.Clone(); backB.RootRoll = -124f * DEG; backB.RootY = 5f;
                Pose getup = idle.Clone(); getup.RootRoll = -28f * DEG; getup.RootY = 2f;
                _giraffeFall = new Pose[] { idle, wind, spin, spin, teeter, back, backB, back, getup, idle, idle };
            }
            Pose p = Keys(t, SmallFallT, _giraffeFall);
            float u = Clamp((t - 0.10f) / 0.30f, 0f, 1f);
            p.RootYaw += TAU * 2.5f * (u * u * (3f - 2f * u));
            p.EyeDizzy = SS(0.12f, 0.20f, t) * (1f - SS(0.87f, 0.91f, t));
            p.EyePhase = t < 0.92f ? 3f * t : 0f;
            p.FxStars = SS(0.50f, 0.58f, t) * (1f - SS(0.84f, 0.90f, t));
            p.FxPhase = t < 0.95f ? Frac(t * 3f) : 0f;
            return p;
        }

        public static Pose GiraffeMeow(float t)
        {
            Pose p = GiraffeBase();
            float e = SS(0.03f, 0.17f, t) * (1f - SS(0.72f, 0.95f, t));
            p.HeadY += 4f * e; p.HeadPitch -= 0.28f * e;
            p.MouthOpen = e * 0.9f; p.EyeHappy = SS(0.3f, 0.7f, e); p.FxMeow = e; p.FxLoud = 1f;
            return p;
        }

        private static Pose GiraffePose(string name, float t, float heading)
        {
            switch (name)
            {
                case "idle": return GiraffeIdle(t); case "walk": return GiraffeWalk(t); case "run": return GiraffeRun(t);
                case "sit": return GiraffeSit(t); case "loading": return GiraffeLoading(t); case "lieDown": return GiraffeLieDown(t);
                case "sleep": return GiraffeSleep(t); case "wake": return GiraffeWake(t);
                case "pawLeft": return GiraffePaw("pawLeft", t, heading); case "pawRight": return GiraffePaw("pawRight", t, heading);
                case "pawBoth": return GiraffePaw("pawBoth", t, heading); case "spinFall": return GiraffeSpinFall(t);
                case "purr360": return GiraffePurr360(t); case "stretch": return GiraffeStretchAt(t, 0f);
                case "meow": return GiraffeMeow(t); case "roll": return GiraffeRoll(t);
            }
            return GiraffeIdle(t);
        }

        // ================================================================ BIRD (upright 2-legged; FL/FR = wings)

        private static Pose BirdBase()
        {
            Pose p = new Pose();
            p.PelX = 0f; p.PelY = 14.5f; p.PelZ = -3.0f;
            p.CheX = 0f; p.CheY = 25.5f; p.CheZ = 1.5f;
            p.HeadX = 0f; p.HeadY = 41.5f; p.HeadZ = 5.0f; p.HeadPitch = 0.02f;
            // FL/FR hold wing tip targets for the bird renderer (skipped by floor pinning in CatEngine)
            p.FLx = 14.5f; p.FLy = 18.0f; p.FLz = -1.0f; p.FLc = 0f;
            p.FRx = -14.5f; p.FRy = 18.0f; p.FRz = -1.0f; p.FRc = 0f;
            // BL/BR are the two floor feet
            p.BLx = 6.5f; p.BLy = 0f; p.BLz = 1.5f; p.BLc = 0f;
            p.BRx = -6.5f; p.BRy = 0f; p.BRz = 1.5f; p.BRc = 0f;
            p.EyeOpen = 1f;
            return p;
        }

        public static Pose BirdIdle(float t)
        {
            Pose p = BirdBase();
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.CheY += 0.45f * br; p.HeadY += 0.4f * br;
            p.FLx = 14.5f + 0.8f * br; p.FRx = -(14.5f + 0.8f * br);
            p.HeadYaw += 8f * DEG * Bump(t, 0.55f, 0.18f);
            p.HeadRoll += 4f * DEG * Bump(t, 0.55f, 0.20f);
            p.EyeOpen = 1f - Bump(t, 0.24f, 0.035f);
            return p;
        }

        public static Pose BirdWalk(float t)
        {
            Pose p = BirdBase();
            float z, y, c;
            const float stride = 26f;
            Foot(t - 0.00f, stride, 0.54f, 6.5f, out z, out y, out c); p.BLz = 1.5f + z; p.BLy = y; p.BLc = c;
            Foot(t - 0.50f, stride, 0.54f, 6.5f, out z, out y, out c); p.BRz = 1.5f + z; p.BRy = y; p.BRc = c;
            p.RootRoll = 9.5f * DEG * S(TAU * t);
            p.CheY = 25.5f + 1.0f * (float)Math.Abs(S(TAU * t));
            p.HeadY = 41.5f + 0.9f * (float)Math.Abs(S(TAU * t));
            p.HeadRoll = -4f * DEG * S(TAU * t);
            // Wings paddle slightly out during waddle
            float flap = S(TAU * t);
            p.FLx = 17.5f; p.FLy = 20.5f + 3.0f * flap; p.FLz = 0f;
            p.FRx = -17.5f; p.FRy = 20.5f - 3.0f * flap; p.FRz = 0f;
            return p;
        }

        public static Pose BirdRun(float t)
        {
            Pose p = BirdBase();
            float z, y, c;
            const float stride = 56f;
            Foot(t - 0.00f, stride, 0.36f, 8.5f, out z, out y, out c); p.BLz = 1.5f + z; p.BLy = y; p.BLc = c;
            Foot(t - 0.50f, stride, 0.36f, 8.5f, out z, out y, out c); p.BRz = 1.5f + z; p.BRy = y; p.BRc = c;
            p.RootY = 4.5f * (float)Math.Abs(S(2f * (float)Math.PI * t));
            p.RootRoll = 8f * DEG * S(TAU * t);
            p.HeadZ = 8.0f; p.HeadPitch = 0.12f;
            // Energetic wing flapping while dashing
            float flap = S(2f * TAU * t);
            p.FLx = 24.5f; p.FLy = 28.0f + 7.5f * flap; p.FLz = 1.0f;
            p.FRx = -24.5f; p.FRy = 28.0f + 7.5f * flap; p.FRz = 1.0f;
            return p;
        }

        public static Pose BirdSit(float t)
        {
            Pose p = BirdBase();
            p.PelY = 12.0f; p.CheY = 22.0f; p.HeadY = 37.5f; p.HeadYaw = 0.30f;
            p.FLx = 13.5f; p.FLy = 16.0f; p.FRx = -13.5f; p.FRy = 16.0f;
            p.HeadRoll = 3f * DEG * S(TAU * t);
            return p;
        }

        public static Pose BirdLoading(float t)
        {
            Pose p = BirdSit(t);
            float a = Win(t, 0.12f, 0.46f, 0.09f), b = Win(t, 0.58f, 0.92f, 0.09f);
            p.HeadRoll += 10f * DEG * a - 10f * DEG * b;
            p.SpinnerAlpha = 1f; p.SpinnerPhase = Frac(t * 3f);
            return p;
        }

        private static Pose BirdSleepBase()
        {
            Pose p = BirdBase();
            p.RootSquash = 0.92f;
            p.PelY = 11.0f; p.CheY = 16.0f; p.HeadY = 26.0f; p.HeadZ = 6.0f; p.HeadYaw = 0.42f; p.HeadPitch = 0.24f;
            p.FLx = 13.0f; p.FLy = 13.0f; p.FRx = -13.0f; p.FRy = 13.0f;
            p.BLy = 0f; p.BLz = 0f; p.BRy = 0f; p.BRz = 0f;
            p.EyeOpen = 0f; p.FxZzz = 0.85f;
            return p;
        }

        public static Pose BirdSleep(float t) { Pose p = BirdSleepBase(); p.CheY += 0.5f * (0.5f - 0.5f * C(TAU * t)); return p; }
        public static Pose BirdLieDown(float t) { Pose p = Blend(BirdSit(0f), BirdSleepBase(), SS(0.06f, 0.88f, t)); p.EyeOpen = 1f - SS(0.25f, 0.85f, t); p.FxZzz = SS(0.75f, 1f, t) * 0.85f; return p; }
        public static Pose BirdWake(float t) { Pose p = Blend(BirdSleepBase(), BirdIdle(0f), SS(0.15f, 0.85f, t)); p.EyeOpen = SS(0.05f, 0.30f, t); return p; }

        public static Pose BirdPaw(string side, float t, float heading)
        {
            int mode = side == "pawLeft" ? 1 : side == "pawRight" ? -1 : 0;
            Pose p = BirdBase();
            float flap = Bump(t, 0.26f, 0.28f);
            p.RootY += 3.0f * flap;
            if (mode >= 0) { p.FLx = 14.5f + 10.5f * flap; p.FLy = 18.0f + 18.0f * flap; p.FLz = 3.0f * flap; }
            if (mode <= 0) { p.FRx = -(14.5f + 10.5f * flap); p.FRy = 18.0f + 18.0f * flap; p.FRz = 3.0f * flap; }
            p.HeadPitch = -0.06f * flap;
            return p;
        }

        public static Pose BirdStretchAt(float t, float h)
        {
            Pose p = BirdBase();
            float flap = S(TAU * 3f * t);
            p.FLx = 24f; p.FLy = 26f + 6f * flap; p.FLz = 4f;
            p.FRx = -24f; p.FRy = 26f + 6f * flap; p.FRz = 4f;
            p.HeadPitch = 0.08f; p.EyeHappy = 0.4f;
            return p;
        }

        public static Pose BirdRoll(float t)
        {
            Pose p = new Pose();
            p.RootPivotY = 18f;
            p.PelY = 15f; p.PelZ = -2f; p.CheY = 20f; p.CheZ = 1f; p.HeadY = 23f; p.HeadZ = 3f;
            p.FLx = 12f; p.FLy = 16f; p.FRx = -12f; p.FRy = 16f;
            p.BLx = 6f; p.BLy = 6f; p.BLz = 0f; p.BRx = -6f; p.BRy = 6f; p.BRz = 0f;
            p.EyeOpen = 0.55f; p.EyeHappy = 0.65f;
            p.RootPitch = TAU * t;
            return p;
        }

        public static Pose BirdPurr360(float t)
        {
            Pose p = BirdBase();
            float e = Win(t, 0.06f, 0.94f, 0.10f), u = Clamp((t - 0.08f) / 0.82f, 0f, 1f);
            p.RootYaw = t >= 0.90f ? TAU : TAU * u;
            p.RootY = 5.5f * (float)Math.Abs(S(4f * (float)Math.PI * u)) * e;
            float flap = S(TAU * 6f * u);
            p.FLx = 23f; p.FLy = 27f + 7f * flap; p.FRx = -23f; p.FRy = 27f + 7f * flap;
            p.EyeHappy = 0.95f * e; p.FxHearts = e; p.FxPurr = e; p.FxPhase = Frac(t * 3f);
            return p;
        }

        private static Pose[] _birdFall;
        public static Pose BirdSpinFall(float t)
        {
            if (_birdFall == null)
            {
                Pose idle = BirdBase();
                Pose spin = idle.Clone(); spin.FLx = 25f; spin.FLy = 30f; spin.FRx = -25f; spin.FRy = 30f;
                Pose teeter = spin.Clone(); teeter.RootRoll = -24f * DEG;
                Pose back = idle.Clone();
                back.RootRoll = -125f * DEG; back.RootYaw = -0.78f; back.RootY = 6f;
                back.HeadPitch = 0.82f; back.FLx = 22f; back.FLy = 20f; back.FRx = -22f; back.FRy = 20f;
                back.EyeDizzy = 1f; back.EyeOpen = 1f;
                Pose backB = back.Clone(); backB.RootRoll = -121f * DEG;
                Pose getup = idle.Clone(); getup.RootRoll = -28f * DEG;
                _birdFall = new Pose[] { idle, spin, spin, spin, teeter, back, backB, back, getup, idle, idle };
            }
            Pose p = Keys(t, SmallFallT, _birdFall);
            float u = Clamp((t - 0.10f) / 0.30f, 0f, 1f);
            p.RootYaw += TAU * 2.5f * (u * u * (3f - 2f * u));
            p.EyeDizzy = SS(0.12f, 0.20f, t) * (1f - SS(0.87f, 0.91f, t));
            p.EyePhase = t < 0.92f ? 3f * t : 0f;
            p.FxStars = SS(0.50f, 0.58f, t) * (1f - SS(0.84f, 0.90f, t));
            p.FxPhase = t < 0.95f ? Frac(t * 3f) : 0f;
            return p;
        }

        public static Pose BirdMeow(float t)
        {
            Pose p = BirdBase();
            float e = SS(0.03f, 0.17f, t) * (1f - SS(0.72f, 0.95f, t));
            p.HeadY += 3f * e; p.HeadPitch -= 0.18f * e;
            p.FLx = 14.5f + 9f * e; p.FLy = 18f + 12f * e;
            p.FRx = -(14.5f + 9f * e); p.FRy = 18f + 12f * e;
            p.MouthOpen = e * 0.9f; p.EyeHappy = SS(0.3f, 0.7f, e); p.FxMeow = e; p.FxLoud = 1f;
            return p;
        }

        private static Pose BirdPose(string name, float t, float heading)
        {
            switch (name)
            {
                case "idle": return BirdIdle(t); case "walk": return BirdWalk(t); case "run": return BirdRun(t);
                case "sit": return BirdSit(t); case "loading": return BirdLoading(t); case "lieDown": return BirdLieDown(t);
                case "sleep": return BirdSleep(t); case "wake": return BirdWake(t);
                case "pawLeft": return BirdPaw("pawLeft", t, heading); case "pawRight": return BirdPaw("pawRight", t, heading);
                case "pawBoth": return BirdPaw("pawBoth", t, heading); case "spinFall": return BirdSpinFall(t);
                case "purr360": return BirdPurr360(t); case "stretch": return BirdStretchAt(t, 0f);
                case "meow": return BirdMeow(t); case "roll": return BirdRoll(t);
            }
            return BirdIdle(t);
        }

        // ================================================================ FROG (saltatorial hopper)

        private static Pose FrogBase()
        {
            Pose p = new Pose();
            p.PelX = 0f; p.PelY = 13.0f; p.PelZ = -8.5f;
            p.CheX = 0f; p.CheY = 15.5f; p.CheZ = 5.0f;
            p.HeadX = 0f; p.HeadY = 22.0f; p.HeadZ = 11.0f; p.HeadPitch = -0.04f;
            p.FLx = 8.5f; p.FLy = 0f; p.FLz = 12.5f; p.FLc = 0.05f;
            p.FRx = -8.5f; p.FRy = 0f; p.FRz = 12.5f; p.FRc = 0.05f;
            p.BLx = 12.0f; p.BLy = 0f; p.BLz = -7.0f; p.BLc = 0.25f;
            p.BRx = -12.0f; p.BRy = 0f; p.BRz = -7.0f; p.BRc = 0.25f;
            p.EyeOpen = 1f;
            return p;
        }

        public static Pose FrogIdle(float t)
        {
            Pose p = FrogBase();
            float puff = 0.5f - 0.5f * C(TAU * 3f * t);
            p.CheY += 0.6f * puff; p.RootSquash = 1f - 0.03f * puff;
            p.EyeOpen = 1f - Bump(t, 0.22f, 0.035f);
            return p;
        }

        public static Pose FrogWalk(float t)
        {
            Pose p = FrogBase();
            t = Frac(t);
            if (t < 0.20f)
            {
                float g = SS(0f, 0.20f, t);
                p.RootSquash = 1f - 0.12f * S((float)Math.PI * g);
                p.CheY = Mix(15.5f, 13.5f, g);
                p.HeadY = Mix(22.0f, 20.0f, g);
            }
            else if (t < 0.72f)
            {
                float u = (t - 0.20f) / 0.52f;
                float air = S((float)Math.PI * u);
                float lift = (float)Math.Pow(Math.Max(0f, air), 0.82);
                p.RootY = 15.0f * lift;
                p.ShadowScale = 1f - 0.28f * air;
                p.ShadowAlpha = 1f - 0.35f * air;
                p.RootSquash = 1f + 0.08f * air;
                p.BLz = p.BRz = Mix(-7f, -27f, SS(0f, 0.4f, u) * (1f - SS(0.75f, 1f, u)));
                p.BLy = p.BRy = 4f + 6f * air;
                p.FLz = p.FRz = Mix(12f, 18f, SS(0.45f, 0.9f, u));
                p.FLy = p.FRy = 5f * (1f - SS(0.45f, 0.9f, u)) * air;
            }
            else
            {
                float r = (t - 0.72f) / 0.28f;
                p.RootSquash = 1f - 0.10f * S((float)Math.PI * r);
                p.BLz = p.BRz = Mix(-24f, -7f, SS(0f, 1f, r));
            }
            return p;
        }

        public static Pose FrogRun(float t)
        {
            Pose p = FrogWalk(t);
            if (t >= 0.20f && t < 0.72f)
            {
                float u = (t - 0.20f) / 0.52f;
                float air = S((float)Math.PI * u);
                p.RootY = 22.0f * (float)Math.Pow(Math.Max(0f, air), 0.80);
                p.ShadowScale = 1f - 0.36f * air;
                p.ShadowAlpha = 1f - 0.44f * air;
            }
            return p;
        }

        public static Pose FrogSit(float t) { return FrogIdle(t); }
        public static Pose FrogLoading(float t) { Pose p = FrogIdle(t); p.SpinnerAlpha = 1f; p.SpinnerPhase = Frac(t * 3f); return p; }
        private static Pose FrogSleepBase() { Pose p = FrogBase(); p.RootSquash = 0.86f; p.HeadY = 17f; p.EyeOpen = 0f; p.FxZzz = 0.85f; return p; }
        public static Pose FrogSleep(float t) { Pose p = FrogSleepBase(); p.RootSquash = 0.86f + 0.04f * (0.5f - 0.5f * C(TAU * t)); return p; }
        public static Pose FrogLieDown(float t) { Pose p = Blend(FrogSit(0f), FrogSleepBase(), SS(0.06f, 0.88f, t)); p.EyeOpen = 1f - SS(0.25f, 0.85f, t); p.FxZzz = SS(0.75f, 1f, t) * 0.85f; return p; }
        public static Pose FrogWake(float t) { Pose p = Blend(FrogSleepBase(), FrogIdle(0f), SS(0.15f, 0.85f, t)); p.EyeOpen = SS(0.05f, 0.30f, t); return p; }

        public static Pose FrogPaw(string side, float t, float heading)
        {
            int mode = side == "pawLeft" ? 1 : side == "pawRight" ? -1 : 0;
            Pose p = FrogBase();
            float raise = Bump(t, 0.22f, 0.26f), hit = Win(t, 0.16f, 0.88f, 0.2f);
            if (mode >= 0) { p.FLy = 14f * raise * (1f - 0.85f * hit); p.FLz = Mix(12f, FrogReachZ, hit); }
            if (mode <= 0) { p.FRy = 14f * raise * (1f - 0.85f * hit); p.FRz = Mix(12f, FrogReachZ, hit); }
            if (mode == 0) p.RootY += 5.5f * raise;
            return p;
        }

        public static Pose FrogStretchAt(float t, float h)
        {
            Pose p = FrogBase();
            p.RootSquash = 0.88f;
            p.FLx = 7f; p.FLy = h; p.FLz = FrogReachZ; p.FRx = -7f; p.FRy = h; p.FRz = FrogReachZ;
            p.BLz = -15f; p.BRz = -15f; p.EyeHappy = 0.35f;
            return p;
        }

        public static Pose FrogRoll(float t)
        {
            Pose p = new Pose();
            p.RootPivotY = 15f;
            p.PelY = 13f; p.PelZ = -3f; p.CheY = 16f; p.CheZ = 1f; p.HeadY = 15f; p.HeadZ = 6f;
            p.FLx = 6f; p.FLy = 3f; p.FRx = -6f; p.FRy = 3f; p.BLx = 8f; p.BLy = 2f; p.BRx = -8f; p.BRy = 2f;
            p.EyeOpen = 0.55f; p.EyeHappy = 0.65f; p.RootPitch = TAU * t;
            return p;
        }

        public static Pose FrogPurr360(float t)
        {
            Pose p = FrogBase();
            float e = Win(t, 0.06f, 0.94f, 0.10f), u = Clamp((t - 0.08f) / 0.82f, 0f, 1f);
            p.RootYaw = t >= 0.90f ? TAU : TAU * u;
            p.RootY = 10f * (float)Math.Abs(S(3f * (float)Math.PI * u)) * e;
            p.EyeHappy = 0.95f * e; p.FxHearts = e; p.FxPurr = e; p.FxPhase = Frac(t * 3f);
            return p;
        }

        private static Pose[] _frogFall;
        public static Pose FrogSpinFall(float t)
        {
            if (_frogFall == null)
            {
                Pose idle = FrogBase();
                Pose spin = idle.Clone(); spin.FLx = 11f; spin.FRx = -11f; spin.BLx = 13f; spin.BRx = -13f;
                Pose teeter = spin.Clone(); teeter.RootRoll = -24f * DEG;
                Pose back = idle.Clone();
                back.RootRoll = -128f * DEG; back.RootYaw = -0.78f; back.RootY = 4f;
                back.HeadPitch = 0.82f; back.FLx = 12f; back.FLy = 1f; back.FRx = -12f; back.FRy = -1f;
                back.BLx = 13f; back.BLy = 0f; back.BRx = -13f; back.BRy = -2f;
                back.EyeDizzy = 1f; back.EyeOpen = 1f;
                Pose backB = back.Clone(); backB.RootRoll = -124f * DEG;
                Pose getup = idle.Clone(); getup.RootRoll = -26f * DEG;
                _frogFall = new Pose[] { idle, spin, spin, spin, teeter, back, backB, back, getup, idle, idle };
            }
            Pose p = Keys(t, SmallFallT, _frogFall);
            float u = Clamp((t - 0.10f) / 0.30f, 0f, 1f);
            p.RootYaw += TAU * 2.5f * (u * u * (3f - 2f * u));
            p.EyeDizzy = SS(0.12f, 0.20f, t) * (1f - SS(0.87f, 0.91f, t));
            p.EyePhase = t < 0.92f ? 3f * t : 0f;
            p.FxStars = SS(0.50f, 0.58f, t) * (1f - SS(0.84f, 0.90f, t));
            p.FxPhase = t < 0.95f ? Frac(t * 3f) : 0f;
            return p;
        }

        public static Pose FrogMeow(float t)
        {
            Pose p = FrogBase();
            float e = SS(0.03f, 0.17f, t) * (1f - SS(0.72f, 0.95f, t));
            p.CheY += 2.5f * e; p.RootSquash = 1f + 0.08f * e;
            p.MouthOpen = e * 0.9f; p.EyeHappy = SS(0.3f, 0.7f, e); p.FxMeow = e; p.FxLoud = 1f;
            return p;
        }

        private static Pose FrogPose(string name, float t, float heading)
        {
            switch (name)
            {
                case "idle": return FrogIdle(t); case "walk": return FrogWalk(t); case "run": return FrogRun(t);
                case "sit": return FrogSit(t); case "loading": return FrogLoading(t); case "lieDown": return FrogLieDown(t);
                case "sleep": return FrogSleep(t); case "wake": return FrogWake(t);
                case "pawLeft": return FrogPaw("pawLeft", t, heading); case "pawRight": return FrogPaw("pawRight", t, heading);
                case "pawBoth": return FrogPaw("pawBoth", t, heading); case "spinFall": return FrogSpinFall(t);
                case "purr360": return FrogPurr360(t); case "stretch": return FrogStretchAt(t, 0f);
                case "meow": return FrogMeow(t); case "roll": return FrogRoll(t);
            }
            return FrogIdle(t);
        }

        // ================================================================ FLYER (perches when idle; flies when moving)

        private static Pose FlyerBase()
        {
            Pose p = new Pose();
            p.PelX = 0f; p.PelY = 14.5f; p.PelZ = -3.0f;
            p.CheX = 0f; p.CheY = 25.5f; p.CheZ = 2.0f;
            p.HeadX = 0f; p.HeadY = 40.5f; p.HeadZ = 6.5f; p.HeadPitch = 0.02f;
            p.FLx = 13.5f; p.FLy = 18.0f; p.FLz = -2.5f; p.FLc = 0f;
            p.FRx = -13.5f; p.FRy = 18.0f; p.FRz = -2.5f; p.FRc = 0f;
            p.BLx = 6.0f; p.BLy = 0f; p.BLz = 1.5f; p.BLc = 0f;
            p.BRx = -6.0f; p.BRy = 0f; p.BRz = 1.5f; p.BRc = 0f;
            p.EyeOpen = 1f;
            return p;
        }

        public static Pose FlyerIdle(float t)
        {
            Pose p = FlyerBase();
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.CheY += 0.45f * br; p.HeadY += 0.4f * br;
            p.FLx = 13.5f + 0.7f * br; p.FRx = -(13.5f + 0.7f * br);
            p.HeadYaw += 10f * DEG * Bump(t, 0.52f, 0.18f);
            p.HeadRoll += 4f * DEG * Bump(t, 0.52f, 0.20f);
            p.EyeOpen = 1f - Bump(t, 0.24f, 0.035f);
            return p;
        }

        public static Pose FlyerWalk(float t)
        {
            Pose p = FlyerBase();
            float flap = S(TAU * t);
            float sweep = C(TAU * t);
            p.RootY = 22.0f + 3.5f * S(TAU * t - 0.55f);
            p.RootPitch = 0.08f;
            p.ShadowScale = 0.72f - 0.06f * flap;
            p.ShadowAlpha = 0.62f;
            p.PelY = 18.0f; p.PelZ = -8.5f;
            p.CheY = 23.0f; p.CheZ = 5.5f;
            p.HeadY = 33.5f; p.HeadZ = 15.0f; p.HeadPitch = 0.10f;
            // Elliptical soaring wingbeat: never clips shadow on downstroke and reads clearly from every heading.
            p.FLx = 36.0f - 5.0f * (float)Math.Abs(flap);
            p.FLy = 30.0f + 18.0f * flap;
            p.FLz = -4.5f - 6.0f * sweep;
            p.FRx = -p.FLx; p.FRy = p.FLy; p.FRz = p.FLz;
            p.BLx = 5.0f; p.BLy = 11.5f; p.BLz = -8.5f; p.BLc = 0.85f;
            p.BRx = -5.0f; p.BRy = 11.5f; p.BRz = -8.5f; p.BRc = 0.85f;
            return p;
        }

        public static Pose FlyerRun(float t)
        {
            Pose p = FlyerBase();
            float flap = S(2f * TAU * t);
            float sweep = C(2f * TAU * t);
            p.RootY = 26.0f + 4.5f * S(2f * TAU * t - 0.45f);
            p.RootPitch = 0.14f;
            p.ShadowScale = 0.64f;
            p.ShadowAlpha = 0.52f;
            p.PelY = 19.0f; p.PelZ = -10.5f;
            p.CheY = 22.0f; p.CheZ = 6.5f;
            p.HeadY = 31.0f; p.HeadZ = 17.5f; p.HeadPitch = 0.16f;
            p.FLx = 40.0f - 6.0f * (float)Math.Abs(flap);
            p.FLy = 31.0f + 19.0f * flap;
            p.FLz = -5.5f - 6.5f * sweep;
            p.FRx = -p.FLx; p.FRy = p.FLy; p.FRz = p.FLz;
            p.BLx = 4.5f; p.BLy = 13.0f; p.BLz = -10.5f; p.BLc = 0.95f;
            p.BRx = -4.5f; p.BRy = 13.0f; p.BRz = -10.5f; p.BRc = 0.95f;
            return p;
        }

        public static Pose FlyerSit(float t)
        {
            Pose p = FlyerBase();
            p.PelY = 12.0f; p.CheY = 22.0f; p.HeadY = 37.0f; p.HeadYaw = 0.28f;
            p.FLx = 12.8f; p.FLy = 16.0f; p.FRx = -12.8f; p.FRy = 16.0f;
            p.HeadRoll = 3f * DEG * S(TAU * t);
            return p;
        }

        public static Pose FlyerLoading(float t)
        {
            Pose p = FlyerSit(t);
            float a = Win(t, 0.12f, 0.46f, 0.09f), b = Win(t, 0.58f, 0.92f, 0.09f);
            p.HeadRoll += 10f * DEG * a - 10f * DEG * b;
            p.SpinnerAlpha = 1f; p.SpinnerPhase = Frac(t * 3f);
            return p;
        }

        private static Pose FlyerSleepBase()
        {
            Pose p = FlyerBase();
            p.RootSquash = 0.92f;
            p.PelY = 11.0f; p.CheY = 16.0f; p.HeadY = 26.0f; p.HeadZ = 6.0f; p.HeadYaw = 0.42f; p.HeadPitch = 0.24f;
            p.FLx = 12.5f; p.FLy = 13.0f; p.FRx = -12.5f; p.FRy = 13.0f;
            p.BLy = 0f; p.BLz = 0f; p.BRy = 0f; p.BRz = 0f;
            p.EyeOpen = 0f; p.FxZzz = 0.85f;
            return p;
        }

        public static Pose FlyerSleep(float t) { Pose p = FlyerSleepBase(); p.CheY += 0.5f * (0.5f - 0.5f * C(TAU * t)); return p; }
        public static Pose FlyerLieDown(float t) { Pose p = Blend(FlyerSit(0f), FlyerSleepBase(), SS(0.06f, 0.88f, t)); p.EyeOpen = 1f - SS(0.25f, 0.85f, t); p.FxZzz = SS(0.75f, 1f, t) * 0.85f; return p; }
        public static Pose FlyerWake(float t) { Pose p = Blend(FlyerSleepBase(), FlyerIdle(0f), SS(0.15f, 0.85f, t)); p.EyeOpen = SS(0.05f, 0.30f, t); return p; }

        public static Pose FlyerPaw(string side, float t, float heading)
        {
            int mode = side == "pawLeft" ? 1 : side == "pawRight" ? -1 : 0;
            Pose p = FlyerBase();
            float flap = Bump(t, 0.26f, 0.28f);
            p.RootY += 6.0f * flap;
            if (mode >= 0) { p.FLx = 13.5f + 18.0f * flap; p.FLy = 18.0f + 20.0f * flap; p.FLz = 3.0f * flap; }
            if (mode <= 0) { p.FRx = -(13.5f + 18.0f * flap); p.FRy = 18.0f + 20.0f * flap; p.FRz = 3.0f * flap; }
            p.HeadPitch = 0.14f * flap;
            return p;
        }

        public static Pose FlyerStretchAt(float t, float h)
        {
            Pose p = FlyerBase();
            float flap = S(TAU * 3f * t);
            p.RootY = 14.0f + 3.0f * flap;
            p.FLx = 34f; p.FLy = 26f + 14f * flap; p.FLz = 3f;
            p.FRx = -34f; p.FRy = 26f + 14f * flap; p.FRz = 3f;
            p.BLy = 8f; p.BLz = -5f; p.BRy = 8f; p.BRz = -5f;
            p.HeadPitch = 0.08f; p.EyeHappy = 0.4f;
            return p;
        }

        public static Pose FlyerRoll(float t)
        {
            Pose p = FlyerBase();
            p.RootY = 16f;
            p.RootPivotY = 20f;
            p.PelY = 16f; p.PelZ = -2f; p.CheY = 21f; p.CheZ = 1f; p.HeadY = 25f; p.HeadZ = 3f;
            p.FLx = 12f; p.FLy = 16f; p.FRx = -12f; p.FRy = 16f;
            p.BLx = 5f; p.BLy = 9f; p.BLz = -4f; p.BRx = -5f; p.BRy = 9f; p.BRz = -4f;
            p.EyeOpen = 0.55f; p.EyeHappy = 0.65f;
            p.RootPitch = TAU * t;
            return p;
        }

        public static Pose FlyerPurr360(float t)
        {
            Pose p = FlyerBase();
            float e = Win(t, 0.06f, 0.94f, 0.10f), u = Clamp((t - 0.08f) / 0.82f, 0f, 1f);
            p.RootYaw = t >= 0.90f ? TAU : TAU * u;
            p.RootY = (16f + 4f * (float)Math.Abs(S(4f * (float)Math.PI * u))) * e;
            float flap = S(TAU * 6f * u);
            p.FLx = 34f; p.FLy = 26f + 12f * flap; p.FRx = -34f; p.FRy = 26f + 12f * flap;
            p.BLy = 8f * e; p.BRy = 8f * e;
            p.EyeHappy = 0.95f * e; p.FxHearts = e; p.FxPurr = e; p.FxPhase = Frac(t * 3f);
            return p;
        }

        private static Pose[] _flyerFall;
        public static Pose FlyerSpinFall(float t)
        {
            if (_flyerFall == null)
            {
                Pose idle = FlyerBase();
                Pose spin = idle.Clone(); spin.RootY = 12f; spin.FLx = 34f; spin.FLy = 30f; spin.FRx = -34f; spin.FRy = 30f;
                Pose teeter = spin.Clone(); teeter.RootRoll = -24f * DEG;
                Pose back = idle.Clone();
                back.RootRoll = -125f * DEG; back.RootYaw = -0.78f; back.RootY = 6f;
                back.HeadPitch = 0.82f; back.FLx = 26f; back.FLy = 20f; back.FRx = -26f; back.FRy = 20f;
                back.EyeDizzy = 1f; back.EyeOpen = 1f;
                Pose backB = back.Clone(); backB.RootRoll = -121f * DEG;
                Pose getup = idle.Clone(); getup.RootRoll = -28f * DEG;
                _flyerFall = new Pose[] { idle, spin, spin, spin, teeter, back, backB, back, getup, idle, idle };
            }
            Pose p = Keys(t, SmallFallT, _flyerFall);
            float u = Clamp((t - 0.10f) / 0.30f, 0f, 1f);
            p.RootYaw += TAU * 2.5f * (u * u * (3f - 2f * u));
            p.EyeDizzy = SS(0.12f, 0.20f, t) * (1f - SS(0.87f, 0.91f, t));
            p.EyePhase = t < 0.92f ? 3f * t : 0f;
            p.FxStars = SS(0.50f, 0.58f, t) * (1f - SS(0.84f, 0.90f, t));
            p.FxPhase = t < 0.95f ? Frac(t * 3f) : 0f;
            return p;
        }

        public static Pose FlyerMeow(float t)
        {
            Pose p = FlyerBase();
            float e = SS(0.03f, 0.17f, t) * (1f - SS(0.72f, 0.95f, t));
            p.HeadY += 3f * e; p.HeadPitch -= 0.22f * e;
            p.FLx = 13.5f + 14.5f * e; p.FLy = 18f + 12f * e;
            p.FRx = -(13.5f + 14.5f * e); p.FRy = 18f + 12f * e;
            p.MouthOpen = e * 0.9f; p.EyeHappy = SS(0.3f, 0.7f, e); p.FxMeow = e; p.FxLoud = 1f;
            return p;
        }

        private static Pose FlyerPose(string name, float t, float heading)
        {
            switch (name)
            {
                case "idle": return FlyerIdle(t); case "walk": return FlyerWalk(t); case "run": return FlyerRun(t);
                case "sit": return FlyerSit(t); case "loading": return FlyerLoading(t); case "lieDown": return FlyerLieDown(t);
                case "sleep": return FlyerSleep(t); case "wake": return FlyerWake(t);
                case "pawLeft": return FlyerPaw("pawLeft", t, heading); case "pawRight": return FlyerPaw("pawRight", t, heading);
                case "pawBoth": return FlyerPaw("pawBoth", t, heading); case "spinFall": return FlyerSpinFall(t);
                case "purr360": return FlyerPurr360(t); case "stretch": return FlyerStretchAt(t, 0f);
                case "meow": return FlyerMeow(t); case "roll": return FlyerRoll(t);
            }
            return FlyerIdle(t);
        }
    }
}
