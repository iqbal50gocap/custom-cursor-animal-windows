using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CatCursorFree
{
    // Procedural 3D silhouettes, species accessories, face decals, and circular avatar badges for all
    // 27 zoo animals. Kept separate from Renderer.cs so existing cat/dog/rabbit/hamster rendering stays
    // untouched.
    internal static partial class Renderer
    {
        private static V3 SkullPtW(Sk sk, float x, float y, float z)
        {
            const float hs = HeadScale;
            return new V3(
                sk.HeadC.X + (sk.Ax.X * x + sk.Ay.X * y + sk.Az.X * z) * hs,
                sk.HeadC.Y + (sk.Ax.Y * x + sk.Ay.Y * y + sk.Az.Y * z) * hs,
                sk.HeadC.Z + (sk.Ax.Z * x + sk.Ay.Z * y + sk.Az.Z * z) * hs);
        }

        private static void SolveZooExtras(Sk sk, Pose P, Palette pal, Frame F, V3 pel, V3 che, V3 head2, V3 back, V3 lat,
            V3 sd, float up, V3 headC, V3 HXw, V3 HYw, V3 HZw)
        {
            string st = pal.Style;

            // Bird wings map directly from FL/FR targets so they flap cleanly without floor IK distortion.
            if (pal.IsAvian)
            {
                float latOff = pal.IsFlyer ? 9.5f : 10.5f;
                float backOff = pal.IsFlyer ? 2.0f : -1.0f;
                V3 wlB = F.Pt(Add(Add(che, lat, latOff), back, backOff));
                V3 wrB = F.Pt(Add(Add(che, lat, -latOff), back, backOff));
                V3 wlT = F.Pt(new V3(P.FLx, P.FLy, P.FLz));
                V3 wrT = F.Pt(new V3(P.FRx, P.FRy, P.FRz));
                sk.WingLBase = Project(wlB); sk.WingLTip = Project(wlT); sk.WingL3 = wlT;
                sk.WingRBase = Project(wrB); sk.WingRTip = Project(wrT); sk.WingR3 = wrT;
            }

            // Custom ear anchor/size overrides for zoo silhouettes
            if (st == "mouse" || st == "koala" || st == "elephant")
            {
                float baseX = st == "elephant" ? 19.5f : st == "koala" ? 18.0f : 16.0f;
                float baseY = st == "elephant" ? 8.5f : 13.5f;
                float len = st == "elephant" ? 16.0f : st == "koala" ? 11.0f : 12.0f;
                float spBase = st == "elephant" ? 1.25f : 0.65f;
                for (int i = 0; i < 2; i++)
                {
                    float sgn = i == 0 ? 1f : -1f;
                    float sp = spBase + ClampF(i == 0 ? P.EarLSplay : P.EarRSplay, -0.2f, 1.0f) * 0.45f;
                    float pt = ClampF(i == 0 ? P.EarLPitch : P.EarRPitch, -0.2f, 1.2f) * 0.45f;
                    EarPt b = new EarPt(); b.X = sgn * baseX; b.Y = baseY; b.Z = st == "elephant" ? 0.5f : -1.5f;
                    EarPt t = new EarPt();
                    t.X = sgn * (baseX + (float)Math.Sin(sp) * len * (float)Math.Cos(pt));
                    t.Y = baseY + (float)Math.Cos(sp) * len * (float)Math.Cos(pt);
                    t.Z = b.Z - (float)Math.Sin(pt) * len;
                    if (i == 0) { sk.EarLBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarLTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                    else { sk.EarRBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarRTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                }
            }
            else if (st == "bear" || st == "panda" || st == "monkey" || st == "lion" || st == "raccoon" || st == "redpanda" || st == "capybara" || st == "hedgehog")
            {
                float bx = (st == "lion" || st == "monkey") ? 18.5f : 16.0f;
                float by = (st == "monkey") ? 9.0f : 14.5f;
                float len = (st == "bear" || st == "panda") ? 9.0f : 7.5f;
                for (int i = 0; i < 2; i++)
                {
                    float sgn = i == 0 ? 1f : -1f;
                    float sp = (st == "monkey" ? 1.15f : 0.62f) + ClampF(i == 0 ? P.EarLSplay : P.EarRSplay, -0.2f, 1.0f) * 0.4f;
                    EarPt b = new EarPt(); b.X = sgn * bx; b.Y = by; b.Z = -1.5f;
                    EarPt t = new EarPt(); t.X = sgn * (bx + (float)Math.Sin(sp) * len); t.Y = by + (float)Math.Cos(sp) * len; t.Z = -1.5f;
                    if (i == 0) { sk.EarLBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarLTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                    else { sk.EarRBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarRTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                }
            }
            else if (st == "sheep")
            {
                for (int i = 0; i < 2; i++)
                {
                    float sgn = i == 0 ? 1f : -1f;
                    EarPt b = new EarPt(); b.X = sgn * 16.5f; b.Y = 10f; b.Z = 0f;
                    EarPt t = new EarPt(); t.X = sgn * 25.5f; t.Y = 3.5f; t.Z = 1.5f;
                    if (i == 0) { sk.EarLBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarLTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                    else { sk.EarRBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarRTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                }
            }
            else if (st == "deer" || st == "giraffe" || st == "cow")
            {
                for (int i = 0; i < 2; i++)
                {
                    float sgn = i == 0 ? 1f : -1f;
                    EarPt b = new EarPt(); b.X = sgn * 14.5f; b.Y = 10.5f; b.Z = -1.0f;
                    EarPt t = new EarPt(); t.X = sgn * 26.0f; t.Y = 14.5f; t.Z = -1.5f;
                    if (i == 0) { sk.EarLBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarLTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                    else { sk.EarRBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarRTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                }
            }
            else if (st == "squirrel")
            {
                // Override rabbit ear geometry with crisp short pointed squirrel ears
                for (int i = 0; i < 2; i++)
                {
                    float sgn = i == 0 ? 1f : -1f;
                    EarPt b = new EarPt(); b.X = sgn * 12.0f; b.Y = 13.5f; b.Z = -1.0f;
                    EarPt t = new EarPt(); t.X = sgn * 16.5f; t.Y = 27.5f; t.Z = -2.0f;
                    if (i == 0) { sk.EarLBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarLTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                    else { sk.EarRBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarRTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                }
            }
            else if (st == "pig")
            {
                // Cute forward-drooping folded pig ears
                for (int i = 0; i < 2; i++)
                {
                    float sgn = i == 0 ? 1f : -1f;
                    EarPt b = new EarPt(); b.X = sgn * 13.5f; b.Y = 13.5f; b.Z = 0.0f;
                    EarPt t = new EarPt(); t.X = sgn * 22.5f; t.Y = 12.5f; t.Z = 8.5f;
                    if (i == 0) { sk.EarLBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarLTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                    else { sk.EarRBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarRTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                }
            }
            else if (st == "zebra")
            {
                // Sleek upright rounded-tip horse ears
                for (int i = 0; i < 2; i++)
                {
                    float sgn = i == 0 ? 1f : -1f;
                    EarPt b = new EarPt(); b.X = sgn * 11.0f; b.Y = 14.5f; b.Z = -1.5f;
                    EarPt t = new EarPt(); t.X = sgn * 14.5f; t.Y = 27.0f; t.Z = -3.0f;
                    if (i == 0) { sk.EarLBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarLTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                    else { sk.EarRBase = Project(SkullPt(headC, HXw, HYw, HZw, b)); sk.EarRTip = Project(SkullPt(headC, HXw, HYw, HZw, t)); }
                }
            }

            // Custom elephant 6-segment downward-curving trunk
            if (st == "elephant")
            {
                const int tn = 6;
                sk.Trunk = new P2[tn + 1];
                float wag = (float)Math.Sin(P.TailPhase * 0.8f) * (0.14f + 0.16f * P.Swim);
                // trumpeting lifts the trunk; otherwise it hangs forward with a curled tip
                float raise = ClampF(P.FxMeow, 0f, 1f);
                V3 start = new V3(0f, -2.5f, 18.0f);
                for (int i = 0; i <= tn; i++)
                {
                    float u = i / (float)tn;
                    float tx = (float)Math.Sin(u * 2.2f) * 1.8f + wag * u * 14f;
                    float ty = start.Y - u * 25.0f + (float)Math.Pow(u, 2.5f) * 9.0f + raise * u * u * 40.0f;
                    float tz = start.Z + u * 15.0f - (float)Math.Pow(u, 2.2f) * 2.0f;
                    V3 tp = SkullPt(headC, HXw, HYw, HZw, new EarPt { X = tx, Y = ty, Z = tz });
                    sk.Trunk[i] = Project(tp);
                    if (i == tn) sk.TrunkTip = tp;
                }
            }

            // Tail anchor for cotton/stub/special tails
            V3 tailBase = F.Pt(Add(Add(pel, head2, -13.0f - 2.0f * up), back, -1.0f + 2.0f * (1f - up)));
            if (tailBase.Y < P.RootY + 5.0f) tailBase.Y = P.RootY + 5.0f;
            sk.Tail3 = tailBase;
            sk.CottonTail = Project(tailBase);

            // Custom tail chains for signature silhouettes
            if (st == "fox" || st == "raccoon" || st == "redpanda" || st == "squirrel" || st == "mouse" || st == "pig" || st == "axolotl"
                || st == "cow" || st == "lion" || st == "giraffe" || st == "zebra" || st == "elephant" || st == "monkey")
            {
                const int n = 10;
                P2[] tpts = new P2[n + 1];
                float len = st == "squirrel" ? 44f : st == "mouse" ? 36f : st == "pig" ? 16f : st == "axolotl" ? 32f
                    : st == "elephant" ? 20f : (st == "cow" || st == "zebra" || st == "giraffe") ? 28f
                    : (st == "lion" || st == "monkey") ? 36f : 36f;
                float lift = st == "squirrel" ? 1.25f : st == "mouse" ? 0.25f : st == "pig" ? 0.8f : st == "axolotl" ? 0.08f
                    : (st == "elephant" || st == "cow" || st == "zebra" || st == "giraffe") ? -0.82f
                    : st == "lion" ? -0.15f : st == "monkey" ? 0.55f : 0.65f;
                float sway = (float)Math.Sin(P.TailPhase) * Math.Max(0.14f, P.TailWave);
                float rest = Smooth(P.FxZzz, 0.05f, 0.75f);
                V3 dir = F.Dir(Nrm(new V3(0f, (float)Math.Sin(lift), -(float)Math.Cos(lift))));
                V3 p = tailBase;
                tpts[0] = Project(p);
                for (int i = 1; i <= n; i++)
                {
                    float u = i / (float)n;
                    V3 step;
                    if (st == "squirrel")
                    {
                        float curl = 0.5f + 1.5f * u;
                        step = F.Dir(new V3(sway * 0.2f * u, (float)Math.Sin(curl) * (len / n), -(float)Math.Cos(curl) * (len / n) * (u > 0.55f ? -0.4f : 1f)));
                    }
                    else if (st == "pig")
                    {
                        float a = u * 6.2831853f * 1.15f;
                        step = F.Dir(new V3((float)Math.Sin(a) * 2.2f, (float)Math.Cos(a) * 1.8f + 0.6f, -1.6f));
                    }
                    else if (st == "monkey")
                    {
                        float curl = u > 0.62f ? (u - 0.62f) / 0.38f * 2.8f : 0f;
                        step = Add(Mul(dir, len / n), F.Dir(new V3(sway * 1.2f * u, (float)Math.Sin(curl) * 2.8f, (float)(1f - Math.Cos(curl)) * 2.2f)));
                    }
                    else if (st == "lion")
                    {
                        step = Add(Mul(dir, len / n), F.Dir(new V3(sway * 1.5f * u, (float)Math.Pow(u, 2.0f) * 2.4f, 0f)));
                    }
                    else if (st == "axolotl")
                    {
                        step = F.Dir(new V3(sway * 2.8f * u, 0.25f, -len / n));
                    }
                    else if (st == "elephant" || st == "cow" || st == "zebra" || st == "giraffe")
                    {
                        step = Add(Mul(dir, len / n), F.Dir(new V3(sway * 1.0f * u, 0f, -0.35f)));
                    }
                    else
                    {
                        step = Add(Mul(dir, len / n), F.Dir(new V3(sway * 1.8f * u, (st == "fox" || st == "redpanda") ? (float)Math.Sin(u * 2.4f) * 1.1f : (float)Math.Sin(u * 3.1f) * 0.7f, 0f)));
                    }
                    if (rest > 0f)
                    {
                        // asleep, the tail comes down and wraps round one flank
                        float wrap = 0.25f + 2.3f * u;
                        step = LerpV(step, F.Dir(new V3((float)Math.Sin(wrap) * len / n, -1.6f, -(float)Math.Cos(wrap) * len / n)), rest);
                    }
                    p = Add(p, step);
                    if (p.Y < P.RootY + 3.0f) p.Y = P.RootY + 3.0f;
                    tpts[i] = Project(p);
                }
                sk.Tail = tpts;
            }
            else if (st == "bear" || st == "panda" || st == "deer" || st == "turtle" || st == "penguin" || st == "duck")
            {
                sk.Tail = new P2[] { sk.CottonTail };
            }
            else if (st == "koala" || st == "hedgehog" || st == "sheep" || st == "capybara" || st == "owl" || st == "frog")
            {
                sk.Tail = new P2[0];
            }
        }

        private static bool HasZooTailBehind(Sk sk)
        {
            return sk.Tail3.Z < sk.Pel3.Z - 1f;
        }

        private static float ZooTailRadius(string st, float u)
        {
            if (st == "fox") return Lerp(4.2f, 7.6f, (float)Math.Sin(Math.PI * Math.Min(1f, u * 0.88f + 0.08f)));
            if (st == "squirrel") return Lerp(4.8f, 9.2f, (float)Math.Sin(Math.PI * Math.Min(1f, u * 0.82f + 0.14f)));
            if (st == "raccoon" || st == "redpanda") return Lerp(4.5f, 6.8f, (float)Math.Sin(Math.PI * Math.Min(1f, u * 0.85f + 0.12f)));
            if (st == "mouse") return Lerp(2.4f, 1.4f, u);
            if (st == "pig") return 2.2f;
            if (st == "axolotl") return Lerp(4.2f, 1.6f, u);
            if (st == "lion" || st == "cow" || st == "giraffe" || st == "zebra" || st == "elephant") return u > 0.82f ? 4.4f : Lerp(2.8f, 1.9f, u);
            if (st == "monkey") return 3.0f;
            return 4.5f;
        }

        private static void DrawZooTail(Graphics g, Pen pen, Sk sk, Palette pal, float e, Color color, bool isRim)
        {
            string st = pal.Style;
            if (sk.Tail == null || sk.Tail.Length == 0) return;
            if (sk.Tail.Length == 1)
            {
                float r = st == "bear" || st == "panda" || st == "deer" ? 4.6f : 3.2f;
                Color tc = isRim ? color : (st == "panda" ? pal.Dark : st == "deer" ? pal.Belly : pal.Base);
                using (SolidBrush br = new SolidBrush(tc))
                    g.FillEllipse(br, sk.Tail[0].X - (r + e), sk.Tail[0].Y - (r + e), (r + e) * 2f, (r + e) * 2f);
                return;
            }
            int n = sk.Tail.Length - 1;
            if (!isRim && st == "axolotl")
            {
                // Translucent dorsal tail fin along the top of the axolotl tail
                using (Pen fp = new Pen(pal.Light, 6.2f))
                {
                    fp.StartCap = LineCap.Round; fp.EndCap = LineCap.Round;
                    for (int i = 1; i <= n; i++)
                        g.DrawLine(fp, sk.Tail[i - 1].X, sk.Tail[i - 1].Y - 2.6f, sk.Tail[i].X, sk.Tail[i].Y - 2.6f);
                }
            }
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n;
                float r = ZooTailRadius(st, u);
                Color segCol = color;
                if (!isRim)
                {
                    if (st == "fox") segCol = u > 0.68f ? pal.Light : pal.Base;
                    else if (st == "raccoon" || st == "redpanda") segCol = (i % 2 == 0) ? pal.Dark : (st == "redpanda" ? pal.Light : pal.Base);
                    else if (st == "mouse" || st == "pig" || st == "axolotl") segCol = pal.Pink;
                    else if (st == "lion" || st == "cow" || st == "giraffe" || st == "zebra" || st == "elephant") segCol = u > 0.78f ? pal.Dark : pal.Base;
                    else segCol = pal.Base;
                }
                pen.Color = segCol;
                pen.Width = Math.Max(1.8f, r * 2f + 2f * e);
                g.DrawLine(pen, sk.Tail[i - 1].X, sk.Tail[i - 1].Y, sk.Tail[i].X, sk.Tail[i].Y);
            }
            pen.Color = color;
            if (!isRim && (st == "squirrel" || st == "tiger")) DrawTailDetail(g, sk, pal);
        }

        // A near leg gets a thin darker edge so it separates from the torso behind it.
        private static void DrawNearZooLeg(Graphics g, Pen pen, Leg L, float up, Palette pal)
        {
            pen.Color = ShadeOf(pal.Style == "panda" || pal.Style == "redpanda" || pal.Style == "sheep" ? pal.Dark : pal.Base);
            DrawZooLeg(g, pen, L, 0.55f, up, pal, true, 0f);
            DrawZooLeg(g, pen, L, 0f, up, pal, false, 0f);
        }

        private static void DrawZooLeg(Graphics g, Pen pen, Leg L, float e, float up, Palette pal, bool isRim, float far)
        {
            string st = pal.Style;
            bool hoof = st == "pig" || st == "cow" || st == "sheep" || st == "deer" || st == "giraffe" || st == "zebra";
            bool darkPaw = st == "fox" || st == "panda" || st == "redpanda" || st == "capybara" || st == "raccoon";
            float ks = st == "mouse" ? 0.68f : st == "hedgehog" || st == "turtle" || st == "axolotl" ? 0.76f
                : st == "elephant" ? 1.18f : pal.IsGiraffe ? 0.68f : pal.IsBear ? 1.05f : pal.IsAvian ? 0.78f : pal.IsFrog ? 0.88f : 0.96f;
            float r0 = (L.Front ? 7.2f : Lerp(8.6f, 11.4f, up)) * ks;
            float r1 = (L.Front ? 6.2f : Lerp(7.2f, 9.2f, up)) * ks;
            float r2 = 4.9f * ks;
            Color legCol = isRim ? pen.Color : (st == "pigeon" ? pal.Pink : pal.IsAvian ? pal.Accent : (st == "panda" || st == "redpanda" ? pal.Dark : st == "sheep" ? pal.Dark : pal.Base));
            if (!isRim) legCol = MixC(legCol, ShadeOf(legCol), far);
            pen.Color = legCol;
            pen.Width = r0 + r1 + 2f * e;
            g.DrawLine(pen, L.Hip.X, L.Hip.Y, L.Knee.X, L.Knee.Y);
            pen.Width = 2f * (r1 * 0.4f + r2 * 0.6f) + 2f * e;
            g.DrawLine(pen, L.Knee.X, L.Knee.Y, L.Foot.X, L.Foot.Y);
            if (!isRim && (hoof || darkPaw || st == "hedgehog" || st == "axolotl" || st == "mouse"))
            {
                Color tip = (st == "hedgehog" || st == "axolotl" || st == "mouse") ? pal.Pink : pal.Dark;
                if (st == "cow" || st == "deer" || st == "giraffe" || st == "zebra" || st == "pig") tip = pal.Accent;
                pen.Color = tip;
            }
            pen.Width = (pal.IsAvian ? 8.2f : 9.0f * ks) + 2f * e;
            g.DrawLine(pen, L.Foot.X, L.Foot.Y, L.Toe.X, L.Toe.Y);
            if (!isRim && !pal.IsAvian && st != "elephant")
                DrawToes(g, L, pen.Width, hoof, IsDark(pen.Color) ? MixC(pen.Color, Color.White, 0.45f) : pal.Dark);
            if (!isRim && st == "elephant")
            {
                using (SolidBrush tb = new SolidBrush(pal.Light))
                    g.FillEllipse(tb, L.Toe.X - 2.2f, L.Toe.Y - 1.2f, 4.4f, 3.2f);
            }
            if (!isRim && (st == "tiger" || st == "zebra"))
            {
                using (Pen sp = new Pen(pal.Dark, 1.8f))
                {
                    sp.StartCap = LineCap.Round; sp.EndCap = LineCap.Round;
                    DrawCrossBand(g, sp, L.Hip, L.Knee, 0.55f, 3.2f * ks);
                    DrawCrossBand(g, sp, L.Knee, L.Foot, 0.48f, 2.5f * ks);
                }
            }
        }

        private static void DrawWing(Graphics g, Sk sk, P2 b, P2 tip, float e, Color col, bool isRim)
        {
            float dx = tip.X - b.X, dy = tip.Y - b.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1f) len = 1f;
            float ux = dx / len, uy = dy / len;
            float cx = (b.X + tip.X) * 0.5f, cy = (b.Y + tip.Y) * 0.5f;
            float rx = len * 0.62f + 3.5f + e, ry = 5.4f + e;
            float ang = (float)(Math.Atan2(uy, ux) * 180.0 / Math.PI);
            GraphicsState st = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(ang);
            using (SolidBrush br = new SolidBrush(col))
                g.FillEllipse(br, -rx, -ry, rx * 2f, ry * 2f);
            if (!isRim) DrawWingBars(g, rx, ry, col);
            g.Restore(st);
        }

        private static void DrawFlyerWing(Graphics g, P2 b, P2 tip, float e, Color mainCol, Color tipCol, bool isRim)
        {
            float dx = tip.X - b.X, dy = tip.Y - b.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1f) len = 1f;
            float ux = dx / len, uy = dy / len;
            float ang = (float)(Math.Atan2(uy, ux) * 180.0 / Math.PI);
            float cx = (b.X + tip.X) * 0.5f, cy = (b.Y + tip.Y) * 0.5f;

            if (len <= 13f)
            {
                // Layered folded wing panel snug to the side when perched
                float rx = len * 0.62f + 4.4f + e, ry = 5.8f + e;
                GraphicsState stf = g.Save();
                g.TranslateTransform(cx, cy);
                g.RotateTransform(ang);
                using (SolidBrush br = new SolidBrush(mainCol))
                    g.FillEllipse(br, -rx, -ry, rx * 2f, ry * 2f);
                if (!isRim && tipCol != mainCol)
                {
                    using (SolidBrush tb = new SolidBrush(tipCol))
                        g.FillEllipse(tb, -rx * 0.1f, -ry * 0.65f, rx * 0.95f, ry * 1.3f);
                }
                if (!isRim) DrawWingBars(g, rx, ry, tipCol);
                g.Restore(stf);
                return;
            }

            // Wide soaring feathered wing: arched leading airfoil + 4 fanned primary feather tips
            float sideY = uy >= -0.2f ? 1f : -1f;
            float px = -uy * sideY, py = ux * sideY;
            if (py < 0f) { px = -px; py = -py; }
            using (Pen fp = new Pen(isRim ? mainCol : tipCol, 6.6f + 2f * e))
            {
                fp.StartCap = LineCap.Round; fp.EndCap = LineCap.Round;
                for (int i = 0; i < 4; i++)
                {
                    float u = 0.36f + i * 0.21f;
                    float sx = Lerp(b.X, tip.X, u * 0.88f);
                    float sy = Lerp(b.Y, tip.Y, u * 0.88f);
                    float ext = 8.0f + i * 2.4f + e;
                    float ex = sx + ux * ext + px * (6.2f - i * 1.1f);
                    float ey = sy + uy * ext + py * (7.8f - i * 1.2f);
                    g.DrawLine(fp, sx, sy, ex, ey);
                }
            }
            float wLen = len * 0.62f + 5.2f + e;
            float wH = 8.6f + e;
            GraphicsState stw = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(ang);
            using (SolidBrush br = new SolidBrush(mainCol))
                g.FillEllipse(br, -wLen, -wH, wLen * 2f, wH * 2f);
            if (!isRim) DrawWingBars(g, wLen, wH, mainCol);
            g.Restore(stw);
        }

        private static void DrawFlyerTail(Graphics g, Sk sk, Palette pal, float e, Color color, bool isRim)
        {
            string st = pal.Style;
            P2 root = sk.Pelvis;
            V3 backDir = new V3(-sk.Fwd3.X, -sk.Fwd3.Y * 0.5f - 0.12f, -sk.Fwd3.Z);
            float bl = LenV(backDir);
            if (bl < 0.01f) backDir = new V3(0f, 0f, -1f);
            else backDir = Mul(backDir, 1f / bl);
            P2 tailEnd = Project(Add(sk.Pel3, backDir, st == "owl" ? 13f : 18f));
            float dx = tailEnd.X - root.X, dy = tailEnd.Y - root.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1f) { dx = 0f; dy = 1f; len = 1f; }
            float ux = dx / len, uy = dy / len;
            float px = -uy, py = ux;

            Color outerC = isRim ? color : (st == "eagle" ? pal.Light : st == "garuda" ? pal.Dark : st == "pigeon" ? pal.Base : pal.Dark);
            Color innerC = isRim ? color : (st == "eagle" ? pal.Light : st == "garuda" ? pal.Light : st == "pigeon" ? pal.Base : pal.Dark);
            float fanLen = st == "owl" ? 12.5f : 17.5f;
            float[] spreads = new float[] { -0.45f, 0f, 0.45f };
            for (int i = 0; i < 3; i++)
            {
                float s = spreads[i];
                float tx = root.X + (ux + px * s) * fanLen;
                float ty = root.Y + (uy + py * s) * fanLen;
                using (Pen tp = new Pen(i == 1 ? innerC : outerC, 7.6f + 2f * e))
                {
                    tp.StartCap = LineCap.Round; tp.EndCap = LineCap.Round;
                    g.DrawLine(tp, root.X, root.Y, tx, ty);
                }
                if (!isRim && st == "pigeon")
                {
                    using (Pen bp = new Pen(pal.Dark, 6.8f))
                    {
                        bp.StartCap = LineCap.Round; bp.EndCap = LineCap.Round;
                        g.DrawLine(bp, Lerp(root.X, tx, 0.78f), Lerp(root.Y, ty, 0.78f), tx, ty);
                    }
                }
            }
        }

        private static void DrawZooHeadAccessories(Graphics g, Sk sk, Palette pal, float e, Color color, bool isRim, bool frontPass)
        {
            string st = pal.Style;
            float f0;
            if (st == "lion")
            {
                if (frontPass) return;
                Color mc = isRim ? color : pal.Accent;
                using (SolidBrush mb = new SolidBrush(mc))
                {
                    const int lobes = 10;
                    float R = 21.5f + e;
                    for (int i = 0; i < lobes; i++)
                    {
                        float a = i / (float)lobes * 6.2831853f;
                        float lx = sk.Head.X + (float)Math.Cos(a) * (R * 0.82f);
                        float ly = sk.Head.Y + (float)Math.Sin(a) * (R * 0.78f);
                        float lr = 8.4f + e;
                        g.FillEllipse(mb, lx - lr, ly - lr, lr * 2f, lr * 2f);
                    }
                    g.FillEllipse(mb, sk.Head.X - R * 0.85f, sk.Head.Y - R * 0.78f, R * 1.70f, R * 1.56f);
                }
                if (!isRim) DrawManeStrands(g, sk, pal);
            }
            else if (st == "sheep")
            {
                if (!frontPass) return;
                Color wc = isRim ? color : pal.Light;
                using (SolidBrush wb = new SolidBrush(wc))
                {
                    float[] ox = new float[] { -7.0f, 0f, 7.0f };
                    for (int i = 0; i < 3; i++)
                    {
                        P2 p = Project(SkullPtW(sk, ox[i], 19.5f, 4.0f));
                        float r = 7.4f + e;
                        g.FillEllipse(wb, p.X - r, p.Y - r, r * 2f, r * 2f);
                    }
                }
            }
            else if (st == "capybara" && frontPass)
            {
                P2 top = Project(SkullPtW(sk, 0f, 22.5f, 2.0f));
                float r = 5.4f + e;
                using (SolidBrush yb = new SolidBrush(isRim ? color : pal.Accent))
                    g.FillEllipse(yb, top.X - r, top.Y - r, r * 2f, r * 1.85f);
                if (!isRim)
                {
                    P2 lfp = Project(SkullPtW(sk, 4.5f, 26.0f, 2.0f));
                    using (SolidBrush lf = new SolidBrush(Color.FromArgb(0x52, 0x9C, 0x3E)))
                        g.FillEllipse(lf, lfp.X - 2.4f, lfp.Y - 1.4f, 4.8f, 2.8f);
                }
            }
            else if (st == "deer" && !frontPass)
            {
                Color ac = isRim ? color : pal.Accent;
                using (Pen ap = new Pen(ac, 2.8f + e))
                {
                    ap.StartCap = LineCap.Round; ap.EndCap = LineCap.Round;
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        P2 b = Project(SkullPtW(sk, sd * 7.5f, 16.5f, -1.0f));
                        P2 mid = Project(SkullPtW(sk, sd * 12.0f, 25.5f, -2.0f));
                        P2 tip = Project(SkullPtW(sk, sd * 16.5f, 35.0f, -3.0f));
                        P2 tine = Project(SkullPtW(sk, sd * 22.0f, 29.0f, 1.5f));
                        g.DrawLine(ap, b.X, b.Y, tip.X, tip.Y);
                        g.DrawLine(ap, mid.X, mid.Y, tine.X, tine.Y);
                    }
                }
            }
            else if (st == "cow" && !frontPass)
            {
                Color hc = isRim ? color : pal.Accent;
                using (Pen hp = new Pen(hc, 3.6f + e))
                {
                    hp.StartCap = LineCap.Round; hp.EndCap = LineCap.Round;
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        P2 b = Project(SkullPtW(sk, sd * 12.5f, 14.0f, 0f));
                        P2 tip = Project(SkullPtW(sk, sd * 20.5f, 23.0f, 3.0f));
                        g.DrawLine(hp, b.X, b.Y, tip.X, tip.Y);
                    }
                }
            }
            else if (st == "elephant" && frontPass)
            {
                if ((sk.Az.Z * CE + sk.Az.Y * SE) > 0.05f)
                {
                    Color tc = isRim ? color : pal.Light;
                    using (Pen tp = new Pen(tc, 3.2f + e))
                    {
                        tp.StartCap = LineCap.Round; tp.EndCap = LineCap.Round;
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            P2 b = Project(SkullPtW(sk, sd * 7.5f, -7.0f, 16.5f));
                            P2 tip = Project(SkullPtW(sk, sd * 14.5f, -8.5f, 21.5f));
                            g.DrawLine(tp, b.X, b.Y, tip.X, tip.Y);
                        }
                    }
                }
            }
            else if (st == "giraffe" && !frontPass)
            {
                Color oc = isRim ? color : pal.Dark;
                using (Pen op = new Pen(oc, 2.5f + e))
                using (SolidBrush ob = new SolidBrush(oc))
                {
                    op.StartCap = LineCap.Round; op.EndCap = LineCap.Round;
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        P2 b = Project(SkullPtW(sk, sd * 6.5f, 16.5f, -1.0f));
                        P2 tip = Project(SkullPtW(sk, sd * 9.0f, 28.5f, -2.0f));
                        g.DrawLine(op, b.X, b.Y, tip.X, tip.Y);
                        float kr = 2.7f + e;
                        g.FillEllipse(ob, tip.X - kr, tip.Y - kr, kr * 2f, kr * 2f);
                    }
                }
            }
            else if (st == "axolotl")
            {
                Color gc = isRim ? color : pal.Accent;
                using (Pen gp = new Pen(gc, 3.2f + e))
                {
                    gp.StartCap = LineCap.Round; gp.EndCap = LineCap.Round;
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        P2 b = Project(DecalPoint(sk, sd * 0.96f, 0.05f, 0f, 0f, out f0));
                        bool isFront = b.D >= sk.Head.D - 1.5f;
                        if (isFront != frontPass) continue;
                        float[] angs = new float[] { -0.52f, -0.05f, 0.45f };
                        for (int k = 0; k < 3; k++)
                        {
                            float a = angs[k];
                            // fan outward on whichever screen side the root landed, so they show from behind too
                            float fx = b.X + (b.X >= sk.Head.X ? 1f : -1f) * (float)Math.Cos(a) * 14.5f;
                            float fy = b.Y + (float)Math.Sin(a) * 12.5f - 1.5f;
                            g.DrawLine(gp, b.X, b.Y, fx, fy);
                        }
                    }
                }
            }
            else if (st == "chicken" && frontPass)
            {
                using (SolidBrush cb = new SolidBrush(isRim ? color : pal.Pink))
                {
                    float[] cz = new float[] { 6.0f, 1.0f, -4.0f };
                    float[] cy = new float[] { 21.0f, 24.0f, 21.0f };
                    for (int i = 0; i < 3; i++)
                    {
                        P2 cp = Project(SkullPtW(sk, 0f, cy[i], cz[i]));
                        float r = (i == 1 ? 4.8f : 4.1f) + e;
                        g.FillEllipse(cb, cp.X - r, cp.Y - r, r * 2f, r * 2f);
                    }
                }
            }
            else if (st == "duck" && frontPass)
            {
                P2 b = Project(SkullPtW(sk, 0f, 20.0f, 0f));
                P2 t = Project(SkullPtW(sk, 1.5f, 27.0f, -4.0f));
                using (Pen tp = new Pen(isRim ? color : pal.Base, 3.2f + e))
                {
                    tp.StartCap = LineCap.Round; tp.EndCap = LineCap.Round;
                    g.DrawLine(tp, b.X, b.Y, t.X, t.Y);
                }
            }
            else if (st == "owl" && !frontPass)
            {
                using (SolidBrush tb = new SolidBrush(isRim ? color : pal.Dark))
                {
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        P2 b1 = Project(SkullPtW(sk, sd * 9.0f, 15.0f, 1.0f));
                        P2 tip = Project(SkullPtW(sk, sd * 16.5f, 25.0f, -2.0f));
                        P2 b2 = Project(SkullPtW(sk, sd * 15.0f, 12.0f, 0f));
                        g.FillPolygon(tb, new PointF[] { b1, tip, b2 });
                    }
                }
            }
            else if (st == "garuda" && !frontPass)
            {
                // Royal 3D swept-back crest plumes (crimson-chestnut sides + gold center plume)
                Color backC = isRim ? color : pal.Dark;
                Color goldC = isRim ? color : pal.Light;
                P2 cB = Project(SkullPtW(sk, 0f, 17.0f, 3.0f));
                P2 cT = Project(SkullPtW(sk, 0f, 31.0f, -9.0f));
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    P2 sB = Project(SkullPtW(sk, sd * 6.0f, 16.0f, 1.0f));
                    P2 sT = Project(SkullPtW(sk, sd * 12.0f, 26.0f, -8.0f));
                    using (Pen sp = new Pen(backC, 4.6f + 2f * e))
                    { sp.StartCap = LineCap.Round; sp.EndCap = LineCap.Round; g.DrawLine(sp, sB.X, sB.Y, sT.X, sT.Y); }
                }
                using (Pen cp = new Pen(goldC, 5.4f + 2f * e))
                { cp.StartCap = LineCap.Round; cp.EndCap = LineCap.Round; g.DrawLine(cp, cB.X, cB.Y, cT.X, cT.Y); }
            }
            else if (st == "garuda" && frontPass && !isRim)
            {
                P2 j = Project(SkullPtW(sk, 0f, 16.0f, 11.0f));
                using (SolidBrush gb = new SolidBrush(pal.Pink))
                    g.FillEllipse(gb, j.X - 3.6f, j.Y - 2.6f, 7.2f, 5.2f);
            }
            else if (st == "frog" && frontPass)
            {
                // Bulging frog eye domes perched on top of the crown
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    P2 b = Project(DecalPoint(sk, sd * 0.48f, 0.68f, 0f, 2.5f, out f0));
                    if (f0 < -0.35f) continue;
                    float dr = 7.4f + e;
                    using (SolidBrush db = new SolidBrush(isRim ? color : pal.Base))
                        g.FillEllipse(db, b.X - dr, b.Y - dr - 2.5f, dr * 2f, dr * 2f);
                    if (!isRim && f0 > 0.05f && sk.EyeShut)
                    {
                        using (Pen lid = new Pen(pal.Dark, 1.9f))
                        {
                            lid.StartCap = LineCap.Round; lid.EndCap = LineCap.Round;
                            g.DrawArc(lid, b.X - 3.9f, b.Y - 6.4f, 7.8f, 6.4f, sk.EyeSmile ? 200f : 20f, 140f);
                        }
                    }
                    else if (!isRim && f0 > 0.05f)
                    {
                        using (SolidBrush eb = new SolidBrush(pal.Eye))
                            g.FillEllipse(eb, b.X - 3.9f, b.Y - 3.9f - 2.5f, 7.8f, 7.8f);
                        using (SolidBrush wb = new SolidBrush(Color.White))
                            g.FillEllipse(wb, b.X - 2.0f, b.Y - 2.8f - 2.5f, 2.6f, 2.6f);
                    }
                }
            }
        }

        private static void DrawZooTorsoMarkings(Graphics g, Sk sk, Palette pal, float pelW, float midW, float cheW, float e, bool isRim)
        {
            string st = pal.Style;
            if (st == "hedgehog")
            {
                Color qc = isRim ? Color.FromArgb(255, 246, 246, 243) : pal.Dark;
                V3 domeC = Add(sk.Mid3, sk.SpineBack, 4.5f);
                P2 dc = Project(domeC);
                float r = 18.5f + e;
                DrawQuills(g, dc, r, e, qc, pal.Light, isRim);
                return;
            }
            if (st == "turtle")
            {
                V3 domeC = Add(sk.Mid3, sk.SpineBack, 3.8f);
                P2 dc = Project(domeC);
                float rx = 18.5f + e, ry = 13.5f + e;
                if (isRim)
                {
                    using (SolidBrush rb = new SolidBrush(Color.FromArgb(255, 246, 246, 243)))
                        g.FillEllipse(rb, dc.X - rx, dc.Y - ry, rx * 2f, ry * 2f);
                    return;
                }
                DrawShell(g, dc, rx, ry, pal);
                return;
            }
            if (st == "sheep")
            {
                Color wc = isRim ? Color.FromArgb(255, 246, 246, 243) : pal.Light;
                using (SolidBrush wb = new SolidBrush(wc))
                {
                    P2[] pts = new P2[] { sk.Pelvis, sk.Mid, sk.Chest };
                    for (int i = 0; i < pts.Length; i++)
                    {
                        float r = (i == 1 ? 23.0f : 20.5f) + e;
                        g.FillEllipse(wb, pts[i].X - r, pts[i].Y - r * 0.92f, r * 2f, r * 1.84f);
                        for (int k = 0; k < 6; k++)
                        {
                            float a = k / 6f * 6.2831853f + i * 0.5f;
                            float px = pts[i].X + (float)Math.Cos(a) * (r * 0.65f);
                            float py = pts[i].Y + (float)Math.Sin(a) * (r * 0.55f);
                            float pr = 8.8f + e;
                            g.FillEllipse(wb, px - pr, py - pr, pr * 2f, pr * 2f);
                        }
                    }
                }
                if (!isRim) DrawWoolCurls(g, sk, wc);
                return;
            }
            if (isRim) return;

            if (st == "panda")
            {
                using (Pen bp = new Pen(pal.Dark, cheW * 0.95f))
                {
                    bp.StartCap = LineCap.Round; bp.EndCap = LineCap.Round;
                    g.DrawLine(bp, sk.Chest.X, sk.Chest.Y, Lerp(sk.Chest.X, sk.Mid.X, 0.55f), Lerp(sk.Chest.Y, sk.Mid.Y, 0.55f));
                }
            }
            else if (st == "tiger" || st == "zebra")
            {
                DrawCoatMarkings(g, sk, pal);
                if (st == "zebra")
                {
                    // True 3D neck mane alternating dark/light tufts along the back edge of the neck
                    const int mn = 6;
                    for (int i = 0; i < mn; i++)
                    {
                        float u0 = 0.05f + i * 0.14f;
                        float u1 = u0 + 0.14f;
                        V3 p0 = Add(LerpV(sk.Che3, sk.HeadC, u0), sk.SpineBack, 8.0f);
                        V3 p1 = Add(LerpV(sk.Che3, sk.HeadC, u1), sk.SpineBack, 8.0f);
                        P2 s0 = Project(p0), s1 = Project(p1);
                        using (Pen mp = new Pen(i % 2 == 0 ? pal.Dark : pal.Light, 4.4f))
                        {
                            mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round;
                            g.DrawLine(mp, s0.X, s0.Y, s1.X, s1.Y);
                        }
                    }
                }
            }
            else if (st == "cow" || st == "deer" || st == "giraffe" || st == "axolotl")
            {
                DrawCoatMarkings(g, sk, pal);
            }
            else if (st == "penguin" || st == "owl" || st == "garuda" || st == "pigeon" || st == "fox" || st == "frog" || st == "bear" || st == "koala" || st == "duck" || st == "chicken" || st == "redpanda" || st == "squirrel")
            {
                // Clean ventral chest/belly oval for contrast
                V3 chestN = Nrm(Add(Mul(sk.Fwd3, 0.90f), sk.SpineBack, -0.42f), sk.Fwd3);
                float face = chestN.Z * CE + chestN.Y * SE;
                float vis = Smooth(face, 0.04f, 0.28f);
                if (vis > 0.03f)
                {
                    V3 side = Nrm(sk.SpineLat, new V3(1, 0, 0));
                    V3 cUp = Nrm(Cross(chestN, side), sk.SpineDir);
                    V3 anchor = LerpV(sk.Che3, sk.Pel3, 0.35f);
                    V3 ctr = Add(anchor, chestN, sk.CheR * 0.65f);
                    float rx = sk.CheR * (st == "penguin" || st == "owl" ? 0.80f : 0.72f);
                    float ry = sk.CheR * (st == "penguin" || st == "owl" ? 1.05f : 0.88f);
                    PointF[] pts = new PointF[22];
                    for (int i = 0; i < 22; i++)
                    {
                        float a = i / 22f * 6.2831853f;
                        pts[i] = Project(Add(Add(ctr, side, (float)Math.Cos(a) * rx), cUp, (float)Math.Sin(a) * ry));
                    }
                    Color bc = st == "redpanda" ? pal.Dark : pal.Belly;
                    using (SolidBrush br = new SolidBrush(Color.FromArgb((int)(255f * vis), bc.R, bc.G, bc.B)))
                        g.FillPolygon(br, pts);
                }
                if (st == "frog") DrawCoatMarkings(g, sk, pal);
            }
        }

        private static void DrawGiraffeNeck(Graphics g, Pen pen, Sk sk, Palette pal, float e, Color color, bool isRim)
        {
            // 4 smoothly tapered sub-capsules along Che3 -> HeadC eliminate the mid-neck bulge at every angle.
            float[] widths = new float[] { 13.4f, 11.4f, 10.6f, 10.0f };
            V3 prev = sk.Che3;
            P2 pPrev = Project(prev);
            pen.Color = color;
            for (int i = 0; i < 4; i++)
            {
                float u = (i + 1) * 0.25f;
                V3 cur = LerpV(sk.Che3, sk.HeadC, u);
                P2 pCur = Project(cur);
                DrawCapsule(g, pen, pPrev, pCur, widths[i] + 2f * e);
                prev = cur;
                pPrev = pCur;
            }
            if (isRim) return;

            // True 3D dorsal mane along the exact back of the neck
            using (Pen mp = new Pen(pal.Dark, 2.8f))
            {
                mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round;
                P2 mPrev = Project(Add(LerpV(sk.Che3, sk.HeadC, 0.14f), sk.Fwd3, -5.8f));
                for (int i = 1; i <= 4; i++)
                {
                    float u = 0.14f + i * 0.18f;
                    P2 mCur = Project(Add(LerpV(sk.Che3, sk.HeadC, u), sk.Fwd3, -5.8f));
                    g.DrawLine(mp, mPrev.X, mPrev.Y, mCur.X, mCur.Y);
                    mPrev = mCur;
                }
            }

            // 4 true 3D giraffe neck spots placed on the camera-facing flank
            using (SolidBrush sb = new SolidBrush(pal.Dark))
            {
                float[] nus = new float[] { 0.22f, 0.42f, 0.62f, 0.80f };
                for (int i = 0; i < nus.Length; i++)
                {
                    float side = (i % 2 == 0) ? 1f : -1f;
                    V3 sp = Add(LerpV(sk.Che3, sk.HeadC, nus[i]), sk.SpineLat, side * 3.6f);
                    P2 s2 = Project(sp);
                    g.FillEllipse(sb, s2.X - 2.6f, s2.Y - 2.2f, 5.2f, 4.4f);
                }
            }
        }

        private static void DrawZooSilhouette(Graphics g, Pen pen, Sk sk, float e, Color color, Palette pal, bool isRim)
        {
            string st = pal.Style;
            float up = sk.Up;
            float pelW = 2f * sk.PelR;
            float midW = 2f * ((sk.PelR + sk.CheR) * 0.5f + (pal.IsBear || pal.IsAvian ? 1.5f : 0f));
            float cheW = 2f * sk.CheR;
            float neckR = pal.IsGiraffe ? 6.2f : pal.IsAvian ? 12.2f : pal.IsBear ? 13.5f : pal.IsFrog ? 12.2f : Lerp(10.6f, 12.4f, up);

            if (pal.IsAvian)
            {
                bool wlFront = sk.WingL3.Z >= sk.Che3.Z;
                bool wrFront = sk.WingR3.Z >= sk.Che3.Z;
                Color wingMain = isRim ? color : st == "penguin" ? MixC(pal.Base, pal.Light, 0.16f) : (st == "duck" || st == "owl" || st == "chicken" ? pal.Dark : pal.Base);
                Color wingTip = isRim ? color : (st == "owl" ? pal.Base : (st == "eagle" || st == "garuda" || st == "pigeon" ? pal.Dark : wingMain));
                if (isRim || !wlFront)
                {
                    if (pal.IsFlyer) DrawFlyerWing(g, sk.WingLBase, sk.WingLTip, e, wingMain, wingTip, isRim);
                    else DrawWing(g, sk, sk.WingLBase, sk.WingLTip, e, wingMain, isRim);
                }
                if (isRim || !wrFront)
                {
                    if (pal.IsFlyer) DrawFlyerWing(g, sk.WingRBase, sk.WingRTip, e, wingMain, wingTip, isRim);
                    else DrawWing(g, sk, sk.WingRBase, sk.WingRTip, e, wingMain, isRim);
                }

                // Legs (only BL/BR for birds)
                DrawZooLeg(g, pen, sk.BL, e, up, pal, isRim, FarLeg(sk.BL, sk.BR));
                DrawZooLeg(g, pen, sk.BR, e, up, pal, isRim, FarLeg(sk.BR, sk.BL));
                if (pal.IsFlyer)
                {
                    DrawFlyerTail(g, sk, pal, e, color, isRim);
                }
                else if (st == "chicken" && sk.Tail != null && sk.Tail.Length > 0)
                {
                    using (SolidBrush tb = new SolidBrush(isRim ? color : pal.Light))
                        g.FillEllipse(tb, sk.Tail[0].X - 6f - e, sk.Tail[0].Y - 9f - e, 12f + 2f * e, 14f + 2f * e);
                }
                else if (sk.Tail != null && sk.Tail.Length > 0)
                {
                    DrawZooTail(g, pen, sk, pal, e, color, isRim);
                }

                pen.Color = color;
                if (isRim)
                {
                    DrawCapsule(g, pen, sk.Pelvis, sk.Mid, (pelW + midW) * 0.5f + 2f * e);
                    DrawCapsule(g, pen, sk.Mid, sk.Chest, (midW + cheW) * 0.5f + 2f * e);
                    DrawCapsule(g, pen, sk.Chest, sk.Neck, (cheW + 2f * neckR) * 0.5f + 2f * e);
                }
                else DrawLoft(g, pen, new P2[] { sk.Pelvis, sk.Mid, sk.Chest, sk.Neck },
                    new float[] { (pelW + midW) * 0.5f, (midW + cheW) * 0.5f, (cheW + 2f * neckR) * 0.5f }, color);
                pen.Color = (!isRim && st == "eagle") ? pal.Light : color;
                DrawCapsule(g, pen, sk.Neck, sk.Head, 2f * neckR * 0.92f + 2f * e);
                pen.Color = color;
                DrawZooTorsoMarkings(g, sk, pal, pelW, midW, cheW, e, isRim);
                if (!isRim) DrawChestFeathers(g, sk, pal);

                // Pigeon iridescent teal-emerald collar band
                if (!isRim && st == "pigeon")
                {
                    float colY = Lerp(sk.Neck.Y, sk.Chest.Y, 0.35f);
                    using (SolidBrush cb = new SolidBrush(pal.Accent))
                        g.FillEllipse(cb, sk.Neck.X - 11.2f, colY - 5.4f, 22.4f, 10.8f);
                }

                if (!isRim && wlFront)
                {
                    if (pal.IsFlyer) DrawFlyerWing(g, sk.WingLBase, sk.WingLTip, 0f, wingMain, wingTip, false);
                    else DrawWing(g, sk, sk.WingLBase, sk.WingLTip, 0f, wingMain, false);
                }
                if (!isRim && wrFront)
                {
                    if (pal.IsFlyer) DrawFlyerWing(g, sk.WingRBase, sk.WingRTip, 0f, wingMain, wingTip, false);
                    else DrawWing(g, sk, sk.WingRBase, sk.WingRTip, 0f, wingMain, false);
                }

                DrawScarf(g, sk, pal, e, color, isRim);
                DrawZooHeadAccessories(g, sk, pal, e, color, isRim, false);
                if (isRim) DrawHeadEllipse(g, sk, e, color);
                else DrawHeadShaded(g, sk, st == "eagle" ? pal.Light : color, color);
                DrawZooHeadAccessories(g, sk, pal, e, color, isRim, true);
                return;
            }

            if (isRim)
            {
                pen.Color = color;
                DrawZooTail(g, pen, sk, pal, e, color, true);
                DrawZooLeg(g, pen, sk.FL, e, up, pal, true, 0f);
                DrawZooLeg(g, pen, sk.FR, e, up, pal, true, 0f);
                DrawZooLeg(g, pen, sk.BL, e, up, pal, true, 0f);
                DrawZooLeg(g, pen, sk.BR, e, up, pal, true, 0f);
                DrawCapsule(g, pen, sk.Pelvis, sk.Mid, (pelW + midW) * 0.5f + 2f * e);
                DrawCapsule(g, pen, sk.Mid, sk.Chest, (midW + cheW) * 0.5f + 2f * e);
                DrawZooTorsoMarkings(g, sk, pal, pelW, midW, cheW, e, true);
                if (pal.IsGiraffe)
                {
                    DrawGiraffeNeck(g, pen, sk, pal, e, color, true);
                }
                else
                {
                    DrawCapsule(g, pen, sk.Chest, sk.Neck, (cheW + 2f * neckR) * 0.5f + 2f * e);
                    DrawCapsule(g, pen, sk.Neck, sk.Head, 2f * neckR * 0.95f + 2f * e);
                }
                DrawScarf(g, sk, pal, e, color, true);
                DrawZooEars(g, pen, sk, pal, e, color, true);
                DrawZooHeadAccessories(g, sk, pal, e, color, true, false);
                DrawHeadEllipse(g, sk, e, color);
                DrawZooHeadAccessories(g, sk, pal, e, color, true, true);
                if (st == "elephant" && sk.Trunk != null) DrawTrunk(g, pen, sk, pal, e, color, true);
                return;
            }

            bool flFront = IsLegInFrontOfTorso(sk.FL, sk.Che3, sk.SpineBack);
            bool frFront = IsLegInFrontOfTorso(sk.FR, sk.Che3, sk.SpineBack);
            bool blFront = IsLegInFrontOfTorso(sk.BL, sk.Pel3, sk.SpineBack);
            bool brFront = IsLegInFrontOfTorso(sk.BR, sk.Pel3, sk.SpineBack);
            bool tailBehind = HasZooTailBehind(sk);

            if (tailBehind) DrawZooTail(g, pen, sk, pal, 0f, color, false);
            if (!flFront) DrawZooLeg(g, pen, sk.FL, 0f, up, pal, false, FarLeg(sk.FL, sk.FR));
            if (!frFront) DrawZooLeg(g, pen, sk.FR, 0f, up, pal, false, FarLeg(sk.FR, sk.FL));
            if (!blFront) DrawZooLeg(g, pen, sk.BL, 0f, up, pal, false, FarLeg(sk.BL, sk.BR));
            if (!brFront) DrawZooLeg(g, pen, sk.BR, 0f, up, pal, false, FarLeg(sk.BR, sk.BL));

            DrawLoft(g, pen, new P2[] { sk.Pelvis, sk.Mid, sk.Chest }, new float[] { (pelW + midW) * 0.5f, (midW + cheW) * 0.5f }, pal.Base);
            if (pal.IsGiraffe)
            {
                DrawGiraffeNeck(g, pen, sk, pal, 0f, pal.Base, false);
            }
            else
            {
                DrawCapsule(g, pen, sk.Chest, sk.Neck, (cheW + 2f * neckR) * 0.5f);
                DrawCapsule(g, pen, sk.Neck, sk.Head, 2f * neckR * 0.95f);
            }
            DrawZooTorsoMarkings(g, sk, pal, pelW, midW, cheW, 0f, false);

            if (flFront) DrawNearZooLeg(g, pen, sk.FL, up, pal);
            if (frFront) DrawNearZooLeg(g, pen, sk.FR, up, pal);
            if (blFront) DrawNearZooLeg(g, pen, sk.BL, up, pal);
            if (brFront) DrawNearZooLeg(g, pen, sk.BR, up, pal);
            if (st == "sheep") DrawZooTorsoMarkings(g, sk, pal, pelW, midW, cheW, 0f, false);
            if (!tailBehind) DrawZooTail(g, pen, sk, pal, 0f, color, false);

            bool away = sk.Az.Z * CE + sk.Az.Y * SE < -0.2f;
            if (away && st == "elephant" && sk.Trunk != null) DrawTrunk(g, pen, sk, pal, 0f, pal.Base, false);
            DrawScarf(g, sk, pal, 0f, color, false);
            DrawZooEars(g, pen, sk, pal, 0f, pal.Base, false);
            DrawZooHeadAccessories(g, sk, pal, 0f, color, false, false);
            // from behind a lion is all mane
            Color headCol = st == "sheep" ? pal.Dark : (away && st == "lion") ? pal.Accent : pal.Base;
            DrawHeadShaded(g, sk, headCol, st == "sheep" ? pal.Light : st == "lion" ? pal.Accent : pal.Base);
            DrawZooHeadAccessories(g, sk, pal, 0f, color, false, true);
            // seen from behind, the shell and the quills are nearer than the head
            if (away && (st == "turtle" || st == "hedgehog")) DrawZooTorsoMarkings(g, sk, pal, pelW, midW, cheW, 0f, false);
            if (!away && st == "elephant" && sk.Trunk != null)
            {
                DrawTrunk(g, pen, sk, pal, 0f, pal.Base, false);
                DrawTrunkCreases(g, sk, pal);
            }
        }

        private static void DrawTrunk(Graphics g, Pen pen, Sk sk, Palette pal, float e, Color color, bool isRim)
        {
            int n = sk.Trunk.Length - 1;
            // a dark edge keeps the trunk readable against a face of the same colour
            for (int pass = isRim ? 1 : 0; pass < 2; pass++)
            {
                pen.Color = pass == 0 ? pal.Dark : color;
                for (int i = 1; i <= n; i++)
                {
                    float u = i / (float)n;
                    pen.Width = Lerp(10.5f, 5.6f, u) + 2f * e + (pass == 0 ? 2.6f : 0f);
                    g.DrawLine(pen, sk.Trunk[i - 1].X, sk.Trunk[i - 1].Y, sk.Trunk[i].X, sk.Trunk[i].Y);
                }
            }
            if (!isRim)
            {
                using (SolidBrush tip = new SolidBrush(Color.FromArgb(0xD8, 0x9C, 0xA8)))
                    g.FillEllipse(tip, sk.Trunk[n].X - 2.6f, sk.Trunk[n].Y - 2.2f, 5.2f, 4.4f);
            }
        }

        private static void DrawZooEars(Graphics g, Pen pen, Sk sk, Palette pal, float e, Color color, bool isRim)
        {
            string st = pal.Style;
            if (pal.IsAvian || pal.IsFrog || st == "turtle" || st == "axolotl") return;

            bool round = st == "bear" || st == "panda" || st == "koala" || st == "monkey" || st == "lion"
                || st == "mouse" || st == "elephant" || st == "raccoon" || st == "redpanda" || st == "capybara"
                || st == "hedgehog";
            bool droop = st == "sheep" || st == "deer" || st == "cow" || st == "giraffe";
            Color earCol = isRim ? color : (st == "panda" || st == "redpanda" || st == "sheep" ? pal.Dark : pal.Base);

            for (int i = 0; i < 2; i++)
            {
                P2 b = i == 0 ? sk.EarLBase : sk.EarRBase;
                P2 tip = i == 0 ? sk.EarLTip : sk.EarRTip;
                pen.Color = earCol;
                if (st == "elephant")
                {
                    float r = 13.5f + e;
                    using (SolidBrush br = new SolidBrush(earCol))
                        g.FillEllipse(br, tip.X - r * 0.85f, tip.Y - r * 0.95f, r * 1.70f, r * 1.90f);
                    if (!isRim && (sk.Az.Z * CE + sk.Az.Y * SE) > 0.05f)
                    {
                        using (SolidBrush ib = new SolidBrush(pal.Pink))
                            g.FillEllipse(ib, tip.X - r * 0.50f, tip.Y - r * 0.60f, r * 1.00f, r * 1.20f);
                    }
                }
                else if (st == "koala" || st == "mouse")
                {
                    float r = (st == "koala" ? 9.5f : 8.6f) + e;
                    using (SolidBrush br = new SolidBrush(earCol))
                        g.FillEllipse(br, tip.X - r, tip.Y - r, r * 2f, r * 2f);
                    if (!isRim && (sk.Az.Z * CE + sk.Az.Y * SE) > 0.05f)
                    {
                        Color inner = st == "koala" ? Color.FromArgb(0xC8, 0xCE, 0xD8) : pal.Pink;
                        float ir = st == "koala" ? 0.48f : 0.58f;
                        using (SolidBrush ib = new SolidBrush(inner))
                            g.FillEllipse(ib, tip.X - r * ir, tip.Y - r * ir, r * ir * 2f, r * ir * 2f);
                    }
                }
                else if (round)
                {
                    float r = (st == "bear" || st == "panda" ? 6.6f : 5.8f) + e;
                    using (SolidBrush br = new SolidBrush(earCol))
                        g.FillEllipse(br, tip.X - r, tip.Y - r, r * 2f, r * 2f);
                    if (!isRim && (st == "bear" || st == "monkey" || st == "redpanda" || st == "raccoon" || st == "lion" || st == "capybara" || st == "hedgehog") && (sk.Az.Z * CE + sk.Az.Y * SE) > 0.05f)
                    {
                        Color inner = st == "bear" ? pal.Light : st == "monkey" ? pal.Accent : st == "lion" || st == "hedgehog" ? pal.Pink : pal.Light;
                        using (SolidBrush ib = new SolidBrush(inner))
                            g.FillEllipse(ib, tip.X - r * 0.52f, tip.Y - r * 0.52f, r * 1.04f, r * 1.04f);
                    }
                }
                else if (droop)
                {
                    pen.Width = 7.4f + 2f * e;
                    g.DrawLine(pen, b.X, b.Y, tip.X, tip.Y);
                    if (!isRim && (sk.Az.Z * CE + sk.Az.Y * SE) > 0.05f)
                        DrawInnerEarSpot(g, new P2(Lerp(b.X, tip.X, 0.82f), Lerp(b.Y, tip.Y, 0.82f), tip.D), 2.0f, pal.Pink);
                }
                else
                {
                    DrawEarSil(g, pen, b, tip, e);
                    if (!isRim && (sk.Az.Z * CE + sk.Az.Y * SE) > 0.05f)
                    {
                        using (SolidBrush ib = new SolidBrush(st == "fox" || st == "zebra" ? pal.Dark : pal.Pink))
                            DrawInnerEarTint(g, ib, b, tip);
                    }
                }
            }
            pen.Color = color;
        }

        private static void DrawZooFace(Graphics g, Pose p, Sk sk, Palette pal)
        {
            string st = pal.Style;
            float open = ClampF(p.EyeOpen, 0f, 1.25f), hap = ClampF(p.EyeHappy, 0f, 1f), diz = ClampF(p.EyeDizzy, 0f, 1f);
            float lookX = ClampF(p.EyeLookX, -1f, 1f), lookY = ClampF(p.EyeLookY, -1f, 1f);
            float f0;

            // Background face masks & markings
            if (st == "panda")
            {
                FillDecalEllipse(g, sk, 0.48f, 0.08f, 6.2f, 5.4f, pal.Dark, 18);
                FillDecalEllipse(g, sk, -0.48f, 0.08f, 6.2f, 5.4f, pal.Dark, 18);
            }
            else if (st == "raccoon")
            {
                FillDecalEllipse(g, sk, 0f, -0.32f, 11.2f, 6.8f, pal.Light, 22);
                FillDecalEllipse(g, sk, 0.46f, 0.10f, 7.6f, 4.6f, pal.Dark, 18);
                FillDecalEllipse(g, sk, -0.46f, 0.10f, 7.6f, 4.6f, pal.Dark, 18);
            }
            else if (st == "redpanda")
            {
                FillDecalEllipse(g, sk, 0f, -0.32f, 11.8f, 7.2f, pal.Belly, 22);
                FillDecalEllipse(g, sk, 0.36f, 0.36f, 3.0f, 2.0f, pal.Belly, 12);
                FillDecalEllipse(g, sk, -0.36f, 0.36f, 3.0f, 2.0f, pal.Belly, 12);
            }
            else if (st == "monkey")
            {
                FillDecalEllipse(g, sk, 0f, -0.18f, 13.5f, 10.5f, pal.Accent, 24);
                FillDecalEllipse(g, sk, 0.36f, 0.14f, 6.2f, 5.5f, pal.Accent, 18);
                FillDecalEllipse(g, sk, -0.36f, 0.14f, 6.2f, 5.5f, pal.Accent, 18);
            }
            else if (st == "fox" || st == "tiger")
            {
                FillDecalEllipse(g, sk, 0.50f, -0.28f, 9.2f, 6.5f, pal.Light, 20);
                FillDecalEllipse(g, sk, -0.50f, -0.28f, 9.2f, 6.5f, pal.Light, 20);
                FillDecalEllipse(g, sk, 0f, -0.34f, 9.8f, 6.0f, pal.Light, 20);
                if (st == "tiger")
                {
                    DrawHeadTabbyDecals(g, sk, pal);
                }
            }
            else if (st == "zebra")
            {
                DrawHeadTabbyDecals(g, sk, pal);
                FillDecalEllipse(g, sk, 0f, -0.34f, 8.2f, 5.4f, pal.Dark, 18);
            }
            else if (st == "penguin")
            {
                FillDecalEllipse(g, sk, 0.38f, 0.02f, 8.6f, 9.2f, pal.Light, 22);
                FillDecalEllipse(g, sk, -0.38f, 0.02f, 8.6f, 9.2f, pal.Light, 22);
                FillDecalEllipse(g, sk, 0f, -0.24f, 10.5f, 7.6f, pal.Light, 20);
            }
            else if (st == "owl")
            {
                FillDecalEllipse(g, sk, 0.40f, 0.06f, 8.8f, 8.2f, pal.Light, 20);
                FillDecalEllipse(g, sk, -0.40f, 0.06f, 8.8f, 8.2f, pal.Light, 20);
            }
            else if (st == "bear" || st == "lion" || st == "deer" || st == "giraffe" || st == "squirrel" || st == "mouse" || st == "hedgehog" || st == "koala" || st == "capybara")
            {
                Color mc = st == "capybara" ? pal.Dark : st == "bear" || st == "koala" ? pal.Light : pal.Belly;
                FillDecalEllipse(g, sk, 0f, -0.30f, st == "capybara" ? 8.8f : 10.0f, st == "capybara" ? 6.0f : 6.4f, mc, 20);
            }
            else if (st == "cow")
            {
                FillDecalEllipse(g, sk, -0.50f, 0.50f, 5.4f, 4.4f, pal.Dark, 16);
                FillDecalEllipse(g, sk, 0f, -0.34f, 11.2f, 7.2f, pal.Pink, 22);
            }
            else if (st == "pig")
            {
                FillDecalEllipse(g, sk, 0f, -0.28f, 9.2f, 6.4f, pal.Dark, 20);
                FillDecalEllipse(g, sk, 0f, -0.28f, 8.2f, 5.5f, pal.Pink, 20);
            }
            else if (st == "frog")
            {
                FillDecalEllipse(g, sk, 0f, -0.42f, 11.5f, 5.0f, pal.Belly, 18);
                FillDecalEllipse(g, sk, 0.56f, -0.14f, 3.8f, 2.8f, pal.Pink, 12);
                FillDecalEllipse(g, sk, -0.56f, -0.14f, 3.8f, 2.8f, pal.Pink, 12);
            }

            DrawSignature(g, sk, pal, sk.Az.Z * CE + sk.Az.Y * SE > 0.05f);
            DrawZooMouthAndCheeks(g, p, sk, pal);

            // Skip main eye loop for Frog (bulging eyes are on the crown)
            if (st != "frog")
            {
                if (st == "capybara" && open > 0.78f && diz < 0.5f && hap < 0.5f) open *= 0.78f;
                float eyeR = (st == "owl" || st == "axolotl" || st == "eagle" || st == "garuda") ? 5.4f : (st == "capybara" || st == "elephant" ? 4.4f : 5.0f);
                for (int side = 1; side >= -1; side -= 2)
                {
                    float az = side * (st == "axolotl" ? 0.56f : 0.46f) + lookX * 0.07f;
                    float el = (st == "capybara" ? 0.14f : 0.06f) + lookY * 0.06f;
                    DecalPoint(sk, az, el, 0f, 0f, out f0);
                    float face = Smooth(f0, 0.08f, 0.26f);
                    if (face <= 0.001f) continue;
                    int alpha = (int)(255f * face);
                    Color eyeCol = Color.FromArgb(alpha, pal.Eye.R, pal.Eye.G, pal.Eye.B);

                    if (diz > 0.5f)
                    {
                        const int n = 26;
                        PointF[] sp = new PointF[n + 1];
                        bool[] ok = new bool[n + 1];
                        for (int i = 0; i <= n; i++)
                        {
                            float tt = i / (float)n, a = tt * 6.2831853f * 2.1f + p.EyePhase * side, r = eyeR * (0.08f + 0.92f * tt);
                            float f;
                            sp[i] = Project(DecalPoint(sk, az, el, (float)Math.Cos(a) * r * side, (float)Math.Sin(a) * r, out f));
                            ok[i] = f > 0.06f;
                        }
                        using (Pen ep = new Pen(st == "sheep" || st == "panda" ? Color.FromArgb(alpha, 255, 224, 128) : eyeCol, 1.7f))
                        { ep.StartCap = LineCap.Round; ep.EndCap = LineCap.Round; StrokeRuns(g, ep, sp, ok, false); }
                    }
                    else if (hap > 0.5f || open < 0.3f)
                    {
                        PointF[] arc = new PointF[9];
                        bool[] aOk = new bool[9];
                        float f;
                        bool isH = hap > 0.5f;
                        for (int i = 0; i < 9; i++)
                        {
                            float t = i / 8f, aq = (t - 0.5f) * eyeR * 1.6f;
                            float cq = isH ? ((float)Math.Sin(Math.PI * t) * 2.8f - 0.5f) : (-(float)Math.Sin(Math.PI * t) * 2.4f + 0.6f);
                            arc[i] = Project(DecalPoint(sk, az, el, aq, cq, out f));
                            aOk[i] = f > 0.06f;
                        }
                        using (Pen ep = new Pen(st == "sheep" || st == "panda" ? Color.FromArgb(alpha, 255, 224, 128) : eyeCol, 1.85f))
                        { ep.StartCap = LineCap.Round; ep.EndCap = LineCap.Round; StrokeRuns(g, ep, arc, aOk, false); }
                    }
                    else
                    {
                        if (st == "owl" || st == "sheep" || st == "panda" || st == "eagle" || st == "garuda" || st == "pigeon")
                        {
                            Color ring = st == "owl" || st == "eagle" ? pal.Accent
                                : st == "garuda" ? pal.Light
                                : st == "pigeon" ? Color.FromArgb(0xF0, 0x9C, 0x3C)
                                : Color.FromArgb(245, 232, 164);
                            FillDecalEllipse(g, sk, az, el, eyeR + 1.5f, eyeR + 1.5f, ring, 18);
                        }
                        // half-shut lids squash the eye instead of snapping it to a line
                        FillDecalEllipse(g, sk, az, el, eyeR, eyeR * Lerp(0.40f, 1f, Smooth(open, 0.3f, 0.9f)), pal.Eye, 18);
                        if (open > 0.55f)
                        {
                            P2 gl = Project(DecalPoint(sk, az, el, -eyeR * 0.28f, eyeR * 0.28f, out f0));
                            if (f0 > 0.08f)
                            {
                                using (SolidBrush wb = new SolidBrush(Color.FromArgb(248, 255, 255, 255)))
                                    g.FillEllipse(wb, gl.X - 1.5f, gl.Y - 1.5f, 3.0f, 3.0f);
                                DrawEyeSparkle(g, sk, az, el, eyeR);
                            }
                        }
                    }
                }
            }

            // True 3D protruding avian beaks visible cleanly in front, 3/4, and side views
            if (pal.IsAvian)
            {
                float beakFace = sk.Az.Z * CE + sk.Az.Y * SE;
                if (beakFace > -0.35f)
                {
                    DrawLowerBeak(g, p, sk, pal, st == "pigeon" ? pal.Dark : pal.Accent, st == "duck" ? 7.2f : 5.0f,
                        st == "duck" || st == "eagle" || st == "garuda" ? 29f : 26.5f, st == "eagle" || st == "garuda" ? -7f : -4.8f);
                    if (st == "eagle" || st == "garuda")
                    {
                        P2 bTop = Project(SkullPtW(sk, 0f, -1.0f, 20.0f));
                        P2 bL = Project(SkullPtW(sk, -5.5f, -4.0f, 19.0f));
                        P2 bR = Project(SkullPtW(sk, 5.5f, -4.0f, 19.0f));
                        P2 bTip = Project(SkullPtW(sk, 0f, -9.0f, 29.0f));
                        using (SolidBrush bb = new SolidBrush(pal.Accent))
                            g.FillPolygon(bb, new PointF[] { bL, bTop, bR, bTip });
                    }
                    else if (st == "duck")
                    {
                        P2 bL = Project(SkullPtW(sk, -7.2f, -3.5f, 18.5f));
                        P2 bR = Project(SkullPtW(sk, 7.2f, -3.5f, 18.5f));
                        P2 bTip = Project(SkullPtW(sk, 0f, -5.0f, 29.0f));
                        P2 bTop = Project(SkullPtW(sk, 0f, -0.5f, 21.0f));
                        using (SolidBrush bb = new SolidBrush(pal.Accent))
                            g.FillPolygon(bb, new PointF[] { bL, bTop, bR, bTip });
                    }
                    else if (st == "pigeon")
                    {
                        P2 bL = Project(SkullPtW(sk, -4.0f, -3.2f, 19.5f));
                        P2 bR = Project(SkullPtW(sk, 4.0f, -3.2f, 19.5f));
                        P2 bTip = Project(SkullPtW(sk, 0f, -4.5f, 27.0f));
                        using (SolidBrush bb = new SolidBrush(pal.Dark))
                            g.FillPolygon(bb, new PointF[] { bL, bR, bTip });
                        P2 cere = Project(SkullPtW(sk, 0f, -1.5f, 22.0f));
                        using (SolidBrush wb = new SolidBrush(Color.White))
                            g.FillEllipse(wb, cere.X - 2.4f, cere.Y - 1.6f, 4.8f, 3.2f);
                    }
                    else
                    {
                        P2 bL = Project(SkullPtW(sk, -4.6f, -3.0f, 19.0f));
                        P2 bR = Project(SkullPtW(sk, 4.6f, -3.0f, 19.0f));
                        P2 bTip = Project(SkullPtW(sk, 0f, -4.8f, 26.0f));
                        using (SolidBrush bb = new SolidBrush(pal.Accent))
                            g.FillPolygon(bb, new PointF[] { bL, bR, bTip });
                        if (st == "chicken")
                        {
                            P2 wt = Project(SkullPtW(sk, 0f, -7.8f, 20.5f));
                            using (SolidBrush wtb = new SolidBrush(pal.Pink))
                                g.FillEllipse(wtb, wt.X - 2.4f, wt.Y - 2.8f, 4.8f, 5.6f);
                        }
                    }
                }
            }
            else if (st == "pig" || st == "cow")
            {
                FillDecalEllipse(g, sk, 0.22f, -0.28f, 1.3f, 1.6f, pal.Accent, 10);
                FillDecalEllipse(g, sk, -0.22f, -0.28f, 1.3f, 1.6f, pal.Accent, 10);
            }
            else if (st == "koala")
            {
                FillDecalEllipse(g, sk, 0f, -0.18f, 4.2f, 5.4f, pal.Accent, 18);
            }
            else if (st == "frog" || st == "turtle" || st == "axolotl")
            {
                if (p.MouthOpen > 0.08f) return;
                PointF[] sm = new PointF[9];
                bool[] sOk = new bool[9];
                float f;
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f, aq = (t - 0.5f) * (st == "frog" ? 11.5f : 7.0f);
                    float cq = -(float)Math.Sin(Math.PI * t) * 2.2f + 1.0f;
                    sm[i] = Project(DecalPoint(sk, 0f, -0.30f, aq, cq, out f));
                    sOk[i] = f > 0.06f;
                }
                using (Pen mp = new Pen(pal.Dark, 1.4f))
                { mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round; StrokeRuns(g, mp, sm, sOk, false); }
            }
            else if (st != "elephant")
            {
                Color nc = st == "mouse" || st == "hedgehog" ? pal.Pink : Color.FromArgb(0x23, 0x1B, 0x1B);
                FillDecalEllipse(g, sk, 0f, -0.18f, 2.8f, 2.0f, nc, 14);
            }
        }

        // Crisp circular avatar portrait renderer for all 27 zoo animals in SettingsForm & Windows tray.
        private static void DrawZooAppIcon(Graphics g, float s, Palette pal)
        {
            if (pal.IsSwimmer || pal.IsJelly)
            {
                DrawAquaticAppIcon(g, s, pal);
                return;
            }
            string st = pal.Style;
            Color dark = pal.Dark, baseC = pal.Base, light = pal.Light, belly = pal.Belly, pink = pal.Pink, acc = pal.Accent;
            using (SolidBrush bb = new SolidBrush(baseC))
            using (SolidBrush db = new SolidBrush(dark))
            using (SolidBrush lb = new SolidBrush(light))
            using (SolidBrush blb = new SolidBrush(belly))
            using (SolidBrush pb = new SolidBrush(pink))
            using (SolidBrush ab = new SolidBrush(acc.IsEmpty ? dark : acc))
            using (SolidBrush eb = new SolidBrush(pal.Eye))
            using (SolidBrush wb = new SolidBrush(Color.White))
            {
                // Lion mane
                if (st == "lion")
                {
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i / 10f * 6.2831853f;
                        float cx = (16f + (float)Math.Cos(a) * 9.5f) * s, cy = (16.5f + (float)Math.Sin(a) * 9.0f) * s;
                        g.FillEllipse(ab, cx - 4.2f * s, cy - 4.2f * s, 8.4f * s, 8.4f * s);
                    }
                }
                // Elephant fan ears
                if (st == "elephant")
                {
                    g.FillEllipse(bb, 1.5f * s, 9.0f * s, 10.5f * s, 13.0f * s);
                    g.FillEllipse(bb, 20.0f * s, 9.0f * s, 10.5f * s, 13.0f * s);
                    g.FillEllipse(pb, 3.6f * s, 11.4f * s, 6.2f * s, 8.2f * s);
                    g.FillEllipse(pb, 22.2f * s, 11.4f * s, 6.2f * s, 8.2f * s);
                }
                // Axolotl feathery gills
                else if (st == "axolotl")
                {
                    using (Pen gp = new Pen(acc, 2.2f * s))
                    {
                        gp.StartCap = LineCap.Round; gp.EndCap = LineCap.Round;
                        g.DrawLine(gp, 7f * s, 14f * s, 2.8f * s, 10f * s); g.DrawLine(gp, 7f * s, 17f * s, 2.2f * s, 17f * s); g.DrawLine(gp, 7f * s, 20f * s, 3.4f * s, 23f * s);
                        g.DrawLine(gp, 25f * s, 14f * s, 29.2f * s, 10f * s); g.DrawLine(gp, 25f * s, 17f * s, 29.8f * s, 17f * s); g.DrawLine(gp, 25f * s, 20f * s, 28.6f * s, 23f * s);
                    }
                }
                // Deer antlers / Cow horns / Giraffe ossicones / Chicken comb / Hedgehog quills
                else if (st == "deer")
                {
                    using (Pen ap = new Pen(acc, 1.8f * s))
                    {
                        ap.StartCap = LineCap.Round; ap.EndCap = LineCap.Round;
                        g.DrawLine(ap, 11f * s, 10f * s, 8f * s, 3.2f * s); g.DrawLine(ap, 9.5f * s, 6.5f * s, 6f * s, 5.2f * s);
                        g.DrawLine(ap, 21f * s, 10f * s, 24f * s, 3.2f * s); g.DrawLine(ap, 22.5f * s, 6.5f * s, 26f * s, 5.2f * s);
                    }
                }
                else if (st == "cow")
                {
                    using (Pen hp = new Pen(acc, 2.4f * s))
                    { hp.StartCap = LineCap.Round; hp.EndCap = LineCap.Round; g.DrawLine(hp, 9f * s, 10f * s, 6f * s, 5f * s); g.DrawLine(hp, 23f * s, 10f * s, 26f * s, 5f * s); }
                }
                else if (st == "giraffe")
                {
                    using (Pen op = new Pen(dark, 1.8f * s))
                    { op.StartCap = LineCap.Round; op.EndCap = LineCap.Round; g.DrawLine(op, 12f * s, 10f * s, 11f * s, 4.5f * s); g.DrawLine(op, 20f * s, 10f * s, 21f * s, 4.5f * s); }
                    g.FillEllipse(db, 9.4f * s, 2.8f * s, 3.4f * s, 3.4f * s);
                    g.FillEllipse(db, 19.2f * s, 2.8f * s, 3.4f * s, 3.4f * s);
                }
                else if (st == "hedgehog")
                {
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i / 12f * 6.2831853f;
                        g.FillEllipse(db, (16f + (float)Math.Cos(a) * 10.2f - 2.6f) * s, (16.2f + (float)Math.Sin(a) * 9.6f - 2.6f) * s, 5.2f * s, 5.2f * s);
                    }
                }
                else if (st == "chicken")
                {
                    g.FillEllipse(pb, 11.2f * s, 4.0f * s, 4.2f * s, 5.5f * s);
                    g.FillEllipse(pb, 14.0f * s, 2.8f * s, 4.4f * s, 6.2f * s);
                    g.FillEllipse(pb, 17.0f * s, 4.4f * s, 4.0f * s, 5.0f * s);
                }
                else if (st == "owl")
                {
                    g.FillPolygon(db, new PointF[] { new PointF(7f * s, 11f * s), new PointF(8f * s, 4.2f * s), new PointF(13f * s, 9f * s) });
                    g.FillPolygon(db, new PointF[] { new PointF(25f * s, 11f * s), new PointF(24f * s, 4.2f * s), new PointF(19f * s, 9f * s) });
                }
                else if (st == "garuda")
                {
                    using (Pen cp = new Pen(dark, 3.0f * s))
                    {
                        cp.StartCap = LineCap.Round; cp.EndCap = LineCap.Round;
                        g.DrawLine(cp, 12f * s, 10f * s, 7.5f * s, 3.2f * s);
                        g.DrawLine(cp, 20f * s, 10f * s, 24.5f * s, 3.2f * s);
                    }
                    using (Pen gp = new Pen(light, 3.4f * s))
                    {
                        gp.StartCap = LineCap.Round; gp.EndCap = LineCap.Round;
                        g.DrawLine(gp, 16f * s, 9.5f * s, 16f * s, 2.0f * s);
                    }
                    g.FillEllipse(pb, 13.6f * s, 6.2f * s, 4.8f * s, 3.8f * s);
                }

                // Ears
                if (!pal.IsAvian && !pal.IsFrog && st != "turtle" && st != "axolotl" && st != "elephant")
                {
                    bool pointed = st == "fox" || st == "tiger" || st == "zebra" || st == "squirrel" || st == "pig";
                    Brush earB = (st == "panda" || st == "redpanda" || st == "sheep") ? db : bb;
                    if (pointed)
                    {
                        g.FillPolygon(earB, new PointF[] { new PointF(6.5f * s, 15f * s), new PointF(6f * s, 4.8f * s), new PointF(14f * s, 10.5f * s) });
                        g.FillPolygon(earB, new PointF[] { new PointF(25.5f * s, 15f * s), new PointF(26f * s, 4.8f * s), new PointF(18f * s, 10.5f * s) });
                    }
                    else if (st == "koala" || st == "mouse")
                    {
                        g.FillEllipse(earB, 2.4f * s, 5.0f * s, 9.8f * s, 9.8f * s);
                        g.FillEllipse(earB, 19.8f * s, 5.0f * s, 9.8f * s, 9.8f * s);
                        using (SolidBrush kb = new SolidBrush(st == "koala" ? Color.FromArgb(0xC8, 0xCE, 0xD8) : pink))
                        {
                            float er = st == "koala" ? 4.8f * s : 5.4f * s;
                            g.FillEllipse(kb, 7.3f * s - er * 0.5f, 9.9f * s - er * 0.5f, er, er);
                            g.FillEllipse(kb, 24.7f * s - er * 0.5f, 9.9f * s - er * 0.5f, er, er);
                        }
                    }
                    else
                    {
                        g.FillEllipse(earB, 4.6f * s, 5.8f * s, 7.4f * s, 7.2f * s);
                        g.FillEllipse(earB, 20.0f * s, 5.8f * s, 7.4f * s, 7.2f * s);
                        if (st == "bear" || st == "monkey")
                        {
                            g.FillEllipse(st == "bear" ? lb : ab, 6.4f * s, 7.6f * s, 3.8f * s, 3.8f * s);
                            g.FillEllipse(st == "bear" ? lb : ab, 21.8f * s, 7.6f * s, 3.8f * s, 3.8f * s);
                        }
                    }
                }

                // Main head ellipse
                Brush headB = st == "sheep" ? db : (st == "eagle" ? lb : bb);
                g.FillEllipse(headB, 5.8f * s, 8.8f * s, 20.4f * s, 18.2f * s);
                if ((pal.PaleContour || st == "eagle") && st != "sheep")
                {
                    Color cc = st == "eagle" ? Color.FromArgb(0xC8, 0xC2, 0xB8) : pal.Contour;
                    if (!cc.IsEmpty)
                        using (Pen cp = new Pen(cc, Math.Max(0.75f, 0.9f * s)))
                            g.DrawEllipse(cp, 5.8f * s, 8.8f * s, 20.4f * s, 18.2f * s);
                }
                if (st == "pigeon")
                {
                    g.FillEllipse(ab, 8.6f * s, 22.8f * s, 14.8f * s, 5.2f * s);
                }

                // Capybara tangerine on crown
                if (st == "capybara")
                {
                    g.FillEllipse(ab, 12.6f * s, 4.2f * s, 6.8f * s, 5.8f * s);
                    using (SolidBrush lf = new SolidBrush(Color.FromArgb(0x52, 0x9C, 0x3E)))
                        g.FillEllipse(lf, 16.4f * s, 3.2f * s, 4.2f * s, 2.6f * s);
                }
                else if (st == "sheep")
                {
                    g.FillEllipse(lb, 7.8f * s, 6.2f * s, 7.4f * s, 6.8f * s);
                    g.FillEllipse(lb, 12.4f * s, 5.0f * s, 7.6f * s, 7.2f * s);
                    g.FillEllipse(lb, 17.0f * s, 6.4f * s, 7.2f * s, 6.6f * s);
                }

                // Face masks
                if (st == "panda")
                {
                    g.FillEllipse(db, 8.2f * s, 13.4f * s, 6.0f * s, 5.6f * s);
                    g.FillEllipse(db, 17.8f * s, 13.4f * s, 6.0f * s, 5.6f * s);
                }
                else if (st == "raccoon")
                {
                    g.FillEllipse(lb, 9.8f * s, 18.2f * s, 12.4f * s, 7.2f * s);
                    g.FillEllipse(db, 6.8f * s, 13.4f * s, 8.6f * s, 5.2f * s);
                    g.FillEllipse(db, 16.6f * s, 13.4f * s, 8.6f * s, 5.2f * s);
                }
                else if (st == "monkey")
                {
                    g.FillEllipse(ab, 8.2f * s, 13.2f * s, 7.8f * s, 7.8f * s);
                    g.FillEllipse(ab, 16.0f * s, 13.2f * s, 7.8f * s, 7.8f * s);
                    g.FillEllipse(ab, 9.2f * s, 17.0f * s, 13.6f * s, 8.6f * s);
                }
                else if (st == "fox" || st == "tiger" || st == "redpanda")
                {
                    g.FillEllipse(lb, 6.2f * s, 17.8f * s, 11.2f * s, 8.4f * s);
                    g.FillEllipse(lb, 14.6f * s, 17.8f * s, 11.2f * s, 8.4f * s);
                    if (st == "tiger")
                    {
                        using (Pen sp = new Pen(dark, 1.3f * s))
                        { sp.StartCap = LineCap.Round; sp.EndCap = LineCap.Round; g.DrawLine(sp, 16f * s, 10f * s, 16f * s, 13.5f * s); g.DrawLine(sp, 13f * s, 10.8f * s, 13.6f * s, 13.8f * s); g.DrawLine(sp, 19f * s, 10.8f * s, 18.4f * s, 13.8f * s); }
                    }
                }
                else if (st == "penguin" || st == "owl")
                {
                    g.FillEllipse(lb, 7.8f * s, 12.2f * s, 8.8f * s, 10.8f * s);
                    g.FillEllipse(lb, 15.4f * s, 12.2f * s, 8.8f * s, 10.8f * s);
                }
                else if (st == "zebra")
                {
                    using (Pen sp = new Pen(dark, 1.4f * s))
                    { sp.StartCap = LineCap.Round; sp.EndCap = LineCap.Round; g.DrawLine(sp, 16f * s, 9.4f * s, 16f * s, 13.2f * s); g.DrawLine(sp, 12.5f * s, 10.2f * s, 13.2f * s, 13.4f * s); g.DrawLine(sp, 19.5f * s, 10.2f * s, 18.8f * s, 13.4f * s); }
                    g.FillEllipse(db, 11.2f * s, 19.2f * s, 9.6f * s, 6.2f * s);
                }
                else if (st == "cow")
                {
                    g.FillEllipse(db, 6.8f * s, 10.2f * s, 6.8f * s, 5.8f * s);
                    g.FillEllipse(pb, 9.6f * s, 18.6f * s, 12.8f * s, 7.2f * s);
                }
                else if (st == "pig")
                {
                    using (Pen pr = new Pen(dark, Math.Max(0.8f, 1.0f * s)))
                    {
                        g.FillEllipse(pb, 11.0f * s, 18.0f * s, 10.0f * s, 6.8f * s);
                        g.DrawEllipse(pr, 11.0f * s, 18.0f * s, 10.0f * s, 6.8f * s);
                    }
                }
                else if (st == "capybara")
                {
                    g.FillEllipse(db, 11.0f * s, 18.6f * s, 10.0f * s, 6.8f * s);
                }
                else if (st == "bear" || st == "koala" || st == "lion" || st == "deer" || st == "giraffe" || st == "squirrel" || st == "mouse" || st == "hedgehog")
                {
                    g.FillEllipse(st == "bear" || st == "koala" ? lb : blb, 10.6f * s, 18.0f * s, 10.8f * s, 7.6f * s);
                }

                // Frog crown eyes
                if (st == "frog")
                {
                    g.FillEllipse(bb, 6.5f * s, 6.0f * s, 8.2f * s, 8.2f * s);
                    g.FillEllipse(bb, 17.3f * s, 6.0f * s, 8.2f * s, 8.2f * s);
                    g.FillEllipse(eb, 8.6f * s, 8.0f * s, 4.0f * s, 4.2f * s);
                    g.FillEllipse(eb, 19.4f * s, 8.0f * s, 4.0f * s, 4.2f * s);
                    g.FillEllipse(wb, 9.5f * s, 8.6f * s, 1.4f * s, 1.4f * s);
                    g.FillEllipse(wb, 20.3f * s, 8.6f * s, 1.4f * s, 1.4f * s);
                    using (Pen sm = new Pen(dark, 1.2f * s))
                    { sm.StartCap = LineCap.Round; sm.EndCap = LineCap.Round; g.DrawArc(sm, 10.6f * s, 17.5f * s, 10.8f * s, 5.2f * s, 15f, 150f); }
                    return;
                }

                // Eyes
                if (st == "owl" || st == "sheep" || st == "panda" || st == "eagle" || st == "garuda" || st == "pigeon")
                {
                    Color rc = st == "owl" || st == "eagle" ? acc
                        : st == "garuda" ? light
                        : st == "pigeon" ? Color.FromArgb(0xF0, 0x9C, 0x3C)
                        : Color.FromArgb(245, 232, 164);
                    using (Pen rp = new Pen(rc, 1.3f * s))
                    {
                        g.DrawEllipse(rp, 9.0f * s, 13.8f * s, 4.6f * s, 4.6f * s);
                        g.DrawEllipse(rp, 18.4f * s, 13.8f * s, 4.6f * s, 4.6f * s);
                    }
                }
                g.FillEllipse(eb, 9.4f * s, 14.2f * s, 3.8f * s, 4.0f * s);
                g.FillEllipse(eb, 18.8f * s, 14.2f * s, 3.8f * s, 4.0f * s);
                g.FillEllipse(wb, 10.3f * s, 14.8f * s, 1.2f * s, 1.2f * s);
                g.FillEllipse(wb, 19.7f * s, 14.8f * s, 1.2f * s, 1.2f * s);

                // Nose / beak / trunk
                if (st == "elephant")
                {
                    using (Pen tp = new Pen(baseC, 4.2f * s))
                    { tp.StartCap = LineCap.Round; tp.EndCap = LineCap.Round; g.DrawLine(tp, 16f * s, 19f * s, 16f * s, 26.8f * s); }
                }
                else if (pal.IsAvian)
                {
                    if (st == "eagle" || st == "garuda")
                    {
                        g.FillPolygon(ab, new PointF[] {
                            new PointF(12.8f * s, 18.8f * s),
                            new PointF(16.0f * s, 17.5f * s),
                            new PointF(19.2f * s, 18.8f * s),
                            new PointF(16.0f * s, 24.4f * s)
                        });
                    }
                    else if (st == "pigeon")
                    {
                        g.FillPolygon(db, new PointF[] {
                            new PointF(13.8f * s, 19.2f * s),
                            new PointF(18.2f * s, 19.2f * s),
                            new PointF(16.0f * s, 23.2f * s)
                        });
                        g.FillEllipse(wb, 14.3f * s, 18.0f * s, 3.4f * s, 2.0f * s);
                    }
                    else
                    {
                        float bw = st == "duck" ? 7.4f * s : 4.8f * s;
                        g.FillEllipse(ab, 16f * s - bw * 0.5f, 18.6f * s, bw, 3.8f * s);
                    }
                }
                else if (st == "koala")
                {
                    g.FillEllipse(ab, 13.6f * s, 17.6f * s, 4.8f * s, 6.2f * s);
                }
                else if (st == "pig" || st == "cow")
                {
                    g.FillEllipse(ab, 13.4f * s, 20.6f * s, 1.8f * s, 2.2f * s);
                    g.FillEllipse(ab, 16.8f * s, 20.6f * s, 1.8f * s, 2.2f * s);
                }
                else if (st == "turtle" || st == "axolotl")
                {
                    using (Pen sm = new Pen(dark, 1.1f * s))
                    { sm.StartCap = LineCap.Round; sm.EndCap = LineCap.Round; g.DrawArc(sm, 12.2f * s, 19.0f * s, 7.6f * s, 4.2f * s, 15f, 150f); }
                }
                else
                {
                    Brush nb = (st == "mouse" || st == "hedgehog") ? pb : eb;
                    g.FillEllipse(nb, 14.3f * s, 19.0f * s, 3.4f * s, 2.4f * s);
                }
            }
        }
    }
}
