using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CatCursorFree
{
    // Finishing layer shared by the walking and flying animals: two-tone volume shading, leg depth, coat
    // markings pinned to the 3D body surface, plumage, and the small facial features.
    internal static partial class Renderer
    {
        private static readonly Color MouthInk = Color.FromArgb(150, 52, 62);
        private static readonly Color TongueInk = Color.FromArgb(242, 138, 146);

        // ---------------------------------------------------------------- shading

        private static Color MixC(Color a, Color b, float k)
        {
            return Color.FromArgb(255, (int)Lerp(a.R, b.R, k), (int)Lerp(a.G, b.G, k), (int)Lerp(a.B, b.B, k));
        }

        // Near-black coats would swallow a darker tone, so they get a cool rim light instead.
        private static Color ShadeOf(Color c)
        {
            float lum = 0.299f * c.R + 0.587f * c.G + 0.114f * c.B;
            if (lum < 48f) return MixC(c, Color.FromArgb(104, 110, 140), 0.32f);
            return MixC(c, Color.FromArgb(62, 38, 74), lum > 225f ? 0.15f : 0.20f);
        }

        // Chain of round-capped segments: the full shape in the shade tone, then the coat colour pulled
        // toward the light at upper left so a soft crescent stays along the underside.
        private static void DrawLoft(Graphics g, Pen pen, P2[] pts, float[] widths, Color col)
        {
            pen.Color = ShadeOf(col);
            for (int i = 0; i < widths.Length; i++) DrawCapsule(g, pen, pts[i], pts[i + 1], widths[i]);
            pen.Color = col;
            GraphicsState st = g.Save();
            g.TranslateTransform(-1.1f, -1.6f);
            for (int i = 0; i < widths.Length; i++) DrawCapsule(g, pen, pts[i], pts[i + 1], widths[i] - 4.0f);
            g.Restore(st);
        }

        // Skull with a chin shadow on whatever lies beneath it and the same two-tone volume as the body.
        private static void DrawHeadShaded(Graphics g, Sk sk, Color col, Color under)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(0.3f, 1.9f);
            DrawHeadEllipse(g, sk, -0.3f, ShadeOf(under));
            g.Restore(st);
            DrawHeadEllipse(g, sk, 0f, ShadeOf(col));
            st = g.Save();
            g.TranslateTransform(-0.9f, -1.2f);
            DrawHeadEllipse(g, sk, -1.5f, col);
            g.Restore(st);
        }

        // 0 = nearer of the pair (or level with it), 1 = clearly the far leg.
        private static float FarLeg(Leg leg, Leg mate)
        {
            return Smooth(mate.Foot3.Z - leg.Foot3.Z, 3f, 12f);
        }

        // Claw or toe lines on a paw seen from the front or side; a single cleft for hooves.
        private static void DrawToes(Graphics g, Leg L, float width, bool hoof, Color ink)
        {
            if (L.Toe.Y < L.Foot.Y - 0.5f) return;
            using (Pen p = new Pen(Color.FromArgb(150, ink.R, ink.G, ink.B), 1.0f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                float x = L.Toe.X, y = L.Toe.Y + width * 0.12f, len = width * 0.26f;
                if (hoof) { g.DrawLine(p, x, y, x, y + len); return; }
                g.DrawLine(p, x - width * 0.17f, y, x - width * 0.19f, y + len);
                g.DrawLine(p, x + width * 0.17f, y, x + width * 0.19f, y + len);
            }
        }

        // ---------------------------------------------------------------- markings on the body surface

        // u runs pelvis to chest; angle is measured round the spine from the back (0) down either flank.
        private static V3 SurfacePoint(Sk sk, float u, float angle, out V3 normal)
        {
            V3 c = u < 0.5f ? LerpV(sk.Pel3, sk.Mid3, u * 2f) : LerpV(sk.Mid3, sk.Che3, u * 2f - 1f);
            normal = Add(Mul(sk.SpineBack, (float)Math.Cos(angle)), sk.SpineLat, (float)Math.Sin(angle));
            return Add(c, normal, Lerp(sk.PelR, sk.CheR, u) * 0.90f);
        }

        private static float Facing(V3 n) { return n.Z * CE + n.Y * SE; }

        private static void BodySpot(Graphics g, Sk sk, float u, float angle, float ru, float ra, Color col)
        {
            V3 n;
            V3 c = SurfacePoint(sk, u, angle, out n);
            float vis = Smooth(Facing(n), 0.10f, 0.34f);
            if (vis < 0.02f) return;
            V3 along = sk.SpineDir, round = Nrm(Cross(n, along), sk.SpineLat);
            PointF[] pts = new PointF[14];
            for (int i = 0; i < pts.Length; i++)
            {
                float a = i / (float)pts.Length * 6.2831853f;
                pts[i] = Project(Add(Add(c, along, (float)Math.Cos(a) * ru), round, (float)Math.Sin(a) * ra));
            }
            using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(col.A * vis), col.R, col.G, col.B)))
                g.FillPolygon(b, pts);
        }

        // Tapered stripe from the spine down one flank.
        private static void BodyStripe(Graphics g, Sk sk, float u, float side, float reach, float width, Color col)
        {
            const int n = 7;
            // seen end-on the bands crowd together, so they thin out instead of merging into a block
            float sx = sk.SpineDir.X, sy = sk.SpineDir.Z * SE - sk.SpineDir.Y * CE;
            width *= Lerp(0.34f, 1f, Smooth((float)Math.Sqrt(sx * sx + sy * sy), 0.30f, 0.80f));
            using (Pen p = new Pen(col, width))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                V3 nrm;
                PointF prev = Project(SurfacePoint(sk, u, 0f, out nrm));
                bool ok = Facing(nrm) > 0.05f;
                for (int i = 1; i <= n; i++)
                {
                    float t = i / (float)n;
                    PointF cur = Project(SurfacePoint(sk, u - 0.05f * t, side * reach * t, out nrm));
                    bool curOk = Facing(nrm) > 0.05f;
                    p.Width = Math.Max(0.9f, width * (1f - 0.65f * t));
                    if (ok && curOk) g.DrawLine(p, prev, cur);
                    prev = cur; ok = curOk;
                }
            }
        }

        private static void DrawCoatMarkings(Graphics g, Sk sk, Palette pal)
        {
            switch (pal.Style)
            {
                case "tiger":
                case "zebra":
                    bool zebra = pal.Style == "zebra";
                    int bands = zebra ? 6 : 5;
                    for (int i = 0; i < bands; i++)
                    {
                        float u = 0.08f + i * (0.84f / (bands - 1));
                        float reach = zebra ? 1.95f : (i % 2 == 0 ? 1.65f : 1.15f);
                        BodyStripe(g, sk, u, 1f, reach, zebra ? 3.4f : 3.0f, pal.Dark);
                        BodyStripe(g, sk, u, -1f, reach, zebra ? 3.4f : 3.0f, pal.Dark);
                    }
                    break;
                case "cow":
                    BodySpot(g, sk, 0.22f, 0.95f, 8.5f, 7.0f, pal.Dark);
                    BodySpot(g, sk, 0.78f, 1.25f, 5.5f, 6.0f, pal.Dark);
                    BodySpot(g, sk, 0.60f, -0.85f, 8.5f, 7.5f, pal.Dark);
                    BodySpot(g, sk, 0.12f, -1.20f, 5.0f, 5.5f, pal.Dark);
                    break;
                case "deer":
                    for (int side = -1; side <= 1; side += 2)
                        for (int i = 0; i < 6; i++)
                            BodySpot(g, sk, 0.10f + i * 0.15f, side * (i % 2 == 0 ? 0.55f : 1.02f), 1.9f, 1.9f, pal.Light);
                    break;
                case "giraffe":
                    for (int side = -1; side <= 1; side += 2)
                        for (int i = 0; i < 6; i++)
                            BodySpot(g, sk, 0.08f + i * 0.17f, side * (i % 2 == 0 ? 0.50f : 1.25f), 3.1f, 3.7f, pal.Dark);
                    break;
                case "frog":
                    BodySpot(g, sk, 0.20f, 0.55f, 2.8f, 2.8f, pal.Accent);
                    BodySpot(g, sk, 0.45f, -0.50f, 3.2f, 3.2f, pal.Accent);
                    BodySpot(g, sk, 0.12f, -0.80f, 2.0f, 2.0f, pal.Accent);
                    BodySpot(g, sk, 0.62f, 0.85f, 2.0f, 2.0f, pal.Accent);
                    break;
                case "axolotl":
                    for (int side = -1; side <= 1; side += 2)
                        for (int i = 0; i < 3; i++)
                            BodySpot(g, sk, 0.20f + i * 0.24f, side * (0.45f + 0.3f * (i % 2)), 1.3f, 1.3f, Color.FromArgb(150, pal.Dark));
                    break;
            }
        }

        // Pointed quills in three rows over a dark dome.
        private static void DrawQuills(Graphics g, PointF c, float r, float e, Color col, Color tip, bool isRim)
        {
            const float ky = 0.85f;
            using (SolidBrush b = new SolidBrush(col))
            {
                g.FillEllipse(b, c.X - r, c.Y - r * ky, r * 2f, r * 2f * ky);
                const int n = 16;
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * 6.2831853f, w = 0.17f + e * 0.01f;
                    g.FillPolygon(b, new PointF[]
                    {
                        OnDome(c, a - w, r * 0.96f, ky), OnDome(c, a + 0.05f, r + 5.6f + e * 0.6f, ky), OnDome(c, a + w, r * 0.96f, ky)
                    });
                }
            }
            if (isRim) return;
            using (Pen p = new Pen(tip, 1.25f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                for (int row = 0; row < 3; row++)
                {
                    int n = 5 + row * 4;
                    float r0 = r * (0.20f + row * 0.28f);
                    for (int i = 0; i < n; i++)
                    {
                        float a = (i + row * 0.5f) / n * 6.2831853f;
                        g.DrawLine(p, OnDome(c, a, r0, ky), OnDome(c, a + 0.06f, r0 + 4.0f, ky));
                    }
                }
            }
        }

        private static PointF OnDome(PointF c, float a, float r, float ky)
        {
            return new PointF(c.X + (float)Math.Cos(a) * r, c.Y + (float)Math.Sin(a) * r * ky);
        }

        // Domed shell: rim, lit upper plate, a hexagonal centre scute and its seams.
        private static void DrawShell(Graphics g, PointF c, float rx, float ry, Palette pal)
        {
            using (SolidBrush b = new SolidBrush(pal.Belly))
                g.FillEllipse(b, c.X - rx, c.Y - ry + 1.5f, rx * 2f, ry * 2f);
            using (SolidBrush b = new SolidBrush(ShadeOf(pal.Accent)))
                g.FillEllipse(b, c.X - rx * 0.90f, c.Y - ry * 0.90f, rx * 1.80f, ry * 1.75f);
            using (SolidBrush b = new SolidBrush(pal.Accent))
                g.FillEllipse(b, c.X - rx * 0.88f, c.Y - ry * 0.90f, rx * 1.68f, ry * 1.56f);
            PointF[] hex = new PointF[6];
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * 6.2831853f;
                hex[i] = new PointF(c.X + (float)Math.Cos(a) * rx * 0.40f, c.Y - 0.8f + (float)Math.Sin(a) * ry * 0.44f);
            }
            using (SolidBrush b = new SolidBrush(MixC(pal.Accent, pal.Belly, 0.28f)))
                g.FillPolygon(b, hex);
            using (Pen p = new Pen(MixC(pal.Accent, pal.Belly, 0.62f), 1.3f))
            {
                p.LineJoin = LineJoin.Round;
                g.DrawPolygon(p, hex);
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * 6.2831853f;
                    g.DrawLine(p, hex[i].X, hex[i].Y, c.X + (float)Math.Cos(a) * rx * 0.84f, c.Y - 0.3f + (float)Math.Sin(a) * ry * 0.82f);
                }
            }
        }

        // Wool curls: short open arcs scattered over the fleece.
        private static void DrawWoolCurls(Graphics g, Sk sk, Color fleece)
        {
            using (Pen p = new Pen(ShadeOf(fleece), 1.3f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                P2[] at = new P2[] { sk.Pelvis, sk.Mid, sk.Chest };
                for (int i = 0; i < at.Length; i++)
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k * 1.5707963f + 0.6f + i * 0.7f;
                        float x = at[i].X + (float)Math.Cos(a) * 11f, y = at[i].Y + (float)Math.Sin(a) * 9f;
                        g.DrawArc(p, x - 3.2f, y - 3.0f, 6.4f, 6.0f, 20f + k * 70f, 215f);
                    }
            }
        }

        // Pale inner sweep of a squirrel tail, or dark rings round a tiger tail.
        private static void DrawTailDetail(Graphics g, Sk sk, Palette pal)
        {
            if (sk.Tail == null || sk.Tail.Length < 8) return;
            int last = sk.Tail.Length - 1;
            bool squirrel = pal.Style == "squirrel";
            using (Pen p = new Pen(squirrel ? pal.Light : pal.Dark, 2.6f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                if (!squirrel)
                {
                    for (int i = 3; i < last; i += 2) DrawCrossBand(g, p, sk.Tail[i - 1], sk.Tail[i], 0.5f, 3.0f);
                    p.Width = 8.4f;
                    g.DrawLine(p, sk.Tail[last - 1].X, sk.Tail[last - 1].Y, sk.Tail[last].X, sk.Tail[last].Y);
                    return;
                }
                for (int i = 2; i < last; i++)
                {
                    p.Width = ZooTailRadius("squirrel", i / (float)last) * 0.85f;
                    g.DrawLine(p, sk.Tail[i - 1].X - 1.3f, sk.Tail[i - 1].Y - 1.3f, sk.Tail[i].X - 1.3f, sk.Tail[i].Y - 1.3f);
                }
            }
        }

        // ---------------------------------------------------------------- plumage

        private static void DrawChestFeathers(Graphics g, Sk sk, Palette pal)
        {
            string st = pal.Style;
            if (st == "penguin") return;
            V3 n = Nrm(Add(Mul(sk.Fwd3, 0.90f), sk.SpineBack, -0.42f), sk.Fwd3);
            float vis = Smooth(Facing(n), 0.10f, 0.36f);
            if (vis < 0.05f) return;
            V3 side = Nrm(sk.SpineLat, new V3(1, 0, 0));
            V3 up = Nrm(Cross(n, side), sk.SpineDir);
            if (up.Y < 0f) up = Mul(up, -1f);
            V3 c = Add(LerpV(sk.Che3, sk.Pel3, 0.42f), n, sk.CheR * 0.75f);
            Color ink = st == "owl" ? pal.Dark : st == "eagle" ? pal.Belly : ShadeOf(pal.Belly);
            using (Pen p = new Pen(Color.FromArgb((int)(vis * (st == "owl" ? 215f : 255f)), ink.R, ink.G, ink.B), 1.25f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                for (int row = 0; row < 3; row++)
                {
                    int count = row == 1 ? 3 : 2;
                    for (int i = 0; i < count; i++)
                    {
                        float x = (i - (count - 1) * 0.5f) * 5.4f, y = 3.6f - row * 4.6f;
                        g.DrawLines(p, new PointF[]
                        {
                            Project(Add(Add(c, side, x - 1.6f), up, y + 0.9f)),
                            Project(Add(Add(c, side, x), up, y - 0.9f)),
                            Project(Add(Add(c, side, x + 1.6f), up, y + 0.9f))
                        });
                    }
                }
            }
        }

        // Feather edges in wing-local space: x runs from shoulder to tip.
        private static void DrawWingBars(Graphics g, float rx, float ry, Color wing)
        {
            Color ink = ShadeOf(wing);
            using (Pen p = new Pen(ink, 1.15f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                for (int i = 0; i < 3; i++)
                {
                    float x = -rx * 0.30f + i * rx * 0.36f, h = ry * (0.62f - i * 0.10f);
                    g.DrawArc(p, x - h * 0.55f, -h, h * 1.1f, h * 2f, -75f, 150f);
                }
            }
        }

        // ---------------------------------------------------------------- faces

        private static void StrokeDecal(Graphics g, Pen pen, Sk sk, float az, float el, float[] a, float[] c)
        {
            PointF[] pts = new PointF[a.Length];
            bool[] ok = new bool[a.Length];
            for (int i = 0; i < a.Length; i++)
            {
                float f;
                pts[i] = Project(DecalPoint(sk, az, el, a[i], c[i], out f));
                ok[i] = f > 0.08f;
            }
            StrokeRuns(g, pen, pts, ok, false);
        }

        // Closed: a philtrum and two soft curves under the nose. Open: a call with a tongue.
        private static void DrawMuzzleMouth(Graphics g, Pose p, Sk sk, float noseEl, float size, Color ink)
        {
            float f;
            DecalPoint(sk, 0f, noseEl - 0.12f, 0f, 0f, out f);
            float vis = Smooth(f, 0.06f, 0.26f);
            if (vis < 0.02f) return;
            float mo = ClampF(p.MouthOpen, 0f, 1.1f), el = noseEl - 0.13f;
            if (mo > 0.08f)
            {
                float w = size * Lerp(0.55f, 1.05f, (float)Math.Sqrt(Math.Min(1f, mo))), h = size * 0.95f * mo;
                const int n = 18;
                PointF[] rim = new PointF[n], tongue = new PointF[n];
                bool[] rOk = new bool[n], tOk = new bool[n];
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * 6.2831853f, s = (float)Math.Sin(a), c = (float)Math.Cos(a);
                    rim[i] = Project(DecalPoint(sk, 0f, el, c * w, s * (s > 0f ? 1.3f : h * 1.5f), out f)); rOk[i] = f > 0.04f;
                    tongue[i] = Project(DecalPoint(sk, 0f, el, c * w * 0.6f, -h * 1.02f + s * h * 0.36f, out f)); tOk[i] = f > 0.04f;
                }
                int al = (int)(255f * vis);
                FillDecal(g, rim, rOk, Color.FromArgb(al, MouthInk));
                FillDecal(g, tongue, tOk, Color.FromArgb(al, TongueInk));
                return;
            }
            using (Pen pen = new Pen(Color.FromArgb((int)(205f * vis), ink.R, ink.G, ink.B), 1.15f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                float w = size * 0.62f;
                StrokeDecal(g, pen, sk, 0f, el, new float[] { 0f, 0f }, new float[] { 1.9f, 0f });
                for (int sd = -1; sd <= 1; sd += 2)
                    StrokeDecal(g, pen, sk, 0f, el, new float[] { 0f, sd * w * 0.30f, sd * w * 0.68f, sd * w },
                        new float[] { 0f, -1.3f, -1.4f, -0.2f });
            }
        }

        // Three fine hairs a side, rooted on the cheek and drooping slightly toward the tip.
        private static void DrawWhiskers(Graphics g, Sk sk, float len, Color ink)
        {
            for (int sd = -1; sd <= 1; sd += 2)
            {
                float f;
                DecalPoint(sk, sd * 0.42f, -0.26f, 0f, 0f, out f);
                float vis = Smooth(f, 0.02f, 0.30f);
                if (vis < 0.05f) continue;
                using (Pen p = new Pen(Color.FromArgb((int)(170f * vis), ink.R, ink.G, ink.B), 0.85f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    for (int i = 0; i < 3; i++)
                    {
                        float el = -0.18f - i * 0.09f;
                        V3 root = DecalPoint(sk, sd * 0.46f, el, 0f, 0f, out f);
                        V3 dir = Nrm(Add(Add(Mul(sk.Ax, sd), sk.Ay, 0.20f - i * 0.26f), sk.Az, 0.30f));
                        P2 a = Project(root), m = Project(Add(root, dir, len * 0.55f)), b = Project(Add(Add(root, dir, len), sk.Ay, -1.6f));
                        g.DrawCurve(p, new PointF[] { a, m, b });
                    }
                }
            }
        }

        private static void DrawBlush(Graphics g, Sk sk, Color pink, float az, float el)
        {
            Color c = Color.FromArgb(95, pink.R, pink.G, pink.B);
            FillDecalEllipse(g, sk, az, el, 3.4f, 2.1f, c, 14);
            FillDecalEllipse(g, sk, -az, el, 3.4f, 2.1f, c, 14);
        }

        // Inner ear of a round or drooping ear.
        private static void DrawInnerEarSpot(Graphics g, P2 at, float r, Color col)
        {
            using (SolidBrush b = new SolidBrush(col))
                g.FillEllipse(b, at.X - r, at.Y - r, r * 2f, r * 2f);
        }

        private static void DrawManeStrands(Graphics g, Sk sk, Palette pal)
        {
            using (Pen p = new Pen(Color.FromArgb(170, pal.Dark.R, pal.Dark.G, pal.Dark.B), 1.3f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                for (int i = 0; i < 20; i++)
                {
                    float a = (i + 0.5f) / 20f * 6.2831853f, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                    float r1 = i % 2 == 0 ? 25.0f : 23.0f;
                    g.DrawLine(p, sk.Head.X + c * 19f, sk.Head.Y + s * 18f, sk.Head.X + c * r1, sk.Head.Y + s * r1 * 0.94f);
                }
            }
        }

        // Ear tufts, brows, forelock, cheek patches: whatever makes one species recognisable from another.
        private static void DrawSignature(Graphics g, Sk sk, Palette pal, bool front)
        {
            string st = pal.Style;
            if (st == "koala" && front)
            {
                using (Pen p = new Pen(pal.Light, 1.5f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    for (int i = 0; i < 2; i++)
                    {
                        P2 t = i == 0 ? sk.EarLTip : sk.EarRTip;
                        for (int k = -1; k <= 1; k++)
                            g.DrawLine(p, t.X + k * 2.2f, t.Y + 1.5f, t.X + k * 3.8f, t.Y + 7.2f - Math.Abs(k) * 1.4f);
                    }
                }
            }
            else if (st == "zebra")
            {
                using (Pen p = new Pen(pal.Dark, 3.6f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    for (int i = 0; i < 4; i++)
                    {
                        P2 a = Project(SkullPtW(sk, 0f, 16.5f - i * 1.2f, 5f - i * 6f)), b = Project(SkullPtW(sk, 0f, 23.5f - i * 1.6f, 3f - i * 7f));
                        g.DrawLine(p, a.X, a.Y, b.X, b.Y);
                    }
                }
            }
            else if (st == "penguin")
            {
                FillDecalEllipse(g, sk, 0.98f, -0.12f, 3.0f, 4.6f, pal.Accent, 14);
                FillDecalEllipse(g, sk, -0.98f, -0.12f, 3.0f, 4.6f, pal.Accent, 14);
            }
            else if (st == "duck") DrawBlush(g, sk, Color.FromArgb(240, 130, 60), 0.82f, -0.22f);
            else if (st == "eagle" || st == "garuda" || st == "owl")
            {
                // brow ridge: the stern look of a raptor
                using (Pen p = new Pen(st == "eagle" ? MixC(pal.Light, pal.Dark, 0.45f) : pal.Dark, 2.0f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    for (int sd = -1; sd <= 1; sd += 2)
                        StrokeDecal(g, p, sk, sd * 0.46f, 0.36f, new float[] { -sd * 4.6f, 0f, sd * 4.8f }, new float[] { -1.6f, 0.3f, 1.4f });
                }
            }
            else if (st == "frog")
            {
                FillDecalEllipse(g, sk, 0.13f, -0.08f, 0.8f, 0.8f, pal.Dark, 8);
                FillDecalEllipse(g, sk, -0.13f, -0.08f, 0.8f, 0.8f, pal.Dark, 8);
            }
            else if (st == "capybara")
            {
                Color c = MixC(pal.Dark, Color.Black, 0.55f);
                FillDecalEllipse(g, sk, 0.16f, -0.16f, 1.5f, 1.1f, c, 10);
                FillDecalEllipse(g, sk, -0.16f, -0.16f, 1.5f, 1.1f, c, 10);
            }
            else if (st == "deer")
            {
                FillDecalEllipse(g, sk, 0.30f, 0.40f, 2.3f, 1.7f, pal.Light, 12);
                FillDecalEllipse(g, sk, -0.30f, 0.40f, 2.3f, 1.7f, pal.Light, 12);
            }
        }

        private static void DrawZooMouthAndCheeks(Graphics g, Pose p, Sk sk, Palette pal)
        {
            string st = pal.Style;
            if (pal.IsAvian || st == "elephant") return;
            Color ink = Color.FromArgb(58, 36, 38);
            if (st == "capybara" || st == "zebra" || st == "sheep") ink = MixC(pal.Dark, Color.White, 0.55f);
            if (st == "frog" || st == "turtle" || st == "axolotl")
            {
                if (p.MouthOpen > 0.08f) DrawMuzzleMouth(g, p, sk, -0.14f, st == "frog" ? 7.6f : 5.4f, ink);
            }
            else
            {
                float noseEl = st == "pig" || st == "cow" ? -0.40f : st == "koala" ? -0.32f : -0.20f;
                DrawMuzzleMouth(g, p, sk, noseEl, st == "mouse" || st == "hedgehog" ? 4.6f : 6.4f, ink);
            }
            if (st == "tiger" || st == "lion" || st == "mouse" || st == "squirrel" || st == "raccoon" || st == "redpanda" || st == "fox")
                DrawWhiskers(g, sk, st == "tiger" || st == "lion" ? 10.5f : 9f, st == "lion" ? Color.White : pal.Dark);
            if (st != "raccoon" && st != "sheep" && st != "zebra" && st != "frog" && st != "tiger")
                DrawBlush(g, sk, pal.Pink, 0.80f, -0.20f);
        }

        // Cats: nose, mouth line and whiskers over the existing eyes.
        private static void DrawCatMuzzle(Graphics g, Pose p, Sk sk, Palette pal)
        {
            bool dark = IsDark(pal.Base);
            if (!dark) FillDecalEllipse(g, sk, 0f, -0.30f, 7.6f, 4.8f, MixC(pal.Base, pal.Belly, 0.80f), 18);
            FillDecalEllipse(g, sk, 0f, -0.16f, 2.1f, 1.5f, pal.Pink, 12);
            Color ink = dark ? MixC(pal.Base, Color.White, 0.50f) : MixC(pal.Dark, Color.Black, 0.35f);
            if (p.MouthOpen <= 0.03f) DrawMuzzleMouth(g, p, sk, -0.19f, 5.6f, ink);
            DrawWhiskers(g, sk, 10.5f, dark ? Color.FromArgb(205, 208, 222) : ink);
        }

        private static void DrawCatchlight(Graphics g, Sk sk, float az, float el, float r)
        {
            float f;
            P2 at = Project(DecalPoint(sk, az, el, -r * 0.30f, r * 0.32f, out f));
            float vis = Smooth(f, 0.08f, 0.26f);
            if (vis < 0.05f) return;
            using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(250f * vis), 255, 255, 255)))
                g.FillEllipse(b, at.X - 1.5f, at.Y - 1.5f, 3f, 3f);
            DrawEyeSparkle(g, sk, az, el, r);
        }

        // Second, smaller catchlight opposite the main one.
        private static void DrawEyeSparkle(Graphics g, Sk sk, float az, float el, float r)
        {
            float f;
            P2 at = Project(DecalPoint(sk, az, el, r * 0.34f, -r * 0.36f, out f));
            float vis = Smooth(f, 0.10f, 0.30f);
            if (vis < 0.05f) return;
            using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(170f * vis), 255, 255, 255)))
                g.FillEllipse(b, at.X - 0.8f, at.Y - 0.8f, 1.6f, 1.6f);
        }

        // Lower mandible swinging down with the call; closed it is only a seam along the beak.
        private static void DrawLowerBeak(Graphics g, Pose p, Sk sk, Palette pal, Color beak, float halfW, float tipZ, float tipY)
        {
            float mo = ClampF(p.MouthOpen, 0f, 1f);
            if (mo < 0.08f) return;
            P2 l = Project(SkullPtW(sk, -halfW * 0.8f, -4.6f, 18.6f)), r = Project(SkullPtW(sk, halfW * 0.8f, -4.6f, 18.6f));
            P2 tip = Project(SkullPtW(sk, 0f, tipY - 8.5f * mo, tipZ - 2.5f)), upper = Project(SkullPtW(sk, 0f, tipY, tipZ - 1.5f));
            using (SolidBrush b = new SolidBrush(MouthInk))
                g.FillPolygon(b, new PointF[] { l, upper, r, tip });
            P2 l2 = Project(SkullPtW(sk, -halfW * 0.7f, -6.4f, 18.0f)), r2 = Project(SkullPtW(sk, halfW * 0.7f, -6.4f, 18.0f));
            using (SolidBrush b = new SolidBrush(ShadeOf(beak)))
                g.FillPolygon(b, new PointF[] { l, l2, tip, r2, r });
        }

        private static void DrawTrunkCreases(Graphics g, Sk sk, Palette pal)
        {
            using (Pen p = new Pen(Color.FromArgb(120, pal.Dark.R, pal.Dark.G, pal.Dark.B), 1.0f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                for (int i = 1; i < sk.Trunk.Length - 1; i++)
                    DrawCrossBand(g, p, sk.Trunk[i - 1], sk.Trunk[i + 1], 0.5f, Lerp(3.4f, 1.8f, i / (float)sk.Trunk.Length));
            }
        }
    }
}
