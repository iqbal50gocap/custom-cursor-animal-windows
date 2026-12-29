using System;

namespace CatCursorFree
{
    // Original procedural animation clips for the 3D cat rig. Each clip is a pure function of its
    // normalised time t (0..1) and produces a full Pose; the engine layers, blends and pins paws.
    internal static partial class Clips
    {
        public const float TAU = 6.283185307f;
        public const float DEG = 0.017453292f;
        public const float Hit = 0.4f;
        public const float ReachX = 5f, ReachZ = 40f;
        public const float WalkStride = 40f, RunStride = 100f;
        public const float SitAt = 0.42f;
        public const float RiseAt = 0.35f;

        public static float Duration(string name)
        {
            switch (name)
            {
                case "idle": return 4.0f;
                case "walk": return 0.72f;
                case "run": return 0.44f;
                case "sit": return 4.0f;
                case "loading": return 3.2f;
                case "lieDown": return 2.1f;
                case "sleep": return 3.6f;
                case "wake": return 2.8f;
                case "pawLeft": case "pawRight": return 0.42f;
                case "pawBoth": return 0.52f;
                case "spinFall": return 3.6f;
                case "purr360": return 2.6f;
                case "stretch": return 2.8f;
                case "meow": return 1.1f;
                case "roll": return 0.64f;
            }
            return 1f;
        }

        public static bool Loop(string name)
        {
            switch (name)
            {
                case "idle": case "walk": case "run": case "sit": case "loading":
                case "sleep": case "stretch": case "roll":
                    return true;
            }
            return false;
        }

        public static float WalkStrideFor(int species)
        {
            if (species == Species.Rabbit) return 44f;
            if (species == Species.Hamster) return 22f;
            if (species == Species.Bear) return 34f;
            if (species == Species.Giraffe) return 46f;
            if (species == Species.Bird) return 26f;
            if (species == Species.Flyer) return 54f;
            if (species == Species.Frog) return 48f;
            if (species == Species.Swimmer) return 56f;
            if (species == Species.Jelly) return 42f;
            return WalkStride;
        }

        public static float RunStrideFor(int species)
        {
            if (species == Species.Rabbit) return 95f;
            if (species == Species.Hamster) return 48f;
            if (species == Species.Bear) return 76f;
            if (species == Species.Giraffe) return 96f;
            if (species == Species.Bird) return 56f;
            if (species == Species.Flyer) return 110f;
            if (species == Species.Frog) return 98f;
            if (species == Species.Swimmer) return 112f;
            if (species == Species.Jelly) return 86f;
            return RunStride;
        }

        public static float ReachZFor(int species)
        {
            if (species == Species.Rabbit) return 31.5f;
            if (species == Species.Hamster) return 27.5f;
            if (species == Species.Bear) return 34.5f;
            if (species == Species.Giraffe) return 38.0f;
            if (species == Species.Bird) return 24.0f;
            if (species == Species.Flyer) return 26.0f;
            if (species == Species.Frog) return 29.0f;
            if (species == Species.Swimmer) return 34.0f;
            if (species == Species.Jelly) return 28.0f;
            return ReachZ;
        }

        public static float Stride(string name)
        {
            return Stride(name, Species.Cat);
        }

        public static float Stride(string name, int species)
        {
            if (name == "walk") return WalkStrideFor(species);
            if (name == "run") return RunStrideFor(species);
            return 60f;
        }

        // ---------------------------------------------------------------- helpers

        private static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        private static float Mix(float a, float b, float t) { return a + (b - a) * t; }
        private static float S(float rad) { return (float)Math.Sin(rad); }
        private static float C(float rad) { return (float)Math.Cos(rad); }
        private static float Frac(float x) { return x - (float)Math.Floor(x); }
        private static float SS(float a, float b, float x)
        {
            x = Clamp((x - a) / (b - a), 0f, 1f);
            return x * x * (3f - 2f * x);
        }
        // Smooth on/off window: rises over [a, a+f], falls over [b-f, b].
        private static float Win(float t, float a, float b, float f) { return SS(a, a + f, t) * (1f - SS(b - f, b, t)); }
        private static float Bump(float t, float c, float w)
        {
            float d = Math.Abs(t - c) / w;
            return d >= 1f ? 0f : (1f + C(d * (float)Math.PI)) * 0.5f;
        }

        public static float WrapAngle(float a)
        {
            while (a > (float)Math.PI) a -= TAU;
            while (a < -(float)Math.PI) a += TAU;
            return a;
        }

        // Blend pose a toward pose b by k (0..1); angles take the short way round.
        public static Pose Blend(Pose a, Pose b, float k)
        {
            int n = PoseReflect.Fields.Length;
            float[] fa = new float[n], fb = new float[n];
            PoseReflect.Read(a, fa); PoseReflect.Read(b, fb);
            for (int i = 0; i < n; i++)
            {
                float d = fb[i] - fa[i];
                if (PoseReflect.Wrap[i]) d = WrapAngle(d);
                fa[i] += d * k;
            }
            Pose o = new Pose();
            PoseReflect.Write(o, fa);
            return o;
        }

        // Foot cycle: stance sweeps straight back by stride, swing lifts and returns.
        private static void Foot(float ph, float stride, float duty, float lift, out float z, out float y, out float curl)
        {
            ph = Frac(ph);
            if (ph < duty)
            {
                z = stride * duty * 0.5f - stride * ph;
                y = 0f; curl = 0f;
                return;
            }
            float u = (ph - duty) / (1f - duty), h = 1f - duty, m = -stride * h;
            float u2 = u * u, u3 = u2 * u;
            z = (2f * u3 - 3f * u2 + 1f) * (-stride * duty * 0.5f) + (u3 - 2f * u2 + u) * m
                + (3f * u2 - 2f * u3) * (stride * duty * 0.5f) + (u3 - u2) * m;
            y = lift * (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 0.85)), 1.25);
            curl = 0.35f * S((float)Math.PI * u);
        }

        // ---------------------------------------------------------------- idle

        public static Pose Idle(float t)
        {
            Pose p = new Pose();
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.PelY += 0.3f * br; p.CheY += 0.5f * br; p.HeadY += 0.45f * br;
            p.HeadPitch -= 0.025f * br;
            p.TailLift = 52f * DEG + 4f * DEG * S(TAU * t);
            p.TailCurlUp = 48f * DEG + 8f * DEG * S(TAU * t + 0.7f);
            p.TailCurlSide = 0.22f * S(TAU * t);
            p.TailWave = 0.16f; p.TailPhase = TAU * 2f * t;
            float fl = Bump(t, 0.545f, 0.022f) + 0.7f * Bump(t, 0.60f, 0.022f);
            p.EarLPitch += 24f * DEG * fl; p.EarLSplay += 30f * DEG * fl;
            p.HeadYaw += 5f * DEG * Bump(t, 0.62f, 0.2f);
            p.HeadRoll += 3.5f * DEG * Bump(t, 0.62f, 0.22f);
            p.EyeOpen = 1f;
            return p;
        }

        // ---------------------------------------------------------------- gait

        public static Pose Walk(float t)
        {
            Pose p = new Pose();
            float liftF = 10.5f, liftB = 9f;
            float z, y, c;
            Foot(t - 0.00f, WalkStride, 0.62f, liftB, out z, out y, out c); p.BLz = -17f + z; p.BLy = y; p.BLc = c;
            Foot(t - 0.25f, WalkStride, 0.62f, liftF, out z, out y, out c); p.FLz = 17f + z; p.FLy = y; p.FLc = c;
            Foot(t - 0.50f, WalkStride, 0.62f, liftB, out z, out y, out c); p.BRz = -17f + z; p.BRy = y; p.BRc = c;
            Foot(t - 0.75f, WalkStride, 0.62f, liftF, out z, out y, out c); p.FRz = 17f + z; p.FRy = y; p.FRc = c;
            float b = S(2f * TAU * t - 0.5f);
            p.PelY = 27.8f + 0.7f * b; p.CheY = 29.3f + 0.6f * S(2f * TAU * t - 1.0f);
            p.PelRoll = 5.5f * DEG * C(TAU * t - 0.31f);
            p.CheRoll = 4.5f * DEG * C(TAU * t - 0.56f);
            p.CheX = 1.0f * S(TAU * t);
            p.HeadY = 52.5f - 0.5f * b; p.HeadZ = 23f - 0.6f * C(2f * TAU * t);
            p.HeadRoll = -2.5f * DEG * C(TAU * t - 0.6f);
            p.HeadYaw = 3.5f * DEG * S(TAU * t);
            p.HeadPitch = 0.02f + 0.03f * S(2f * TAU * t);
            p.TailLift = 46f * DEG + 6f * DEG * S(TAU * t);
            p.TailCurlUp = 44f * DEG + 8f * DEG * S(TAU * t + 0.4f);
            p.TailSide = 0.16f * S(TAU * t - 0.2f);
            p.TailWave = 0.3f; p.TailPhase = TAU * 2f * t;
            return p;
        }

        public static Pose Run(float t)
        {
            Pose p = new Pose();
            float z, y, c;
            Foot(t - 0.00f, RunStride, 0.27f, 12f, out z, out y, out c); p.BLz = -17f + z; p.BLy = y; p.BLc = c;
            Foot(t - 0.07f, RunStride, 0.27f, 12f, out z, out y, out c); p.BRz = -17f + z; p.BRy = y; p.BRc = c;
            Foot(t - 0.43f, RunStride, 0.27f, 13f, out z, out y, out c); p.FRz = 17f + z; p.FRy = y; p.FRc = c;
            Foot(t - 0.51f, RunStride, 0.27f, 13f, out z, out y, out c); p.FLz = 17f + z; p.FLy = y; p.FLc = c;
            float ext = C(TAU * t - 0.36f * TAU);
            float air = 0.5f + 0.5f * C(2f * TAU * t - 0.74f * TAU);
            p.PelY = 26.5f + 1.6f * air - 1.2f * ext; p.PelZ = -17f - 1.5f * ext;
            p.CheY = 27.5f + 1.8f * air + 1.4f * ext; p.CheZ = 14.5f + 2.0f * ext;
            p.PelRoll = 7f * DEG * C(TAU * t - 0.2f); p.CheRoll = 6f * DEG * C(TAU * t - 0.45f);
            p.HeadY = 50.5f + 1.2f * air; p.HeadZ = 24f + 1.8f * ext; p.HeadPitch = 0.12f - 0.06f * ext;
            p.EarLPitch = 20f * DEG; p.EarRPitch = 20f * DEG;
            p.EarLSplay = 0.26f; p.EarRSplay = 0.26f;
            p.TailLift = 64f * DEG + 6f * DEG * S(TAU * t); p.TailCurlUp = 6f * DEG + 8f * DEG * S(TAU * t + 0.5f);
            p.TailWave = 0.35f; p.TailPhase = TAU * 2f * t;
            return p;
        }

        // ---------------------------------------------------------------- rest

        private static Pose SitBase()
        {
            Pose p = new Pose();
            p.PelY = 14.5f; p.PelZ = -6f; p.PelX = 0f;
            p.CheY = 33f; p.CheZ = 3.5f;
            p.HeadY = 61.5f; p.HeadZ = 12f; p.HeadYaw = 0.46f; p.HeadRoll = 0.15f; p.HeadPitch = -0.03f;
            p.FLx = 8.5f; p.FLy = 0f; p.FLz = 12.5f; p.FLc = 0f;
            p.FRx = -8.5f; p.FRy = 0f; p.FRz = 12.5f; p.FRc = 0f;
            p.BLx = 12f; p.BLy = 0f; p.BLz = -8f; p.BLc = 0.35f;
            p.BRx = -12f; p.BRy = 0f; p.BRz = -8f; p.BRc = 0.35f;
            p.TailLift = 3f * DEG; p.TailSide = 1.05f; p.TailCurlSide = 1.45f; p.TailCurlUp = 0.2f; p.TailGround = 1f;
            p.EarLPitch = 0f; p.EarRPitch = 0f;
            return p;
        }

        public static Pose Sit(float t)
        {
            Pose p = SitBase();
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.CheY += 0.45f * br; p.HeadY += 0.4f * br;
            p.HeadRoll += 2.5f * DEG * S(TAU * t);
            p.HeadYaw += 3f * DEG * S(TAU * t + 0.8f);
            float fl = Bump(t, 0.70f, 0.025f);
            p.EarRPitch += 14f * DEG * fl; p.EarRSplay += 22f * DEG * fl;
            float fl2 = Bump(t, 0.24f, 0.025f);
            p.EarLPitch += 10f * DEG * fl2; p.EarLSplay += 16f * DEG * fl2;
            p.TailWave = 0.08f; p.TailPhase = TAU * 2f * t;
            p.TailCurlSide += 0.05f * S(TAU * 2f * t);
            return p;
        }

        private static Pose SleepBase()
        {
            Pose p = new Pose();
            p.PelX = 0f; p.PelY = 12f; p.PelZ = -14f; p.PelRoll = 0.12f;
            p.CheX = 0f; p.CheY = 12.5f; p.CheZ = 8f;
            p.HeadX = 4.5f; p.HeadY = 13.2f; p.HeadZ = 23f; p.HeadYaw = 0.72f; p.HeadPitch = 0.2f; p.HeadRoll = 0.22f;
            p.EarLPitch = 8f * DEG; p.EarRPitch = 8f * DEG; p.EarLSplay = 0.16f; p.EarRSplay = 0.16f;
            p.FLx = 8f; p.FLy = 1.5f; p.FLz = 21f; p.FLc = 0.55f;
            p.FRx = -8f; p.FRy = 1.5f; p.FRz = 21f; p.FRc = 0.55f;
            p.BLx = 11f; p.BLy = 0f; p.BLz = -13f; p.BLc = 0.55f;
            p.BRx = -11f; p.BRy = 0f; p.BRz = -13f; p.BRc = 0.55f;
            p.TailLift = 2f * DEG; p.TailSide = 1.25f; p.TailCurlUp = 0.35f; p.TailCurlSide = 2.3f; p.TailGround = 1f;
            p.EyeOpen = 0f; p.EyeHappy = 0f; p.FxZzz = 0.85f;
            return p;
        }

        public static Pose Sleep(float t)
        {
            Pose p = SleepBase();
            float br = 0.5f - 0.5f * C(TAU * t);
            p.CheY += 0.55f * br; p.PelY += 0.3f * br; p.HeadY += 0.25f * br;
            p.HeadRoll += 1.5f * DEG * S(TAU * t + 0.5f);
            float fl = Bump(t, 0.72f, 0.03f) + 0.6f * Bump(t, 0.79f, 0.03f);
            p.EarLSplay += 26f * DEG * fl; p.EarLPitch += 12f * DEG * fl;
            p.TailWave = 0.05f; p.TailPhase = TAU * t;
            p.TailCurlSide += 0.08f * S(TAU * t);
            return p;
        }

        public static Pose LieDown(float t)
        {
            Pose a = Sit(0f), b = SleepBase();
            float k = SS(0.06f, 0.88f, t);
            Pose p = Blend(a, b, k);
            // head stays up while the body drops, then settles last
            float hk = SS(0.28f, 0.95f, t);
            p.HeadY = Mix(61.5f, 13.2f, hk); p.HeadZ = Mix(12f, 23f, hk);
            p.HeadX = Mix(0f, 4.5f, hk); p.HeadYaw = Mix(0.46f, 0.72f, hk);
            p.HeadPitch = Mix(-0.03f, 0.2f, hk); p.HeadRoll = Mix(0.15f, 0.22f, hk);
            p.EyeOpen = 1f - SS(0.25f, 0.85f, t);
            p.FxZzz = SS(0.75f, 1f, t) * 0.85f;
            p.FxPhase = t;
            return p;
        }

        public static Pose Wake(float t)
        {
            Pose sleep = SleepBase(), idle = Idle(0f);
            // first a peek with the head still low, then push up, bow into a stretch and stand.
            Pose peek = sleep.Clone();
            peek.HeadY = 22f; peek.HeadZ = 22f; peek.HeadX = 3f; peek.HeadYaw = 0.35f;
            peek.HeadPitch = 0.05f; peek.HeadRoll = 0.1f; peek.EyeOpen = 0.55f; peek.FxZzz = 0f;
            float a = SS(0.04f, 0.24f, t);
            Pose p = Blend(sleep, peek, a);
            p.EyeOpen = SS(0.05f, 0.28f, t);
            p.FxZzz = (1f - SS(0.02f, 0.16f, t)) * 0.85f;
            float b = SS(0.24f, 0.62f, t);
            p = Blend(p, idle, b);
            float bow = Win(t, 0.34f, 0.86f, 0.16f);
            p.PelY += 4f * bow; p.PelZ -= 2f * bow;
            p.CheY -= 10f * bow; p.CheZ += 3f * bow;
            p.HeadY -= 19f * bow; p.HeadZ += 2f * bow; p.HeadPitch += 0.3f * bow;
            p.FLz += 20f * bow; p.FRz += 20f * bow; p.FLy += 1.5f * bow; p.FRy += 1.5f * bow;
            p.BLz -= 3f * bow; p.BRz -= 3f * bow;
            p.TailLift += 42f * DEG * bow; p.TailCurlUp -= 30f * DEG * bow;
            p.EarLPitch += 10f * DEG * bow; p.EarRPitch += 10f * DEG * bow;
            float quiver = Win(t, 0.44f, 0.66f, 0.05f) * S(t * 230f);
            p.TailCurlSide += 0.12f * quiver;
            p.HeadRoll += 0.05f * Win(t, 0.3f, 0.7f, 0.1f) * S(t * 24f);
            return p;
        }

        public static Pose Loading(float t)
        {
            Pose p = Sit(t);
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.CheY += 0.3f * br;
            float a = Win(t, 0.12f, 0.46f, 0.09f), b = Win(t, 0.58f, 0.92f, 0.09f);
            p.HeadRoll += 10f * DEG * a - 9f * DEG * b;
            p.HeadX += 1.6f * a - 1.4f * b;
            p.EarLPitch += 8f * DEG * Bump(t, 0.34f, 0.04f);
            p.EarRPitch += 8f * DEG * Bump(t, 0.78f, 0.04f);
            p.EyeOpen = 0.9f; p.SpinnerAlpha = 1f;
            p.SpinnerPhase = Frac(t * 3f);
            return p;
        }

        // ---------------------------------------------------------------- paws

        public static Pose Paw(string side, float t, float heading)
        {
            int mode = side == "pawLeft" ? 1 : side == "pawRight" ? -1 : 0;
            Pose p = Idle(0f);
            float raise = Bump(t, 0.22f, 0.26f);
            float hit = Win(t, 0.16f, 0.88f, 0.2f);
            float press = Win(t, 0.3f, 0.68f, 0.12f);
            // twist the body so the striking paw clears the silhouette on either facing
            float near = mode == 0 ? 0f : (heading >= -0.75f || heading <= -2.4f ? 1f : -1f);
            float twist = (mode == 0 ? 0.18f : 0.24f * near) * (raise * 0.7f - hit * 0.5f);
            p.RootYaw = twist;
            p.CheRoll += (mode == 0 ? 0f : mode * 0.12f * (raise * 0.8f - hit * 0.5f));
            p.PelY -= 1.6f * hit; p.PelZ -= 1.2f * hit;
            p.CheY -= 4.2f * hit + 0.6f * press; p.CheZ += 2.0f * hit;
            p.HeadY -= 8.5f * hit; p.HeadZ += 2.0f * hit; p.HeadPitch += 0.26f * hit;
            p.HeadX += 1.5f * mode * hit;
            p.EarLPitch += 20f * DEG * hit; p.EarRPitch += 20f * DEG * hit;
            p.EarLSplay += 10f * DEG * hit; p.EarRSplay += 10f * DEG * hit;
            p.TailLift = 58f * DEG + 14f * DEG * hit; p.TailCurlUp = 40f * DEG;
            p.TailWave = 0.2f; p.TailPhase = TAU * 2f * t;
            if (mode >= 0)
            {
                p.FLx = 7f - 1.5f * hit; p.FLy = 16f * raise * (1f - 0.85f * hit); p.FLz = 16f + 25f * hit; p.FLc = 0.18f * raise;
            }
            if (mode <= 0)
            {
                p.FRx = -7f + 1.5f * hit; p.FRy = 16f * raise * (1f - 0.85f * hit); p.FRz = 16f + 25f * hit; p.FRc = 0.18f * raise;
            }
            if (mode == 0)
            {
                p.FLx = 7f; p.FRx = -7f; p.FLz = p.FRz = 16f + 22f * hit;
            }
            p.EyeLookY = 0.15f * hit;
            return p;
        }

        // Layered over the body while a button is held: chest low, rump and tail high, arms out to the pointer.
        public static Pose StretchAt(float t, float h)
        {
            float u = Clamp(h / 34f, 0f, 1f);
            float br = 0.5f - 0.5f * C(TAU * 2f * t), pull = 0.5f - 0.5f * C(TAU * t);
            Pose p = Idle(0f);
            p.PelX = 0f; p.PelY = 32f - 2f * u; p.PelZ = -20f - 1.5f * pull;
            p.CheX = 0f; p.CheY = 15.5f + 8f * u + 0.6f * br; p.CheZ = 11f - pull;
            p.HeadX = 0f; p.HeadY = 32f + 25f * u + 0.8f * br; p.HeadZ = 25f; p.HeadPitch = 0.06f - 0.22f * u;
            p.HeadYaw = 3f * DEG * S(TAU * t);
            p.EarLPitch = 14f * DEG; p.EarRPitch = 14f * DEG; p.EarLSplay = 0.14f; p.EarRSplay = 0.14f;
            p.TailLift = 72f * DEG; p.TailCurlUp = 34f * DEG; p.TailSide = 0.2f * S(TAU * t);
            p.TailCurlSide = 0.55f + 0.25f * S(TAU * t + 0.5f);
            p.TailWave = 0.22f; p.TailPhase = TAU * 2f * t;
            p.FLx = 6.5f - 0.5f * u; p.FLy = h; p.FLz = ReachZ; p.FLc = 0f;
            p.FRx = -(6.5f - 0.5f * u); p.FRy = h; p.FRz = ReachZ; p.FRc = 0f;
            p.BLx = 10f; p.BLz = -22f; p.BLc = 0f;
            p.BRx = -10f; p.BRz = -22f; p.BRc = 0f;
            p.EyeOpen = 1f - Bump(t, 0.5f, 0.05f);
            p.EyeHappy = 0.35f;
            return p;
        }

        // ---------------------------------------------------------------- roll

        private static Pose Ball()
        {
            Pose p = new Pose();
            p.RootPivotY = 22f;
            p.PelX = 0f; p.PelY = 18f; p.PelZ = -10f; p.PelRoll = 0f;
            p.CheX = 0f; p.CheY = 26f; p.CheZ = 0f;
            p.HeadX = 0f; p.HeadY = 21f; p.HeadZ = 14f; p.HeadPitch = 0.56f; p.HeadYaw = 0f; p.HeadRoll = 0f;
            p.FLx = 7f; p.FLy = 3f; p.FLz = 6f; p.FLc = 1f;
            p.FRx = -7f; p.FRy = 3f; p.FRz = 6f; p.FRc = 1f;
            p.BLx = 9f; p.BLy = 2f; p.BLz = -2f; p.BLc = 1f;
            p.BRx = -9f; p.BRy = 2f; p.BRz = -2f; p.BRc = 1f;
            p.TailLift = -2.0f; p.TailCurlUp = -2.1f; p.TailGround = 0f; p.TailSide = 0f; p.TailCurlSide = 0f;
            p.EarLPitch = 10f * DEG; p.EarRPitch = 10f * DEG; p.EarLSplay = 0.05f; p.EarRSplay = 0.05f;
            p.EyeOpen = 0.55f; p.EyeHappy = 0.6f;
            return p;
        }

        public static Pose Roll(float t)
        {
            Pose p = Ball();
            float a = TAU * t;
            p.RootPitch = a;
            float under = (float)Math.Pow(0.5 + 0.5 * C(a - 130f * DEG), 1.5);
            p.EarLPitch = p.EarRPitch = (10f + 85f * under) * DEG;
            p.RootY = 2f * under;
            p.ShadowScale = 1f - 0.06f * under;
            p.EyeDizzy = 0f;
            return p;
        }

        // ---------------------------------------------------------------- purr and turn

        public static Pose Purr360(float t)
        {
            Pose idle = Idle(0f);
            Pose down = idle.Clone();
            down.CheY = 27f; down.HeadY = 49f; down.HeadPitch = 6f * DEG; down.PelY = 26f; down.TailLift = 60f * DEG;
            Pose proud = idle.Clone();
            proud.CheY = 32f; proud.CheZ = 14f; proud.PelY = 29.5f; proud.HeadY = 57f; proud.HeadZ = 22f; proud.HeadPitch = -7f * DEG;
            proud.TailLift = 88f * DEG; proud.TailCurlUp = 8f * DEG;
            Pose p;
            if (t < 0.07f) p = Blend(idle, down, SS(0f, 0.07f, t));
            else if (t < 0.17f) p = Blend(down, proud, SS(0.07f, 0.17f, t));
            else if (t < 0.84f) p = proud.Clone();
            else if (t < 0.93f) p = Blend(proud, idle, SS(0.84f, 0.93f, t));
            else p = Blend(idle, Idle(0f), SS(0.93f, 1f, t));
            float e = Win(t, 0.07f, 0.95f, 0.1f);
            float u = Clamp((t - 0.09f) / 0.8f, 0f, 1f);
            float s = 0.16f, r;
            if (u < s) r = u * u / (2f * s);
            else if (u > 1f - s) r = (1f - s) - (1f - u) * (1f - u) / (2f * s);
            else r = u - s * 0.5f;
            float yaw = TAU * r / (1f - s);
            p.RootYaw = t >= 0.89f ? TAU : yaw;
            float steps = 6f, ph = yaw / TAU * steps;
            float hop = 0.5f - 0.5f * C(ph * TAU - 0.05f);
            p.CheY += 1.9f * e * hop; p.PelY += 1.6f * e * (0.5f - 0.5f * C(ph * TAU - 0.12f));
            p.HeadY += 2.0f * e * (0.5f - 0.5f * C(ph * TAU - 0.16f));
            // little trot: diagonal paws lift with each half step
            float q1 = Math.Max(0f, S(ph * TAU)), q2 = Math.Max(0f, -S(ph * TAU));
            p.FLz += 3.5f * e * S(ph * TAU); p.FLy += 6.5f * e * q1; p.FLc = Math.Max(p.FLc, 0.5f * e * q1);
            p.BRz -= 3.5f * e * S(ph * TAU); p.BRy += 6.5f * e * q1; p.BRc = Math.Max(p.BRc, 0.5f * e * q1);
            p.FRz -= 3.5f * e * S(ph * TAU); p.FRy += 6.5f * e * q2; p.FRc = Math.Max(p.FRc, 0.5f * e * q2);
            p.BLz += 3.5f * e * S(ph * TAU); p.BLy += 6.5f * e * q2; p.BLc = Math.Max(p.BLc, 0.5f * e * q2);
            p.HeadRoll += 7f * DEG * e * S(ph * TAU - 0.1f);
            p.HeadYaw += 14f * DEG * e * S(ph * TAU + 0.4f) * 0.5f;
            p.CheRoll += 4f * DEG * e * S(ph * TAU);
            p.PelRoll -= 4f * DEG * e * S(ph * TAU);
            p.TailWave = 0.3f; p.TailPhase = yaw * 2f + t * 4f;
            p.EyeHappy = 0.6f * e;
            p.MouthOpen = 0.4f * e;
            p.FxPurr = e;
            p.FxPhase = Frac(t * 4f);
            return p;
        }

        // ---------------------------------------------------------------- spin and fall

        private static Pose Keys(float t, float[] ts, Pose[] ps)
        {
            int n = ts.Length;
            if (t <= ts[0]) return ps[0].Clone();
            if (t >= ts[n - 1]) return ps[n - 1].Clone();
            for (int i = 0; i < n - 1; i++)
            {
                if (t <= ts[i + 1])
                {
                    float k = SS(ts[i], ts[i + 1], t);
                    return Blend(ps[i], ps[i + 1], k);
                }
            }
            return ps[n - 1].Clone();
        }

        private static readonly float[] FallT = new float[] { 0f, 0.06f, 0.14f, 0.38f, 0.45f, 0.53f, 0.60f, 0.67f, 0.84f, 0.90f, 0.955f, 1f };
        private static Pose[] _fall;
        private static Pose[] FallKeys()
        {
            if (_fall != null) return _fall;
            Pose idle = Idle(0f);
            Pose wind = idle.Clone();
            wind.CheY = 26f; wind.PelY = 25.5f; wind.HeadY = 48f; wind.HeadPitch = 0.1f; wind.TailLift = 60f * DEG;
            wind.EarLPitch = 16f * DEG; wind.EarRPitch = 16f * DEG; wind.EyeOpen = 0.7f;
            Pose spin = idle.Clone();
            spin.CheY = 30.5f; spin.CheZ = 14f; spin.PelY = 29.5f; spin.HeadY = 56f; spin.HeadZ = 22f;
            spin.FLx = 13f; spin.FRx = -13f; spin.BLx = 13f; spin.BRx = -13f;
            spin.TailLift = 70f * DEG; spin.TailCurlUp = 10f * DEG;
            Pose wide = spin.Clone();
            Pose teeterA = wide.Clone();
            teeterA.RootRoll = -10f * DEG; teeterA.CheX = 6f; teeterA.CheY = 24f; teeterA.PelX = 3f; teeterA.PelY = 22f;
            teeterA.HeadX = 11f; teeterA.HeadY = 45f; teeterA.HeadRoll = -0.3f; teeterA.HeadPitch = 0.06f;
            teeterA.EyeOpen = 0.8f;
            Pose teeterB = wide.Clone();
            teeterB.RootRoll = 13f * DEG; teeterB.RootYaw = -0.17f; teeterB.CheX = -6f; teeterB.CheY = 25f; teeterB.PelX = -4f; teeterB.PelY = 22f;
            teeterB.HeadX = -12f; teeterB.HeadY = 46f; teeterB.HeadRoll = 0.34f; teeterB.HeadPitch = 0.04f;
            teeterB.EyeOpen = 0.8f;
            Pose side = wide.Clone();
            side.RootRoll = 90f * DEG; side.RootYaw = -0.5f; side.RootX = 12f; side.RootZ = 4f; side.RootY = 4f;
            side.CheY = 25f; side.CheZ = 10f; side.PelY = 24f; side.HeadY = 34f; side.HeadPitch = 0.7f;
            side.HeadRoll = 0.3f; side.HeadYaw = -0.2f;
            side.FLx = 22f; side.FLy = 10f; side.FLz = 14f; side.FRx = -18f; side.FRy = 14f; side.FRz = 10f;
            side.BLx = 22f; side.BLy = 8f; side.BLz = -16f; side.BRx = -20f; side.BRy = 8f; side.BRz = -18f;
            side.TailLift = 20f * DEG; side.TailSide = 0.6f; side.TailGround = 1f;
            side.EarLPitch = 30f * DEG; side.EarRPitch = 30f * DEG;
            side.EyeDizzy = 1f; side.EyeOpen = 1f; side.EyeHappy = 0f;
            Pose lie = side.Clone();
            lie.RootRoll = 152f * DEG; lie.RootYaw = -0.58f; lie.RootX = 8f; lie.RootZ = 5f; lie.RootY = 3f;
            lie.HeadY = 36f; lie.HeadPitch = 0.9f; lie.HeadRoll = 0.4f;
            lie.FLy = 16f; lie.FRy = 4f; lie.BLy = 4f; lie.BRy = 16f;
            lie.FLz = 18f; lie.BRz = -24f;
            lie.EyeDizzy = 1f;
            Pose flop = lie.Clone();
            flop.RootRoll = 160f * DEG; flop.RootY = 6f; flop.HeadPitch = 0.82f;
            Pose getup = idle.Clone();
            getup.RootRoll = 32f * DEG; getup.RootYaw = -0.24f; getup.RootX = 4f; getup.RootY = 2f;
            getup.CheY = 18f; getup.PelY = 17f; getup.HeadY = 37f; getup.HeadZ = 21f; getup.HeadPitch = 0.24f;
            getup.HeadRoll = 0.1f; getup.FLx = 12f; getup.FRx = -12f; getup.BLz = -19f; getup.BRz = -19f;
            getup.TailLift = 30f * DEG; getup.EyeOpen = 0.85f;
            Pose stand = idle.Clone();
            stand.CheY = 25f; stand.PelY = 23.5f; stand.HeadY = 46f; stand.HeadPitch = 0.08f;
            stand.FLx = 11f; stand.FRx = -11f; stand.EyeOpen = 0.95f;
            _fall = new Pose[] { idle, wind, spin, spin, teeterA, teeterB, side, flop, lie, getup, stand, idle };
            return _fall;
        }

        public static Pose SpinFall(float t)
        {
            Pose p = Keys(t, FallT, FallKeys());
            float e = Win(t, 0.07f, 0.43f, 0.05f);
            float u = Clamp((t - 0.12f) / (0.42f - 0.12f), 0f, 1f);
            float whirl = TAU * 2.5f * (u * u * (3f - 2f * u));
            p.RootYaw += whirl;
            // scrambling paws and minor wobble while whirling
            float q = S(t * 60f) * 0.5f + 0.5f;
            p.FLy += 5f * e * q; p.BLy += 5f * e * (1f - q);
            p.FRy += 5f * e * (1f - q); p.BRy += 5f * e * q;
            p.RootRoll += 6f * DEG * e * S(u * 3f * (float)Math.PI);
            p.HeadRoll += 9f * DEG * e * S(u * 3f * (float)Math.PI - 0.12f);
            p.TailWave = 0.5f * e; p.TailPhase = t * 30f;
            // dazed: paws wave, head lolls
            float d = Win(t, 0.64f, 0.85f, 0.05f), w = (t - 0.64f) / 0.115f;
            p.FLz += 3.5f * d * S(w * 6f); p.BLz += 3f * d * S(w * 6f - 0.3f);
            p.FRz += 2f * d * S(w * 6f - 0.5f); p.BRy += 2f * d * S(w * 6f - 0.2f);
            p.HeadRoll += 7f * DEG * d * S(w * 3f);
            p.TailCurlUp += 40f * DEG * Bump(t, 0.745f, 0.05f);
            p.EyeDizzy = SS(0.12f, 0.2f, t) * (1f - SS(0.885f, 0.9f, t));
            p.EyeOpen = 1f;
            p.EyePhase = t < 0.92f ? 3f * t : 0f;
            p.FxStars = SS(0.52f, 0.6f, t) * (1f - SS(0.85f, 0.9f, t));
            p.FxPhase = t < 0.95f ? Frac(t * 3f) : 0f;
            return p;
        }

        // ---------------------------------------------------------------- meow

        public static Pose Meow(float t)
        {
            Pose p = Idle(0f);
            float e = SS(0.03f, 0.17f, t) * (1f - SS(0.72f, 0.95f, t));
            p.PelY -= 1.5f * e; p.CheY += 3f * e; p.CheZ += 1.5f * e;
            p.HeadY += 6f * e; p.HeadZ += 3f * e; p.HeadPitch -= 0.33f * e;
            p.EarLPitch += 20f * DEG * e; p.EarRPitch += 20f * DEG * e;
            p.EarLSplay += 16f * DEG * e; p.EarRSplay += 16f * DEG * e;
            p.TailLift += 16f * DEG * e; p.TailCurlUp -= 22f * DEG * e;
            p.MouthOpen = Math.Max(p.MouthOpen, e * 0.9f);
            p.HeadX += 0.5f * e * S(t * 67f); p.HeadRoll += 2f * DEG * e * S(t * 53f);
            p.EyeHappy = Math.Max(p.EyeHappy, SS(0.3f, 0.7f, e));
            p.FxMeow = e; p.FxLoud = 1f;
            return p;
        }

        public static Pose Idle(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitIdle(t);
            if (species == Species.Hamster) return HamsterIdle(t);
            if (species == Species.Bear) return BearIdle(t);
            if (species == Species.Giraffe) return GiraffeIdle(t);
            if (species == Species.Bird) return BirdIdle(t);
            if (species == Species.Flyer) return FlyerIdle(t);
            if (species == Species.Frog) return FrogIdle(t);
            if (species == Species.Swimmer) return SwimmerIdle(t);
            if (species == Species.Jelly) return JellyIdle(t);
            return Idle(t);
        }

        public static Pose Walk(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitWalk(t);
            if (species == Species.Hamster) return HamsterWalk(t);
            if (species == Species.Bear) return BearWalk(t);
            if (species == Species.Giraffe) return GiraffeWalk(t);
            if (species == Species.Bird) return BirdWalk(t);
            if (species == Species.Flyer) return FlyerWalk(t);
            if (species == Species.Frog) return FrogWalk(t);
            if (species == Species.Swimmer) return SwimmerWalk(t);
            if (species == Species.Jelly) return JellyWalk(t);
            return Walk(t);
        }

        public static Pose Run(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitRun(t);
            if (species == Species.Hamster) return HamsterRun(t);
            if (species == Species.Bear) return BearRun(t);
            if (species == Species.Giraffe) return GiraffeRun(t);
            if (species == Species.Bird) return BirdRun(t);
            if (species == Species.Flyer) return FlyerRun(t);
            if (species == Species.Frog) return FrogRun(t);
            if (species == Species.Swimmer) return SwimmerRun(t);
            if (species == Species.Jelly) return JellyRun(t);
            return Run(t);
        }

        public static Pose Sit(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitSit(t);
            if (species == Species.Hamster) return HamsterSit(t);
            if (species == Species.Bear) return BearSit(t);
            if (species == Species.Giraffe) return GiraffeSit(t);
            if (species == Species.Bird) return BirdSit(t);
            if (species == Species.Flyer) return FlyerSit(t);
            if (species == Species.Frog) return FrogSit(t);
            if (species == Species.Swimmer) return SwimmerSit(t);
            if (species == Species.Jelly) return JellySit(t);
            return Sit(t);
        }

        public static Pose Loading(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitLoading(t);
            if (species == Species.Hamster) return HamsterLoading(t);
            if (species == Species.Bear) return BearLoading(t);
            if (species == Species.Giraffe) return GiraffeLoading(t);
            if (species == Species.Bird) return BirdLoading(t);
            if (species == Species.Flyer) return FlyerLoading(t);
            if (species == Species.Frog) return FrogLoading(t);
            if (species == Species.Swimmer) return SwimmerLoading(t);
            if (species == Species.Jelly) return JellyLoading(t);
            return Loading(t);
        }

        public static Pose LieDown(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitLieDown(t);
            if (species == Species.Hamster) return HamsterLieDown(t);
            if (species == Species.Bear) return BearLieDown(t);
            if (species == Species.Giraffe) return GiraffeLieDown(t);
            if (species == Species.Bird) return BirdLieDown(t);
            if (species == Species.Flyer) return FlyerLieDown(t);
            if (species == Species.Frog) return FrogLieDown(t);
            if (species == Species.Swimmer) return SwimmerLieDown(t);
            if (species == Species.Jelly) return JellyLieDown(t);
            return LieDown(t);
        }

        public static Pose Sleep(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitSleep(t);
            if (species == Species.Hamster) return HamsterSleep(t);
            if (species == Species.Bear) return BearSleep(t);
            if (species == Species.Giraffe) return GiraffeSleep(t);
            if (species == Species.Bird) return BirdSleep(t);
            if (species == Species.Flyer) return FlyerSleep(t);
            if (species == Species.Frog) return FrogSleep(t);
            if (species == Species.Swimmer) return SwimmerSleep(t);
            if (species == Species.Jelly) return JellySleep(t);
            return Sleep(t);
        }

        public static Pose Wake(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitWake(t);
            if (species == Species.Hamster) return HamsterWake(t);
            if (species == Species.Bear) return BearWake(t);
            if (species == Species.Giraffe) return GiraffeWake(t);
            if (species == Species.Bird) return BirdWake(t);
            if (species == Species.Flyer) return FlyerWake(t);
            if (species == Species.Frog) return FrogWake(t);
            if (species == Species.Swimmer) return SwimmerWake(t);
            if (species == Species.Jelly) return JellyWake(t);
            return Wake(t);
        }

        public static Pose Paw(string side, float t, float heading, int species)
        {
            if (species == Species.Rabbit) return RabbitPaw(side, t, heading);
            if (species == Species.Hamster) return HamsterPaw(side, t, heading);
            if (species == Species.Bear) return BearPaw(side, t, heading);
            if (species == Species.Giraffe) return GiraffePaw(side, t, heading);
            if (species == Species.Bird) return BirdPaw(side, t, heading);
            if (species == Species.Flyer) return FlyerPaw(side, t, heading);
            if (species == Species.Frog) return FrogPaw(side, t, heading);
            if (species == Species.Swimmer) return SwimmerPaw(side, t, heading);
            if (species == Species.Jelly) return JellyPaw(side, t, heading);
            return Paw(side, t, heading);
        }

        public static Pose StretchAt(float t, float h, int species)
        {
            if (species == Species.Rabbit) return RabbitStretchAt(t, h);
            if (species == Species.Hamster) return HamsterStretchAt(t, h);
            if (species == Species.Bear) return BearStretchAt(t, h);
            if (species == Species.Giraffe) return GiraffeStretchAt(t, h);
            if (species == Species.Bird) return BirdStretchAt(t, h);
            if (species == Species.Flyer) return FlyerStretchAt(t, h);
            if (species == Species.Frog) return FrogStretchAt(t, h);
            if (species == Species.Swimmer) return SwimmerStretchAt(t, h);
            if (species == Species.Jelly) return JellyStretchAt(t, h);
            return StretchAt(t, h);
        }

        public static Pose Roll(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitRoll(t);
            if (species == Species.Hamster) return HamsterRoll(t);
            if (species == Species.Bear) return BearRoll(t);
            if (species == Species.Giraffe) return GiraffeRoll(t);
            if (species == Species.Bird) return BirdRoll(t);
            if (species == Species.Flyer) return FlyerRoll(t);
            if (species == Species.Frog) return FrogRoll(t);
            if (species == Species.Swimmer) return SwimmerRoll(t);
            if (species == Species.Jelly) return JellyRoll(t);
            return Roll(t);
        }

        public static Pose Purr360(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitPurr360(t);
            if (species == Species.Hamster) return HamsterPurr360(t);
            if (species == Species.Bear) return BearPurr360(t);
            if (species == Species.Giraffe) return GiraffePurr360(t);
            if (species == Species.Bird) return BirdPurr360(t);
            if (species == Species.Flyer) return FlyerPurr360(t);
            if (species == Species.Frog) return FrogPurr360(t);
            if (species == Species.Swimmer) return SwimmerPurr360(t);
            if (species == Species.Jelly) return JellyPurr360(t);
            return Purr360(t);
        }

        public static Pose SpinFall(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitSpinFall(t);
            if (species == Species.Hamster) return HamsterSpinFall(t);
            if (species == Species.Bear) return BearSpinFall(t);
            if (species == Species.Giraffe) return GiraffeSpinFall(t);
            if (species == Species.Bird) return BirdSpinFall(t);
            if (species == Species.Flyer) return FlyerSpinFall(t);
            if (species == Species.Frog) return FrogSpinFall(t);
            if (species == Species.Swimmer) return SwimmerSpinFall(t);
            if (species == Species.Jelly) return JellySpinFall(t);
            return SpinFall(t);
        }

        public static Pose Meow(float t, int species)
        {
            if (species == Species.Rabbit) return RabbitMeow(t);
            if (species == Species.Hamster) return HamsterMeow(t);
            if (species == Species.Bear) return BearMeow(t);
            if (species == Species.Giraffe) return GiraffeMeow(t);
            if (species == Species.Bird) return BirdMeow(t);
            if (species == Species.Flyer) return FlyerMeow(t);
            if (species == Species.Frog) return FrogMeow(t);
            if (species == Species.Swimmer) return SwimmerMeow(t);
            if (species == Species.Jelly) return JellyMeow(t);
            return Meow(t);
        }

        public static Pose Pose(string name, float t, float heading)
        {
            return Pose(name, t, heading, Species.Cat);
        }

        public static Pose Pose(string name, float t, float heading, int species)
        {
            if (species == Species.Rabbit) return RabbitPose(name, t, heading);
            if (species == Species.Hamster) return HamsterPose(name, t, heading);
            if (species == Species.Bear) return BearPose(name, t, heading);
            if (species == Species.Giraffe) return GiraffePose(name, t, heading);
            if (species == Species.Bird) return BirdPose(name, t, heading);
            if (species == Species.Flyer) return FlyerPose(name, t, heading);
            if (species == Species.Frog) return FrogPose(name, t, heading);
            if (species == Species.Swimmer) return SwimmerPose(name, t, heading);
            if (species == Species.Jelly) return JellyPose(name, t, heading);
            switch (name)
            {
                case "idle": return Idle(t);
                case "walk": return Walk(t);
                case "run": return Run(t);
                case "sit": return Sit(t);
                case "loading": return Loading(t);
                case "lieDown": return LieDown(t);
                case "sleep": return Sleep(t);
                case "wake": return Wake(t);
                case "pawLeft": return Paw("pawLeft", t, heading);
                case "pawRight": return Paw("pawRight", t, heading);
                case "pawBoth": return Paw("pawBoth", t, heading);
                case "spinFall": return SpinFall(t);
                case "purr360": return Purr360(t);
                case "stretch": return StretchAt(t, 0f);
                case "meow": return Meow(t);
                case "roll": return Roll(t);
            }
            return Idle(t);
        }
    }
}
