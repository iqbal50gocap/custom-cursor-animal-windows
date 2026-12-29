using System;

namespace CatCursorFree
{
    // Aquatic archetype clips: Swimmer (horizontal hovering/swimming fish & cetacean: arowana, shark,
    // whale; FL/FR encode pectoral fin tips) and Jelly (pulsing medusa bell: jellyfish).
    internal static partial class Clips
    {
        private const float SwimmerReachZ = 34.0f;
        private const float JellyReachZ = 28.0f;

        // ================================================================ SWIMMER

        private static Pose SwimmerBase()
        {
            Pose p = new Pose();
            p.RootY = 16.0f;
            p.ShadowScale = 0.80f;
            p.ShadowAlpha = 0.54f;
            p.PelX = 0f; p.PelY = 14.5f; p.PelZ = -15.5f; p.PelRoll = 0f;
            p.CheX = 0f; p.CheY = 15.5f; p.CheZ = 11.5f; p.CheRoll = 0f;
            p.HeadX = 0f; p.HeadY = 16.5f; p.HeadZ = 22.5f; p.HeadPitch = 0f;
            // FL/FR hold pectoral fin tip targets (CatEngine skips floor pinning for Swimmer)
            p.FLx = 24.0f; p.FLy = 3.5f; p.FLz = 1.5f; p.FLc = 0f;
            p.FRx = -24.0f; p.FRy = 3.5f; p.FRz = 1.5f; p.FRc = 0f;
            p.BLx = 0f; p.BLy = 12.0f; p.BLz = -12.0f;
            p.BRx = 0f; p.BRy = 12.0f; p.BRz = -12.0f;
            p.TailWave = 0.35f;
            p.TailGround = 0f;
            p.EyeOpen = 1f;
            return p;
        }

        public static Pose SwimmerIdle(float t)
        {
            Pose p = SwimmerBase();
            float bob = S(TAU * t);
            float scull = S(TAU * 2f * t);
            p.RootY = 16.0f + 1.8f * bob;
            p.ShadowScale = 0.80f - 0.04f * bob;
            p.ShadowAlpha = 0.54f - 0.04f * bob;
            p.FLx = 24.0f + 1.8f * scull;
            p.FLy = 3.5f + 2.2f * scull;
            p.FLz = 1.5f + 2.6f * C(TAU * 2f * t);
            p.FRx = -p.FLx; p.FRy = p.FLy; p.FRz = p.FLz;
            p.HeadYaw = 3.5f * DEG * S(TAU * t);
            p.TailWave = 0.42f;
            p.TailPhase = TAU * 2f * t;
            p.EyeOpen = 1f - Bump(t, 0.28f, 0.032f);
            return p;
        }

        public static Pose SwimmerWalk(float t)
        {
            Pose p = SwimmerBase();
            float bob = S(TAU * t);
            float wave = S(TAU * t);
            p.RootY = 17.5f + 1.6f * bob;
            p.ShadowScale = 0.78f - 0.03f * bob;
            p.ShadowAlpha = 0.52f - 0.03f * bob;
            p.FLx = 25.0f + 2.0f * C(TAU * t);
            p.FLy = 3.0f + 2.4f * wave;
            p.FLz = -0.5f + 2.8f * C(TAU * t);
            p.FRx = -p.FLx; p.FRy = p.FLy; p.FRz = p.FLz;
            p.HeadYaw = 5f * DEG * wave;
            p.PelRoll = 3f * DEG * wave;
            p.CheRoll = -2.5f * DEG * wave;
            p.TailWave = 0.88f;
            p.TailPhase = TAU * t;
            return p;
        }

        public static Pose SwimmerRun(float t)
        {
            Pose p = SwimmerBase();
            float bob = S(2f * TAU * t);
            float wave = S(2f * TAU * t);
            p.RootY = 19.5f + 2.0f * bob;
            p.RootPitch = 0.08f;
            p.ShadowScale = 0.72f - 0.04f * bob;
            p.ShadowAlpha = 0.48f - 0.04f * bob;
            p.FLx = 27.0f;
            p.FLy = 3.5f + 2.2f * wave;
            p.FLz = -6.5f;
            p.FRx = -p.FLx; p.FRy = p.FLy; p.FRz = p.FLz;
            p.HeadYaw = 6.5f * DEG * wave;
            p.PelRoll = 4.5f * DEG * wave;
            p.CheRoll = -3.5f * DEG * wave;
            p.TailWave = 1.28f;
            p.TailPhase = 2f * TAU * t;
            return p;
        }

        public static Pose SwimmerSit(float t)
        {
            Pose p = SwimmerBase();
            float bob = S(TAU * t);
            p.RootY = 11.0f + 0.9f * bob;
            p.ShadowScale = 0.86f;
            p.ShadowAlpha = 0.62f;
            p.HeadYaw = 0.30f + 3f * DEG * S(TAU * t);
            p.FLy = 3.0f + 1.2f * bob; p.FRy = p.FLy;
            p.TailWave = 0.22f;
            p.TailPhase = TAU * t;
            return p;
        }

        public static Pose SwimmerLoading(float t)
        {
            Pose p = SwimmerSit(t);
            float a = Win(t, 0.12f, 0.46f, 0.09f), b = Win(t, 0.58f, 0.92f, 0.09f);
            p.HeadRoll += 8f * DEG * a - 8f * DEG * b;
            p.SpinnerAlpha = 1f;
            p.SpinnerPhase = Frac(t * 3f);
            return p;
        }

        private static Pose SwimmerSleepBase()
        {
            Pose p = SwimmerBase();
            p.RootY = 8.0f;
            p.ShadowScale = 0.90f;
            p.ShadowAlpha = 0.66f;
            p.HeadYaw = 0.36f;
            p.HeadPitch = 0.08f;
            p.FLx = 21.0f; p.FLy = 2.5f; p.FLz = 0.5f;
            p.FRx = -21.0f; p.FRy = 2.5f; p.FRz = 0.5f;
            p.TailWave = 0.10f;
            p.EyeOpen = 0f;
            p.FxZzz = 0.85f;
            return p;
        }

        public static Pose SwimmerSleep(float t)
        {
            Pose p = SwimmerSleepBase();
            float br = 0.5f - 0.5f * C(TAU * t);
            p.RootY = 8.0f + 0.65f * br;
            p.TailPhase = TAU * t;
            return p;
        }

        public static Pose SwimmerLieDown(float t)
        {
            Pose p = Blend(SwimmerSit(0f), SwimmerSleepBase(), SS(0.06f, 0.88f, t));
            p.EyeOpen = 1f - SS(0.25f, 0.85f, t);
            p.FxZzz = SS(0.75f, 1f, t) * 0.85f;
            p.FxPhase = t;
            return p;
        }

        public static Pose SwimmerWake(float t)
        {
            Pose p = Blend(SwimmerSleepBase(), SwimmerIdle(0f), SS(0.12f, 0.82f, t));
            float flick = Bump(t, 0.42f, 0.18f);
            p.TailWave = 0.12f + 0.75f * flick;
            p.TailPhase = TAU * 2f * t;
            p.EyeOpen = SS(0.05f, 0.30f, t);
            p.FxZzz = (1f - SS(0.02f, 0.16f, t)) * 0.85f;
            return p;
        }

        public static Pose SwimmerPaw(string side, float t, float heading)
        {
            int mode = side == "pawLeft" ? 1 : side == "pawRight" ? -1 : 0;
            Pose p = SwimmerBase();
            float raise = Bump(t, 0.24f, 0.26f);
            float hit = Win(t, 0.16f, 0.88f, 0.20f);
            if (mode == 0)
            {
                // Playful mini water-breach hop flaring both pectoral fins
                p.RootY += 10.0f * raise;
                p.RootPitch = -0.18f * raise + 0.10f * hit;
                p.ShadowScale = 0.80f - 0.18f * raise;
                p.ShadowAlpha = 0.54f - 0.20f * raise;
                p.FLx = 28.0f; p.FLy = 4.5f + 4.0f * raise; p.FLz = 11.0f * hit;
                p.FRx = -28.0f; p.FRy = p.FLy; p.FRz = p.FLz;
                p.MouthOpen = 0.55f * hit;
                p.TailWave = 1.05f;
                p.TailPhase = TAU * 2f * t;
                return p;
            }
            p.RootZ += 4.5f * hit;
            p.RootYaw = 0.14f * mode * (raise - hit * 0.4f);
            if (mode > 0) { p.FLx = 28.0f; p.FLz = Mix(1.5f, 14.0f, hit); p.FLy = 4.5f + 2.5f * raise; }
            else { p.FRx = -28.0f; p.FRz = Mix(1.5f, 14.0f, hit); p.FRy = 4.5f + 2.5f * raise; }
            p.MouthOpen = 0.65f * hit;
            p.TailWave = 0.85f;
            p.TailPhase = TAU * 2f * t;
            return p;
        }

        public static Pose SwimmerStretchAt(float t, float h)
        {
            Pose p = SwimmerBase();
            p.RootY = 17.0f + h * 0.18f;
            p.CheZ = 14.0f;
            p.HeadZ = 25.0f;
            p.FLx = 21.0f; p.FLz = 12.0f;
            p.FRx = -21.0f; p.FRz = 12.0f;
            p.TailWave = 1.0f;
            p.TailPhase = TAU * 4f * t;
            p.EyeHappy = 0.35f;
            return p;
        }

        public static Pose SwimmerRoll(float t)
        {
            Pose p = SwimmerBase();
            p.RootY = 18.0f;
            p.RootPivotY = 16.0f;
            p.FLx = 14.0f; p.FLz = -2.0f;
            p.FRx = -14.0f; p.FRz = -2.0f;
            p.TailWave = 0.70f;
            p.TailPhase = TAU * 2f * t;
            p.EyeOpen = 0.55f;
            p.EyeHappy = 0.65f;
            p.RootPitch = TAU * t;
            return p;
        }

        public static Pose SwimmerPurr360(float t)
        {
            Pose p = SwimmerBase();
            float e = Win(t, 0.06f, 0.94f, 0.10f);
            float u = Clamp((t - 0.08f) / 0.82f, 0f, 1f);
            p.RootYaw = t >= 0.90f ? TAU : TAU * u;
            p.RootY = 18.0f + 4.0f * (float)Math.Abs(S(3f * (float)Math.PI * u)) * e;
            p.RootRoll = -10f * DEG * e;
            p.TailWave = 1.15f;
            p.TailPhase = TAU * 4f * u;
            p.EyeHappy = 0.95f * e;
            p.FxHearts = e;
            p.FxPurr = e;
            p.FxPhase = Frac(t * 3f);
            return p;
        }

        private static Pose[] _swimmerFall;
        public static Pose SwimmerSpinFall(float t)
        {
            if (_swimmerFall == null)
            {
                Pose idle = SwimmerBase();
                Pose spin = idle.Clone(); spin.RootY = 16.5f; spin.FLx = 24f; spin.FRx = -24f;
                Pose teeter = spin.Clone(); teeter.RootRoll = -28f * DEG;
                Pose back = idle.Clone();
                back.RootRoll = -135f * DEG; back.RootYaw = -0.78f; back.RootY = 14.0f;
                back.HeadPitch = 0.45f; back.FLx = 22f; back.FRx = -22f;
                back.EyeDizzy = 1f; back.EyeOpen = 1f;
                Pose backB = back.Clone(); backB.RootRoll = -130f * DEG; backB.RootY = 15.5f;
                Pose getup = idle.Clone(); getup.RootRoll = -26f * DEG; getup.RootY = 15.5f;
                _swimmerFall = new Pose[] { idle, spin, spin, spin, teeter, back, backB, back, getup, idle, idle };
            }
            Pose p = Keys(t, SmallFallT, _swimmerFall);
            float u = Clamp((t - 0.10f) / 0.30f, 0f, 1f);
            p.RootYaw += TAU * 2.5f * (u * u * (3f - 2f * u));
            p.TailWave = 0.55f; p.TailPhase = TAU * 3f * t;
            p.EyeDizzy = SS(0.12f, 0.20f, t) * (1f - SS(0.87f, 0.91f, t));
            p.EyePhase = t < 0.92f ? 3f * t : 0f;
            p.FxStars = SS(0.50f, 0.58f, t) * (1f - SS(0.84f, 0.90f, t));
            p.FxPhase = t < 0.95f ? Frac(t * 3f) : 0f;
            return p;
        }

        public static Pose SwimmerMeow(float t)
        {
            Pose p = SwimmerBase();
            float e = SS(0.03f, 0.17f, t) * (1f - SS(0.72f, 0.95f, t));
            p.RootY += 4.0f * e;
            p.HeadPitch -= 0.28f * e;
            p.FLx = 18.0f + 7.0f * e; p.FRx = -p.FLx;
            p.MouthOpen = 0.95f * e;
            p.EyeHappy = SS(0.3f, 0.7f, e);
            p.TailWave = 0.90f; p.TailPhase = TAU * 2f * t;
            p.FxMeow = e; p.FxLoud = 1f;
            return p;
        }

        private static Pose SwimmerPose(string name, float t, float heading)
        {
            switch (name)
            {
                case "idle": return SwimmerIdle(t); case "walk": return SwimmerWalk(t); case "run": return SwimmerRun(t);
                case "sit": return SwimmerSit(t); case "loading": return SwimmerLoading(t); case "lieDown": return SwimmerLieDown(t);
                case "sleep": return SwimmerSleep(t); case "wake": return SwimmerWake(t);
                case "pawLeft": return SwimmerPaw("pawLeft", t, heading); case "pawRight": return SwimmerPaw("pawRight", t, heading);
                case "pawBoth": return SwimmerPaw("pawBoth", t, heading); case "spinFall": return SwimmerSpinFall(t);
                case "purr360": return SwimmerPurr360(t); case "stretch": return SwimmerStretchAt(t, 0f);
                case "meow": return SwimmerMeow(t); case "roll": return SwimmerRoll(t);
            }
            return SwimmerIdle(t);
        }

        // ================================================================ JELLY (pulsing medusa bell)

        private static Pose JellyBase()
        {
            Pose p = new Pose();
            p.RootY = 23.0f;
            p.ShadowScale = 0.72f;
            p.ShadowAlpha = 0.45f;
            p.PelX = 0f; p.PelY = 14f; p.PelZ = 0f;
            p.CheX = 0f; p.CheY = 20f; p.CheZ = 0f;
            p.HeadX = 0f; p.HeadY = 24f; p.HeadZ = 0f;
            p.TailWave = 0.45f;
            p.TailGround = 0f;
            p.EyeOpen = 1f;
            return p;
        }

        public static Pose JellyIdle(float t)
        {
            Pose p = JellyBase();
            float pulse = S(TAU * t);
            p.RootSquash = 1.0f + 0.08f * pulse;
            p.RootY = 22.0f + 3.2f * S(TAU * t - 0.8f);
            p.ShadowScale = 0.72f - 0.06f * S(TAU * t - 0.8f);
            p.ShadowAlpha = 0.45f - 0.05f * S(TAU * t - 0.8f);
            p.TailPhase = TAU * t;
            p.TailWave = 0.50f;
            p.EyeOpen = 1f - Bump(t, 0.30f, 0.032f);
            return p;
        }

        public static Pose JellyWalk(float t)
        {
            Pose p = JellyBase();
            t = Frac(t);
            if (t < 0.35f)
            {
                float u = t / 0.35f;
                p.RootSquash = Mix(1.0f, 0.85f, SS(0f, 1f, u));
                p.RootY = 21.0f - 1.5f * S((float)Math.PI * u);
                p.RootPitch = 0.14f;
            }
            else if (t < 0.72f)
            {
                float u = (t - 0.35f) / 0.37f;
                float thrust = S((float)Math.PI * u);
                p.RootSquash = Mix(0.85f, 1.16f, SS(0f, 0.55f, u));
                p.RootY = 21.0f + 7.0f * thrust;
                p.RootPitch = 0.22f;
            }
            else
            {
                float u = (t - 0.72f) / 0.28f;
                p.RootSquash = Mix(1.16f, 1.0f, SS(0f, 1f, u));
                p.RootY = Mix(24.0f, 21.0f, u);
                p.RootPitch = 0.18f;
            }
            p.ShadowScale = 0.68f - 0.08f * (p.RootY - 21.0f) / 7.0f;
            p.ShadowAlpha = 0.42f;
            p.TailWave = 0.95f;
            p.TailPhase = TAU * t;
            return p;
        }

        public static Pose JellyRun(float t)
        {
            Pose p = JellyBase();
            t = Frac(t);
            if (t < 0.32f)
            {
                float u = t / 0.32f;
                p.RootSquash = Mix(1.0f, 0.83f, SS(0f, 1f, u));
                p.RootY = 22.0f - 2.0f * S((float)Math.PI * u);
                p.RootPitch = 0.24f;
            }
            else if (t < 0.74f)
            {
                float u = (t - 0.32f) / 0.42f;
                p.RootSquash = Mix(0.83f, 1.18f, SS(0f, 0.55f, u));
                p.RootY = 22.0f + 10.0f * S((float)Math.PI * u);
                p.RootPitch = 0.34f;
            }
            else
            {
                float u = (t - 0.74f) / 0.26f;
                p.RootSquash = Mix(1.18f, 1.0f, SS(0f, 1f, u));
                p.RootY = Mix(26.0f, 22.0f, u);
                p.RootPitch = 0.26f;
            }
            p.ShadowScale = 0.62f;
            p.ShadowAlpha = 0.38f;
            p.TailWave = 1.35f;
            p.TailPhase = 2f * TAU * t;
            return p;
        }

        public static Pose JellySit(float t)
        {
            Pose p = JellyBase();
            float s = S(TAU * t);
            p.RootY = 16.0f + 1.4f * s;
            p.RootSquash = 0.96f + 0.04f * s;
            p.ShadowScale = 0.78f;
            p.ShadowAlpha = 0.52f;
            p.HeadYaw = 0.22f * s;
            p.TailWave = 0.30f;
            p.TailPhase = TAU * t;
            return p;
        }

        public static Pose JellyLoading(float t)
        {
            Pose p = JellySit(t);
            p.HeadRoll = 7f * DEG * (Win(t, 0.12f, 0.46f, 0.09f) - Win(t, 0.58f, 0.92f, 0.09f));
            p.SpinnerAlpha = 1f;
            p.SpinnerPhase = Frac(t * 3f);
            return p;
        }

        private static Pose JellySleepBase()
        {
            Pose p = JellyBase();
            p.RootY = 12.0f;
            p.RootSquash = 0.96f;
            p.ShadowScale = 0.82f;
            p.ShadowAlpha = 0.58f;
            p.HeadYaw = 0.32f;
            p.HeadPitch = 0.12f;
            p.TailWave = 0.18f;
            p.EyeOpen = 0f;
            p.FxZzz = 0.85f;
            return p;
        }

        public static Pose JellySleep(float t)
        {
            Pose p = JellySleepBase();
            float s = 0.5f - 0.5f * C(TAU * t);
            p.RootY = 12.0f + 1.2f * s;
            p.RootSquash = 0.96f + 0.06f * s;
            p.TailPhase = TAU * t;
            return p;
        }

        public static Pose JellyLieDown(float t)
        {
            Pose p = Blend(JellySit(0f), JellySleepBase(), SS(0.06f, 0.88f, t));
            p.EyeOpen = 1f - SS(0.25f, 0.85f, t);
            p.FxZzz = SS(0.75f, 1f, t) * 0.85f;
            p.FxPhase = t;
            return p;
        }

        public static Pose JellyWake(float t)
        {
            Pose p = Blend(JellySleepBase(), JellyIdle(0f), SS(0.12f, 0.82f, t));
            p.RootY += 4.5f * Bump(t, 0.38f, 0.18f);
            p.RootSquash += 0.10f * Bump(t, 0.32f, 0.16f);
            p.EyeOpen = SS(0.05f, 0.30f, t);
            p.FxZzz = (1f - SS(0.02f, 0.16f, t)) * 0.85f;
            return p;
        }

        public static Pose JellyPaw(string side, float t, float heading)
        {
            int mode = side == "pawLeft" ? 1 : side == "pawRight" ? -1 : 0;
            Pose p = JellyBase();
            float pulse = Bump(t, 0.28f, 0.26f);
            p.RootSquash = 1.0f + 0.18f * pulse;
            p.RootY = 23.0f + (mode == 0 ? 8.5f : 6.0f) * pulse;
            p.RootRoll = -0.18f * mode * pulse;
            p.TailWave = 1.25f;
            p.TailPhase = TAU * 2f * t;
            p.EyeHappy = 0.35f * pulse;
            return p;
        }

        public static Pose JellyStretchAt(float t, float h)
        {
            Pose p = JellyBase();
            p.RootY = 22.0f + h * 0.15f;
            p.RootPitch = 0.35f;
            p.RootSquash = 1.05f + 0.06f * S(TAU * 2f * t);
            p.TailWave = 1.10f;
            p.TailPhase = TAU * 2f * t;
            p.EyeHappy = 0.35f;
            return p;
        }

        public static Pose JellyRoll(float t)
        {
            Pose p = JellyBase();
            // Swirl smoothly around vertical axis with pulsing bell so dome & eyes always stay aligned.
            p.RootY = 23.0f + 3.0f * S(TAU * t);
            p.RootYaw = TAU * t;
            p.RootRoll = 0.24f * S(TAU * t);
            p.RootSquash = 1.0f + 0.14f * S(2f * TAU * t);
            p.TailWave = 1.20f;
            p.TailPhase = TAU * 2f * t;
            p.EyeOpen = 0.55f;
            p.EyeHappy = 0.78f;
            return p;
        }

        public static Pose JellyPurr360(float t)
        {
            Pose p = JellyBase();
            float e = Win(t, 0.06f, 0.94f, 0.10f);
            float u = Clamp((t - 0.08f) / 0.82f, 0f, 1f);
            p.RootYaw = t >= 0.90f ? TAU : TAU * u;
            float bounce = (float)Math.Abs(S(3f * (float)Math.PI * u));
            p.RootY = 23.0f + 5.0f * bounce * e;
            p.RootSquash = 1.0f + 0.10f * bounce * e;
            p.TailWave = 1.05f;
            p.TailPhase = TAU * 3f * u;
            p.EyeHappy = 0.95f * e;
            p.FxHearts = e;
            p.FxPurr = e;
            p.FxPhase = Frac(t * 3f);
            return p;
        }

        private static Pose[] _jellyFall;
        public static Pose JellySpinFall(float t)
        {
            if (_jellyFall == null)
            {
                Pose idle = JellyBase();
                Pose spin = idle.Clone(); spin.RootY = 24.0f; spin.RootSquash = 1.08f;
                Pose teeter = spin.Clone(); teeter.RootRoll = -30f * DEG;
                Pose back = idle.Clone();
                back.RootRoll = -140f * DEG; back.RootYaw = -0.78f; back.RootY = 21.0f;
                back.EyeDizzy = 1f; back.EyeOpen = 1f;
                Pose backB = back.Clone(); backB.RootRoll = -134f * DEG; backB.RootY = 23.0f;
                Pose getup = idle.Clone(); getup.RootRoll = -24f * DEG; getup.RootY = 22.0f;
                _jellyFall = new Pose[] { idle, spin, spin, spin, teeter, back, backB, back, getup, idle, idle };
            }
            Pose p = Keys(t, SmallFallT, _jellyFall);
            float u = Clamp((t - 0.10f) / 0.30f, 0f, 1f);
            p.RootYaw += TAU * 2.5f * (u * u * (3f - 2f * u));
            p.TailWave = 0.90f; p.TailPhase = TAU * 2f * t;
            p.EyeDizzy = SS(0.12f, 0.20f, t) * (1f - SS(0.87f, 0.91f, t));
            p.EyePhase = t < 0.92f ? 3f * t : 0f;
            p.FxStars = SS(0.50f, 0.58f, t) * (1f - SS(0.84f, 0.90f, t));
            p.FxPhase = t < 0.95f ? Frac(t * 3f) : 0f;
            return p;
        }

        public static Pose JellyMeow(float t)
        {
            Pose p = JellyBase();
            float e = SS(0.03f, 0.17f, t) * (1f - SS(0.72f, 0.95f, t));
            p.RootY += 5.0f * e;
            p.RootSquash = 1.0f + 0.15f * e;
            p.TailWave = 0.95f; p.TailPhase = TAU * 2f * t;
            p.EyeHappy = SS(0.3f, 0.7f, e);
            p.FxMeow = e; p.FxLoud = 1f;
            return p;
        }

        private static Pose JellyPose(string name, float t, float heading)
        {
            switch (name)
            {
                case "idle": return JellyIdle(t); case "walk": return JellyWalk(t); case "run": return JellyRun(t);
                case "sit": return JellySit(t); case "loading": return JellyLoading(t); case "lieDown": return JellyLieDown(t);
                case "sleep": return JellySleep(t); case "wake": return JellyWake(t);
                case "pawLeft": return JellyPaw("pawLeft", t, heading); case "pawRight": return JellyPaw("pawRight", t, heading);
                case "pawBoth": return JellyPaw("pawBoth", t, heading); case "spinFall": return JellySpinFall(t);
                case "purr360": return JellyPurr360(t); case "stretch": return JellyStretchAt(t, 0f);
                case "meow": return JellyMeow(t); case "roll": return JellyRoll(t);
            }
            return JellyIdle(t);
        }
    }
}
