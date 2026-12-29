using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CatCursorFree
{
    // What the pet can wear. "season" picks one of the concrete items from the calendar.
    internal static class Wardrobe
    {
        public static readonly string[] Keys = new string[] { "none", "hat", "scarf", "glasses", "season" };
        public static readonly string[] Labels = new string[] { "None", "Hat", "Scarf", "Glasses", "Seasonal" };

        public static bool Exists(string key) { return Array.IndexOf(Keys, key) >= 0; }

        public static string Resolve(string accessory, DateTime today)
        {
            if (accessory != "season") return accessory;
            switch (today.Month)
            {
                case 1: return today.Day <= 7 ? "party" : "scarf";
                case 2: return "hearts";
                case 3: case 4: case 5: return "flowers";
                case 6: case 7: return "shades";
                case 8: return "redwhite";
                case 9: return "straw";
                case 10: return "witch";
                case 11: return "scarf";
                default: return "santa";
            }
        }
    }

    // Worn items. Hats are rings stacked along the skull's own up axis and scarves a ring round the neck, so
    // both follow every head turn; glasses and headbands are decals on the skull like the eyes.
    internal static partial class Renderer
    {
        private static bool IsHat(string worn)
        {
            return worn == "hat" || worn == "santa" || worn == "witch" || worn == "party" || worn == "straw" || worn == "flowers";
        }

        private static bool HatFacesAway(Sk sk) { return sk.Ay.Z * CE + sk.Ay.Y * SE < -0.15f; }

        private static float HatSeat(Palette pal)
        {
            if (pal.Style == "sheep") return 23.0f;
            if (pal.IsFrog) return 18.5f;
            float skX, skY, skZ;
            SkullRadii(pal.Kind, pal.Style, out skX, out skY, out skZ);
            return skY * 0.82f;
        }

        private static List<PointF> Ring(Sk sk, float x, float y, float z, float r)
        {
            const int n = 22;
            List<PointF> pts = new List<PointF>(n);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * 6.2831853f;
                pts.Add(Project(SkullPtW(sk, x + (float)Math.Cos(a) * r, y, z + (float)Math.Sin(a) * r)));
            }
            return pts;
        }

        private static float Turn2(PointF o, PointF a, PointF b) { return (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X); }

        private static PointF[] ConvexHull(List<PointF> src)
        {
            List<PointF> p = new List<PointF>(src);
            p.Sort(delegate(PointF a, PointF b) { int c = a.X.CompareTo(b.X); return c != 0 ? c : a.Y.CompareTo(b.Y); });
            PointF[] h = new PointF[p.Count * 2];
            int k = 0;
            for (int i = 0; i < p.Count; i++)
            {
                while (k >= 2 && Turn2(h[k - 2], h[k - 1], p[i]) <= 0f) k--;
                h[k++] = p[i];
            }
            int lower = k + 1;
            for (int i = p.Count - 2; i >= 0; i--)
            {
                while (k >= lower && Turn2(h[k - 2], h[k - 1], p[i]) <= 0f) k--;
                h[k++] = p[i];
            }
            Array.Resize(ref h, Math.Max(1, k - 1));
            return h;
        }

        private static void FillGrown(Graphics g, PointF[] poly, Color col, float e)
        {
            if (poly.Length < 3) return;
            using (SolidBrush b = new SolidBrush(col)) g.FillPolygon(b, poly);
            if (e <= 0f) return;
            using (Pen p = new Pen(col, 2f * e)) { p.LineJoin = LineJoin.Round; g.DrawPolygon(p, poly); }
        }

        private static void HatBand(Graphics g, List<PointF> a, List<PointF> b, Color col, float e)
        {
            List<PointF> all = new List<PointF>(a);
            all.AddRange(b);
            FillGrown(g, ConvexHull(all), col, e);
        }

        private static void Dot(Graphics g, PointF p, float r, Color col)
        {
            using (SolidBrush b = new SolidBrush(col)) g.FillEllipse(b, p.X - r, p.Y - r, r * 2f, r * 2f);
        }

        private static void DrawHat(Graphics g, Sk sk, Palette pal, float e, Color rim, bool isRim)
        {
            string w = sk.Worn;
            float y = HatSeat(pal);
            float z = pal.IsFrog ? -10f : -2f;   // behind the frog's eye domes
            if (w == "flowers") { DrawFlowerCrown(g, sk, e, rim, isRim); return; }

            if (w == "hat")
            {
                Color felt = isRim ? rim : Color.FromArgb(0xA8, 0x32, 0x4A), band = isRim ? rim : Color.FromArgb(0xF7, 0xE3, 0xC0);
                FillGrown(g, Ring(sk, 0f, y, z, 15.5f).ToArray(), isRim ? rim : Color.FromArgb(0x86, 0x24, 0x3A), e);
                HatBand(g, Ring(sk, 0f, y, z, 9.8f), Ring(sk, 0f, y + 13f, z, 10.6f), felt, e);
                if (isRim) return;
                HatBand(g, Ring(sk, 0f, y + 0.4f, z, 9.9f), Ring(sk, 0f, y + 3.6f, z, 10.1f), band, 0f);
                FillGrown(g, Ring(sk, 0f, y + 13f, z, 10.6f).ToArray(), Color.FromArgb(0xC4, 0x4A, 0x62), 0f);
            }
            else if (w == "straw")
            {
                Color straw = isRim ? rim : Color.FromArgb(0xEC, 0xC8, 0x70);
                FillGrown(g, Ring(sk, 0f, y, z, 18f).ToArray(), isRim ? rim : Color.FromArgb(0xDB, 0xB0, 0x52), e);
                HatBand(g, Ring(sk, 0f, y, z, 10.5f), Ring(sk, 0f, y + 7.5f, z, 8f), straw, e);
                if (isRim) return;
                HatBand(g, Ring(sk, 0f, y + 0.3f, z, 10.6f), Ring(sk, 0f, y + 2.8f, z, 10.2f), Color.FromArgb(0xD2, 0x4A, 0x4A), 0f);
                FillGrown(g, Ring(sk, 0f, y + 7.5f, z, 8f).ToArray(), Color.FromArgb(0xF5, 0xDA, 0x92), 0f);
            }
            else if (w == "witch")
            {
                Color cloth = isRim ? rim : Color.FromArgb(0x6A, 0x4B, 0xA0);
                FillGrown(g, Ring(sk, 0f, y, z, 17.5f).ToArray(), isRim ? rim : Color.FromArgb(0x52, 0x38, 0x82), e);
                HatBand(g, Ring(sk, 0f, y, z, 9.8f), Ring(sk, 0.6f, y + 12f, z - 1f, 4.6f), cloth, e);
                HatBand(g, Ring(sk, 0.6f, y + 12f, z - 1f, 4.6f), Ring(sk, 5f, y + 19f, z - 3f, 0.8f), cloth, e);
                if (!isRim) HatBand(g, Ring(sk, 0f, y + 0.4f, z, 9.9f), Ring(sk, 0.1f, y + 3.6f, z, 8.6f), Color.FromArgb(0xF0, 0x8A, 0x28), 0f);
            }
            else if (w == "party")
            {
                HatBand(g, Ring(sk, 0f, y, z, 8.8f), Ring(sk, 0f, y + 19f, z, 0.6f), isRim ? rim : Color.FromArgb(0x3F, 0xA7, 0xC9), e);
                if (!isRim)
                {
                    HatBand(g, Ring(sk, 0f, y + 4f, z, 7.1f), Ring(sk, 0f, y + 7f, z, 5.8f), Color.FromArgb(0xFF, 0xD1, 0x4A), 0f);
                    HatBand(g, Ring(sk, 0f, y + 11f, z, 4.1f), Ring(sk, 0f, y + 13.5f, z, 3.0f), Color.FromArgb(0xF2, 0x6B, 0x8A), 0f);
                }
                Dot(g, Project(SkullPtW(sk, 0f, y + 19.5f, z)), 3.2f + e, isRim ? rim : Color.FromArgb(0xFF, 0xF4, 0xDC));
            }
            else
            {
                Color red = isRim ? rim : Color.FromArgb(0xD2, 0x32, 0x3C), fluff = isRim ? rim : Color.FromArgb(0xFA, 0xF7, 0xF0);
                float swing = (float)Math.Sin(sk.SwimPhase) * 1.2f;
                List<PointF> a = Ring(sk, 0f, y + 3f, z, 11.5f), b = Ring(sk, 2.5f, y + 11f, z - 1f, 7.4f);
                List<PointF> c = Ring(sk, 9f, y + 15f, z - 2f, 3.6f), d = Ring(sk, 15f + swing, y + 11f, z - 2f, 1.6f);
                HatBand(g, a, b, red, e); HatBand(g, b, c, red, e); HatBand(g, c, d, red, e);
                Dot(g, Project(SkullPtW(sk, 16f + swing, y + 9f, z - 2f)), 3.8f + e, isRim ? rim : Color.FromArgb(0xEC, 0xE8, 0xE0));
                HatBand(g, Ring(sk, 0f, y, z, 13f), Ring(sk, 0f, y + 4f, z, 12.4f), fluff, e);
            }
        }

        private static void DrawFlowerCrown(Graphics g, Sk sk, float e, Color rim, bool isRim)
        {
            Color[] petals = new Color[] { Color.FromArgb(0xF7, 0x8F, 0xB3), Color.FromArgb(0xFF, 0xF6, 0xE6), Color.FromArgb(0xFF, 0xD1, 0x4A), Color.FromArgb(0xB3, 0x9D, 0xF2) };
            const int n = 11;
            // farthest first, so a near bloom overlaps its neighbour
            List<KeyValuePair<float, int>> order = new List<KeyValuePair<float, int>>();
            PointF[] at = new PointF[n];
            for (int i = 0; i < n; i++)
            {
                float face;
                float a = i / (float)n * 6.2831853f;
                P2 p = Project(DecalPoint(sk, a, 0.82f, 0f, 0f, out face));
                // on a frog the wreath sits behind the eye domes
                if (sk.Kind == Species.Frog) p = Project(SkullPtW(sk, (float)Math.Sin(a) * 13f, 17f, -9f + (float)Math.Cos(a) * 7f));
                at[i] = p;
                if (face > -0.25f) order.Add(new KeyValuePair<float, int>(p.D, i));
            }
            order.Sort(delegate(KeyValuePair<float, int> a, KeyValuePair<float, int> b) { return a.Key.CompareTo(b.Key); });
            for (int k = 0; k < order.Count; k++)
            {
                int i = order[k].Value;
                PointF c = at[i];
                if (isRim) { Dot(g, c, 5.0f + e, rim); continue; }
                Dot(g, new PointF(c.X + 3.4f, c.Y + 1.2f), 2.4f, Color.FromArgb(0x5C, 0x9E, 0x4C));
                for (int q = 0; q < 5; q++)
                {
                    double a = q * Math.PI * 2.0 / 5.0 + i;
                    Dot(g, new PointF(c.X + (float)Math.Cos(a) * 2.5f, c.Y + (float)Math.Sin(a) * 2.5f), 2.1f, petals[i % petals.Length]);
                }
                Dot(g, c, 1.5f, Color.FromArgb(0xE8, 0x9A, 0x2E));
            }
        }

        private static void EyeSpot(Palette pal, out float az, out float el, out float r)
        {
            string st = pal.Style;
            if (st == "arowana") { az = 0.58f; el = 0.14f; r = 5.2f; }
            else if (st == "shark") { az = 0.52f; el = 0.10f; r = 4.4f; }
            else if (st == "whale") { az = 0.64f; el = -0.10f; r = 4.4f; }
            else if (pal.IsJelly) { az = 0.40f; el = -0.04f; r = 4.4f; }
            else if (pal.IsDog) { az = 0.46f; el = 0.20f; r = 5.6f; }
            else if (pal.IsZoo) { az = st == "axolotl" ? 0.56f : 0.46f; el = st == "capybara" ? 0.14f : 0.06f; r = 5.0f; }
            else if (pal.IsRabbit) { az = 0.48f; el = 0.04f; r = 5.8f; }
            else if (pal.IsHamster) { az = 0.45f; el = 0.02f; r = 5.6f; }
            else { az = 0.485f; el = 0.12f; r = 5.6f; }
        }

        private static void LensOffset(string worn, float a, float r, out float x, out float y)
        {
            x = (float)Math.Cos(a) * r; y = (float)Math.Sin(a) * r;
            if (worn == "shades") { x *= 1.06f; y = y > 0f ? y * 0.72f : y * 0.92f; }
            else if (worn == "hearts")
            {
                float s = (float)Math.Sin(a), c = (float)Math.Cos(a);
                x = 16f * s * s * s / 16f * r * 1.05f;
                y = (13f * c - 5f * (float)Math.Cos(2f * a) - 2f * (float)Math.Cos(3f * a) - (float)Math.Cos(4f * a)) / 16f * r * 1.05f;
            }
        }

        private static void DrawGlasses(Graphics g, Sk sk, Palette pal)
        {
            string w = sk.Worn;
            bool dark = IsDark(pal.Base);
            Color frame = w == "hearts" ? Color.FromArgb(0xE0, 0x3E, 0x62) : w == "shades" ? (dark ? Color.FromArgb(0xE8, 0xB8, 0x4A) : Color.FromArgb(0x20, 0x20, 0x28))
                : dark ? Color.FromArgb(0xF2, 0xC2, 0x55) : Color.FromArgb(0x4A, 0x30, 0x26);
            Color glass = w == "hearts" ? Color.FromArgb(120, 0xFF, 0x8F, 0xAE) : w == "shades" ? Color.FromArgb(238, 0x24, 0x26, 0x34) : Color.FromArgb(46, 0xD8, 0xF0, 0xFF);
            float az, el, r;
            EyeSpot(pal, out az, out el, out r);
            r += w == "hearts" ? 3.2f : 2.4f;
            const int n = 28;
            using (Pen pen = new Pen(frame, 1.7f))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                float f;
                if (pal.IsFrog)
                {
                    // the frog's eyes sit on domes above the skull
                    P2[] dome = new P2[2];
                    int seen = 0;
                    for (int i = 0; i < 2; i++)
                    {
                        dome[i] = Project(DecalPoint(sk, i == 0 ? 0.48f : -0.48f, 0.68f, 0f, 2.5f, out f));
                        if (f < 0.05f) continue;
                        seen++;
                        PointF[] lens = new PointF[n];
                        for (int k = 0; k < n; k++)
                        {
                            float x, y;
                            LensOffset(w, k / (float)n * 6.2831853f, 6.6f, out x, out y);
                            lens[k] = new PointF(dome[i].X + x, dome[i].Y - 2.5f - y);
                        }
                        using (SolidBrush b = new SolidBrush(glass)) g.FillPolygon(b, lens);
                        g.DrawPolygon(pen, lens);
                    }
                    if (seen == 2 && Math.Abs(dome[1].X - dome[0].X) > 14f)
                    {
                        float dir = Math.Sign(dome[1].X - dome[0].X);
                        g.DrawLine(pen, dome[0].X + dir * 6.6f, dome[0].Y - 2.5f, dome[1].X - dir * 6.6f, dome[1].Y - 2.5f);
                    }
                    return;
                }

                for (int side = 1; side >= -1; side -= 2)
                {
                    DecalPoint(sk, side * az, el, 0f, 0f, out f);
                    if (f > 0.10f)
                    {
                        PointF[] lens = new PointF[n];
                        bool[] ok = new bool[n];
                        for (int k = 0; k < n; k++)
                        {
                            float x, y;
                            LensOffset(w, k / (float)n * 6.2831853f, r, out x, out y);
                            lens[k] = Project(DecalPoint(sk, side * az, el, x, y, out f));
                            ok[k] = f > 0.04f;
                        }
                        FillDecal(g, lens, ok, glass);
                        StrokeRuns(g, pen, lens, ok, true);
                        if (w == "shades")
                            FillDecalEllipse(g, sk, side * az - 0.10f, el + 0.09f, 1.9f, 1.1f, Color.FromArgb(150, 255, 255, 255), 10);
                    }
                    StrokeArc(g, sk, pen, side * (az + r / 21f), side * 1.62f, el + 0.05f);
                }
                StrokeArc(g, sk, pen, -(az - r / 21f), az - r / 21f, el + 0.06f);
            }
        }

        private static void StrokeArc(Graphics g, Sk sk, Pen pen, float az0, float az1, float el)
        {
            const int n = 9;
            PointF[] pts = new PointF[n];
            bool[] ok = new bool[n];
            for (int i = 0; i < n; i++)
            {
                float f;
                pts[i] = Project(DecalPoint(sk, Lerp(az0, az1, i / (float)(n - 1)), el, 0f, 0f, out f));
                ok[i] = f > 0.04f;
            }
            StrokeRuns(g, pen, pts, ok, false);
        }

        private static void DrawHeadband(Graphics g, Sk sk, float e, Color rim, bool isRim)
        {
            for (int pass = 0; pass < (isRim ? 1 : 2); pass++)
            {
                using (Pen pen = new Pen(isRim ? rim : pass == 0 ? Color.FromArgb(0xFA, 0xF7, 0xF0) : Color.FromArgb(0xD8, 0x2A, 0x34), isRim ? 6.4f + 2f * e : 3.4f))
                {
                    pen.LineJoin = LineJoin.Round;
                    const int n = 40;
                    PointF[] pts = new PointF[n];
                    bool[] ok = new bool[n];
                    for (int i = 0; i < n; i++)
                    {
                        float f;
                        pts[i] = Project(DecalPoint(sk, i / (float)n * 6.2831853f, (isRim ? 0.70f : pass == 0 ? 0.62f : 0.78f) - (sk.Kind == Species.Frog ? 0.42f : 0f), 0f, 0f, out f));
                        ok[i] = f > -0.03f;
                    }
                    StrokeRuns(g, pen, pts, ok, true);
                }
            }
        }

        // Called by each silhouette just before the head goes on, so the head and ears overlap the scarf.
        private static void DrawScarf(Graphics g, Sk sk, Palette pal, float e, Color rim, bool isRim)
        {
            if (sk.Worn != "scarf") return;
            V3 up = new V3(0f, 1f, 0f), axis, c;
            float r;
            if (pal.IsJelly)
            {
                axis = sk.Ay; c = SkullPtW(sk, 0f, -8f, 0f); r = 16.5f;
            }
            else
            {
                axis = Nrm(Sub(sk.HeadC, sk.Che3), up);
                c = LerpV(sk.Che3, sk.HeadC, pal.IsGiraffe ? 0.42f : 0.38f);
                r = pal.IsGiraffe ? 7.2f : pal.Style == "lion" ? sk.CheR * 1.25f : sk.CheR * 0.98f;
            }
            V3 u = Nrm(Sub(sk.SpineLat, axis, Dot(sk.SpineLat, axis)), new V3(1f, 0f, 0f));
            V3 v = Cross(u, axis);
            if (Dot(v, sk.Fwd3) < 0f) v = Mul(v, -1f);

            bool warm = pal.Base.R > 0xB0 && pal.Base.R > pal.Base.B * 1.35f;
            Color wool = isRim ? rim : warm ? Color.FromArgb(0x2F, 0x6F, 0xB5) : Color.FromArgb(0xD2, 0x43, 0x4A);
            Color stripe = Color.FromArgb(0xF7, 0xE3, 0xC0);
            float thick = pal.IsGiraffe ? 5.4f : 6.6f;

            const int n = 36;
            PointF[] ring = new PointF[n];
            bool[] near = new bool[n];
            float cd = Project(c).D;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * 6.2831853f;
                P2 p = Project(Add(Add(c, u, (float)Math.Cos(a) * r), v, (float)Math.Sin(a) * r));
                ring[i] = p; near[i] = p.D >= cd - 1.5f;
            }
            using (Pen pen = new Pen(wool, thick + 2f * e))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                StrokeRuns(g, pen, ring, near, true);
                if (!isRim)
                {
                    pen.Width = 1.5f; pen.Color = stripe;
                    StrokeRuns(g, pen, ring, near, true);
                    pen.Width = thick; pen.Color = wool;
                }

                V3 outward = Nrm(Add(Mul(u, 0.62f), v, 0.78f));
                if (outward.Z * CE + outward.Y * SE < -0.05f) return;
                float sway = (float)Math.Sin(sk.SwimPhase) * 1.6f;
                V3 hang = pal.IsSwimmer ? Nrm(Add(Mul(sk.Fwd3, -0.8f), up, -0.6f)) : new V3(0f, -1f, 0f);
                V3 knot = Add(c, outward, r + 0.8f), tip = Add(Add(knot, hang, 13f), u, 1.5f + sway);
                if (tip.Y < 3f && !pal.IsSwimmer && !pal.IsJelly) tip.Y = 3f;
                P2 k0 = Project(knot), t0 = Project(tip);
                pen.EndCap = LineCap.Flat;
                g.DrawLine(pen, k0.X, k0.Y, t0.X, t0.Y);
                if (isRim) return;
                pen.StartCap = LineCap.Flat; pen.Color = stripe;
                g.DrawLine(pen, Lerp(k0.X, t0.X, 0.80f), Lerp(k0.Y, t0.Y, 0.80f), Lerp(k0.X, t0.X, 0.94f), Lerp(k0.Y, t0.Y, 0.94f));
                Dot(g, k0, thick * 0.62f, ShadeOf(wool));
            }
        }

        // The reminder bubble: stays inside the visible part of the screen, and goes below the pet when there is
        // no room above it.
        private static void DrawNote(Graphics g, float headX, float headY, float footY, PetNote note, RectangleF canvas)
        {
            int alpha = (int)(255f * Clamp01(note.Amount));
            if (alpha < 8) return;
            RectangleF room = RectangleF.Intersect(note.View, canvas);
            if (room.Width < 40f || room.Height < 40f) room = canvas;
            float px = ClampF(12.5f / Math.Max(0.2f, g.Transform.Elements[0]), 10f, 17f);
            using (Font font = new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                SizeF t = g.MeasureString(note.Text, font);
                float w = t.Width + 14f, h = t.Height + 9f;
                bool below = headY - h - 9f < room.Top + 1f;
                float y = below ? footY + 10f : headY - h - 9f;
                float x = ClampF(headX - w * 0.5f, room.Left + 2f, Math.Max(room.Left + 2f, room.Right - w - 2f));
                float tail = ClampF(headX, x + 12f, x + w - 12f);
                using (GraphicsPath path = new GraphicsPath())
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 252, 251, 248)))
                using (Pen edge = new Pen(Color.FromArgb(alpha, 24, 21, 28), 1.6f))
                using (SolidBrush ink = new SolidBrush(Color.FromArgb(alpha, 24, 21, 28)))
                {
                    const float d = 14f;
                    edge.LineJoin = LineJoin.Round;
                    path.AddArc(x, y, d, d, 180f, 90f);
                    if (below) path.AddLines(new PointF[] { new PointF(tail - 5f, y), new PointF(tail, y - 7f), new PointF(tail + 5f, y) });
                    path.AddArc(x + w - d, y, d, d, 270f, 90f);
                    path.AddArc(x + w - d, y + h - d, d, d, 0f, 90f);
                    if (!below) path.AddLines(new PointF[] { new PointF(tail + 5f, y + h), new PointF(tail, y + h + 7f), new PointF(tail - 5f, y + h) });
                    path.AddArc(x, y + h - d, d, d, 90f, 90f);
                    path.CloseFigure();
                    g.FillPath(fill, path);
                    g.DrawPath(edge, path);
                    g.DrawString(note.Text, font, ink, new RectangleF(x - 4f, y, w + 8f, h), sf);
                }
            }
        }
    }
}
