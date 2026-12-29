using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CatCursorFree
{
    // 3D-projected flat silhouette rig. The pose lives on the floor plane (x left, y up, z forward)
    // and is viewed from a camera raised 22 degrees above the horizon; the root yaw turns the whole
    // cat on that floor, so walking down the screen is the cat facing the viewer, not a sprite flip.
    // Geometry is solved every frame (spine, IK legs, tail chain, skull frame) and painted twice:
    // once expanded in the rim colour, once at true size in the coat colour.
    internal static partial class Renderer
    {
        // Room around the hotspot (the pointer) for the trailing body, tail, and a tall pair of ears;
        // the hotspot sits low so the cat stands on the floor just above the pointer. Margins cover the
        // full tow distance (Reach + CatEngine.TowMax) plus the tail on every side, so fast reversals and
        // jumps never run off the bitmap.
        public const float CanvasW = 360f;
        public const float CanvasH = 250f;
        public const float HotX = 180f;
        public const float HotY = 155f;
        public const float Reach = 41.8f;      // pointer sits this many cat units in front of the root, on the floor
        public const float ElevDeg = 22f;
        public const float SE = 0.3746066f;    // sin(22 deg)
        public const float CE = 0.9271839f;    // cos(22 deg)
        private const float HeadScale = 0.8f, SkX = 26f, SkY = 20f, SkZ = 21.5f;   // skull radii in skull-local units

        public static float SpeciesReach(int kind)
        {
            if (kind == Species.Rabbit) return 33.5f;
            if (kind == Species.Hamster) return 29.5f;
            if (kind == Species.Bear) return 36.5f;
            if (kind == Species.Giraffe) return 41.0f;
            if (kind == Species.Bird) return 28.5f;
            if (kind == Species.Flyer) return 30.0f;
            if (kind == Species.Frog) return 30.5f;
            if (kind == Species.Swimmer) return 36.0f;
            if (kind == Species.Jelly) return 30.0f;
            return Reach;
        }

        private static void SkullRadii(int kind, out float skX, out float skY, out float skZ)
        {
            SkullRadii(kind, "", out skX, out skY, out skZ);
        }

        private static void SkullRadii(int kind, string style, out float skX, out float skY, out float skZ)
        {
            if (style == "arowana") { skX = 16.5f; skY = 16.0f; skZ = 24.5f; return; }
            if (style == "shark") { skX = 20.5f; skY = 17.5f; skZ = 24.5f; return; }
            if (style == "whale") { skX = 25.5f; skY = 22.0f; skZ = 24.5f; return; }
            if (kind == Species.Jelly) { skX = 24.5f; skY = 19.5f; skZ = 24.5f; return; }
            if (kind == Species.Rabbit) { skX = 24.5f; skY = 22.0f; skZ = 22.5f; return; }
            if (kind == Species.Hamster) { skX = 27.5f; skY = 21.0f; skZ = 22.0f; return; }
            if (kind == Species.Bear) { skX = 25.5f; skY = 22.0f; skZ = 22.0f; return; }
            if (kind == Species.Giraffe) { skX = 20.0f; skY = 17.5f; skZ = 22.5f; return; }
            if (kind == Species.Bird) { skX = 22.5f; skY = 21.5f; skZ = 21.5f; return; }
            if (kind == Species.Flyer) { skX = 21.5f; skY = 20.5f; skZ = 21.5f; return; }
            if (kind == Species.Frog) { skX = 26.5f; skY = 17.5f; skZ = 21.0f; return; }
            skX = SkX; skY = SkY; skZ = SkZ;
        }

        private struct V3
        {
            public float X, Y, Z;
            public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
        }

        private struct P2
        {
            public float X, Y, D;               // screen x/y and camera depth (bigger = nearer)
            public P2(float x, float y, float d) { X = x; Y = y; D = d; }
            public static implicit operator PointF(P2 p) { return new PointF(p.X, p.Y); }
        }

        private sealed class Leg
        {
            public P2 Hip, Knee, Paw, Foot, Toe;
            public V3 Knee3, Foot3;
            public float Curl;
            public bool Front;
        }

        private sealed class Sk
        {
            public P2 Pelvis, Mid, Chest, Neck, Head;
            public P2 EarLBase, EarLTip, EarRBase, EarRTip;
            public P2[] Tail;
            public V3 Tail3;
            public P2 CottonTail;
            public P2[] Trunk;
            public V3 TrunkTip;
            public P2 WingLBase, WingLTip, WingRBase, WingRTip;
            public V3 WingL3, WingR3;
            public P2 FinLBase, FinLTip, FinRBase, FinRTip;
            public V3 FinL3, FinR3;
            public V3[] Tail3Chain;
            public P2[][] Tentacles;
            public float[] TentacleDepth;
            public float SwimPhase, SwimWave, Swim, Squash = 1f, MouthOpen, FxMeow;
            public bool EyeShut, EyeSmile;
            public Leg FL, FR, BL, BR;
            public V3 HeadC, Ax, Ay, Az;
            public V3 Pel3, Mid3, Che3, SpineDir, SpineBack, SpineLat;
            public float PelR, CheR;
            public float HeadX, HeadY, Up;
            public int Kind;
            public string Style = "", Worn = "none";
            public V3 Fwd3;
        }

        // ---------------------------------------------------------------- vector helpers

        private static V3 Add(V3 a, V3 b) { return new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        private static V3 Add(V3 a, V3 b, float k) { return new V3(a.X + b.X * k, a.Y + b.Y * k, a.Z + b.Z * k); }
        private static V3 Sub(V3 a, V3 b) { return new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        private static V3 Sub(V3 a, V3 b, float k) { return new V3(a.X - b.X * k, a.Y - b.Y * k, a.Z - b.Z * k); }
        private static V3 Mul(V3 a, float k) { return new V3(a.X * k, a.Y * k, a.Z * k); }
        private static float Dot(V3 a, V3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        private static float LenV(V3 a) { return (float)Math.Sqrt(a.X * a.X + a.Y * a.Y + a.Z * a.Z); }
        private static V3 Nrm(V3 a) { float l = LenV(a); return l > 1e-6f ? new V3(a.X / l, a.Y / l, a.Z / l) : new V3(0, 0, 1); }
        private static V3 Nrm(V3 a, V3 fallback) { float l = LenV(a); return l > 1e-6f ? new V3(a.X / l, a.Y / l, a.Z / l) : fallback; }
        private static V3 Cross(V3 a, V3 b) { return new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); }
        private static V3 LerpV(V3 a, V3 b, float t) { return new V3(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t); }
        private static float Smooth(float v, float a, float b) { float t = (v - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3f - 2f * t); }
        private static float ClampF(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        private static float Lerp(float a, float b, float t) { return a + (b - a) * t; }

        private static V3 RotAxis(V3 v, V3 k, float a)
        {
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a), d = Dot(v, k) * (1f - c);
            V3 x = Cross(k, v);
            return new V3(v.X * c + x.X * s + k.X * d, v.Y * c + x.Y * s + k.Y * d, v.Z * c + x.Z * s + k.Z * d);
        }

        // Camera: screen y = z * sin(elev) - y * cos(elev); depth grows toward the viewer.
        private static P2 Project(V3 p)
        {
            return new P2(p.X, p.Z * SE - p.Y * CE, p.Z * CE + p.Y * SE);
        }

        // ---------------------------------------------------------------- root frame

        private sealed class Frame
        {
            public float Rx, Ry, Rz, Pivot, Lift, Kx, Sq;
            public float Cy, Sy, Cp, Sp, Cr, Sr;

            public V3 Dir(V3 d) { return Turn(d.X, d.Y, d.Z); }
            public V3 Vec(V3 d) { return Turn(d.X * Kx, d.Y * Sq, d.Z * Kx); }

            private V3 Turn(float x, float y, float z)
            {
                float x1 = x * Cr - y * Sr, y1 = x * Sr + y * Cr;
                float y2 = y1 * Cp - z * Sp, z2 = y1 * Sp + z * Cp;
                return new V3(x1 * Cy + z2 * Sy, y2, -x1 * Sy + z2 * Cy);
            }

            public V3 Pt(V3 p)
            {
                V3 q = Turn(p.X * Kx, p.Y * Sq - Pivot, p.Z * Kx);
                return new V3(q.X + Rx, q.Y + Pivot + Ry + Lift, q.Z + Rz);
            }
        }

        // ---------------------------------------------------------------- IK and solve

        private static void Ik(V3 hip, V3 target, float l1, float l2, V3 pole, out V3 knee, out V3 paw)
        {
            V3 d = Sub(target, hip);
            float L = LenV(d);
            float reach = (l1 + l2) * 0.985f;
            paw = target;
            if (L > reach)
            {
                float s = Math.Min(L / reach, 1.7f);
                l1 *= s; l2 *= s;
                if (L > reach * 1.7f)
                {
                    paw = Add(hip, d, reach * 1.7f / L);
                    d = Sub(paw, hip); L = LenV(d);
                }
            }
            V3 n = Nrm(d, new V3(0, -1, 0));
            float Lc = Math.Max(L, Math.Abs(l1 - l2) + 0.5f);
            V3 p = Sub(pole, n, Dot(pole, n));
            if (LenV(p) < 0.05f) p = Sub(new V3(0, 1, 0), n, n.Y);
            p = Nrm(p, new V3(0, 1, 0));
            float a = ClampF((l1 * l1 - l2 * l2 + Lc * Lc) / (2f * Lc), -l1, l1);
            float h = (float)Math.Sqrt(Math.Max(0f, l1 * l1 - a * a));
            knee = Add(Add(hip, n, a), p, h);
        }

        private static V3 Place(V3 o, V3 lat, V3 head2, float side, float l, float dn, float fw, float roll)
        {
            float c = (float)Math.Cos(roll), s = (float)Math.Sin(roll), a = side * l, b = -dn;
            float x = a * c - b * s, y = a * s + b * c;
            return Add(Add(new V3(o.X, o.Y + y, o.Z), lat, x), head2, fw);
        }

        private static Leg SolveLeg(string which, int side, bool front, float tx, float ty, float tz, float curl,
            Frame F, V3 pel, V3 che, V3 head2, V3 lat, float up, float latRoll, float fwdRoll, int kind)
        {
            V3 hip;
            float ankOff, l1, l2, toeLen;
            if (kind == Species.Rabbit)
            {
                hip = front
                    ? Place(che, lat, head2, side, 7.2f, 3.5f + 1.0f * up, 2.5f + 5.0f * up, fwdRoll)
                    : Place(pel, lat, head2, side, 10.5f + 1.5f * up, 2.5f - 2.0f * up, 2.0f * up, latRoll);
                ankOff = front ? 3.4f : 3.8f;
                l1 = front ? 7.2f : 10.5f;
                l2 = front ? 7.2f : 10.0f;
                toeLen = front ? 3.8f : 8.5f;
            }
            else if (kind == Species.Hamster)
            {
                hip = front
                    ? Place(che, lat, head2, side, 9.0f, 5.0f, 3.5f + 4.5f * up, fwdRoll)
                    : Place(pel, lat, head2, side, 11.2f, 5.5f, -1.5f + 2.0f * up, latRoll);
                ankOff = 2.6f;
                l1 = 5.5f;
                l2 = 5.5f;
                toeLen = front ? 3.6f : 4.4f;
            }
            else if (kind == Species.Bear)
            {
                hip = front
                    ? Place(che, lat, head2, side, 10.2f, 5.0f, 2.0f + 5.0f * up, fwdRoll)
                    : Place(pel, lat, head2, side, 11.0f, 4.5f, 1.5f * up, latRoll);
                ankOff = 4.0f; l1 = 9.5f; l2 = 9.0f; toeLen = 5.5f;
            }
            else if (kind == Species.Giraffe)
            {
                hip = front
                    ? Place(che, lat, head2, side, 7.6f, 4.5f, 2.0f + 4.0f * up, fwdRoll)
                    : Place(pel, lat, head2, side, 8.2f, 4.5f, 1.5f * up, latRoll);
                ankOff = 3.6f; l1 = 16.5f; l2 = 16.5f; toeLen = 4.4f;
            }
            else if (kind == Species.Bird || kind == Species.Flyer)
            {
                hip = Place(pel, lat, head2, side, 6.2f, 3.5f, 1.0f, latRoll);
                ankOff = 2.6f; l1 = 6.5f; l2 = 6.5f; toeLen = 6.8f;
            }
            else if (kind == Species.Frog)
            {
                hip = front
                    ? Place(che, lat, head2, side, 8.5f, 3.5f, 3.5f, fwdRoll)
                    : Place(pel, lat, head2, side, 11.5f, 2.5f, 0.0f, latRoll);
                ankOff = 2.8f; l1 = front ? 6.5f : 10.0f; l2 = front ? 6.5f : 9.5f; toeLen = front ? 4.5f : 7.8f;
            }
            else
            {
                hip = front
                    ? Place(che, lat, head2, side, 8.6f, 5f + 1f * up, 1f + 9.5f * up, fwdRoll)
                    : Place(pel, lat, head2, side, 9.2f + 2f * up, 5f - 4f * up, 2.5f * up, latRoll);
                ankOff = 4.6f;
                l1 = front ? 10.5f : 11.5f;
                l2 = front ? 10.5f : 11.0f;
                toeLen = 6.5f;
            }
            float lift = Smooth(ty, 4f, 16f);
            curl = ClampF(curl, 0f, 1f);
            V3 flat = (kind == Species.Hamster && !front)
                ? Nrm(Add(new V3(0.38f * side, -0.06f, 0.25f), head2, 0.35f), new V3(0, 0, 1))
                : Nrm(Add(new V3(0.1f * side, 0, 1f), head2, 0.6f), new V3(0, 0, 1));
            V3 ank0 = new V3(tx, ty + ankOff, tz);
            V3 nd = Nrm(Sub(ank0, hip), new V3(0, -1, 0));
            V3 hinge = Cross(nd, lat);
            float g = front ? -1f : 1f;
            float dnlat = Dot(nd, lat);
            V3 pole = Add(Add(new V3(hinge.X * g, hinge.Y * g, hinge.Z * g), front ? new V3(0, 1, 0) : head2, 0.7f * g * dnlat * dnlat), lat, 0.28f * side);
            V3 knee, paw;
            Ik(hip, ank0, l1, l2, pole, out knee, out paw);
            V3 fd = Nrm(Add(Nrm(Sub(paw, knee), new V3(0, -1, 0)), head2, front ? 0.9f : 0f), new V3(0, 0, 1));
            V3 dir = Nrm(LerpV(flat, fd, lift * (kind == Species.Hamster ? 0.60f : 0.85f)), flat);
            dir = Nrm(LerpV(dir, new V3(0, -1, -0.25f), curl * 0.8f), flat);
            float cOff = kind == Species.Hamster ? 0.8f : 1.8f;
            V3 c = Add(paw, dir, cOff); c.Y -= 0.2f;
            Leg L = new Leg();
            L.Front = front; L.Curl = curl;
            L.Knee3 = F.Pt(knee);
            L.Foot3 = F.Pt(c);
            L.Hip = Project(F.Pt(hip));
            L.Knee = Project(L.Knee3);
            L.Paw = Project(F.Pt(paw));
            L.Foot = Project(L.Foot3);
            L.Toe = Project(F.Pt(Add(c, dir, toeLen)));
            return L;
        }

        private sealed class EarPt { public float X, Y, Z, Hw, Th; }

        private static float Leaf(float d, float a, float p)
        {
            float q = 1f - (float)Math.Pow(1f - Math.Min(d / 34f, 1f), p);
            return a * (float)Math.Pow(Math.Max(0f, q), 0.86f);
        }

        private static EarPt EarPoint(float side, float pitch, float splay, float d)
        {
            float o = 1f + Leaf(d, 10.4f, 1.9f), i = 1f + Leaf(d, 12.5f, 1.6f), th = 1f + Leaf(d, 9.5f, 1.5f);
            float w = Smooth(-d, -34f, -10f);
            float x = 15.5f + (o - i) * 0.5f, y = 41f - d, z = -2.5f + 0.06f * d;
            float px = 15f, py = 13f, pz = -2f;
            float a = -pitch * w, b = -splay * w;
            float dx = x - px, dy = y - py, dz = z - pz, t;
            t = dy * (float)Math.Cos(a) - dz * (float)Math.Sin(a); dz = dy * (float)Math.Sin(a) + dz * (float)Math.Cos(a); dy = t;
            t = dx * (float)Math.Cos(b) - dy * (float)Math.Sin(b); dy = dx * (float)Math.Sin(b) + dy * (float)Math.Cos(b); dx = t;
            EarPt e = new EarPt();
            e.X = side * (px + dx); e.Y = py + dy; e.Z = pz + dz;
            e.Hw = (o + i) * 0.5f; e.Th = th;
            return e;
        }

        private static EarPt DogEarPoint(float side, float pitch, float splay, bool tip)
        {
            EarPt e = new EarPt();
            if (!tip)
            {
                e.X = side * 18.5f;
                e.Y = 13.5f;
                e.Z = 2.0f;
            }
            else
            {
                e.X = side * (25.5f + splay * 6.5f);
                e.Y = -11.5f + pitch * 7.5f;
                e.Z = 4.5f + pitch * 4.5f;
            }
            return e;
        }

        // Tall upright rabbit ears: sleek narrow leaf rising from the crown, allowing full fold-back
        // along the spine during sleep, stretch, and roll.
        private static EarPt RabbitEarPoint(float side, float pitch, float splay, bool tip)
        {
            EarPt e = new EarPt();
            if (!tip)
            {
                e.X = side * 8.2f;
                e.Y = 15.5f;
                e.Z = -2.5f;
                e.Hw = 3.8f;
            }
            else
            {
                const float len = 36f;
                float sp = 0.08f + ClampF(splay, -0.2f, 1.2f) * 0.85f;
                float pt = ClampF(pitch, -0.3f, 1.60f);
                float cp = (float)Math.Cos(pt);
                e.X = side * (8.2f + (float)Math.Sin(sp) * len * cp);
                e.Y = 15.5f + (float)Math.Cos(sp) * len * cp;
                e.Z = -2.5f - (float)Math.Sin(pt) * len;
                e.Hw = 3.8f;
            }
            return e;
        }

        // Small wide-set round hamster ears perched on the upper temples of the skull.
        private static EarPt HamsterEarPoint(float side, float pitch, float splay, bool tip)
        {
            EarPt e = new EarPt();
            if (!tip)
            {
                e.X = side * 17.5f;
                e.Y = 13.5f;
                e.Z = -1.5f;
                e.Hw = 4.2f;
            }
            else
            {
                const float len = 8.2f;
                float sp = 0.62f + ClampF(splay, -0.2f, 1.2f) * 0.55f;
                float pt = ClampF(pitch, -0.2f, 1.2f) * 0.65f;
                float cp = (float)Math.Cos(pt);
                e.X = side * (17.5f + (float)Math.Sin(sp) * len * cp);
                e.Y = 13.5f + (float)Math.Cos(sp) * len * cp;
                e.Z = -1.5f - (float)Math.Sin(pt) * len;
                e.Hw = 4.2f;
            }
            return e;
        }

        // Tail radius by species: cat tapers 4.5 -> 1.7, dog is short and plump, rabbit is a round puff,
        // hamster a tiny stub. k is the segment fraction (1/n..1); kd is the segment midpoint used by the
        // cat silhouette taper.
        private static float TailRadius(int kind, float k, float kd)
        {
            if (kind == Species.Dog) return 5.0f + (3.6f - 5.0f) * (float)Math.Pow(k, 0.9f);
            if (kind == Species.Rabbit) return 5.2f + 0.5f * k;
            if (kind == Species.Hamster) return 2.8f + (2.0f - 2.8f) * k;
            return 4.5f + (1.7f - 4.5f) * (float)Math.Pow(kd, 0.9f);
        }

        private static Sk Solve(Pose P, float heading, float rootX, float rootZ, Palette pal)
        {
            float totalYaw = heading + P.RootYaw;
            Frame F = new Frame();
            F.Rx = rootX + P.RootX; F.Ry = P.RootY; F.Rz = rootZ + P.RootZ;
            F.Pivot = P.RootPivotY;
            float sq = ClampF(P.RootSquash, 0.4f, 2f);
            F.Sq = sq; F.Kx = 1f / (float)Math.Sqrt(sq);
            F.Cy = (float)Math.Cos(totalYaw); F.Sy = (float)Math.Sin(totalYaw);
            F.Cp = (float)Math.Cos(P.RootPitch); F.Sp = (float)Math.Sin(P.RootPitch);
            F.Cr = (float)Math.Cos(P.RootRoll); F.Sr = (float)Math.Sin(P.RootRoll);

            V3 pel = new V3(P.PelX, P.PelY, P.PelZ), che = new V3(P.CheX, P.CheY, P.CheZ);
            V3 sv = Sub(che, pel), sd = Nrm(sv);
            float sl = LenV(sv);
            float up = Smooth(sd.Y, 0.05f, 0.85f);
            V3 head2 = Nrm(new V3(sv.X, 0f, Math.Max(sv.Z, -6f) + 9f + 6f * up), new V3(0, 0, 1));
            V3 lat = new V3(head2.Z, 0f, -head2.X);

            // arched spine
            V3 back = new V3(-head2.X * up, 1f - up, -head2.Z * up);
            back = Nrm(Sub(back, sd, Dot(back, sd)), new V3(0, 1, 0));
            float arch = ClampF(1.5f + (28f - sl) * 0.35f, -2f, 7f);
            V3 mid = Add(LerpV(pel, che, 0.5f), back, arch);

            // keep the torso out of the floor whatever the root does
            float floorMin = pal.Kind == Species.Rabbit ? 7.5f : (pal.Kind == Species.Hamster || pal.Kind == Species.Frog) ? 7.0f : 8f;
            float sink = (pal.IsSwimmer || pal.IsJelly) ? 0f : (floorMin - Math.Min(F.Pt(pel).Y - P.RootY, F.Pt(che).Y - P.RootY));
            F.Lift = Math.Max(0f, sink);

            // head frame
            float cy = (float)Math.Cos(P.HeadYaw), sy = (float)Math.Sin(P.HeadYaw);
            float cp = (float)Math.Cos(P.HeadPitch), sp = (float)Math.Sin(P.HeadPitch);
            float cr = (float)Math.Cos(P.HeadRoll), sr = (float)Math.Sin(P.HeadRoll);
            V3 HX, HY, HZ;
            HeadTurn(F, 1, 0, 0, cy, sy, cp, sp, cr, sr, out HX);
            HeadTurn(F, 0, 1, 0, cy, sy, cp, sp, cr, sr, out HY);
            HeadTurn(F, 0, 0, 1, cy, sy, cp, sp, cr, sr, out HZ);
            const float hs = HeadScale;
            float skX, skY, skZ;
            SkullRadii(pal.Kind, pal.Style ?? "", out skX, out skY, out skZ);
            V3 HXw = Mul(HX, hs), HYw = Mul(HY, hs), HZw = Mul(HZ, hs);
            float hBlend = pal.Kind == Species.Giraffe ? 1.0f : pal.Kind == Species.Rabbit ? 0.92f : (pal.Kind == Species.Hamster || pal.Kind == Species.Bird || pal.Kind == Species.Flyer || pal.Kind == Species.Frog || pal.IsSwimmer || pal.IsJelly) ? 0.90f : 0.85f;
            V3 headC = F.Pt(LerpV(che, new V3(P.HeadX, P.HeadY, P.HeadZ), hBlend));
            float hDrop = (float)Math.Sqrt(Math.Pow(HXw.Y * skX, 2) + Math.Pow(HYw.Y * skY, 2) + Math.Pow(HzwOf(HZw).Y * skZ, 2));
            if (!pal.IsSwimmer && !pal.IsJelly)
                headC.Y += Math.Max(0f, hDrop - (headC.Y - P.RootY));

            Sk sk = new Sk();
            sk.Kind = pal.Kind;
            sk.Style = pal.Style ?? "";
            sk.SwimPhase = P.TailPhase;
            sk.SwimWave = P.TailWave;
            sk.Swim = ClampF(P.Swim, 0f, 1f);
            sk.Squash = sq;
            sk.MouthOpen = P.MouthOpen;
            sk.FxMeow = P.FxMeow;
            sk.EyeSmile = P.EyeHappy > 0.5f;
            sk.EyeShut = sk.EyeSmile || P.EyeOpen < 0.3f;
            sk.Fwd3 = F.Dir(head2);
            sk.HeadC = headC; sk.Ax = HX; sk.Ay = HY; sk.Az = HZ; sk.Up = up;
            sk.Pel3 = F.Pt(pel); sk.Mid3 = F.Pt(mid); sk.Che3 = F.Pt(che);
            sk.SpineDir = F.Dir(sd); sk.SpineBack = F.Dir(back); sk.SpineLat = F.Dir(lat);
            sk.PelR = pal.Style == "arowana" ? 9.0f
                : pal.Style == "shark" ? 9.2f
                : pal.Style == "whale" ? 13.0f
                : pal.IsJelly ? 10.0f
                : pal.Style == "squirrel" ? Lerp(13.0f, 14.5f, up)
                : pal.Style == "mouse" ? Lerp(13.2f, 14.4f, up)
                : pal.Kind == Species.Rabbit ? Lerp(19.0f, 21.5f, up)
                : pal.Kind == Species.Hamster ? Lerp(17.8f, 19.2f, up)
                : pal.Kind == Species.Bear ? Lerp(18.5f, 20.5f, up)
                : pal.Kind == Species.Giraffe ? Lerp(12.0f, 13.4f, up)
                : pal.Kind == Species.Bird ? Lerp(16.2f, 17.5f, up)
                : pal.Kind == Species.Flyer ? Lerp(14.5f, 15.8f, up)
                : pal.Kind == Species.Frog ? Lerp(16.0f, 17.0f, up)
                : Lerp(14.8f, 19f, up);
            sk.CheR = pal.Style == "arowana" ? 12.2f
                : pal.Style == "shark" ? 15.0f
                : pal.Style == "whale" ? 18.8f
                : pal.IsJelly ? 12.0f
                : pal.Style == "squirrel" ? Lerp(11.8f, 13.0f, up)
                : pal.Style == "mouse" ? Lerp(12.4f, 13.4f, up)
                : pal.Kind == Species.Rabbit ? Lerp(14.2f, 15.6f, up)
                : pal.Kind == Species.Hamster ? Lerp(17.2f, 17.5f, up)
                : pal.Kind == Species.Bear ? Lerp(17.8f, 19.0f, up)
                : pal.Kind == Species.Giraffe ? Lerp(11.6f, 13.0f, up)
                : pal.Kind == Species.Bird ? Lerp(15.0f, 15.8f, up)
                : pal.Kind == Species.Flyer ? Lerp(14.0f, 15.0f, up)
                : pal.Kind == Species.Frog ? Lerp(15.2f, 16.0f, up)
                : Lerp(14.6f, 16.4f, up);
            if (pal.Style == "elephant") { sk.PelR *= 1.15f; sk.CheR *= 1.16f; }
            sk.Pelvis = Project(sk.Pel3);
            sk.Mid = Project(sk.Mid3);
            sk.Chest = Project(sk.Che3);
            V3 nl = Add(che, sd, 6f);
            sk.Neck = Project(LerpV(F.Pt(nl), headC, 0.45f));
            sk.Head = Project(headC);
            sk.HeadX = sk.Head.X; sk.HeadY = sk.Head.Y;

            sk.FL = SolveLeg("FL", 1, true, P.FLx, P.FLy, P.FLz, P.FLc, F, pel, che, head2, lat, up, P.PelRoll, P.CheRoll, pal.Kind);
            sk.FR = SolveLeg("FR", -1, true, P.FRx, P.FRy, P.FRz, P.FRc, F, pel, che, head2, lat, up, P.PelRoll, P.CheRoll, pal.Kind);
            sk.BL = SolveLeg("BL", 1, false, P.BLx, P.BLy, P.BLz, P.BLc, F, pel, che, head2, lat, up, P.PelRoll, P.CheRoll, pal.Kind);
            sk.BR = SolveLeg("BR", -1, false, P.BRx, P.BRy, P.BRz, P.BRc, F, pel, che, head2, lat, up, P.PelRoll, P.CheRoll, pal.Kind);

            if (pal.IsSwimmer || pal.IsJelly)
            {
                SolveAquaticExtras(sk, P, pal, F, pel, che, head2, back, lat, sd, up, headC, HXw, HYw, HZw);
                return sk;
            }

            // tail: cat/dog use a 12-segment chain; rabbit has a round cottontail puff; hamster has no visible tail
            int kind = pal.Kind;
            if (kind == Species.Rabbit)
            {
                float tw = (float)Math.Sin(P.TailPhase) * P.TailWave * 1.4f;
                V3 tailLocal = Add(Add(pel, head2, -13.5f - 2.0f * up), back, -1.5f + 2.5f * (1f - up));
                tailLocal = Add(tailLocal, lat, tw);
                V3 tw3 = F.Pt(tailLocal);
                if (tw3.Y < P.RootY + 6.0f) tw3.Y = P.RootY + 6.0f;
                sk.Tail3 = tw3;
                sk.CottonTail = Project(tw3);
                sk.Tail = new P2[] { sk.CottonTail };
            }
            else if (kind == Species.Hamster)
            {
                sk.Tail = new P2[0];
            }
            else
            {
                const int n = 12;
                float seg = kind == Species.Dog ? 24f / n : 52f / n;
                float lift = kind == Species.Dog ? ClampF(P.TailLift * 0.42f, -0.08f, 0.52f) : P.TailLift;
                float tside = P.TailSide;
                float waveAmp = kind == Species.Dog ? Math.Max(P.TailWave * 1.55f, 0.22f) : P.TailWave;
                float curlUp = kind == Species.Dog ? P.TailCurlUp * 0.28f : P.TailCurlUp;
                V3 hd = new V3(-head2.X, 0f, -head2.Z);
                V3 d = new V3(-head2.X * (float)Math.Cos(lift), (float)Math.Sin(lift), -head2.Z * (float)Math.Cos(lift));
                V3 u = new V3(head2.X * (float)Math.Sin(lift), (float)Math.Cos(lift), head2.Z * (float)Math.Sin(lift));
                V3 Y = new V3(0, 1, 0);
                d = RotAxis(d, Y, -tside); u = RotAxis(u, Y, -tside);
                V3 pLocal = Add(Add(Add(pel, sd, -9f - up), head2, -3f - 7f * up), back, 3f * (1f - up));
                V3 p = F.Pt(pLocal);               // the chain lives in world space after this point
                V3 dw = F.Dir(d), uw = F.Dir(u);
                P2[] tail = new P2[n + 1];
                float flr = P.RootY, gnd = ClampF(P.TailGround, 0f, 1f);
                float fy0 = flr + (kind == Species.Dog ? 5.0f : 4.5f);
                if (gnd > 0f && p.Y < fy0)
                {
                    p.Y = p.Y + (fy0 - p.Y) * gnd;
                }
                tail[0] = Project(p);
                V3 ph = RotAxis(hd, Y, -tside);
                ph.Y = 0;
                float phLen = (float)Math.Sqrt(ph.X * ph.X + ph.Z * ph.Z);
                ph = phLen > 0.05f ? new V3(ph.X / phLen, 0, ph.Z / phLen) : new V3(0, 0, 1);
                float wPrev = 0f;
                for (int i = 1; i <= n; i++)
                {
                    V3 s = Cross(uw, dw);
                    float k = (float)i / n;
                    float w = waveAmp * (float)Math.Sin(P.TailPhase - 3.6f * k) * (0.15f + 0.85f * k);
                    float bs = P.TailCurlSide / n + (w - wPrev), bu = curlUp / n;
                    wPrev = w;
                    V3 d1 = Nrm(Add(dw, s, -(float)Math.Tan(ClampF(bs, -1.2f, 1.2f))), dw);
                    float cb = (float)Math.Cos(bu), sb = (float)Math.Sin(bu);
                    V3 d2 = Add(new V3(d1.X * cb, d1.Y * cb, d1.Z * cb), uw, sb);
                    uw = Nrm(Sub(uw, d1, sb / Math.Max(0.2f, cb)), uw);
                    dw = Nrm(d2, dw);
                    uw = Nrm(Sub(uw, dw, Dot(uw, dw)), uw);
                    V3 a = p;
                    V3 q = Add(a, dw, seg);
                    float tr = TailRadius(kind, k, k);
                    float fy = flr + tr;
                    if (gnd > 0f && q.Y < fy)
                    {
                        V3 q0 = q, u0 = uw;
                        float push = Math.Min(1f, (fy - q.Y) / seg), ny = q.Y + (fy - q.Y) * gnd;
                        float dy = ClampF(ny - a.Y, -seg, seg);
                        float want = (float)Math.Sqrt(Math.Max(0.05f, seg * seg - dy * dy));
                        // keep trailing the way it already goes, so a tail pressed straight down never flips over
                        float kk = Math.Max(0f, 0.45f - (dw.X * ph.X + dw.Z * ph.Z));
                        float hx = dw.X + ph.X * kk, hz = dw.Z + ph.Z * kk, hl = (float)Math.Sqrt(hx * hx + hz * hz);
                        if (hl < 1e-4f) { hx = ph.X; hz = ph.Z; hl = 1f; }
                        q = new V3(a.X + hx / hl * want, ny, a.Z + hz / hl * want);
                        dw = Nrm(Sub(q, a), dw);
                        uw = Nrm(Add(uw, Y, 3f * push * gnd), Y);
                        uw = Nrm(Sub(uw, dw, Dot(uw, dw)), Y);
                        if (gnd < 1f)
                        {
                            q = LerpV(q0, q, gnd);
                            dw = Nrm(Sub(q, a), dw);
                            uw = LerpV(u0, uw, gnd);
                            uw = Nrm(Sub(uw, dw, Dot(uw, dw)), u0);
                        }
                    }
                    float dl = (float)Math.Sqrt(dw.X * dw.X + dw.Z * dw.Z);
                    float px = ph.X * (1f - dl) + dw.X, pz = ph.Z * (1f - dl) + dw.Z;
                    float pm = (float)Math.Sqrt(px * px + pz * pz);
                    if (pm > 1e-4f) ph = new V3(px / pm, 0, pz / pm);
                    p = q;
                    tail[i] = Project(q);
                }
                sk.Tail = tail;
            }

            // ears
            EarPt bL, tL, bR, tR;
            if (kind == Species.Dog)
            {
                bL = DogEarPoint(1f, P.EarLPitch, P.EarLSplay, false);
                tL = DogEarPoint(1f, P.EarLPitch, P.EarLSplay, true);
                bR = DogEarPoint(-1f, P.EarRPitch, P.EarRSplay, false);
                tR = DogEarPoint(-1f, P.EarRPitch, P.EarRSplay, true);
            }
            else if (kind == Species.Rabbit)
            {
                bL = RabbitEarPoint(1f, P.EarLPitch, P.EarLSplay, false);
                tL = RabbitEarPoint(1f, P.EarLPitch, P.EarLSplay, true);
                bR = RabbitEarPoint(-1f, P.EarRPitch, P.EarRSplay, false);
                tR = RabbitEarPoint(-1f, P.EarRPitch, P.EarRSplay, true);
            }
            else if (kind == Species.Hamster)
            {
                bL = HamsterEarPoint(1f, P.EarLPitch, P.EarLSplay, false);
                tL = HamsterEarPoint(1f, P.EarLPitch, P.EarLSplay, true);
                bR = HamsterEarPoint(-1f, P.EarRPitch, P.EarRSplay, false);
                tR = HamsterEarPoint(-1f, P.EarRPitch, P.EarRSplay, true);
            }
            else
            {
                bL = EarPoint(1f, P.EarLPitch, P.EarLSplay, 25f);
                tL = EarPoint(1f, P.EarLPitch, P.EarLSplay, 0f);
                bR = EarPoint(-1f, P.EarRPitch, P.EarRSplay, 25f);
                tR = EarPoint(-1f, P.EarRPitch, P.EarRSplay, 0f);
            }
            V3 ebl = SkullPt(headC, HXw, HYw, HZw, bL); V3 etl = SkullPt(headC, HXw, HYw, HZw, tL);
            V3 ebr = SkullPt(headC, HXw, HYw, HZw, bR); V3 etr = SkullPt(headC, HXw, HYw, HZw, tR);
            sk.EarLBase = Project(ebl); sk.EarLTip = Project(etl);
            sk.EarRBase = Project(ebr); sk.EarRTip = Project(etr);
            if (pal.IsZoo)
            {
                SolveZooExtras(sk, P, pal, F, pel, che, head2, back, lat, sd, up, headC, HXw, HYw, HZw);
            }
            return sk;
        }

        private static V3 HzwOf(V3 v) { return v; }

        private static V3 SkullPt(V3 c, V3 hx, V3 hy, V3 hz, EarPt e)
        {
            return new V3(c.X + hx.X * e.X + hy.X * e.Y + hz.X * e.Z,
                          c.Y + hx.Y * e.X + hy.Y * e.Y + hz.Y * e.Z,
                          c.Z + hx.Z * e.X + hy.Z * e.Y + hz.Z * e.Z);
        }

        // Head rotation: roll, pitch, yaw applied to a local direction, then root rotation.
        private static void HeadTurn(Frame F, float x, float y, float z, float cy, float sy, float cp, float sp, float cr, float sr, out V3 w)
        {
            float x1 = x * cr - y * sr, y1 = x * sr + y * cr;
            float y2 = y1 * cp - z * sp, z2 = y1 * sp + z * cp;
            V3 local = new V3(x1 * cy + z2 * sy, y2, -x1 * sy + z2 * cy);
            w = F.Dir(local);
        }

        // ---------------------------------------------------------------- drawing

        // Poses live in absolute floor units (cat units; x right, z away). ptX/ptZ is where the pointer
        // sits on that floor, and it is pinned to the canvas hotspot: the cat is drawn around it.
        public static void Draw(Graphics g, Pose p, float heading, Config cfg) { Draw(g, p, heading, cfg, 0f, 0f, 0f, 0f); }

        public static void Draw(Graphics g, Pose p, float heading, Config cfg, float rootX, float rootZ, float ptX, float ptZ)
        {
            Palette pal = Palettes.Get(cfg.Coat);
            Sk sk = Solve(p, heading, rootX, rootZ, pal);
            sk.Worn = Wardrobe.Resolve(cfg.Accessory, DateTime.Now);
            bool hat = IsHat(sk.Worn), hatBehind = hat && HatFacesAway(sk), band = sk.Worn == "redwhite";
            GraphicsState view = g.Save();
            g.TranslateTransform(HotX - ptX, HotY - ptZ * SE);

            DrawShadow(g, p, heading, rootX, rootZ);

            // The travel view turns the whole body on screen about its own centre. The pivot sits at a fixed
            // height so a stroke's bob stays along the body axis instead of the screen vertical.
            PointF pivot = sk.Mid;
            if (pal.IsSwimmer || pal.IsJelly)
                pivot = Project(new V3(rootX + p.RootX, pal.IsJelly ? 40f : 31f, rootZ + p.RootZ));
            float tiltDeg = p.Tilt * 57.29578f;
            GraphicsState body = g.Save();
            if (tiltDeg != 0f)
            {
                g.TranslateTransform(pivot.X, pivot.Y);
                g.RotateTransform(tiltDeg);
                g.TranslateTransform(-pivot.X, -pivot.Y);
            }

            float rim = cfg.Sticker ? ((pal.IsSmallPet || pal.IsZoo) ? 1.85f : 1.7f) : (cfg.Outline ? 0.8f : 0f);
            if (rim > 0f)
            {
                Color rc = cfg.Sticker ? Color.FromArgb(255, 246, 246, 243) : pal.Outline;
                DrawSilhouette(g, sk, rim, rc, pal, true);
                if (hat) DrawHat(g, sk, pal, rim, rc, true);
                else if (band) DrawHeadband(g, sk, rim, rc, true);
            }
            if (cfg.Sticker && pal.PaleContour && !pal.Contour.IsEmpty)
            {
                DrawSilhouette(g, sk, 0.55f, pal.Contour, pal, true);
            }
            if (hatBehind) DrawHat(g, sk, pal, 0f, Color.Empty, false);
            DrawSilhouette(g, sk, 0f, pal.Base, pal, false);
            // the medusa bell turns without its face, so what it wears on top goes with the bell
            if (hat && !hatBehind && pal.IsJelly) DrawHat(g, sk, pal, 0f, Color.Empty, false);
            if (band && pal.IsJelly) DrawHeadband(g, sk, 0f, Color.Empty, false);
            // where the head lands once tilted; effects anchor there and stay upright
            float hc = (float)Math.Cos(p.Tilt), hs = (float)Math.Sin(p.Tilt);
            float hx = sk.Head.X - pivot.X, hy = sk.Head.Y - pivot.Y;
            P2 headShown = new P2(pivot.X + hx * hc - hy * hs, pivot.Y + hx * hs + hy * hc, sk.Head.D);
            if (pal.IsJelly && tiltDeg != 0f)
            {
                // a medusa keeps its cartoon face upright inside the turned bell
                g.Restore(body);
                body = g.Save();
                g.TranslateTransform(headShown.X - sk.Head.X, headShown.Y - sk.Head.Y);
            }
            if (pal.IsSwimmer || pal.IsJelly)
            {
                DrawAquaticFace(g, p, sk, pal);
            }
            else if (pal.IsZoo)
            {
                DrawZooFace(g, p, sk, pal);
            }
            else
            {
                if (pal.Stripes)
                {
                    DrawHeadTabbyDecals(g, sk, pal);
                }
                if (pal.IsDog)
                {
                    DrawDogFace(g, p, sk, pal);
                }
                else if (pal.IsSmallPet)
                {
                    DrawSmallPetFace(g, p, sk, pal);
                }
                else
                {
                    DrawCatMuzzle(g, p, sk, pal);
                    DrawFace(g, p, sk, pal);
                }
            }

            if (sk.Worn == "glasses" || sk.Worn == "shades" || sk.Worn == "hearts") DrawGlasses(g, sk, pal);
            if (hat && !hatBehind && !pal.IsJelly) DrawHat(g, sk, pal, 0f, Color.Empty, false);
            if (band && !pal.IsJelly) DrawHeadband(g, sk, 0f, Color.Empty, false);

            g.Restore(body);
            sk.Head = headShown;

            float spinVis = Smooth(sk.Az.Y * SE + sk.Az.Z * CE, -0.5f, -0.15f);
            if (p.SpinnerAlpha * spinVis > 0.03f)
                DrawSpinner(g, sk, p.SpinnerPhase, p.SpinnerAlpha * spinVis, pal);
            if (p.FxPurr > 0.03f)
                DrawPurr(g, sk.Mid.X, (sk.Mid.Y + sk.Chest.Y) * 0.5f, p.FxPhase, p.FxPurr, 28f, pal);
            if (p.FxHearts > 0.03f)
                DrawHearts(g, sk.Head.X, sk.Head.Y - (pal.IsRabbit || pal.Style == "deer" ? 28f : 18f), p.FxPhase, p.FxHearts, 22f);
            if (p.FxStars > 0.02f || p.EyeDizzy > 0.05f)
                DrawStars(g, sk.Head.X, sk.Head.Y - 8f, p.FxPhase, Math.Max(p.FxStars, p.EyeDizzy * 0.8f), 25f);
            if (p.FxZzz > 0.02f)
                DrawZzz(g, p.FxPhase, p.FxZzz, sk.Head.X + 13f, sk.Head.Y - 22f);
            bool speaking = p.Note != null && p.Note.Amount > 0.02f;
            if (speaking || p.FxMeow > 0.02f)
            {
                float bubbleLift = (hat ? 12f : 0f) + ((pal.IsRabbit || pal.Style == "deer") ? 40f : pal.Style == "whale" ? 36f : (pal.Style == "chicken" || pal.Style == "owl") ? 34f : pal.IsGiraffe ? 20f : pal.IsFlyer ? 24f : (pal.IsSwimmer || pal.IsJelly) ? 28f : 26f);
                if (speaking)
                    DrawNote(g, sk.Head.X, sk.Head.Y - bubbleLift + 6f, (rootZ + p.RootZ) * SE, p.Note, new RectangleF(ptX - HotX, ptZ * SE - HotY, CanvasW, CanvasH));
                else DrawMeowBubble(g, sk.Head.X, sk.Head.Y - bubbleLift, p.FxPhase, p.FxMeow, p.FxLoud, pal);
            }
            g.Restore(view);

            if (p.Marker && p.MarkerStyle != "none")
                DrawMarker(g, p.MarkerStyle, p.MarkerColor);
        }

        private static void DrawShadow(Graphics g, Pose p, float heading, float rootX, float rootZ)
        {
            float a = ClampF(p.ShadowAlpha, 0f, 1f);
            if (a <= 0.02f) return;
            float hy = heading + p.RootYaw;
            float rx = 23f * ClampF(p.ShadowScale, 0.4f, 1.4f);
            // centre the pool under the middle of the torso, on the floor
            float wx = rootX + p.RootX - 2f * (float)Math.Sin(hy);
            float wz = rootZ + p.RootZ - 2f * (float)Math.Cos(hy);
            float cx = wx, cy = wz * SE;
            using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(40f * a), 0, 0, 0)))
                g.FillEllipse(b, cx - rx, cy - rx * SE * 1.05f, rx * 2f, rx * SE * 2.1f);
        }

        private static bool IsLegInFrontOfTorso(Leg L, V3 body3, V3 spineBack)
        {
            V3 bellyN = Mul(spineBack, -1f);
            if (bellyN.Y * SE + bellyN.Z * CE > 0.35f && Dot(Sub(L.Foot3, body3), bellyN) > -2f)
                return true;
            return L.Foot3.Z >= body3.Z - 2.0f;
        }

        private static void DrawCottonTail(Graphics g, Sk sk, Palette pal, float e, Color color, bool isRim)
        {
            float r = 6.2f + e;
            P2 t = sk.CottonTail;
            if (isRim)
            {
                using (SolidBrush br = new SolidBrush(color))
                    g.FillEllipse(br, t.X - r, t.Y - r, r * 2f, r * 2f);
                return;
            }
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(85, pal.Dark.R, pal.Dark.G, pal.Dark.B)))
                g.FillEllipse(sh, t.X - r + 0.4f, t.Y - r + 1.2f, r * 2f, r * 2f);
            using (SolidBrush br = new SolidBrush(pal.Belly))
                g.FillEllipse(br, t.X - r, t.Y - r, r * 2f, r * 2f);
        }

        private static void DrawHeadEllipse(Graphics g, Sk sk, float e, Color color)
        {
            float skX, skY, skZ;
            SkullRadii(sk.Kind, sk.Style, out skX, out skY, out skZ);
            float sux = sk.Ax.X * skX * HeadScale, suy = (sk.Ax.Z * SE - sk.Ax.Y * CE) * skX * HeadScale;
            float svx = sk.Ay.X * skY * HeadScale, svy = (sk.Ay.Z * SE - sk.Ay.Y * CE) * skY * HeadScale;
            float swx = sk.Az.X * skZ * HeadScale, swy = (sk.Az.Z * SE - sk.Az.Y * CE) * skZ * HeadScale;
            float mxx = sux * sux + svx * svx + swx * swx, mxy = sux * suy + svx * svy + swx * swy, myy = suy * suy + svy * svy + swy * swy;
            float tr = mxx + myy, disc = (float)Math.Sqrt(Math.Max(0f, tr * tr * 0.25f - (mxx * myy - mxy * mxy)));
            float r1 = (float)Math.Sqrt(Math.Max(0.01f, tr * 0.5f + disc)) + e;
            float r2 = (float)Math.Sqrt(Math.Max(0.01f, tr * 0.5f - disc)) + e;
            float ang = 0.5f * (float)Math.Atan2(2f * mxy, mxx - myy) * 180f / (float)Math.PI;
            using (SolidBrush b = new SolidBrush(color))
            {
                GraphicsState st = g.Save();
                g.TranslateTransform(sk.Head.X, sk.Head.Y);
                g.RotateTransform(ang);
                g.FillEllipse(b, -r1, -r2, r1 * 2f, r2 * 2f);
                g.Restore(st);
            }
        }

        private static void DrawSmallPetSilhouette(Graphics g, Pen pen, Sk sk, float e, Color color, Palette pal, bool isRim)
        {
            float up = sk.Up;
            float pelW, midW, cheW, neckR;
            if (pal.IsRabbit)
            {
                pelW = 2f * Lerp(19.0f, 21.5f, up);
                midW = 2f * Lerp(17.5f, 19.5f, up);
                cheW = 2f * Lerp(14.2f, 15.6f, up);
                neckR = Lerp(10.8f, 11.8f, up);
            }
            else
            {
                pelW = 2f * Lerp(17.8f, 19.2f, up);
                midW = 2f * Lerp(18.6f, 20.0f, up);
                cheW = 2f * Lerp(17.2f, 17.5f, up);
                neckR = Lerp(15.2f, 15.6f, up);
            }

            if (isRim)
            {
                pen.Color = color;
                DrawSmallPetLegSil(g, pen, sk.FL, e, up, pal, true);
                DrawSmallPetLegSil(g, pen, sk.FR, e, up, pal, true);
                DrawSmallPetLegSil(g, pen, sk.BL, e, up, pal, true);
                DrawSmallPetLegSil(g, pen, sk.BR, e, up, pal, true);
                if (pal.IsRabbit) DrawCottonTail(g, sk, pal, e, color, true);
                DrawCapsule(g, pen, sk.Pelvis, sk.Mid, (pelW + midW) * 0.5f + 2f * e);
                DrawCapsule(g, pen, sk.Mid, sk.Chest, (midW + cheW) * 0.5f + 2f * e);
                DrawCapsule(g, pen, sk.Chest, sk.Neck, (cheW + 2f * neckR) * 0.5f + 2f * e);
                DrawCapsule(g, pen, sk.Neck, sk.Head, 2f * neckR * 0.95f + 2f * e);
                DrawScarf(g, sk, pal, e, color, true);
                if (pal.IsRabbit)
                {
                    DrawRabbitEarSil(g, pen, sk.EarLBase, sk.EarLTip, e);
                    DrawRabbitEarSil(g, pen, sk.EarRBase, sk.EarRTip, e);
                }
                else
                {
                    DrawRoundEarSil(g, pen, sk.EarLBase, sk.EarLTip, e);
                    DrawRoundEarSil(g, pen, sk.EarRBase, sk.EarRTip, e);
                }
                DrawHeadEllipse(g, sk, e, color);
                return;
            }

            bool flFront = IsLegInFrontOfTorso(sk.FL, sk.Che3, sk.SpineBack);
            bool frFront = IsLegInFrontOfTorso(sk.FR, sk.Che3, sk.SpineBack);
            bool blFront = IsLegInFrontOfTorso(sk.BL, sk.Pel3, sk.SpineBack);
            bool brFront = IsLegInFrontOfTorso(sk.BR, sk.Pel3, sk.SpineBack);
            bool tailFront = pal.IsRabbit && (sk.Tail3.Z >= sk.Pel3.Z - 1f);

            // 1. Far legs
            pen.Color = pal.Base;
            if (!flFront) DrawSmallPetLegSil(g, pen, sk.FL, 0f, up, pal, false);
            if (!frFront) DrawSmallPetLegSil(g, pen, sk.FR, 0f, up, pal, false);
            if (!blFront) DrawSmallPetLegSil(g, pen, sk.BL, 0f, up, pal, false);
            if (!brFront) DrawSmallPetLegSil(g, pen, sk.BR, 0f, up, pal, false);

            // 2. Far cottontail
            if (pal.IsRabbit && !tailFront) DrawCottonTail(g, sk, pal, 0f, color, false);

            // 3. Torso capsules
            pen.Color = pal.Base;
            DrawLoft(g, pen, new P2[] { sk.Pelvis, sk.Mid, sk.Chest }, new float[] { (pelW + midW) * 0.5f, (midW + cheW) * 0.5f }, pal.Base);

            // 4. Neck capsule (drawn BEFORE the ventral bib so the chest/neck front stays white/cream)
            pen.Color = pal.Base;
            DrawCapsule(g, pen, sk.Chest, sk.Neck, (cheW + 2f * neckR) * 0.5f);
            DrawCapsule(g, pen, sk.Neck, sk.Head, 2f * neckR * 0.95f);

            // 5. Ventral chest + belly patch before near legs
            DrawSmallPetBelly(g, sk, pal);

            // 6. Near legs (paws rest naturally over chest/belly and hind feet show in back view)
            pen.Color = pal.Base;
            if (flFront) DrawSmallPetLegSil(g, pen, sk.FL, 0f, up, pal, false);
            if (frFront) DrawSmallPetLegSil(g, pen, sk.FR, 0f, up, pal, false);
            if (blFront) DrawSmallPetLegSil(g, pen, sk.BL, 0f, up, pal, false);
            if (brFront) DrawSmallPetLegSil(g, pen, sk.BR, 0f, up, pal, false);

            // 7. Near cottontail
            if (pal.IsRabbit && tailFront) DrawCottonTail(g, sk, pal, 0f, color, false);

            DrawScarf(g, sk, pal, 0f, color, false);

            // 8. Depth-sorted ears
            bool leftFirst = sk.EarLTip.D <= sk.EarRTip.D;
            P2 b1 = leftFirst ? sk.EarLBase : sk.EarRBase, t1 = leftFirst ? sk.EarLTip : sk.EarRTip;
            P2 b2 = leftFirst ? sk.EarRBase : sk.EarLBase, t2 = leftFirst ? sk.EarRTip : sk.EarLTip;
            pen.Color = pal.Base;
            if (pal.IsRabbit)
            {
                DrawRabbitEarSil(g, pen, b1, t1, 0f);
                DrawSmallPetInnerEar(g, sk, pal, b1, t1, false);
                DrawRabbitEarSil(g, pen, b2, t2, 0f);
                DrawSmallPetInnerEar(g, sk, pal, b2, t2, false);
            }
            else
            {
                DrawRoundEarSil(g, pen, b1, t1, 0f);
                DrawSmallPetInnerEar(g, sk, pal, b1, t1, true);
                DrawRoundEarSil(g, pen, b2, t2, 0f);
                DrawSmallPetInnerEar(g, sk, pal, b2, t2, true);
            }

            // 9. Skull ellipse
            DrawHeadShaded(g, sk, pal.Base, pal.Base);
        }

        private static void DrawSilhouette(Graphics g, Sk sk, float e, Color color, Palette pal, bool isRim)
        {
            using (Pen pen = new Pen(color, 1f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;

                if (pal.IsSwimmer)
                {
                    DrawSwimmerSilhouette(g, pen, sk, e, color, pal, isRim);
                    return;
                }
                if (pal.IsJelly)
                {
                    DrawJellySilhouette(g, pen, sk, e, color, pal, isRim);
                    return;
                }
                if (pal.IsZoo)
                {
                    DrawZooSilhouette(g, pen, sk, e, color, pal, isRim);
                    return;
                }
                if (pal.IsSmallPet)
                {
                    DrawSmallPetSilhouette(g, pen, sk, e, color, pal, isRim);
                    return;
                }

                // tail
                DrawTailChain(g, pen, sk, pal, e, color, isRim);

                // legs (each nearer leg naturally covers farther leg stripes)
                if (!isRim) pen.Color = MixC(color, ShadeOf(color), FarLeg(sk.FL, sk.FR));
                DrawLegSil(g, pen, sk.FL, e, sk.Up, pal, isRim);
                if (!isRim && pal.Stripes) DrawSingleLegStripes(g, sk.FL, pal);
                if (!isRim) pen.Color = MixC(color, ShadeOf(color), FarLeg(sk.FR, sk.FL));
                DrawLegSil(g, pen, sk.FR, e, sk.Up, pal, isRim);
                if (!isRim && pal.Stripes) DrawSingleLegStripes(g, sk.FR, pal);
                if (!isRim) pen.Color = MixC(color, ShadeOf(color), FarLeg(sk.BL, sk.BR));
                DrawLegSil(g, pen, sk.BL, e, sk.Up, pal, isRim);
                if (!isRim && pal.Stripes) DrawSingleLegStripes(g, sk.BL, pal);
                if (!isRim) pen.Color = MixC(color, ShadeOf(color), FarLeg(sk.BR, sk.BL));
                DrawLegSil(g, pen, sk.BR, e, sk.Up, pal, isRim);
                if (!isRim && pal.Stripes) DrawSingleLegStripes(g, sk.BR, pal);

                // torso: a loft from pelvis to chest, fatter when the cat sits upright
                float up = sk.Up;
                float pelW = 2f * Lerp(14.8f, 19f, up), midW = 2f * Lerp(14.4f, 19f, up), cheW = 2f * Lerp(14.6f, 16.4f, up);
                float neckR = Lerp(10.6f, 12.6f, up);
                pen.Color = color;
                if (isRim)
                {
                    DrawCapsule(g, pen, sk.Pelvis, sk.Mid, (pelW + midW) * 0.5f + 2f * e);
                    DrawCapsule(g, pen, sk.Mid, sk.Chest, (midW + cheW) * 0.5f + 2f * e);
                }
                else DrawLoft(g, pen, new P2[] { sk.Pelvis, sk.Mid, sk.Chest }, new float[] { (pelW + midW) * 0.5f, (midW + cheW) * 0.5f }, color);

                // subtle seated front-leg crease lines for dimensional silhouettes
                if (!isRim && sk.Up > 0.25f && (pal.IsDog || pal.Stripes))
                {
                    int ca = (int)(110f * Smooth(sk.Up, 0.25f, 0.7f));
                    using (Pen cp = new Pen(Color.FromArgb(ca, pal.Dark), 1.3f))
                    {
                        cp.StartCap = LineCap.Round; cp.EndCap = LineCap.Round;
                        DrawLegCrease(g, cp, sk.FL);
                        DrawLegCrease(g, cp, sk.FR);
                    }
                }

                // Draw torso stripes BEFORE neck, ears, and head so back-of-head never gets painted over.
                if (!isRim && pal.Stripes) DrawTorsoStripes(g, sk, pal);

                // neck: chest to head, narrowing toward the skull
                DrawCapsule(g, pen, sk.Chest, sk.Neck, (cheW + 2f * neckR) * 0.5f + 2f * e);
                DrawCapsule(g, pen, sk.Neck, sk.Head, 2f * neckR * 0.95f + 2f * e);

                DrawScarf(g, sk, pal, e, color, isRim);

                // ears (dog floppy ears depth-sort behind/in-front of skull)
                bool earLFront = sk.EarLTip.D >= sk.Head.D;
                bool earRFront = sk.EarRTip.D >= sk.Head.D;
                if (pal.IsDog)
                {
                    Color earCol = isRim ? color : pal.Dark;
                    pen.Color = earCol;
                    if (isRim || !earLFront) DrawDogEarSil(g, pen, sk.EarLBase, sk.EarLTip, e);
                    if (isRim || !earRFront) DrawDogEarSil(g, pen, sk.EarRBase, sk.EarRTip, e);
                    pen.Color = color;
                }
                else
                {
                    DrawEarSil(g, pen, sk.EarLBase, sk.EarLTip, e);
                    DrawEarSil(g, pen, sk.EarRBase, sk.EarRTip, e);
                }

                // head: exact silhouette of the skull ellipsoid, an ellipse from the projected shape matrix
                if (isRim) DrawHeadEllipse(g, sk, e, color);
                else DrawHeadShaded(g, sk, color, color);

                if (pal.IsDog && !isRim)
                {
                    pen.Color = pal.Dark;
                    if (earLFront) DrawDogEarSil(g, pen, sk.EarLBase, sk.EarLTip, e);
                    if (earRFront) DrawDogEarSil(g, pen, sk.EarRBase, sk.EarRTip, e);
                    pen.Color = color;
                }
            }
        }

        private static void DrawTailChain(Graphics g, Pen pen, Sk sk, Palette pal, float e, Color color, bool isRim)
        {
            Color tailCol = color;
            if (!isRim)
            {
                if (pal.IsDog) tailCol = pal.Belly;
                else if (pal.IsRabbit) tailCol = pal.Light;
                else if (pal.IsHamster) tailCol = pal.Pink;
            }
            pen.Color = tailCol;
            int n = sk.Tail.Length - 1;
            for (int i = 1; i <= n; i++)
            {
                float k = (float)i / n;
                float r = TailRadius(pal.Kind, k, k - 0.5f / n);
                pen.Width = Math.Max(1.2f, r * 2f + 2f * e);
                g.DrawLine(pen, sk.Tail[i - 1].X, sk.Tail[i - 1].Y, sk.Tail[i].X, sk.Tail[i].Y);
            }
            if (!isRim && pal.Stripes) DrawTailStripes(g, sk, pal);
            pen.Color = color;
        }

        private static void DrawLegCrease(Graphics g, Pen pen, Leg L)
        {
            float x0 = Lerp(L.Hip.X, L.Knee.X, 0.25f);
            float y0 = Lerp(L.Hip.Y, L.Knee.Y, 0.25f);
            float x1 = Lerp(L.Knee.X, L.Foot.X, 0.45f);
            float y1 = Lerp(L.Knee.Y, L.Foot.Y, 0.45f);
            g.DrawLine(pen, x0, y0, x1, y1);
        }

        // Rounded drooping floppy puppy ear hanging from the upper side of the skull.
        private static void DrawDogEarSil(Graphics g, Pen pen, P2 b, P2 tip, float e)
        {
            float dx = tip.X - b.X, dy = tip.Y - b.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.5f)
            {
                float r = 7.0f + e;
                using (SolidBrush br = new SolidBrush(pen.Color))
                    g.FillEllipse(br, b.X - r, b.Y - r, r * 2f, r * 2f);
                return;
            }
            float ux = dx / len, uy = dy / len, nx = -uy, ny = ux;
            float hw0 = 5.4f + e;
            float hw1 = 8.4f + e;
            float topExt = 2.5f + e;
            float botExt = 3.5f + e;

            PointF[] pts = new PointF[18];
            // Top rounded cap (3 pts)
            pts[0] = new PointF(b.X - nx * hw0, b.Y - ny * hw0);
            pts[1] = new PointF(b.X - ux * topExt - nx * (hw0 * 0.55f), b.Y - uy * topExt - ny * (hw0 * 0.55f));
            pts[2] = new PointF(b.X - ux * topExt + nx * (hw0 * 0.55f), b.Y - uy * topExt + ny * (hw0 * 0.55f));
            pts[3] = new PointF(b.X + nx * hw0, b.Y + ny * hw0);
            // Outer bulging side down toward lower lobe
            pts[4] = new PointF(b.X + ux * len * 0.28f + nx * Lerp(hw0, hw1, 0.55f), b.Y + uy * len * 0.28f + ny * Lerp(hw0, hw1, 0.55f));
            pts[5] = new PointF(b.X + ux * len * 0.60f + nx * hw1, b.Y + uy * len * 0.60f + ny * hw1);
            pts[6] = new PointF(b.X + ux * len * 0.85f + nx * (hw1 * 0.88f), b.Y + uy * len * 0.85f + ny * (hw1 * 0.88f));
            // Smooth rounded bottom lobe
            for (int i = 0; i <= 4; i++)
            {
                float a = i / 4f * (float)Math.PI;
                float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                pts[7 + i] = new PointF(
                    tip.X + nx * (ca * hw1 * 0.72f) + ux * (sa * botExt),
                    tip.Y + ny * (ca * hw1 * 0.72f) + uy * (sa * botExt));
            }
            // Inner side back up to base
            pts[12] = new PointF(b.X + ux * len * 0.85f - nx * (hw1 * 0.88f), b.Y + uy * len * 0.85f - ny * (hw1 * 0.88f));
            pts[13] = new PointF(b.X + ux * len * 0.60f - nx * hw1, b.Y + uy * len * 0.60f - ny * hw1);
            pts[14] = new PointF(b.X + ux * len * 0.35f - nx * Lerp(hw0, hw1, 0.65f), b.Y + uy * len * 0.35f - ny * Lerp(hw0, hw1, 0.65f));
            pts[15] = new PointF(b.X + ux * len * 0.16f - nx * Lerp(hw0, hw1, 0.25f), b.Y + uy * len * 0.16f - ny * Lerp(hw0, hw1, 0.25f));
            pts[16] = new PointF(b.X - nx * (hw0 * 1.02f), b.Y - ny * (hw0 * 1.02f));
            pts[17] = new PointF(b.X - nx * hw0, b.Y - ny * hw0);

            using (SolidBrush br = new SolidBrush(pen.Color))
                g.FillClosedCurve(br, pts, FillMode.Winding, 0.45f);
            pen.Width = 1.0f + e;
            pen.LineJoin = LineJoin.Round;
            g.DrawClosedCurve(pen, pts, 0.45f, FillMode.Winding);
        }

        // ---------------------------------------------------------------- tabby markings (3D projected)

        private static void DrawTailStripes(Graphics g, Sk sk, Palette pal)
        {
            int n = sk.Tail.Length - 1;
            int[] idx = new int[] { 2, 4, 6, 8, 10 };
            using (Pen pen = new Pen(pal.Dark, 2.3f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                for (int m = 0; m < idx.Length; m++)
                {
                    int i = idx[m];
                    if (i < 1 || i > n) continue;
                    P2 a = sk.Tail[i - 1], b = sk.Tail[i];
                    float dx = b.X - a.X, dy = b.Y - a.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (len < 0.4f) continue;
                    float nx = -dy / len, ny = dx / len;
                    float k = (float)i / n;
                    float r = 4.5f + (1.7f - 4.5f) * (float)Math.Pow(k - 0.5f / n, 0.9f);
                    float hl = r * 0.675f;
                    float cx = (a.X + b.X) * 0.5f, cy = (a.Y + b.Y) * 0.5f;
                    g.DrawLine(pen, cx - nx * hl, cy - ny * hl, cx + nx * hl, cy + ny * hl);
                }
            }
        }

        private static void DrawSingleLegStripes(Graphics g, Leg L, Palette pal)
        {
            using (Pen pen = new Pen(pal.Dark, 1.8f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                DrawCrossBand(g, pen, L.Hip, L.Knee, 0.58f, 3.0f);
                DrawCrossBand(g, pen, L.Knee, L.Foot, 0.45f, 2.4f);
            }
        }

        private static void DrawCrossBand(Graphics g, Pen pen, P2 a, P2 b, float t, float halfLen)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1.2f) return;
            float nx = -dy / len, ny = dx / len;
            float cx = Lerp(a.X, b.X, t), cy = Lerp(a.Y, b.Y, t);
            g.DrawLine(pen, cx - nx * halfLen, cy - ny * halfLen, cx + nx * halfLen, cy + ny * halfLen);
        }

        // Four 3D saddle stripes wrapped across the Bezier torso spine and clipped to camera-facing normals.
        private static void DrawTorsoStripes(Graphics g, Sk sk, Palette pal)
        {
            float[] us = new float[] { 0.22f, 0.42f, 0.60f, 0.76f };
            const int sn = 11;
            PointF[] pts = new PointF[sn];
            bool[] ok = new bool[sn];
            using (Pen pen = new Pen(pal.Dark, 2.1f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                for (int m = 0; m < us.Length; m++)
                {
                    float u = us[m], v = 1f - u;
                    V3 c = new V3(
                        v * v * sk.Pel3.X + 2f * v * u * sk.Mid3.X + u * u * sk.Che3.X,
                        v * v * sk.Pel3.Y + 2f * v * u * sk.Mid3.Y + u * u * sk.Che3.Y,
                        v * v * sk.Pel3.Z + 2f * v * u * sk.Mid3.Z + u * u * sk.Che3.Z);
                    V3 tDir = Nrm(Add(Mul(Sub(sk.Mid3, sk.Pel3), 2f * v), Sub(sk.Che3, sk.Mid3), 2f * u), sk.SpineDir);
                    float R = Lerp(sk.PelR, sk.CheR, u) * 0.94f;
                    for (int k = 0; k < sn; k++)
                    {
                        float theta = Lerp(-1.02f, 1.02f, k / (float)(sn - 1));
                        V3 radial = Add(Mul(sk.SpineBack, (float)Math.Cos(theta)), sk.SpineLat, (float)Math.Sin(theta));
                        V3 pos = Add(Add(c, radial, R), tDir, -2.2f * (float)Math.Sin(Math.Abs(theta)));
                        float face = radial.Z * CE + radial.Y * SE;
                        pts[k] = Project(pos);
                        ok[k] = face > 0.08f;
                    }
                    StrokeRuns(g, pen, pts, ok, false);
                }
            }
        }

        private static void DrawHeadTabbyDecals(Graphics g, Sk sk, Palette pal)
        {
            // Forehead M-stripes
            float[] faz = new float[] { 0f, 0.22f, -0.22f };
            using (Pen fp = new Pen(pal.Dark, 2.0f))
            {
                fp.StartCap = LineCap.Round; fp.EndCap = LineCap.Round;
                for (int m = 0; m < faz.Length; m++)
                {
                    float az0 = faz[m];
                    PointF[] pts = new PointF[6];
                    bool[] ok = new bool[6];
                    for (int k = 0; k < 6; k++)
                    {
                        float t = k / 5f;
                        float a = (m == 0 ? 0f : (m == 1 ? 1.8f * t : -1.8f * t));
                        float c = -3.8f + t * 8.0f;
                        float f;
                        pts[k] = Project(DecalPoint(sk, az0, 0.64f, a, c, out f));
                        ok[k] = f > 0.08f;
                    }
                    StrokeRuns(g, fp, pts, ok, false);
                }
            }

            // Cheek whisker-tabby dashes (two per side)
            using (Pen cp = new Pen(pal.Dark, 1.6f))
            {
                cp.StartCap = LineCap.Round; cp.EndCap = LineCap.Round;
                float[] cels = new float[] { -0.10f, -0.24f };
                for (int side = 1; side >= -1; side -= 2)
                {
                    for (int m = 0; m < cels.Length; m++)
                    {
                        PointF[] pts = new PointF[5];
                        bool[] ok = new bool[5];
                        for (int k = 0; k < 5; k++)
                        {
                            float t = k / 4f;
                            float a = side * (-2.6f + t * 5.2f);
                            float c = t * (m == 0 ? 1.1f : -0.6f);
                            float f;
                            pts[k] = Project(DecalPoint(sk, side * 0.92f, cels[m], a, c, out f));
                            ok[k] = f > 0.08f;
                        }
                        StrokeRuns(g, cp, pts, ok, false);
                    }
                }
            }

            // Pale coats (white, cream): delicate inner ear blush when the face turns toward the camera
            if (pal.PaleContour && (sk.Az.Z * CE + sk.Az.Y * SE) > 0.1f)
            {
                using (SolidBrush eb = new SolidBrush(Color.FromArgb(110, pal.Pink.R, pal.Pink.G, pal.Pink.B)))
                {
                    DrawInnerEarTint(g, eb, sk.EarLBase, sk.EarLTip);
                    DrawInnerEarTint(g, eb, sk.EarRBase, sk.EarRTip);
                }
            }
        }

        private static void DrawInnerEarTint(Graphics g, Brush brush, P2 b, P2 tip)
        {
            float dx = tip.X - b.X, dy = tip.Y - b.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 3f) return;
            float ux = dx / len, uy = dy / len, nx = -uy, ny = ux;
            PointF[] tri = new PointF[]
            {
                new PointF(b.X + ux * len * 0.10f + nx * 3.2f, b.Y + uy * len * 0.10f + ny * 3.2f),
                new PointF(b.X + ux * len * 0.10f - nx * 3.2f, b.Y + uy * len * 0.10f - ny * 3.2f),
                new PointF(b.X + ux * len * 0.68f, b.Y + uy * len * 0.68f)
            };
            g.FillPolygon(brush, tri);
        }

        private static void DrawSmallPetLegSil(Graphics g, Pen pen, Leg L, float e, float up, Palette pal, bool isRim)
        {
            if (pal.IsRabbit)
            {
                // Solid gray bunny limbs (no white socks), plump hind haunches and dainty front arms
                float r0 = L.Front ? 4.9f : Lerp(11.6f, 12.8f, up);
                float r1 = L.Front ? 4.2f : Lerp(8.2f, 9.6f, up);
                float r2 = L.Front ? 3.9f : 5.0f;
                pen.Color = isRim ? pen.Color : pal.Base;
                pen.Width = r0 + r1 + 2f * e;
                g.DrawLine(pen, L.Hip.X, L.Hip.Y, L.Knee.X, L.Knee.Y);
                pen.Width = 2f * (r1 * 0.4f + r2 * 0.6f) + 2f * e;
                g.DrawLine(pen, L.Knee.X, L.Knee.Y, L.Foot.X, L.Foot.Y);
                pen.Width = 2f * r2 + 2f * e;
                g.DrawLine(pen, L.Foot.X, L.Foot.Y, L.Toe.X, L.Toe.Y);
                if (!isRim)
                {
                    using (Pen cp = new Pen(Color.FromArgb(90, pal.Dark.R, pal.Dark.G, pal.Dark.B), 1.1f))
                    {
                        cp.StartCap = LineCap.Round; cp.EndCap = LineCap.Round;
                        if (L.Front)
                            g.DrawLine(cp, Lerp(L.Knee.X, L.Foot.X, 0.25f), Lerp(L.Knee.Y, L.Foot.Y, 0.25f), L.Foot.X, L.Foot.Y);
                        else
                            g.DrawLine(cp, Lerp(L.Hip.X, L.Knee.X, 0.35f), Lerp(L.Hip.Y, L.Knee.Y, 0.35f), L.Knee.X, L.Knee.Y);
                    }
                }
                return;
            }

            // Hamster: golden upper shoulder (only when extended) + plump pink teardrop paw nub
            float hdx = L.Knee.X - L.Hip.X, hdy = L.Knee.Y - L.Hip.Y;
            bool ext = (hdx * hdx + hdy * hdy) > 2.25f;
            if (ext)
            {
                if (!isRim) pen.Color = pal.Base;
                pen.Width = 8.4f + 2f * e;
                g.DrawLine(pen, L.Hip.X, L.Hip.Y, L.Knee.X, L.Knee.Y);
            }
            if (!isRim)
            {
                using (Pen rimP = new Pen(Color.FromArgb(95, pal.Dark.R, pal.Dark.G, pal.Dark.B), 10.4f))
                {
                    rimP.StartCap = LineCap.Round; rimP.EndCap = LineCap.Round;
                    if (ext) g.DrawLine(rimP, Lerp(L.Knee.X, L.Foot.X, 0.45f), Lerp(L.Knee.Y, L.Foot.Y, 0.45f), L.Foot.X, L.Foot.Y);
                    g.DrawLine(rimP, L.Foot.X, L.Foot.Y, L.Toe.X, L.Toe.Y);
                }
                pen.Color = pal.Pink;
            }
            if (ext)
            {
                pen.Width = 7.0f + 2f * e;
                g.DrawLine(pen, Lerp(L.Knee.X, L.Foot.X, 0.35f), Lerp(L.Knee.Y, L.Foot.Y, 0.35f), L.Foot.X, L.Foot.Y);
            }
            pen.Width = 8.6f + 2f * e;
            g.DrawLine(pen, L.Foot.X, L.Foot.Y, L.Toe.X, L.Toe.Y);
        }

        private static void DrawLegSil(Graphics g, Pen pen, Leg L, float e, float up, Palette pal, bool isRim)
        {
            float r0 = L.Front ? 7.4f : Lerp(8.6f, 12f, up), r1 = L.Front ? 6.4f : Lerp(7.2f, 9.5f, up);
            float r2 = 5.1f;
            pen.Width = r0 + r1 + 2f * e;
            g.DrawLine(pen, L.Hip.X, L.Hip.Y, L.Knee.X, L.Knee.Y);
            pen.Width = 2f * (r1 * 0.4f + r2 * 0.6f) + 2f * e;
            g.DrawLine(pen, L.Knee.X, L.Knee.Y, L.Foot.X, L.Foot.Y);
            pen.Width = 9.4f + 2f * e;
            g.DrawLine(pen, L.Foot.X, L.Foot.Y, L.Toe.X, L.Toe.Y);
        }

        // Sleek tapered upright rabbit ear leaf with base tucked into the crown.
        private static void DrawRabbitEarSil(Graphics g, Pen pen, P2 b, P2 tip, float e)
        {
            float dx = tip.X - b.X, dy = tip.Y - b.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.5f)
            {
                float fr = 4.6f + e;
                using (SolidBrush br = new SolidBrush(pen.Color))
                    g.FillEllipse(br, b.X - fr, b.Y - fr, fr * 2f, fr * 2f);
                return;
            }
            float ux = dx / len, uy = dy / len, nx = -uy, ny = ux;
            float hwBase = 3.8f + e, hwMax = 5.4f + e, back = 4.0f + e;
            const int seg = 10;
            PointF[] pts = new PointF[2 * seg + 4];
            int idx = 0;
            pts[idx++] = new PointF(b.X - ux * back + nx * hwBase, b.Y - uy * back + ny * hwBase);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int k = 0; k <= seg; k++)
                {
                    int i = pass == 0 ? k : seg - k;
                    float t = i / (float)seg;
                    float w = hwMax * (float)Math.Sqrt(Math.Max(0f, (float)Math.Sin(Math.PI * (0.18f + 0.82f * t))));
                    float px = Lerp(b.X, tip.X, t), py = Lerp(b.Y, tip.Y, t);
                    float sgn = pass == 0 ? 1f : -1f;
                    pts[idx++] = new PointF(px + nx * w * sgn, py + ny * w * sgn);
                }
            }
            pts[idx++] = new PointF(b.X - ux * back - nx * hwBase, b.Y - uy * back - ny * hwBase);
            using (SolidBrush brush = new SolidBrush(pen.Color))
                g.FillPolygon(brush, pts);
            pen.Width = 1.0f + e;
            pen.LineJoin = LineJoin.Round;
            g.DrawPolygon(pen, pts);
        }

        // Soft wide-set rounded dome hamster ear.
        private static void DrawRoundEarSil(Graphics g, Pen pen, P2 b, P2 tip, float e)
        {
            float dx = tip.X - b.X, dy = tip.Y - b.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            float ux = len < 0.5f ? 0f : dx / len, uy = len < 0.5f ? -1f : dy / len;
            float cx = b.X + ux * Math.Min(len, 6f) * 0.55f, cy = b.Y + uy * Math.Min(len, 6f) * 0.55f;
            float rx = 5.8f + e, ry = 5.2f + e;
            float ang = (float)(Math.Atan2(uy, ux) * 180.0 / Math.PI);
            GraphicsState st = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(ang);
            using (SolidBrush br = new SolidBrush(pen.Color))
                g.FillEllipse(br, -rx, -ry, rx * 2f, ry * 2f);
            pen.Width = 1.0f + e;
            g.DrawEllipse(pen, -rx, -ry, rx * 2f, ry * 2f);
            g.Restore(st);
        }

        // Pink inner-ear leaf/crescent painted only on the base pass and faded out when the head turns away.
        private static void DrawSmallPetInnerEar(Graphics g, Sk sk, Palette pal, P2 b, P2 tip, bool round)
        {
            float face = sk.Az.Z * CE + sk.Az.Y * SE;
            float vis = Smooth(face, -0.22f, 0.16f);
            if (vis < 0.03f) return;
            float dx = tip.X - b.X, dy = tip.Y - b.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 2f && !round) return;
            float ux = len < 0.5f ? 0f : dx / len, uy = len < 0.5f ? -1f : dy / len, nx = -uy, ny = ux;
            int alpha = (int)((round ? 195f : 230f) * vis);
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(alpha, pal.Pink.R, pal.Pink.G, pal.Pink.B)))
            {
                if (round)
                {
                    float cx = b.X + ux * Math.Min(len, 6f) * 0.65f, cy = b.Y + uy * Math.Min(len, 6f) * 0.65f;
                    float rx = 3.2f, ry = 2.7f;
                    float ang = (float)(Math.Atan2(uy, ux) * 180.0 / Math.PI);
                    GraphicsState st = g.Save();
                    g.TranslateTransform(cx, cy);
                    g.RotateTransform(ang);
                    g.FillEllipse(brush, -rx, -ry, rx * 2f, ry * 2f);
                    g.Restore(st);
                }
                else
                {
                    const int seg = 6;
                    PointF[] pts = new PointF[2 * seg + 2];
                    int idx = 0;
                    for (int pass = 0; pass < 2; pass++)
                    {
                        for (int k = 0; k <= seg; k++)
                        {
                            float u = (pass == 0 ? k : seg - k) / (float)seg;
                            float t = Lerp(0.20f, 0.86f, u);
                            float w = 2.0f * (float)Math.Sqrt(Math.Max(0f, (float)Math.Sin(Math.PI * u)));
                            float px = Lerp(b.X, tip.X, t), py = Lerp(b.Y, tip.Y, t);
                            float sgn = pass == 0 ? 1f : -1f;
                            pts[idx++] = new PointF(px + nx * w * sgn, py + ny * w * sgn);
                        }
                    }
                    g.FillPolygon(brush, pts);
                }
            }
        }

        private static void DrawCapsule(Graphics g, Pen pen, P2 a, P2 b, float width)
        {
            pen.Width = width;
            g.DrawLine(pen, a.X, a.Y, b.X, b.Y);
        }

        // Leaf-shaped ear: fat near the skull, tapering to a point, drawn as two quadratic curves with
        // the base pushed a little way into the head so there is never a notch at the join.
        private static void DrawEarSil(Graphics g, Pen pen, P2 b, P2 tip, float e)
        {
            float dx = tip.X - b.X, dy = tip.Y - b.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.5f) return;
            float ux = dx / len, uy = dy / len, nx = -uy, ny = ux;
            float hw = 9.1f + e, back = 4.5f + e;
            float ax0 = b.X - ux * back, ay0 = b.Y - uy * back;
            float tx = tip.X + ux * e * 0.6f, ty = tip.Y + uy * e * 0.6f;
            float bx0 = ax0 + nx * hw, by0 = ay0 + ny * hw;
            float bx1 = ax0 - nx * hw, by1 = ay0 - ny * hw;
            float cxl = b.X + ux * len * 0.38f + nx * hw * 1.02f, cyl = b.Y + uy * len * 0.38f + ny * hw * 1.02f;
            float cxr = b.X + ux * len * 0.38f - nx * hw * 1.02f, cyr = b.Y + uy * len * 0.38f - ny * hw * 1.02f;
            PointF[] pts = new PointF[18];
            const int seg = 8;
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg, u = 1f - t;
                pts[i] = new PointF(u * u * bx0 + 2f * u * t * cxl + t * t * tx, u * u * by0 + 2f * u * t * cyl + t * t * ty);
                pts[17 - i] = new PointF(u * u * bx1 + 2f * u * t * cxr + t * t * tx, u * u * by1 + 2f * u * t * cyr + t * t * ty);
            }
            using (SolidBrush brush = new SolidBrush(pen.Color))
                g.FillPolygon(brush, pts);
            pen.Width = 1.2f + e;
            pen.LineJoin = LineJoin.Round;
            g.DrawPolygon(pen, pts);
        }

        // Point on the skull surface in decal coordinates: az/el pick the anchor on the ellipsoid, (a, c)
        // offset it along the surface tangent frame (a = the cat's left, c = up, skull-local units).
        // Returns the world position; face is 1 when the surface normal points at the camera, < 0 away.
        private static V3 DecalPoint(Sk sk, float az, float el, float a, float c, out float face)
        {
            float skX, skY, skZ;
            SkullRadii(sk.Kind, sk.Style, out skX, out skY, out skZ);
            float dx = (float)Math.Sin(az) * (float)Math.Cos(el), dy = (float)Math.Sin(el), dz = (float)Math.Cos(az) * (float)Math.Cos(el);
            float k = 1f / (float)Math.Sqrt((dx / skX) * (dx / skX) + (dy / skY) * (dy / skY) + (dz / skZ) * (dz / skZ));
            float px = dx * k, py = dy * k, pz = dz * k;
            V3 n = Nrm(new V3(px / (skX * skX), py / (skY * skY), pz / (skZ * skZ)));
            V3 t = Nrm(new V3(n.Z, 0f, -n.X), new V3(1, 0, 0));
            V3 b = Cross(n, t);
            float x = px + t.X * a + b.X * c, y = py + t.Y * a + b.Y * c, z = pz + t.Z * a + b.Z * c;
            float m = 1f / (float)Math.Sqrt((x / skX) * (x / skX) + (y / skY) * (y / skY) + (z / skZ) * (z / skZ));
            x *= m; y *= m; z *= m;
            float nx = x / (skX * skX), ny = y / (skY * skY), nz = z / (skZ * skZ);
            float nl = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
            V3 wn = Add(Add(Mul(sk.Ax, nx), Mul(sk.Ay, ny)), Mul(sk.Az, nz));
            face = (wn.Z * CE + wn.Y * SE) / nl / HeadScale;
            return new V3(
                sk.HeadC.X + HeadScale * (sk.Ax.X * x + sk.Ay.X * y + sk.Az.X * z),
                sk.HeadC.Y + HeadScale * (sk.Ax.Y * x + sk.Ay.Y * y + sk.Az.Y * z),
                sk.HeadC.Z + HeadScale * (sk.Ax.Z * x + sk.Ay.Z * y + sk.Az.Z * z));
        }

        // Ventral chest bib + belly oval for small pets, drawn directly onto the torso BEFORE near legs.
        // Both patches are gated smoothly by their camera-facing normals so they never leak onto back views.
        private static void DrawSmallPetBelly(Graphics g, Sk sk, Palette pal)
        {
            bool hamster = pal.IsHamster;
            V3 side = Nrm(sk.SpineLat, new V3(1, 0, 0));
            const int mn = 28;
            PointF[] pts = new PointF[mn];

            // Chest front patch (anchored slightly down between chest and pelvis so the head never hides it)
            V3 chestN = Nrm(Add(Mul(sk.Fwd3, 0.88f), sk.SpineBack, -0.46f), sk.Fwd3);
            float chestFace = chestN.Z * CE + chestN.Y * SE;
            float chestVis = Smooth(chestFace, 0.04f, 0.28f);
            if (chestVis > 0.02f)
            {
                V3 cUp = Nrm(Cross(chestN, side), sk.SpineDir);
                float rChest = sk.CheR;
                V3 anchor = LerpV(sk.Che3, sk.Pel3, hamster ? 0.30f : 0.25f);
                V3 center = Add(Add(anchor, chestN, rChest * 0.65f), cUp, hamster ? 0.0f : -1.0f);
                float rx = rChest * (hamster ? 0.86f : 0.82f);
                float ry = rChest * (hamster ? 0.92f : 1.05f);
                for (int i = 0; i < mn; i++)
                {
                    float a = i / (float)mn * 6.2831853f;
                    V3 p = Add(Add(center, side, (float)Math.Cos(a) * rx), cUp, (float)Math.Sin(a) * ry);
                    pts[i] = Project(p);
                }
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255f * chestVis), pal.Belly.R, pal.Belly.G, pal.Belly.B)))
                    g.FillPolygon(b, pts);
            }

            // Full belly oval (visible when rearing up or belly-up in Shake hard)
            V3 bellyN = Mul(sk.SpineBack, -1f);
            float bellyFace = bellyN.Z * CE + bellyN.Y * SE;
            float bellyVis = Smooth(bellyFace, 0.06f, 0.26f);
            if (bellyVis > 0.02f)
            {
                V3 bUp = Nrm(sk.SpineDir, new V3(0, 0, 1));
                float rMid = (sk.PelR + sk.CheR) * 0.5f;
                V3 center = Add(sk.Mid3, bellyN, rMid * 0.82f);
                float rx = rMid * (hamster ? 0.84f : 0.78f);
                float ry = rMid * (hamster ? 0.96f : 1.05f);
                for (int i = 0; i < mn; i++)
                {
                    float a = i / (float)mn * 6.2831853f;
                    V3 p = Add(Add(center, side, (float)Math.Cos(a) * rx), bUp, (float)Math.Sin(a) * ry);
                    pts[i] = Project(p);
                }
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255f * bellyVis), pal.Belly.R, pal.Belly.G, pal.Belly.B)))
                    g.FillPolygon(b, pts);
            }
        }

        private static void FillDecalEllipse(Graphics g, Sk sk, float az, float el, float rx, float ry, Color col, int segs)
        {
            float fc;
            DecalPoint(sk, az, el, 0f, 0f, out fc);
            float vis = Smooth(fc, 0.04f, 0.22f);
            if (vis < 0.01f) return;
            PointF[] pts = new PointF[segs];
            bool[] ok = new bool[segs];
            float f;
            for (int i = 0; i < segs; i++)
            {
                float a = i / (float)segs * 6.2831853f;
                pts[i] = Project(DecalPoint(sk, az, el, (float)Math.Cos(a) * rx, (float)Math.Sin(a) * ry, out f));
                ok[i] = f > 0.06f;
            }
            FillDecal(g, pts, ok, Color.FromArgb((int)(col.A * vis), col.R, col.G, col.B));
        }

        // Rabbit / hamster face decals: wide scalloped cream cheek-pouch bib (hamster) or soft white muzzle
        // (rabbit), dainty pink nose, big low-set glossy dark eyes with crisp catchlight, clean ^ ^ / u u
        // happy & sleep arcs, and cute open calling mouth (thump / squeak).
        private static void DrawSmallPetFace(Graphics g, Pose p, Sk sk, Palette pal)
        {
            bool hamster = pal.IsHamster;
            float eyeR = hamster ? 5.6f : 6.2f, eyeW = 1.6f;
            float open = ClampF(p.EyeOpen, 0f, 1.25f), hap = ClampF(p.EyeHappy, 0f, 1f), diz = ClampF(p.EyeDizzy, 0f, 1f);
            float lookX = ClampF(p.EyeLookX, -1f, 1f), lookY = ClampF(p.EyeLookY, -1f, 1f);

            // Lower-face cheek/muzzle patch
            if (hamster)
            {
                FillDecalEllipse(g, sk, 0f, -0.32f, 11.4f, 6.8f, pal.Belly, 22);
                FillDecalEllipse(g, sk, 0.40f, -0.28f, 9.8f, 7.2f, pal.Belly, 22);
                FillDecalEllipse(g, sk, -0.40f, -0.28f, 9.8f, 7.2f, pal.Belly, 22);
            }
            else
            {
                FillDecalEllipse(g, sk, 0f, -0.28f, 12.2f, 8.2f, pal.Belly, 26);
            }

            // Hamster soft pink cheek blush
            if (hamster)
            {
                Color blush = Color.FromArgb(145, pal.Pink.R, pal.Pink.G, pal.Pink.B);
                FillDecalEllipse(g, sk, 0.74f, -0.20f, 3.8f, 2.6f, blush, 16);
                FillDecalEllipse(g, sk, -0.74f, -0.20f, 3.8f, 2.6f, blush, 16);
            }

            // Dainty pink nose
            float fn;
            float noseEl = hamster ? -0.16f : -0.15f;
            DecalPoint(sk, 0f, noseEl, 0f, 0f, out fn);
            float nvis = Smooth(fn, 0.04f, 0.22f);
            if (nvis > 0.01f)
            {
                int na = (int)(255f * nvis);
                const int nn = 18;
                PointF[] nose = new PointF[nn];
                bool[] nOk = new bool[nn];
                float rx = hamster ? 2.1f : 2.6f, ry = hamster ? 1.6f : 1.9f;
                float f;
                for (int i = 0; i < nn; i++)
                {
                    float a = i / (float)nn * 6.2831853f, s = (float)Math.Sin(a), c = (float)Math.Cos(a);
                    float aa = c * rx * (s < 0f ? 0.78f : 1f);
                    float cc = s * ry + (s < 0f ? 0.28f : 0f) * (1f - Math.Abs(c));
                    nose[i] = Project(DecalPoint(sk, 0f, noseEl, aa, cc, out f));
                    nOk[i] = f > 0.06f;
                }
                FillDecal(g, nose, nOk, Color.FromArgb(na, pal.Pink.R, pal.Pink.G, pal.Pink.B));
            }

            float mo = ClampF(p.MouthOpen, 0f, 1.15f);
            if (mo <= 0.08f) DrawMuzzleMouth(g, p, sk, noseEl - 0.03f, hamster ? 4.4f : 5.6f, Color.FromArgb(92, 62, 66));
            DrawWhiskers(g, sk, 9.5f, pal.Dark);

            // Open calling mouth (thump / squeak)
            if (mo > 0.08f)
            {
                float fc;
                DecalPoint(sk, 0f, -0.40f, 0f, 0f, out fc);
                float oface = Smooth(fc, 0.06f, 0.24f);
                if (oface > 0.001f)
                {
                    int oa = (int)(255f * oface);
                    float w = Lerp(2.4f, hamster ? 5.6f : 6.4f, (float)Math.Sqrt(Math.Min(1f, mo)));
                    float h = (hamster ? 6.8f : 8.0f) * mo, mtop = 2.0f;
                    const int ons = 20;
                    PointF[] rim = new PointF[ons], tongue = new PointF[ons];
                    bool[] rOk = new bool[ons], tOk = new bool[ons];
                    float f;
                    for (int i = 0; i < ons; i++)
                    {
                        float a = i / (float)ons * 6.2831853f, s = (float)Math.Sin(a), c = (float)Math.Cos(a);
                        float cy = mtop - 1.1f * mo + s * (s > 0f ? 1.6f * mo : h);
                        rim[i] = Project(DecalPoint(sk, 0f, -0.40f, c * w, cy, out f)); rOk[i] = f > 0.06f;
                        float ty = mtop - 1.1f * mo - h * 0.70f + s * h * (s > 0f ? 0.26f : 0.20f);
                        tongue[i] = Project(DecalPoint(sk, 0f, -0.40f, c * w * 0.62f, ty, out f)); tOk[i] = f > 0.06f;
                    }
                    FillDecal(g, rim, rOk, Color.FromArgb(oa, 150, 56, 66));
                    FillDecal(g, tongue, tOk, Color.FromArgb(oa, 242, 140, 148));
                    if (!hamster && mo > 0.35f)
                    {
                        float tw = w * 0.24f;
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            PointF[] tooth = new PointF[4];
                            bool[] thOk = new bool[4];
                            float cxo = sd * (tw * 0.5f + 0.12f);
                            float[] ta = new float[] { cxo - tw * 0.42f, cxo + tw * 0.42f, cxo + tw * 0.36f, cxo - tw * 0.36f };
                            float[] tc = new float[] { mtop + 0.4f, mtop + 0.4f, mtop - 2.3f * mo, mtop - 2.3f * mo };
                            for (int i = 0; i < 4; i++) { tooth[i] = Project(DecalPoint(sk, 0f, -0.40f, ta[i], tc[i], out f)); thOk[i] = f > 0.06f; }
                            FillDecal(g, tooth, thOk, Color.FromArgb(oa, 252, 252, 248));
                        }
                    }
                }
            }

            // Big glossy low-set dark eyes (or clean ^ ^ happy / u u sleeping arcs)
            for (int side = 1; side >= -1; side -= 2)
            {
                float az = side * (hamster ? 0.45f : 0.46f) + lookX * 0.07f;
                float el = (hamster ? 0.02f : 0.04f) + lookY * 0.07f;
                float f0;
                DecalPoint(sk, az, el, 0f, 0f, out f0);
                float face = Smooth(f0, 0.08f, 0.26f);
                if (face <= 0.001f) continue;
                int alpha = (int)(255f * face);
                Color eyeCol = Color.FromArgb(alpha, pal.Eye.R, pal.Eye.G, pal.Eye.B);

                if (diz > 0.5f)
                {
                    const int n = 30;
                    float ph = p.EyePhase * side;
                    PointF[] sp = new PointF[n + 1];
                    bool[] ok = new bool[n + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        float tt = i / (float)n, a = tt * 6.2831853f * 2.15f + ph, r = (eyeR + 0.4f) * (0.06f + 0.94f * tt);
                        float f;
                        sp[i] = Project(DecalPoint(sk, az, el, (float)Math.Cos(a) * r * side, (float)Math.Sin(a) * r, out f));
                        ok[i] = f > 0.06f;
                    }
                    using (Pen pen = new Pen(eyeCol, eyeW * 1.05f))
                    {
                        pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                        StrokeRuns(g, pen, sp, ok, false);
                    }
                    continue;
                }

                if (hap > 0.5f || open < 0.3f)
                {
                    const int an = 11;
                    PointF[] arc = new PointF[an];
                    bool[] aOk = new bool[an];
                    float f;
                    bool isHappy = hap > 0.5f;
                    for (int i = 0; i < an; i++)
                    {
                        float t = i / (float)(an - 1);
                        float aq = (t - 0.5f) * eyeR * 1.65f;
                        float curve = (float)Math.Sin(Math.PI * t);
                        float cq = isHappy ? (curve * 3.0f - 0.6f) : (-curve * 2.6f + 0.8f);
                        arc[i] = Project(DecalPoint(sk, az, el, aq, cq, out f));
                        aOk[i] = f > 0.06f;
                    }
                    using (Pen pen = new Pen(eyeCol, 1.9f))
                    {
                        pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                        StrokeRuns(g, pen, arc, aOk, false);
                    }
                    continue;
                }

                const int rn = 26;
                float rr = eyeR * Lerp(0.92f, 1.04f, ClampF(open, 0f, 1f));
                float ry = rr * Lerp(0.42f, 1.02f, Smooth(open, 0.3f, 0.95f));
                PointF[] pts = new PointF[rn];
                bool[] okp = new bool[rn];
                int okc = 0;
                for (int i = 0; i < rn; i++)
                {
                    float a = i / (float)rn * 6.2831853f;
                    float f;
                    pts[i] = Project(DecalPoint(sk, az, el, (float)Math.Cos(a) * rr, (float)Math.Sin(a) * ry, out f));
                    okp[i] = f > 0.06f;
                    if (okp[i]) okc++;
                }
                if (okc < 3) continue;
                FillDecal(g, pts, okp, eyeCol);

                // Crisp white upper-inner catchlight
                if (open > 0.55f)
                {
                    float fg;
                    P2 gl = Project(DecalPoint(sk, az, el, -rr * 0.28f, ry * 0.28f, out fg));
                    float gvis = Smooth(fg, 0.08f, 0.26f);
                    if (gvis > 0.04f)
                    {
                        float gr = hamster ? 1.55f : 1.65f;
                        using (SolidBrush wb = new SolidBrush(Color.FromArgb((int)(250f * gvis), 255, 255, 255)))
                            g.FillEllipse(wb, ER(gl.X, gl.Y, gr * 2f, gr * 2f));
                        DrawEyeSparkle(g, sk, az, el, rr);
                    }
                }
            }
        }

        // Eyes and mouth are decals wrapped onto the skull surface. Each eye is a ring of points sampled
        // on the ellipsoid, so it foreshortens and slides round the head as the cat turns; points facing
        // away are dropped and the remaining runs are stroked.
        private static void DrawFace(Graphics g, Pose p, Sk sk, Palette pal)
        {
            const float eyeR = 5.6f, eyeW = 1.5f;
            float open = ClampF(p.EyeOpen, 0f, 1.25f), hap = ClampF(p.EyeHappy, 0f, 1f), diz = ClampF(p.EyeDizzy, 0f, 1f);
            float lookX = ClampF(p.EyeLookX, -1f, 1f), lookY = ClampF(p.EyeLookY, -1f, 1f);

            for (int side = 1; side >= -1; side -= 2)
            {
                float az = side * 0.485f + lookX * 0.09f, el = 0.12f + lookY * 0.09f;
                float f0;
                DecalPoint(sk, az, el, 0f, 0f, out f0);
                float face = Smooth(f0, 0.08f, 0.26f);
                if (face <= 0.001f) continue;
                int alpha = (int)(255f * face);
                Color eyeCol = Color.FromArgb(alpha, pal.Eye.R, pal.Eye.G, pal.Eye.B);

                if (diz > 0.5f)
                {
                    // dizzy: one open spiral per eye, turning opposite ways
                    const int n = 30;
                    float ph = p.EyePhase * side;
                    PointF[] sp = new PointF[n + 1];
                    bool[] ok = new bool[n + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        float tt = i / (float)n, a = tt * 6.2831853f * 2.15f + ph, r = (eyeR + 0.5f) * (0.06f + 0.94f * tt);
                        float f;
                        sp[i] = Project(DecalPoint(sk, az, el, (float)Math.Cos(a) * r * side, (float)Math.Sin(a) * r, out f));
                        ok[i] = f > 0.06f;
                    }
                    using (Pen pen = new Pen(eyeCol, eyeW * 0.92f))
                    {
                        pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                        StrokeRuns(g, pen, sp, ok, false);
                    }
                    continue;
                }

                // Ring whose two halves can fold: lids down give a soft U, happy gives an arch.
                const int rn = 26;
                float o = Math.Min(open, 1f);
                float top = o > 0.12f ? Lerp(0.3f, 1f, (o - 0.12f) / 0.88f) : Lerp(-0.5f, 0.3f, o / 0.12f);
                float bot = Lerp(-0.5f, -1f, Math.Min(1f, o / 0.3f));
                float droop = 0.16f * Smooth(o, 0f, 0.3f) * (1f - Smooth(o, 0.45f, 0.95f)) * (1f - hap) * side;
                if (open > 1f) { top = open; bot = -open; }
                top = Lerp(top, 0.62f, hap); bot = Lerp(bot, 0.62f, hap);
                float shift = Lerp(Lerp(1.2f, 0f, o), -2f, hap);
                float rr = eyeR * Lerp(1f, 1.04f, Math.Max(hap, 1f - o));
                PointF[] pts = new PointF[rn];
                bool[] okp = new bool[rn];
                float fsum = 0f;
                int okc = 0;
                for (int i = 0; i < rn; i++)
                {
                    float a = i / (float)rn * 6.2831853f, s = (float)Math.Sin(a);
                    float aq = (float)Math.Cos(a) * rr;
                    float cq = shift + eyeR * ((s > 0f ? top * s : -bot * s) - (s > 0f ? droop * (float)Math.Cos(a) * s : 0f));
                    float f;
                    pts[i] = Project(DecalPoint(sk, az, el, aq, cq, out f));
                    okp[i] = f > 0.06f;
                    if (okp[i]) { fsum += f; okc++; }
                }
                if (okc < 2) continue;
                float shut = Math.Max(hap, 1f - Smooth(open, 0.3f, 0.55f));
                if (!pal.SlitPupil && shut <= 0.5f)
                {
                    // tabby and pale coats: dark pupil filling the visible ring
                    PointF[] seen = new PointF[okc];
                    int si = 0;
                    for (int i = 0; i < rn; i++) if (okp[i]) seen[si++] = pts[i];
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, 26, 20, 24)))
                        g.FillPolygon(b, seen);
                    DrawCatchlight(g, sk, az, el, eyeR);
                }
                float w = eyeW * Lerp(1f, 1.12f, hap) * (0.45f + 0.55f * ClampF(fsum / okc * 1.15f, 0f, 1f));
                if (w < 0.95f) w = 0.95f;
                using (Pen pen = new Pen(eyeCol, w))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    StrokeRuns(g, pen, pts, okp, true);
                }
            }

            float mo = ClampF(p.MouthOpen, 0f, 1.15f);
            if (mo > 0.03f)
            {
                float fc;
                DecalPoint(sk, 0f, -0.3f, 0f, 0f, out fc);
                float mface = Smooth(fc, 0.06f, 0.24f);
                if (mface > 0.001f)
                {
                    int ma = (int)(255f * mface);
                    float w = Lerp(2.8f, 8f, (float)Math.Sqrt(Math.Min(1f, mo))), h = 12.5f * mo, mtop = 3.2f;
                    const int mn = 22;
                    PointF[] rim = new PointF[mn], tongue = new PointF[mn];
                    bool[] rOk = new bool[mn], tOk = new bool[mn];
                    float f;
                    for (int i = 0; i < mn; i++)
                    {
                        float a = i / (float)mn * 6.2831853f, s = (float)Math.Sin(a), ca = (float)Math.Cos(a);
                        float ax = ca * w * (s < 0f ? 1f - 0.1f * s * s : 1f);
                        float cy = mtop - 1.6f * mo + s * (s > 0f ? 2.2f * mo : h);
                        rim[i] = Project(DecalPoint(sk, 0f, -0.3f, ax, cy, out f)); rOk[i] = f > 0.06f;
                        float ty = mtop - 1.6f * mo - h * 0.72f + s * h * (s > 0f ? 0.26f : 0.2f);
                        tongue[i] = Project(DecalPoint(sk, 0f, -0.3f, ca * w * 0.62f, ty, out f)); tOk[i] = f > 0.06f;
                    }
                    FillDecal(g, rim, rOk, Color.FromArgb(ma, 163, 42, 56));
                    FillDecal(g, tongue, tOk, Color.FromArgb(ma, 242, 135, 140));
                    if (mo > 0.35f)
                    {
                        for (int sd = 1; sd >= -1; sd -= 2)
                        {
                            PointF[] fang = new PointF[3];
                            bool[] fOk = new bool[3];
                            float[,] fv = new float[,] { { sd * w * 0.74f, mtop - 0.5f * mo }, { sd * w * 0.34f, mtop + 0.3f * mo }, { sd * w * 0.52f, mtop - 4.2f * mo } };
                            for (int i = 0; i < 3; i++) { fang[i] = Project(DecalPoint(sk, 0f, -0.3f, fv[i, 0], fv[i, 1], out f)); fOk[i] = f > 0.06f; }
                            FillDecal(g, fang, fOk, Color.FromArgb(ma, 255, 255, 255));
                        }
                    }
                }
            }
        }

        // Puppy face decals: cream oval muzzle, black button nose, warm cream-ringed dark eyes, panting pink
        // tongue while awake, and open barking mouth when MouthOpen > 0.08.
        private static void DrawDogFace(Graphics g, Pose p, Sk sk, Palette pal)
        {
            const float eyeR = 5.7f, eyeW = 1.75f;
            float open = ClampF(p.EyeOpen, 0f, 1.25f), hap = ClampF(p.EyeHappy, 0f, 1f), diz = ClampF(p.EyeDizzy, 0f, 1f);
            float lookX = ClampF(p.EyeLookX, -1f, 1f), lookY = ClampF(p.EyeLookY, -1f, 1f);

            // Cream oval muzzle
            float fm;
            DecalPoint(sk, 0f, -0.26f, 0f, 0f, out fm);
            if (Smooth(fm, 0.06f, 0.24f) > 0.01f)
            {
                int ma = (int)(255f * Smooth(fm, 0.06f, 0.24f));
                const int mn = 22;
                PointF[] muz = new PointF[mn];
                bool[] mOk = new bool[mn];
                float f;
                for (int i = 0; i < mn; i++)
                {
                    float a = i / (float)mn * 6.2831853f;
                    muz[i] = Project(DecalPoint(sk, 0f, -0.26f, (float)Math.Cos(a) * 10.8f, (float)Math.Sin(a) * 8.2f, out f));
                    mOk[i] = f > 0.06f;
                }
                FillDecal(g, muz, mOk, Color.FromArgb(ma, pal.Belly.R, pal.Belly.G, pal.Belly.B));
            }

            // Cute pink panting tongue (awake, mouth closed)
            float mo = ClampF(p.MouthOpen, 0f, 1.15f);
            if (p.EyeOpen > 0.35f && diz < 0.5f && mo <= 0.08f)
            {
                float ft;
                DecalPoint(sk, 0f, -0.46f, 0f, 0f, out ft);
                float tvis = Smooth(ft, 0.06f, 0.24f);
                if (tvis > 0.01f)
                {
                    int ta = (int)(255f * tvis);
                    float bob = (float)Math.Sin(p.FxPhase * 10f) * 0.5f;
                    float tw = 3.7f, th = 6.6f + bob;
                    PointF[] tng = new PointF[16];
                    bool[] tOk = new bool[16];
                    float f;
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i / 16f * 6.2831853f, s = (float)Math.Sin(a), ca = (float)Math.Cos(a);
                        float cy = s > 0f ? s * 2.2f : s * th;
                        tng[i] = Project(DecalPoint(sk, 0f, -0.46f, ca * tw, cy, out f));
                        tOk[i] = f > 0.06f;
                    }
                    FillDecal(g, tng, tOk, Color.FromArgb(ta, pal.Pink.R, pal.Pink.G, pal.Pink.B));
                    float fc1, fc2;
                    P2 l0 = Project(DecalPoint(sk, 0f, -0.46f, 0f, 0.8f, out fc1));
                    P2 l1 = Project(DecalPoint(sk, 0f, -0.46f, 0f, -th * 0.65f, out fc2));
                    if (fc1 > 0.06f && fc2 > 0.06f)
                    {
                        using (Pen cp = new Pen(Color.FromArgb(ta, 0xD4, 0x5D, 0x73), 1.0f))
                        {
                            cp.StartCap = LineCap.Round; cp.EndCap = LineCap.Round;
                            g.DrawLine(cp, l0.X, l0.Y, l1.X, l1.Y);
                        }
                    }
                }
            }

            // Barking open mouth
            if (mo > 0.08f)
            {
                float fc;
                DecalPoint(sk, 0f, -0.34f, 0f, 0f, out fc);
                float mface = Smooth(fc, 0.06f, 0.24f);
                if (mface > 0.001f)
                {
                    int ma = (int)(255f * mface);
                    float w = Lerp(3.0f, 7.6f, (float)Math.Sqrt(Math.Min(1f, mo))), h = 11.2f * mo, mtop = 2.6f;
                    const int mn = 20;
                    PointF[] rim = new PointF[mn], tongue = new PointF[mn];
                    bool[] rOk = new bool[mn], tOk = new bool[mn];
                    float f;
                    for (int i = 0; i < mn; i++)
                    {
                        float a = i / (float)mn * 6.2831853f, s = (float)Math.Sin(a), ca = (float)Math.Cos(a);
                        float cy = mtop - 1.4f * mo + s * (s > 0f ? 2.0f * mo : h);
                        rim[i] = Project(DecalPoint(sk, 0f, -0.34f, ca * w, cy, out f)); rOk[i] = f > 0.06f;
                        float ty = mtop - 1.4f * mo - h * 0.72f + s * h * (s > 0f ? 0.26f : 0.2f);
                        tongue[i] = Project(DecalPoint(sk, 0f, -0.34f, ca * w * 0.62f, ty, out f)); tOk[i] = f > 0.06f;
                    }
                    FillDecal(g, rim, rOk, Color.FromArgb(ma, 130, 36, 44));
                    FillDecal(g, tongue, tOk, Color.FromArgb(ma, pal.Pink.R, pal.Pink.G, pal.Pink.B));
                    if (mo > 0.35f)
                    {
                        for (int sd = 1; sd >= -1; sd -= 2)
                        {
                            PointF[] fang = new PointF[3];
                            bool[] fOk = new bool[3];
                            float[,] fv = new float[,] { { sd * w * 0.72f, mtop - 0.5f * mo }, { sd * w * 0.32f, mtop + 0.3f * mo }, { sd * w * 0.50f, mtop - 3.6f * mo } };
                            for (int i = 0; i < 3; i++) { fang[i] = Project(DecalPoint(sk, 0f, -0.34f, fv[i, 0], fv[i, 1], out f)); fOk[i] = f > 0.06f; }
                            FillDecal(g, fang, fOk, Color.FromArgb(ma, 255, 255, 255));
                        }
                    }
                }
            }

            // Black button nose
            float fn;
            DecalPoint(sk, 0f, -0.11f, 0f, 0f, out fn);
            if (Smooth(fn, 0.06f, 0.24f) > 0.01f)
            {
                int na = (int)(255f * Smooth(fn, 0.06f, 0.24f));
                const int nn = 16;
                PointF[] nose = new PointF[nn];
                bool[] nOk = new bool[nn];
                float f;
                for (int i = 0; i < nn; i++)
                {
                    float a = i / (float)nn * 6.2831853f;
                    nose[i] = Project(DecalPoint(sk, 0f, -0.11f, (float)Math.Cos(a) * 4.3f, (float)Math.Sin(a) * 2.9f, out f));
                    nOk[i] = f > 0.06f;
                }
                FillDecal(g, nose, nOk, Color.FromArgb(na, 0x1B, 0x15, 0x14));
            }

            // Warm cream-ringed dark eyes
            for (int side = 1; side >= -1; side -= 2)
            {
                float az = side * 0.44f + lookX * 0.08f, el = 0.22f + lookY * 0.08f;
                float f0;
                DecalPoint(sk, az, el, 0f, 0f, out f0);
                float face = Smooth(f0, 0.08f, 0.26f);
                if (face <= 0.001f) continue;
                int alpha = (int)(255f * face);
                Color eyeCol = Color.FromArgb(alpha, pal.Eye.R, pal.Eye.G, pal.Eye.B);

                if (diz > 0.5f)
                {
                    const int n = 30;
                    float ph = p.EyePhase * side;
                    PointF[] sp = new PointF[n + 1];
                    bool[] ok = new bool[n + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        float tt = i / (float)n, a = tt * 6.2831853f * 2.15f + ph, r = (eyeR + 0.5f) * (0.06f + 0.94f * tt);
                        float f;
                        sp[i] = Project(DecalPoint(sk, az, el, (float)Math.Cos(a) * r * side, (float)Math.Sin(a) * r, out f));
                        ok[i] = f > 0.06f;
                    }
                    using (Pen pen = new Pen(eyeCol, eyeW * 0.92f))
                    {
                        pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                        StrokeRuns(g, pen, sp, ok, false);
                    }
                    continue;
                }

                const int rn = 26;
                float o = Math.Min(open, 1f);
                float top = o > 0.12f ? Lerp(0.3f, 1f, (o - 0.12f) / 0.88f) : Lerp(-0.5f, 0.3f, o / 0.12f);
                float bot = Lerp(-0.5f, -1f, Math.Min(1f, o / 0.3f));
                float droop = 0.16f * Smooth(o, 0f, 0.3f) * (1f - Smooth(o, 0.45f, 0.95f)) * (1f - hap) * side;
                if (open > 1f) { top = open; bot = -open; }
                top = Lerp(top, 0.62f, hap); bot = Lerp(bot, 0.62f, hap);
                float shift = Lerp(Lerp(1.2f, 0f, o), -2f, hap);
                float rr = eyeR * Lerp(1f, 1.04f, Math.Max(hap, 1f - o));
                PointF[] pts = new PointF[rn];
                bool[] okp = new bool[rn];
                float fsum = 0f;
                int okc = 0;
                for (int i = 0; i < rn; i++)
                {
                    float a = i / (float)rn * 6.2831853f, s = (float)Math.Sin(a);
                    float aq = (float)Math.Cos(a) * rr;
                    float cq = shift + eyeR * ((s > 0f ? top * s : -bot * s) - (s > 0f ? droop * (float)Math.Cos(a) * s : 0f));
                    float f;
                    pts[i] = Project(DecalPoint(sk, az, el, aq, cq, out f));
                    okp[i] = f > 0.06f;
                    if (okp[i]) { fsum += f; okc++; }
                }
                if (okc < 2) continue;
                float shut = Math.Max(hap, 1f - Smooth(open, 0.3f, 0.55f));
                if (shut <= 0.5f)
                {
                    PointF[] seen = new PointF[okc];
                    int si = 0;
                    for (int i = 0; i < rn; i++) if (okp[i]) seen[si++] = pts[i];
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, 0x1B, 0x14, 0x10)))
                        g.FillPolygon(b, seen);
                    DrawCatchlight(g, sk, az, el, eyeR);
                }
                float w = eyeW * Lerp(1f, 1.12f, hap) * (0.45f + 0.55f * ClampF(fsum / okc * 1.15f, 0f, 1f));
                if (w < 0.95f) w = 0.95f;
                using (Pen pen = new Pen(eyeCol, w))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    StrokeRuns(g, pen, pts, okp, true);
                }
            }
        }

        // Stroke visible runs of a decal polygon: one closed loop when every point faces the camera,
        // otherwise one polyline per run of visible points.
        private static void StrokeRuns(Graphics g, Pen pen, PointF[] pts, bool[] ok, bool closed)
        {
            int n = pts.Length, firstGap = -1;
            if (closed)
            {
                for (int i = 0; i < n; i++) if (!ok[i]) { firstGap = i; break; }
                if (firstGap < 0) { g.DrawPolygon(pen, pts); return; }
            }
            int runStart = -1;
            for (int k = 0; k <= n; k++)
            {
                int i = (firstGap >= 0 ? (firstGap + k) % n : k) % n;
                bool on = k < n && ok[i];
                if (on && runStart < 0) runStart = k;
                else if (!on && runStart >= 0)
                {
                    int len = k - runStart;
                    if (len >= 2)
                    {
                        PointF[] run = new PointF[len];
                        for (int j = 0; j < len; j++) run[j] = pts[((firstGap >= 0 ? firstGap : 0) + runStart + j) % n];
                        g.DrawLines(pen, run);
                    }
                    runStart = -1;
                }
            }
        }

        private static void FillDecal(Graphics g, PointF[] pts, bool[] ok, Color col)
        {
            PointF[] seen = new PointF[pts.Length];
            int c = 0;
            for (int i = 0; i < pts.Length; i++) if (ok[i]) seen[c++] = pts[i];
            if (c < 3) return;
            if (c != pts.Length) Array.Resize(ref seen, c);
            using (SolidBrush b = new SolidBrush(col))
                g.FillPolygon(b, seen);
        }
    }
}
