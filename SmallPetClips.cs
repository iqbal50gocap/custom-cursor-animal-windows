using System;

namespace CatCursorFree
{
    // Species-specific procedural clips for Rabbit (saltatorial bunny hopping, upright loaf, flat-folded
    // ears) and Hamster (rapid waddling scurry, plump clasped-paw sit, flat mochi pancake).
    internal static partial class Clips
    {
        private const float RabbitReachZ = 31.5f;
        private const float HamsterReachZ = 27.5f;

        // ================================================================ RABBIT

        private static Pose RabbitBase()
        {
            Pose p = new Pose();
            p.PelX = 0f; p.PelY = 18f; p.PelZ = -11f; p.PelRoll = 0f;
            p.CheX = 0f; p.CheY = 23.5f; p.CheZ = 7.5f; p.CheRoll = 0f;
            p.HeadX = 0f; p.HeadY = 39.5f; p.HeadZ = 14.5f; p.HeadPitch = 0.04f; p.HeadYaw = 0f; p.HeadRoll = 0f;
            p.FLx = 7.4f; p.FLy = 0f; p.FLz = 13.5f; p.FLc = 0.08f;
            p.FRx = -7.4f; p.FRy = 0f; p.FRz = 13.5f; p.FRc = 0.08f;
            p.BLx = 10.5f; p.BLy = 0f; p.BLz = -9.0f; p.BLc = 0.15f;
            p.BRx = -10.5f; p.BRy = 0f; p.BRz = -9.0f; p.BRc = 0.15f;
            p.EarLPitch = 8f * DEG; p.EarRPitch = 8f * DEG;
            p.EarLSplay = 0.10f; p.EarRSplay = 0.10f;
            p.TailLift = 20f * DEG; p.TailWave = 0.10f; p.TailGround = 1f;
            p.EyeOpen = 1f;
            return p;
        }

        public static Pose RabbitIdle(float t)
        {
            Pose p = RabbitBase();
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.PelY += 0.35f * br; p.CheY += 0.55f * br; p.HeadY += 0.45f * br;
            p.HeadPitch -= 0.02f * br;
            p.TailWave = 0.14f; p.TailPhase = TAU * 2f * t;
            float fl = Bump(t, 0.48f, 0.026f) + 0.65f * Bump(t, 0.54f, 0.026f);
            p.EarLPitch += 16f * DEG * fl; p.EarLSplay += 16f * DEG * fl;
            float fl2 = Bump(t, 0.80f, 0.03f);
            p.EarRPitch += 10f * DEG * fl2;
            p.HeadYaw += 4.5f * DEG * Bump(t, 0.58f, 0.18f);
            p.HeadRoll += 3f * DEG * Bump(t, 0.58f, 0.20f);
            p.EyeOpen = 1f - Bump(t, 0.22f, 0.035f);
            return p;
        }

        // True saltatorial bunny hop: gather/crouch -> paired hind-leg airborne launch -> front landing -> hind tuck.
        public static Pose RabbitWalk(float t)
        {
            Pose p = RabbitBase();
            t = Frac(t);
            if (t < 0.22f)
            {
                float g = SS(0f, 0.22f, t);
                p.RootSquash = Mix(0.95f, 0.90f, S((float)Math.PI * g));
                p.PelY = Mix(18f, 16.5f, g); p.PelZ = Mix(-11f, -9.0f, g);
                p.CheY = Mix(23.5f, 21.5f, g); p.CheZ = Mix(7.5f, 8.0f, g);
                p.HeadY = Mix(39.5f, 37.0f, g); p.HeadZ = Mix(14.5f, 15.0f, g);
                p.HeadPitch = Mix(0.04f, 0.08f, g);
                p.FLz = Mix(15.5f, 14.0f, g); p.FRz = p.FLz;
                p.BLz = Mix(-6.0f, -9.0f, g); p.BRz = p.BLz;
                p.BLc = p.BRc = 0.20f;
                p.EarLPitch = p.EarRPitch = 6f * DEG + 6f * DEG * g;
                p.EarLSplay = p.EarRSplay = 0.10f;
            }
            else if (t < 0.72f)
            {
                float u = (t - 0.22f) / 0.50f;
                float air = S((float)Math.PI * u);
                float lift = (float)Math.Pow(Math.Max(0f, air), 0.85);
                p.RootY = 12.5f * lift;
                p.ShadowScale = 1f - 0.24f * air;
                p.ShadowAlpha = 1f - 0.30f * air;
                float pitch = 1f - 2f * u; // +1 launch nose up, -1 landing nose down
                p.RootSquash = 1f + 0.06f * air;
                p.PelY = 18f - 1.5f * pitch * air; p.PelZ = -11f - 3.5f * air;
                p.CheY = 23.5f + 3.5f * pitch * air; p.CheZ = 7.5f + 3.0f * air;
                p.HeadY = 39.5f + 2.8f * pitch * air; p.HeadZ = 14.5f + 3.2f * air;
                p.HeadPitch = 0.06f - 0.10f * pitch * air;
                // Paired hind legs kick back together symmetrically in mid-air
                float hindKick = SS(0.0f, 0.45f, u) * (1f - SS(0.75f, 1.0f, u));
                p.BLz = p.BRz = Mix(-8f, -24f, hindKick);
                p.BLy = p.BRy = 4f + 6f * air;
                p.BLc = p.BRc = 0.15f + 0.25f * air;
                // Front paws tuck up on ascent, then extend forward-down for landing near u = 0.92
                float tuck = SS(0f, 0.28f, u) * (1f - SS(0.55f, 0.92f, u));
                float reach = SS(0.50f, 0.92f, u);
                p.FLz = p.FRz = Mix(12f, 18f, reach) - 2f * tuck;
                p.FLy = p.FRy = 7.5f * tuck + 1.5f * (1f - reach) * air;
                p.FLc = p.FRc = 0.55f * tuck;
                p.EarLPitch = p.EarRPitch = (8f + 20f * air) * DEG;
                p.EarLSplay = p.EarRSplay = 0.12f + 0.14f * air;
            }
            else
            {
                float r = (t - 0.72f) / 0.28f;
                float sq = S((float)Math.PI * r);
                p.RootSquash = 1f - 0.09f * sq;
                p.PelY = 18f - 1.5f * sq; p.PelZ = Mix(-14.5f, -11f, r);
                p.CheY = 23.5f - 1.8f * sq; p.CheZ = Mix(9.0f, 7.5f, r);
                p.HeadY = 39.5f - 1.8f * sq; p.HeadZ = Mix(16.0f, 14.5f, r);
                p.HeadPitch = 0.08f * sq + 0.04f;
                // Front paws anchor ahead while both hind feet draw forward together under the rump
                p.FLz = p.FRz = Mix(18f, 14.5f, r);
                p.FLy = p.FRy = 0f; p.FLc = p.FRc = 0.08f;
                p.BLz = p.BRz = Mix(-22f, -6f, SS(0f, 1f, r));
                p.BLy = p.BRy = 2.5f * sq;
                p.BLc = p.BRc = 0.22f * sq + 0.15f;
                p.EarLPitch = p.EarRPitch = Mix(24f, 6f, r) * DEG - 8f * DEG * sq * (1f - r);
                p.EarLSplay = p.EarRSplay = Mix(0.18f, 0.10f, r);
            }
            p.TailWave = 0.25f; p.TailPhase = TAU * t;
            return p;
        }

        // Energetic bounding bunny leap: higher arc, stretched mid-air body, trailing paired hind feet.
        public static Pose RabbitRun(float t)
        {
            Pose p = RabbitBase();
            t = Frac(t);
            if (t < 0.18f)
            {
                float g = SS(0f, 0.18f, t);
                p.RootSquash = 1f - 0.10f * S((float)Math.PI * g);
                p.PelY = 16.5f; p.PelZ = -9.5f;
                p.CheY = 21.5f; p.CheZ = 8.5f;
                p.HeadY = 36.5f; p.HeadZ = 16.0f; p.HeadPitch = 0.10f;
                p.BLz = p.BRz = -7.5f; p.FLz = p.FRz = 14.5f;
                p.EarLPitch = p.EarRPitch = 20f * DEG;
                p.EarLSplay = p.EarRSplay = 0.18f;
            }
            else if (t < 0.76f)
            {
                float u = (t - 0.18f) / 0.58f;
                float air = S((float)Math.PI * u);
                float lift = (float)Math.Pow(Math.Max(0f, air), 0.80);
                p.RootY = 19.5f * lift;
                p.ShadowScale = 1f - 0.34f * air;
                p.ShadowAlpha = 1f - 0.42f * air;
                float pitch = 1f - 2f * u;
                p.RootSquash = 1f + 0.08f * air;
                p.PelY = 19.5f - 2.0f * pitch * air; p.PelZ = Mix(-11f, -17f, air);
                p.CheY = 25.0f + 4.5f * pitch * air; p.CheZ = Mix(7.5f, 13.0f, air);
                p.HeadY = 41.0f + 3.5f * pitch * air; p.HeadZ = Mix(14.5f, 21.0f, air);
                p.HeadPitch = 0.08f - 0.12f * pitch * air;
                float hindKick = SS(0f, 0.35f, u) * (1f - SS(0.75f, 1f, u));
                p.BLz = p.BRz = Mix(-9f, -29f, hindKick);
                p.BLy = p.BRy = 5.5f + 7f * air;
                p.BLc = p.BRc = 0.15f + 0.2f * air;
                float reach = SS(0.32f, 0.88f, u);
                p.FLz = p.FRz = Mix(11f, 22f, reach);
                p.FLy = p.FRy = 9f * (1f - reach) * air;
                p.FLc = p.FRc = 0.45f * (1f - reach) * air;
                p.EarLPitch = p.EarRPitch = (18f + 28f * air) * DEG;
                p.EarLSplay = p.EarRSplay = 0.16f + 0.14f * air;
            }
            else
            {
                float r = (t - 0.76f) / 0.24f;
                float sq = S((float)Math.PI * r);
                p.RootSquash = 1f - 0.11f * sq;
                p.PelY = 17.5f - 2f * sq; p.PelZ = Mix(-16f, -10f, r);
                p.CheY = 22.5f - 2f * sq; p.CheZ = Mix(11.5f, 8.0f, r);
                p.HeadY = 38.5f - 2f * sq; p.HeadZ = Mix(18.5f, 15.0f, r);
                p.HeadPitch = 0.10f;
                p.FLz = p.FRz = Mix(21f, 14.5f, r);
                p.BLz = p.BRz = Mix(-26f, -7.5f, SS(0f, 1f, r));
                p.BLy = p.BRy = 3f * sq;
                p.EarLPitch = p.EarRPitch = Mix(42f, 18f, r) * DEG;
                p.EarLSplay = p.EarRSplay = 0.18f;
            }
            p.TailWave = 0.3f; p.TailPhase = TAU * t;
            return p;
        }

        private static Pose RabbitSitBase()
        {
            Pose p = new Pose();
            p.PelX = 0f; p.PelY = 14.5f; p.PelZ = -5.5f; p.PelRoll = 0f;
            p.CheX = 0f; p.CheY = 29.5f; p.CheZ = 2.0f;
            p.HeadX = 0f; p.HeadY = 47.0f; p.HeadZ = 7.0f; p.HeadYaw = 0.38f; p.HeadRoll = 0.10f; p.HeadPitch = -0.02f;
            p.FLx = 7.2f; p.FLy = 6.5f; p.FLz = 11.5f; p.FLc = 0.42f;
            p.FRx = -7.2f; p.FRy = 6.5f; p.FRz = 11.5f; p.FRc = 0.42f;
            p.BLx = 11.2f; p.BLy = 0f; p.BLz = -4.5f; p.BLc = 0.25f;
            p.BRx = -11.2f; p.BRy = 0f; p.BRz = -4.5f; p.BRc = 0.25f;
            p.EarLPitch = 4f * DEG; p.EarRPitch = 4f * DEG;
            p.EarLSplay = 0.08f; p.EarRSplay = 0.08f;
            p.TailLift = 18f * DEG; p.TailGround = 1f;
            return p;
        }

        public static Pose RabbitSit(float t)
        {
            Pose p = RabbitSitBase();
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.CheY += 0.4f * br; p.HeadY += 0.35f * br;
            p.HeadRoll += 2.5f * DEG * S(TAU * t);
            p.HeadYaw += 3f * DEG * S(TAU * t + 0.6f);
            float fl = Bump(t, 0.68f, 0.025f);
            p.EarRPitch += 14f * DEG * fl; p.EarRSplay += 16f * DEG * fl;
            float fl2 = Bump(t, 0.24f, 0.025f);
            p.EarLPitch += 10f * DEG * fl2; p.EarLSplay += 14f * DEG * fl2;
            p.TailWave = 0.08f; p.TailPhase = TAU * 2f * t;
            return p;
        }

        public static Pose RabbitLoading(float t)
        {
            Pose p = RabbitSit(t);
            float a = Win(t, 0.12f, 0.46f, 0.09f), b = Win(t, 0.58f, 0.92f, 0.09f);
            p.HeadRoll += 9f * DEG * a - 9f * DEG * b;
            p.HeadX += 1.2f * a - 1.2f * b;
            p.EarLPitch += 10f * DEG * Bump(t, 0.32f, 0.045f);
            p.EarRPitch += 10f * DEG * Bump(t, 0.76f, 0.045f);
            p.EyeOpen = 0.92f;
            p.SpinnerAlpha = 1f;
            p.SpinnerPhase = Frac(t * 3f);
            return p;
        }

        private static Pose RabbitSleepBase()
        {
            Pose p = new Pose();
            p.PelX = 0f; p.PelY = 12.5f; p.PelZ = -9.5f; p.PelRoll = 0.06f;
            p.CheX = 0f; p.CheY = 13.5f; p.CheZ = 5.5f;
            p.HeadX = 2.5f; p.HeadY = 16.5f; p.HeadZ = 15.5f; p.HeadYaw = 0.55f; p.HeadPitch = 0.18f; p.HeadRoll = 0.12f;
            // Ears fold flat backward along the back for a cozy sleeping bunny loaf
            p.EarLPitch = 78f * DEG; p.EarRPitch = 82f * DEG;
            p.EarLSplay = 0.14f; p.EarRSplay = 0.14f;
            p.FLx = 5.5f; p.FLy = 0.5f; p.FLz = 11.5f; p.FLc = 0.70f;
            p.FRx = -5.5f; p.FRy = 0.5f; p.FRz = 11.5f; p.FRc = 0.70f;
            p.BLx = 9.5f; p.BLy = 0f; p.BLz = -7.5f; p.BLc = 0.70f;
            p.BRx = -9.5f; p.BRy = 0f; p.BRz = -7.5f; p.BRc = 0.70f;
            p.TailLift = 15f * DEG; p.TailGround = 1f;
            p.EyeOpen = 0f; p.EyeHappy = 0f; p.FxZzz = 0.85f;
            return p;
        }

        public static Pose RabbitSleep(float t)
        {
            Pose p = RabbitSleepBase();
            float br = 0.5f - 0.5f * C(TAU * t);
            p.CheY += 0.55f * br; p.PelY += 0.35f * br; p.HeadY += 0.25f * br;
            p.HeadRoll += 1.5f * DEG * S(TAU * t + 0.5f);
            float fl = Bump(t, 0.74f, 0.035f);
            p.EarLSplay += 14f * DEG * fl; p.EarLPitch -= 10f * DEG * fl;
            p.TailWave = 0.04f; p.TailPhase = TAU * t;
            return p;
        }

        public static Pose RabbitLieDown(float t)
        {
            Pose a = RabbitSit(0f), b = RabbitSleepBase();
            float k = SS(0.06f, 0.88f, t);
            Pose p = Blend(a, b, k);
            float hk = SS(0.28f, 0.94f, t);
            p.HeadY = Mix(47.0f, 16.5f, hk); p.HeadZ = Mix(7.0f, 15.5f, hk);
            p.HeadX = Mix(0f, 2.5f, hk); p.HeadYaw = Mix(0.38f, 0.55f, hk);
            p.HeadPitch = Mix(-0.02f, 0.18f, hk); p.HeadRoll = Mix(0.10f, 0.12f, hk);
            float ek = SS(0.22f, 0.92f, t);
            p.EarLPitch = Mix(4f, 78f, ek) * DEG; p.EarRPitch = Mix(4f, 82f, ek) * DEG;
            p.EyeOpen = 1f - SS(0.25f, 0.85f, t);
            p.FxZzz = SS(0.75f, 1f, t) * 0.85f;
            p.FxPhase = t;
            return p;
        }

        public static Pose RabbitWake(float t)
        {
            Pose sleep = RabbitSleepBase(), idle = RabbitIdle(0f);
            Pose perk = sleep.Clone();
            perk.HeadY = 26f; perk.HeadZ = 15f; perk.HeadX = 1.5f; perk.HeadYaw = 0.25f;
            perk.HeadPitch = 0.05f; perk.HeadRoll = 0.06f; perk.EyeOpen = 0.65f; perk.FxZzz = 0f;
            perk.EarLPitch = 24f * DEG; perk.EarRPitch = 24f * DEG;
            float a = SS(0.04f, 0.26f, t);
            Pose p = Blend(sleep, perk, a);
            p.EyeOpen = SS(0.05f, 0.28f, t);
            p.FxZzz = (1f - SS(0.02f, 0.16f, t)) * 0.85f;
            float b = SS(0.26f, 0.65f, t);
            p = Blend(p, idle, b);
            float bow = Win(t, 0.36f, 0.84f, 0.15f);
            p.PelY += 3f * bow;
            p.CheY -= 7f * bow; p.CheZ += 2f * bow;
            p.HeadY -= 12f * bow; p.HeadZ += 2f * bow; p.HeadPitch += 0.22f * bow;
            p.FLz += 14f * bow; p.FRz += 14f * bow;
            p.EarLPitch += 24f * DEG * bow; p.EarRPitch += 24f * DEG * bow;
            return p;
        }

        public static Pose RabbitPaw(string side, float t, float heading)
        {
            int mode = side == "pawLeft" ? 1 : side == "pawRight" ? -1 : 0;
            Pose p = RabbitBase();
            float raise = Bump(t, 0.22f, 0.26f);
            float hit = Win(t, 0.16f, 0.88f, 0.2f);
            float press = Win(t, 0.3f, 0.68f, 0.12f);
            if (mode == 0)
            {
                // Playful bunny rear-up raising both front paws wide showing the white chest/belly
                p.RootY += 4.5f * raise;
                p.PelY = 15.0f; p.PelZ = -5.5f;
                p.CheY = 28.5f + 2.5f * raise - 5.0f * hit; p.CheZ = 3.0f + 4.5f * hit;
                p.HeadY = 45.5f + 2.5f * raise - 7.5f * hit; p.HeadZ = 8.5f + 6.0f * hit;
                p.HeadPitch = -0.05f * raise + 0.20f * hit;
                p.FLx = 9.5f - 3.5f * hit; p.FRx = -(9.5f - 3.5f * hit);
                p.FLy = p.FRy = 26f * raise * (1f - 0.85f * hit);
                p.FLz = p.FRz = Mix(12f, RabbitReachZ, hit);
                p.FLc = p.FRc = 0.25f * raise;
                p.EarLPitch = p.EarRPitch = (6f + 16f * hit) * DEG;
                p.EarLSplay = p.EarRSplay = 0.10f + 0.14f * raise;
                p.EyeLookY = 0.15f * hit;
                return p;
            }
            float near = (heading >= -0.75f || heading <= -2.4f) ? 1f : -1f;
            p.RootYaw = 0.20f * near * (raise * 0.7f - hit * 0.5f);
            p.PelY = 15.5f; p.PelZ = -6.5f;
            p.CheY = 27.5f - 3.5f * hit - 0.5f * press; p.CheZ = 4.5f + 3.0f * hit;
            p.HeadY = 44.0f - 6.0f * hit; p.HeadZ = 10.5f + 3.5f * hit;
            p.HeadPitch = 0.20f * hit; p.HeadX = 1.2f * mode * hit;
            p.EarLPitch = p.EarRPitch = (10f + 14f * hit) * DEG;
            p.EarLSplay = p.EarRSplay = 0.10f + 0.10f * hit;
            if (mode > 0)
            {
                p.FLx = 6.2f - 1.2f * hit; p.FLy = 15f * raise * (1f - 0.85f * hit); p.FLz = Mix(13f, RabbitReachZ, hit); p.FLc = 0.20f * raise;
                p.FRx = -5.5f; p.FRy = 6.5f; p.FRz = 11.0f; p.FRc = 0.45f;
            }
            else
            {
                p.FRx = -6.2f + 1.2f * hit; p.FRy = 15f * raise * (1f - 0.85f * hit); p.FRz = Mix(13f, RabbitReachZ, hit); p.FRc = 0.20f * raise;
                p.FLx = 5.5f; p.FLy = 6.5f; p.FLz = 11.0f; p.FLc = 0.45f;
            }
            p.EyeLookY = 0.15f * hit;
            return p;
        }

        public static Pose RabbitStretchAt(float t, float h)
        {
            float u = Clamp(h / 28f, 0f, 1f);
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            Pose p = RabbitBase();
            p.PelX = 0f; p.PelY = 13.5f; p.PelZ = -14.5f;
            p.CheX = 0f; p.CheY = 13.5f + 5f * u + 0.4f * br; p.CheZ = 9.5f;
            p.HeadX = 0f; p.HeadY = 20.5f + 14f * u + 0.5f * br; p.HeadZ = 18.0f; p.HeadPitch = 0.12f - 0.15f * u;
            p.EarLPitch = p.EarRPitch = 68f * DEG;
            p.EarLSplay = p.EarRSplay = 0.14f;
            p.FLx = 5.2f; p.FLy = h; p.FLz = RabbitReachZ; p.FLc = 0f;
            p.FRx = -5.2f; p.FRy = h; p.FRz = RabbitReachZ; p.FRc = 0f;
            p.BLx = 9.5f; p.BLy = 0f; p.BLz = -17.5f; p.BLc = 0.15f;
            p.BRx = -9.5f; p.BRy = 0f; p.BRz = -17.5f; p.BRc = 0.15f;
            p.EyeOpen = 1f - Bump(t, 0.5f, 0.05f);
            p.EyeHappy = 0.35f;
            return p;
        }

        public static Pose RabbitRoll(float t)
        {
            Pose p = new Pose();
            p.RootPivotY = 18.5f;
            p.PelX = 0f; p.PelY = 15.5f; p.PelZ = -5.5f;
            p.CheX = 0f; p.CheY = 20.5f; p.CheZ = 2.0f;
            p.HeadX = 0f; p.HeadY = 18.0f; p.HeadZ = 10.0f; p.HeadPitch = 0.42f;
            p.FLx = 5.5f; p.FLy = 4f; p.FLz = 5f; p.FLc = 1f;
            p.FRx = -5.5f; p.FRy = 4f; p.FRz = 5f; p.FRc = 1f;
            p.BLx = 8.0f; p.BLy = 3f; p.BLz = -2f; p.BLc = 1f;
            p.BRx = -8.0f; p.BRy = 3f; p.BRz = -2f; p.BRc = 1f;
            p.EarLPitch = p.EarRPitch = 86f * DEG;
            p.EarLSplay = p.EarRSplay = 0.05f;
            p.TailGround = 0f;
            p.EyeOpen = 0.55f; p.EyeHappy = 0.65f;
            p.RootPitch = TAU * t;
            float under = (float)Math.Pow(0.5 + 0.5 * C(p.RootPitch - 130f * DEG), 1.5);
            p.RootY = 2.0f * under;
            p.ShadowScale = 1f - 0.08f * under;
            return p;
        }

        // Joyful bunny binky-spin with 3 happy hops, tucked front paws, and floating hearts.
        public static Pose RabbitPurr360(float t)
        {
            Pose p = RabbitSitBase();
            float e = Win(t, 0.06f, 0.94f, 0.10f);
            float u = Clamp((t - 0.08f) / 0.82f, 0f, 1f);
            float s = 0.14f, r;
            if (u < s) r = u * u / (2f * s);
            else if (u > 1f - s) r = (1f - s) - (1f - u) * (1f - u) / (2f * s);
            else r = u - s * 0.5f;
            p.RootYaw = t >= 0.90f ? TAU : TAU * r / (1f - s);
            float hops = (float)Math.Abs(S(3f * (float)Math.PI * u));
            p.RootY = 8.5f * hops * e;
            p.ShadowScale = 1f - 0.18f * hops * e;
            p.ShadowAlpha = 1f - 0.24f * hops * e;
            p.HeadYaw = 0f; p.HeadRoll = 8f * DEG * e * S(u * TAU * 3f);
            p.RootRoll = 5f * DEG * e * S(u * TAU * 3f);
            p.EarLPitch = p.EarRPitch = (6f + 16f * hops) * DEG;
            p.EarLSplay = p.EarRSplay = 0.12f + 0.14f * hops * e;
            p.EyeHappy = 0.90f * e;
            p.FxHearts = e;
            p.FxPurr = e;
            p.FxPhase = Frac(t * 3f);
            return p;
        }

        private static readonly float[] SmallFallT = new float[] { 0f, 0.06f, 0.14f, 0.38f, 0.46f, 0.54f, 0.62f, 0.83f, 0.90f, 0.96f, 1f };
        private static Pose[] _rabbitFall;
        private static Pose[] RabbitFallKeys()
        {
            if (_rabbitFall != null) return _rabbitFall;
            Pose idle = RabbitBase();
            Pose wind = idle.Clone();
            wind.CheY = 20.5f; wind.PelY = 16.5f; wind.HeadY = 36f; wind.HeadPitch = 0.10f;
            wind.EarLPitch = wind.EarRPitch = 22f * DEG; wind.EyeOpen = 0.7f;
            Pose spin = idle.Clone();
            spin.CheY = 24f; spin.PelY = 19f; spin.HeadY = 41f;
            spin.FLx = 10f; spin.FRx = -10f; spin.BLx = 12f; spin.BRx = -12f;
            spin.EarLSplay = spin.EarRSplay = 0.25f;
            Pose teeter = spin.Clone();
            teeter.RootRoll = -24f * DEG; teeter.CheX = 4f; teeter.HeadRoll = -0.28f;
            // Belly-up flop showing white tummy, dizzy spiral eyes, and all 4 paws waving up
            // Negative roll pairs with the +2.5 turn whirl so the belly aims straight toward the camera.
            Pose back = idle.Clone();
            back.RootRoll = -128f * DEG; back.RootYaw = -0.78f; back.RootY = 6f; back.RootZ = 2f;
            back.PelY = 18f; back.PelZ = -10f; back.CheY = 19f; back.CheZ = 7f;
            back.HeadY = 26f; back.HeadZ = 14f; back.HeadPitch = 0.92f; back.HeadYaw = 0.0f; back.HeadRoll = 0.0f;
            back.FLx = 12f; back.FLy = 2f; back.FLz = 11f; back.FLc = 0.25f;
            back.FRx = -12f; back.FRy = -1f; back.FRz = 10f; back.FRc = 0.25f;
            back.BLx = 13f; back.BLy = 1f; back.BLz = -11f; back.BLc = 0.2f;
            back.BRx = -13f; back.BRy = -2f; back.BRz = -10f; back.BRc = 0.2f;
            back.EarLPitch = back.EarRPitch = 16f * DEG;
            back.EarLSplay = back.EarRSplay = 0.65f;
            back.EyeDizzy = 1f; back.EyeOpen = 1f;
            Pose backB = back.Clone();
            backB.RootRoll = -124f * DEG; backB.RootY = 5f;
            Pose getup = idle.Clone();
            getup.RootRoll = -28f * DEG; getup.RootYaw = -0.20f; getup.RootY = 2f;
            getup.CheY = 17f; getup.PelY = 15f; getup.HeadY = 30f;
            getup.EarLSplay = getup.EarRSplay = 0.25f; getup.EyeOpen = 0.85f;
            Pose stand = idle.Clone();
            stand.CheY = 21f; stand.PelY = 16.5f; stand.HeadY = 37f;
            _rabbitFall = new Pose[] { idle, wind, spin, spin, teeter, back, backB, back, getup, stand, idle };
            return _rabbitFall;
        }

        public static Pose RabbitSpinFall(float t)
        {
            Pose p = Keys(t, SmallFallT, RabbitFallKeys());
            float e = Win(t, 0.08f, 0.42f, 0.05f);
            float u = Clamp((t - 0.10f) / 0.30f, 0f, 1f);
            p.RootYaw += TAU * 2.5f * (u * u * (3f - 2f * u));
            float d = Win(t, 0.56f, 0.83f, 0.05f), w = (t - 0.56f) / 0.12f;
            p.FLy += 3.5f * d * S(w * 7f); p.FRy += 3.5f * d * S(w * 7f + 2f);
            p.BLy += 4.0f * d * S(w * 6f + 1f); p.BRy += 4.0f * d * S(w * 6f + 3.5f);
            p.HeadRoll += 6f * DEG * d * S(w * 3.5f);
            p.EyeDizzy = SS(0.12f, 0.20f, t) * (1f - SS(0.87f, 0.91f, t));
            p.EyeOpen = 1f;
            p.EyePhase = t < 0.92f ? 3f * t : 0f;
            p.FxStars = SS(0.50f, 0.58f, t) * (1f - SS(0.84f, 0.90f, t));
            p.FxPhase = t < 0.95f ? Frac(t * 3f) : 0f;
            return p;
        }

        public static Pose RabbitMeow(float t)
        {
            Pose p = RabbitBase();
            float e = SS(0.03f, 0.17f, t) * (1f - SS(0.72f, 0.95f, t));
            float lift = Win(t, 0.04f, 0.18f, 0.04f);
            float stamp = Bump(t, 0.18f, 0.045f);
            p.CheY += 3.0f * e; p.HeadY += 4.5f * e; p.HeadZ += 1.5f * e;
            p.HeadPitch -= 0.24f * e;
            p.BRy += 6.5f * lift;
            p.RootSquash = 1f - 0.08f * stamp;
            p.EarLPitch += 12f * DEG * e; p.EarRPitch += 12f * DEG * e;
            p.EarLSplay += 10f * DEG * e; p.EarRSplay += 10f * DEG * e;
            p.MouthOpen = Math.Max(p.MouthOpen, e * 0.9f);
            p.EyeHappy = Math.Max(p.EyeHappy, SS(0.3f, 0.7f, e));
            p.FxMeow = e; p.FxLoud = 1f;
            return p;
        }

        private static Pose RabbitPose(string name, float t, float heading)
        {
            switch (name)
            {
                case "idle": return RabbitIdle(t);
                case "walk": return RabbitWalk(t);
                case "run": return RabbitRun(t);
                case "sit": return RabbitSit(t);
                case "loading": return RabbitLoading(t);
                case "lieDown": return RabbitLieDown(t);
                case "sleep": return RabbitSleep(t);
                case "wake": return RabbitWake(t);
                case "pawLeft": return RabbitPaw("pawLeft", t, heading);
                case "pawRight": return RabbitPaw("pawRight", t, heading);
                case "pawBoth": return RabbitPaw("pawBoth", t, heading);
                case "spinFall": return RabbitSpinFall(t);
                case "purr360": return RabbitPurr360(t);
                case "stretch": return RabbitStretchAt(t, 0f);
                case "meow": return RabbitMeow(t);
                case "roll": return RabbitRoll(t);
            }
            return RabbitIdle(t);
        }

        // ================================================================ HAMSTER

        private static Pose HamsterBase()
        {
            Pose p = new Pose();
            p.PelX = 0f; p.PelY = 15.0f; p.PelZ = -8.5f; p.PelRoll = 0f;
            p.CheX = 0f; p.CheY = 16.5f; p.CheZ = 5.5f; p.CheRoll = 0f;
            p.HeadX = 0f; p.HeadY = 23.5f; p.HeadZ = 11.0f; p.HeadPitch = 0.04f; p.HeadYaw = 0f; p.HeadRoll = 0f;
            p.FLx = 7.0f; p.FLy = 0f; p.FLz = 11.5f; p.FLc = 0.05f;
            p.FRx = -7.0f; p.FRy = 0f; p.FRz = 11.5f; p.FRc = 0.05f;
            p.BLx = 9.5f; p.BLy = 0f; p.BLz = -9.5f; p.BLc = 0.05f;
            p.BRx = -9.5f; p.BRy = 0f; p.BRz = -9.5f; p.BRc = 0.05f;
            p.EarLPitch = 6f * DEG; p.EarRPitch = 6f * DEG;
            p.EarLSplay = 0.12f; p.EarRSplay = 0.12f;
            p.TailGround = 1f;
            p.EyeOpen = 1f;
            return p;
        }

        public static Pose HamsterIdle(float t)
        {
            Pose p = HamsterBase();
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.RootSquash = 1f - 0.025f * br;
            p.PelY += 0.25f * br; p.CheY += 0.4f * br; p.HeadY += 0.35f * br;
            float tw = Bump(t, 0.55f, 0.03f);
            p.EarLPitch += 14f * DEG * tw; p.EarRSplay += 12f * DEG * Bump(t, 0.72f, 0.03f);
            p.HeadYaw += 5f * DEG * Bump(t, 0.58f, 0.18f);
            p.HeadRoll += 3.5f * DEG * Bump(t, 0.58f, 0.20f);
            p.EyeOpen = 1f - Bump(t, 0.24f, 0.035f);
            return p;
        }

        // Rapid pitter-patter waddle scurry with short alternating feet.
        public static Pose HamsterWalk(float t)
        {
            Pose p = HamsterBase();
            float z, y, c;
            const float stride = 22f;
            Foot(t - 0.00f, stride, 0.56f, 5.5f, out z, out y, out c); p.BLx = 10.2f; p.BLz = -10.5f + z; p.BLy = y; p.BLc = c;
            Foot(t - 0.25f, stride, 0.56f, 5.5f, out z, out y, out c); p.FLx = 7.4f; p.FLz = 11.5f + z; p.FLy = y; p.FLc = c;
            Foot(t - 0.50f, stride, 0.56f, 5.5f, out z, out y, out c); p.BRx = -10.2f; p.BRz = -10.5f + z; p.BRy = y; p.BRc = c;
            Foot(t - 0.75f, stride, 0.56f, 5.5f, out z, out y, out c); p.FRx = -7.4f; p.FRz = 11.5f + z; p.FRy = y; p.FRc = c;
            float b = S(2f * TAU * t);
            p.PelY = 15.0f + 0.8f * b; p.CheY = 16.5f + 0.8f * S(2f * TAU * t - 0.6f);
            p.PelRoll = 8.5f * DEG * C(TAU * t);
            p.CheRoll = 7.0f * DEG * C(TAU * t - 0.4f);
            p.CheX = 1.4f * S(TAU * t);
            p.HeadY = 26.0f + 0.6f * b; p.HeadZ = 13.0f;
            p.HeadRoll = -4.5f * DEG * C(TAU * t);
            p.HeadPitch = 0.0f;
            p.TailWave = 0.28f; p.TailPhase = TAU * 2f * t;
            return p;
        }

        // Zooming low hamster torpedo scurry.
        public static Pose HamsterRun(float t)
        {
            Pose p = HamsterBase();
            float z, y, c;
            const float stride = 48f;
            Foot(t - 0.00f, stride, 0.34f, 6.5f, out z, out y, out c); p.BLx = 10.2f; p.BLz = -12.0f + z; p.BLy = y; p.BLc = c;
            Foot(t - 0.12f, stride, 0.34f, 6.5f, out z, out y, out c); p.FRx = -7.4f; p.FRz = 12.0f + z; p.FRy = y; p.FRc = c;
            Foot(t - 0.50f, stride, 0.34f, 6.5f, out z, out y, out c); p.BRx = -10.2f; p.BRz = -12.0f + z; p.BRy = y; p.BRc = c;
            Foot(t - 0.62f, stride, 0.34f, 6.5f, out z, out y, out c); p.FLx = 7.4f; p.FLz = 12.0f + z; p.FLy = y; p.FLc = c;
            p.RootSquash = 0.94f;
            p.RootY = 2.8f * Math.Max(0f, S(2f * TAU * t));
            p.PelY = 14.0f; p.CheY = 14.8f; p.HeadY = 22.0f; p.HeadZ = 14.5f; p.HeadPitch = 0.04f;
            p.PelRoll = 7f * DEG * C(TAU * t);
            p.CheRoll = 5f * DEG * C(TAU * t - 0.35f);
            p.EarLPitch = p.EarRPitch = 26f * DEG;
            p.EarLSplay = p.EarRSplay = 0.22f;
            p.TailWave = 0.38f; p.TailPhase = TAU * 3f * t;
            return p;
        }

        private static Pose HamsterSitBase()
        {
            Pose p = new Pose();
            p.PelX = 0f; p.PelY = 14.0f; p.PelZ = -3.5f;
            p.CheX = 0f; p.CheY = 23.5f; p.CheZ = 0.5f;
            p.HeadX = 0f; p.HeadY = 34.0f; p.HeadZ = 3.5f; p.HeadYaw = 0.34f; p.HeadRoll = 0.08f; p.HeadPitch = -0.02f;
            // Both pink front paws clasped together over the cream tummy
            p.FLx = 4.6f; p.FLy = 13.5f; p.FLz = 13.0f; p.FLc = 0.55f;
            p.FRx = -4.6f; p.FRy = 13.5f; p.FRz = 13.0f; p.FRc = 0.55f;
            p.BLx = 9.5f; p.BLy = 0f; p.BLz = 1.5f; p.BLc = 0.15f;
            p.BRx = -9.5f; p.BRy = 0f; p.BRz = 1.5f; p.BRc = 0.15f;
            p.EarLPitch = 6f * DEG; p.EarRPitch = 6f * DEG;
            p.EarLSplay = 0.12f; p.EarRSplay = 0.12f;
            p.TailGround = 1f;
            return p;
        }

        public static Pose HamsterSit(float t)
        {
            Pose p = HamsterSitBase();
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            p.CheY += 0.4f * br; p.HeadY += 0.35f * br;
            float nib = 0.6f * S(TAU * 4f * t);
            p.FLy += nib; p.FRy -= nib * 0.5f;
            p.HeadRoll += 2.5f * DEG * S(TAU * t);
            p.HeadYaw += 3f * DEG * S(TAU * t + 0.5f);
            return p;
        }

        public static Pose HamsterLoading(float t)
        {
            Pose p = HamsterSit(t);
            float a = Win(t, 0.12f, 0.46f, 0.09f), b = Win(t, 0.58f, 0.92f, 0.09f);
            p.HeadRoll += 9f * DEG * a - 9f * DEG * b;
            p.HeadX += 1.0f * a - 1.0f * b;
            p.EyeOpen = 0.92f;
            p.SpinnerAlpha = 1f;
            p.SpinnerPhase = Frac(t * 3f);
            return p;
        }

        private static Pose HamsterSleepBase()
        {
            Pose p = new Pose();
            p.RootSquash = 0.88f;
            p.PelX = 0f; p.PelY = 11.5f; p.PelZ = -7.5f; p.PelRoll = 0.05f;
            p.CheX = 0f; p.CheY = 12.0f; p.CheZ = 4.0f;
            p.HeadX = 1.8f; p.HeadY = 13.5f; p.HeadZ = 11.5f; p.HeadYaw = 0.50f; p.HeadPitch = 0.18f; p.HeadRoll = 0.10f;
            p.EarLPitch = p.EarRPitch = 28f * DEG;
            p.EarLSplay = p.EarRSplay = 0.20f;
            p.FLx = 5.5f; p.FLy = 0.5f; p.FLz = 9.0f; p.FLc = 0.65f;
            p.FRx = -5.5f; p.FRy = 0.5f; p.FRz = 9.0f; p.FRc = 0.65f;
            p.BLx = 8.5f; p.BLy = 0f; p.BLz = -6.5f; p.BLc = 0.65f;
            p.BRx = -8.5f; p.BRy = 0f; p.BRz = -6.5f; p.BRc = 0.65f;
            p.EyeOpen = 0f; p.EyeHappy = 0f; p.FxZzz = 0.85f;
            return p;
        }

        public static Pose HamsterSleep(float t)
        {
            Pose p = HamsterSleepBase();
            float br = 0.5f - 0.5f * C(TAU * t);
            p.RootSquash = 0.88f + 0.03f * br;
            p.CheY += 0.5f * br; p.PelY += 0.3f * br; p.HeadY += 0.25f * br;
            return p;
        }

        public static Pose HamsterLieDown(float t)
        {
            Pose a = HamsterSit(0f), b = HamsterSleepBase();
            float k = SS(0.06f, 0.88f, t);
            Pose p = Blend(a, b, k);
            float hk = SS(0.28f, 0.94f, t);
            p.HeadY = Mix(34.0f, 13.5f, hk); p.HeadZ = Mix(3.5f, 11.5f, hk);
            p.HeadYaw = Mix(0.34f, 0.50f, hk);
            p.EyeOpen = 1f - SS(0.25f, 0.85f, t);
            p.FxZzz = SS(0.75f, 1f, t) * 0.85f;
            p.FxPhase = t;
            return p;
        }

        public static Pose HamsterWake(float t)
        {
            Pose sleep = HamsterSleepBase(), idle = HamsterIdle(0f);
            Pose perk = sleep.Clone();
            perk.RootSquash = 0.96f;
            perk.HeadY = 19.5f; perk.HeadZ = 11.0f; perk.HeadYaw = 0.22f; perk.HeadPitch = 0.05f;
            perk.EyeOpen = 0.7f; perk.FxZzz = 0f;
            perk.EarLPitch = perk.EarRPitch = 12f * DEG;
            float a = SS(0.04f, 0.28f, t);
            Pose p = Blend(sleep, perk, a);
            p.EyeOpen = SS(0.05f, 0.28f, t);
            p.FxZzz = (1f - SS(0.02f, 0.16f, t)) * 0.85f;
            return Blend(p, idle, SS(0.28f, 0.72f, t));
        }

        public static Pose HamsterPaw(string side, float t, float heading)
        {
            int mode = side == "pawLeft" ? 1 : side == "pawRight" ? -1 : 0;
            Pose p = HamsterBase();
            float raise = Bump(t, 0.22f, 0.26f);
            float hit = Win(t, 0.16f, 0.88f, 0.2f);
            if (mode == 0)
            {
                p.RootY += 3.5f * raise;
                p.PelY = 14.5f; p.PelZ = -4.0f;
                p.CheY = 21.5f + 2f * raise - 3.5f * hit; p.CheZ = 1.5f + 3f * hit;
                p.HeadY = 31.5f + 2f * raise - 5.5f * hit; p.HeadZ = 5.0f + 5f * hit;
                p.HeadPitch = -0.05f * raise + 0.16f * hit;
                p.FLx = 11.5f - 5.5f * hit; p.FRx = -(11.5f - 5.5f * hit);
                p.FLy = p.FRy = 22f * raise * (1f - 0.85f * hit);
                p.FLz = p.FRz = Mix(10f, HamsterReachZ, hit);
                p.FLc = p.FRc = 0.25f * raise;
                p.EyeLookY = 0.15f * hit;
                return p;
            }
            float near = (heading >= -0.75f || heading <= -2.4f) ? 1f : -1f;
            p.RootYaw = 0.20f * near * (raise * 0.7f - hit * 0.5f);
            p.PelY = 14.5f; p.PelZ = -4.5f;
            p.CheY = 20.5f - 2.5f * hit; p.CheZ = 2.0f + 2.5f * hit;
            p.HeadY = 30.0f - 4.0f * hit; p.HeadZ = 6.5f + 3.0f * hit;
            p.HeadPitch = 0.15f * hit; p.HeadX = 1.0f * mode * hit;
            if (mode > 0)
            {
                p.FLx = 7.0f - 1.5f * hit; p.FLy = 13f * raise * (1f - 0.85f * hit); p.FLz = Mix(11f, HamsterReachZ, hit); p.FLc = 0.2f * raise;
                p.FRx = -4.5f; p.FRy = 11.0f; p.FRz = 11.0f; p.FRc = 0.5f;
            }
            else
            {
                p.FRx = -7.0f + 1.5f * hit; p.FRy = 13f * raise * (1f - 0.85f * hit); p.FRz = Mix(11f, HamsterReachZ, hit); p.FRc = 0.2f * raise;
                p.FLx = 4.5f; p.FLy = 11.0f; p.FLz = 11.0f; p.FLc = 0.5f;
            }
            p.EyeLookY = 0.15f * hit;
            return p;
        }

        public static Pose HamsterStretchAt(float t, float h)
        {
            float u = Clamp(h / 24f, 0f, 1f);
            float br = 0.5f - 0.5f * C(TAU * 2f * t);
            Pose p = HamsterBase();
            p.RootSquash = 0.90f;
            p.PelX = 0f; p.PelY = 12.5f; p.PelZ = -11.5f;
            p.CheX = 0f; p.CheY = 12.5f + 4f * u + 0.35f * br; p.CheZ = 7.5f;
            p.HeadX = 0f; p.HeadY = 16.5f + 10f * u + 0.4f * br; p.HeadZ = 14.0f; p.HeadPitch = 0.12f - 0.12f * u;
            p.FLx = 6.2f; p.FLy = h; p.FLz = HamsterReachZ; p.FLc = 0f;
            p.FRx = -6.2f; p.FRy = h; p.FRz = HamsterReachZ; p.FRc = 0f;
            p.BLx = 9.0f; p.BLy = 0f; p.BLz = -14.0f; p.BLc = 0.1f;
            p.BRx = -9.0f; p.BRy = 0f; p.BRz = -14.0f; p.BRc = 0.1f;
            p.EyeOpen = 1f - Bump(t, 0.5f, 0.05f);
            p.EyeHappy = 0.35f;
            return p;
        }

        public static Pose HamsterRoll(float t)
        {
            Pose p = new Pose();
            p.RootPivotY = 16.5f;
            p.PelX = 0f; p.PelY = 14.5f; p.PelZ = -4.0f;
            p.CheX = 0f; p.CheY = 17.5f; p.CheZ = 1.5f;
            p.HeadX = 0f; p.HeadY = 16.0f; p.HeadZ = 7.5f; p.HeadPitch = 0.35f;
            p.FLx = 5.0f; p.FLy = 3f; p.FLz = 4f; p.FLc = 1f;
            p.FRx = -5.0f; p.FRy = 3f; p.FRz = 4f; p.FRc = 1f;
            p.BLx = 7.5f; p.BLy = 2f; p.BLz = -2f; p.BLc = 1f;
            p.BRx = -7.5f; p.BRy = 2f; p.BRz = -2f; p.BRc = 1f;
            p.EarLPitch = p.EarRPitch = 55f * DEG;
            p.EarLSplay = p.EarRSplay = 0.05f;
            p.EyeOpen = 0.55f; p.EyeHappy = 0.65f;
            p.RootPitch = TAU * t;
            float under = (float)Math.Pow(0.5 + 0.5 * C(p.RootPitch - 130f * DEG), 1.5);
            p.RootY = 1.5f * under;
            p.ShadowScale = 1f - 0.06f * under;
            return p;
        }

        public static Pose HamsterPurr360(float t)
        {
            Pose p = HamsterSitBase();
            float e = Win(t, 0.06f, 0.94f, 0.10f);
            float u = Clamp((t - 0.08f) / 0.82f, 0f, 1f);
            float s = 0.14f, r;
            if (u < s) r = u * u / (2f * s);
            else if (u > 1f - s) r = (1f - s) - (1f - u) * (1f - u) / (2f * s);
            else r = u - s * 0.5f;
            p.RootYaw = t >= 0.90f ? TAU : TAU * r / (1f - s);
            float hops = (float)Math.Abs(S(4f * (float)Math.PI * u));
            p.RootY = 3.5f * hops * e;
            p.RootRoll = 6f * DEG * e * S(u * TAU * 4f);
            p.HeadYaw = 0f; p.HeadRoll = 5f * DEG * e * S(u * TAU * 4f);
            p.EyeHappy = 0.95f * e;
            p.FxHearts = e;
            p.FxPurr = e;
            p.FxPhase = Frac(t * 3f);
            return p;
        }

        private static Pose[] _hamsterFall;
        private static Pose[] HamsterFallKeys()
        {
            if (_hamsterFall != null) return _hamsterFall;
            Pose idle = HamsterBase();
            Pose wind = idle.Clone();
            wind.CheY = 15.0f; wind.PelY = 14.0f; wind.HeadY = 21.5f; wind.HeadPitch = 0.08f; wind.EyeOpen = 0.7f;
            Pose spin = idle.Clone();
            spin.CheY = 17.5f; spin.PelY = 16.0f; spin.HeadY = 25.0f;
            spin.FLx = 9.5f; spin.FRx = -9.5f; spin.BLx = 11f; spin.BRx = -11f;
            Pose teeter = spin.Clone();
            teeter.RootRoll = -24f * DEG; teeter.CheX = 3f; teeter.HeadRoll = -0.25f;
            // Belly-up flop showing full cream tummy, dizzy spiral eyes, and all 4 pink paws waving up
            // Negative roll pairs with the +2.5 turn whirl so the belly aims straight toward the camera.
            Pose back = idle.Clone();
            back.RootRoll = -128f * DEG; back.RootYaw = -0.78f; back.RootY = 4f; back.RootZ = 1f;
            back.PelY = 15f; back.PelZ = -7.5f; back.CheY = 16f; back.CheZ = 5.0f;
            back.HeadY = 20f; back.HeadZ = 10.5f; back.HeadPitch = 0.90f; back.HeadYaw = 0.0f; back.HeadRoll = 0.0f;
            back.FLx = 12.5f; back.FLy = 1f; back.FLz = 8.5f; back.FLc = 0.25f;
            back.FRx = -12.5f; back.FRy = -1f; back.FRz = 8.0f; back.FRc = 0.25f;
            back.BLx = 13.0f; back.BLy = 0f; back.BLz = -7.5f; back.BLc = 0.2f;
            back.BRx = -13.0f; back.BRy = -2f; back.BRz = -7.0f; back.BRc = 0.2f;
            back.EarLPitch = back.EarRPitch = 16f * DEG;
            back.EarLSplay = back.EarRSplay = 0.35f;
            back.EyeDizzy = 1f; back.EyeOpen = 1f;
            Pose backB = back.Clone();
            backB.RootRoll = -124f * DEG; backB.RootY = 3.5f;
            Pose getup = idle.Clone();
            getup.RootRoll = -26f * DEG; getup.RootYaw = -0.18f; getup.RootY = 1.5f;
            getup.CheY = 14f; getup.PelY = 13f; getup.HeadY = 20f; getup.EyeOpen = 0.85f;
            Pose stand = idle.Clone();
            stand.CheY = 15.5f; stand.PelY = 14.5f; stand.HeadY = 22.5f;
            _hamsterFall = new Pose[] { idle, wind, spin, spin, teeter, back, backB, back, getup, stand, idle };
            return _hamsterFall;
        }

        public static Pose HamsterSpinFall(float t)
        {
            Pose p = Keys(t, SmallFallT, HamsterFallKeys());
            float u = Clamp((t - 0.10f) / 0.30f, 0f, 1f);
            p.RootYaw += TAU * 2.5f * (u * u * (3f - 2f * u));
            float d = Win(t, 0.56f, 0.83f, 0.05f), w = (t - 0.56f) / 0.12f;
            p.FLy += 3.0f * d * S(w * 7.5f); p.FRy += 3.0f * d * S(w * 7.5f + 2f);
            p.BLy += 3.5f * d * S(w * 6.5f + 1f); p.BRy += 3.5f * d * S(w * 6.5f + 3.5f);
            p.HeadRoll += 5f * DEG * d * S(w * 3.5f);
            p.EyeDizzy = SS(0.12f, 0.20f, t) * (1f - SS(0.87f, 0.91f, t));
            p.EyeOpen = 1f;
            p.EyePhase = t < 0.92f ? 3f * t : 0f;
            p.FxStars = SS(0.50f, 0.58f, t) * (1f - SS(0.84f, 0.90f, t));
            p.FxPhase = t < 0.95f ? Frac(t * 3f) : 0f;
            return p;
        }

        public static Pose HamsterMeow(float t)
        {
            Pose p = HamsterBase();
            float e = SS(0.03f, 0.17f, t) * (1f - SS(0.72f, 0.95f, t));
            p.CheY += 3.0f * e; p.HeadY += 4.5f * e; p.HeadZ += 1.2f * e;
            p.HeadPitch -= 22f * DEG * e;
            p.MouthOpen = Math.Max(p.MouthOpen, e * 0.9f);
            p.EyeHappy = Math.Max(p.EyeHappy, SS(0.3f, 0.7f, e));
            p.FxMeow = e; p.FxLoud = 1f;
            return p;
        }

        private static Pose HamsterPose(string name, float t, float heading)
        {
            switch (name)
            {
                case "idle": return HamsterIdle(t);
                case "walk": return HamsterWalk(t);
                case "run": return HamsterRun(t);
                case "sit": return HamsterSit(t);
                case "loading": return HamsterLoading(t);
                case "lieDown": return HamsterLieDown(t);
                case "sleep": return HamsterSleep(t);
                case "wake": return HamsterWake(t);
                case "pawLeft": return HamsterPaw("pawLeft", t, heading);
                case "pawRight": return HamsterPaw("pawRight", t, heading);
                case "pawBoth": return HamsterPaw("pawBoth", t, heading);
                case "spinFall": return HamsterSpinFall(t);
                case "purr360": return HamsterPurr360(t);
                case "stretch": return HamsterStretchAt(t, 0f);
                case "meow": return HamsterMeow(t);
                case "roll": return HamsterRoll(t);
            }
            return HamsterIdle(t);
        }
    }
}
