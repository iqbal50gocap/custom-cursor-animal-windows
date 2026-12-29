using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CatCursorFree
{
    // Procedural 3D aquatic silhouettes, fins, tentacles, scales, whale water spout, face decals,
    // and circular avatar badges for arowana, shark, whale, and jellyfish.
    internal static partial class Renderer
    {
        private static void SolveAquaticExtras(Sk sk, Pose P, Palette pal, Frame F, V3 pel, V3 che, V3 head2, V3 back, V3 lat,
            V3 sd, float up, V3 headC, V3 HXw, V3 HYw, V3 HZw)
        {
            string st = pal.Style;
            if (pal.IsSwimmer)
            {
                // Pectoral fins anchored at chest flanks extending to FL/FR targets
                float finLat = sk.CheR * 0.72f;
                float finYOff = st == "whale" ? -3.0f : -2.0f;
                V3 flB = F.Pt(Add(Add(che, lat, finLat), back, finYOff));
                V3 frB = F.Pt(Add(Add(che, lat, -finLat), back, finYOff));
                V3 flT = F.Pt(new V3(P.FLx, P.FLy, P.FLz));
                V3 frT = F.Pt(new V3(P.FRx, P.FRy, P.FRz));
                sk.FinL3 = flT; sk.FinR3 = frT;
                sk.FinLBase = Project(flB); sk.FinLTip = Project(flT);
                sk.FinRBase = Project(frB); sk.FinRTip = Project(frT);

                // 8-segment true 3D tail chain
                const int tn = 8;
                float tailLen = st == "arowana" ? 34f : st == "shark" ? 32f : 30f;
                float amp = Math.Max(0.18f, P.TailWave) * (st == "whale" ? 6.2f : 7.0f);
                V3[] wpts = new V3[tn + 1];
                P2[] ppts = new P2[tn + 1];
                V3 tailStart = Add(sk.Pel3, sk.Fwd3, -4.5f);
                wpts[0] = tailStart;
                ppts[0] = Project(tailStart);

                V3 backDir = Mul(sk.Fwd3, -1f);
                bool verticalWave = (st == "whale");
                for (int i = 1; i <= tn; i++)
                {
                    float u = i / (float)tn;
                    float wave = (float)Math.Sin(P.TailPhase - u * (verticalWave ? 2.8f : 3.2f)) * amp * (u * (0.45f + 0.55f * u));
                    V3 pos = Add(tailStart, backDir, u * tailLen);
                    if (verticalWave)
                    {
                        pos = Add(pos, sk.SpineBack, wave);
                        if (pos.Y < 4.5f) pos.Y = 4.5f;
                    }
                    else
                    {
                        pos = Add(pos, sk.SpineLat, wave);
                    }
                    wpts[i] = pos;
                    ppts[i] = Project(pos);
                }
                sk.Tail3Chain = wpts;
                sk.Tail = ppts;
                sk.Tail3 = wpts[0];
                return;
            }

            if (pal.IsJelly)
            {
                // 6 trailing 3D 7-segment tentacles arranged around the underside rim of the bell
                const int tCount = 6;
                const int segs = 7;
                sk.Tentacles = new P2[tCount][];
                sk.TentacleDepth = new float[tCount];
                float wave = Math.Max(0.18f, P.TailWave);
                float bellR = 11.8f / (float)Math.Sqrt(Math.Max(0.5f, sk.Squash));
                float segDrop = 3.8f;

                for (int k = 0; k < tCount; k++)
                {
                    float ang = (k / (float)tCount) * 6.2831853f + 0.35f;
                    float lx = (float)Math.Cos(ang) * bellR;
                    float lz = (float)Math.Sin(ang) * bellR;
                    V3 anchor = SkullPtW(sk, lx, -8.5f, lz);
                    P2[] chain = new P2[segs];
                    float depthSum = 0f;
                    float tentLenMult = (k % 2 == 0) ? 1.12f : 0.90f;

                    for (int s = 0; s < segs; s++)
                    {
                        float u = s / (float)(segs - 1);
                        float sway = (float)Math.Sin(P.TailPhase + k * 1.05f - u * 3.6f) * (2.2f + 4.8f * wave) * u;
                        float trail = (5.0f * wave) * u * u * (1f - sk.Swim);
                        V3 pos = new V3(anchor.X, anchor.Y - s * segDrop * tentLenMult, anchor.Z);
                        pos = Add(pos, sk.SpineLat, sway * 0.78f);
                        pos = Add(pos, sk.Fwd3, -trail + sway * 0.25f * (float)Math.Sin(ang));
                        if (pos.Y < 2.5f) pos.Y = 2.5f;
                        P2 pp = Project(pos);
                        chain[s] = pp;
                        depthSum += pp.D;
                    }
                    sk.Tentacles[k] = chain;
                    sk.TentacleDepth[k] = depthSum / segs;
                }
                sk.Tail = new P2[0];
            }
        }

        // ---------------------------------------------------------------- Swimmer drawing

        private static float SwimmerTailWidth(string st, float u)
        {
            if (st == "arowana") return Lerp(15.5f, 4.6f, (float)Math.Pow(u, 0.85));
            if (st == "shark") return Lerp(17.5f, 4.4f, (float)Math.Pow(u, 0.82));
            return Lerp(23.5f, 6.2f, (float)Math.Pow(u, 0.85)); // whale
        }

        private static void DrawPectoralFin(Graphics g, P2 b, P2 tip, float e, Color col, Color trimCol, string st, bool isRim)
        {
            float dx = tip.X - b.X, dy = tip.Y - b.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1f) len = 1f;
            float ux = dx / len, uy = dy / len;
            float nx = -uy, ny = ux;

            float wBase = st == "shark" ? 7.2f : st == "whale" ? 6.6f : 4.2f;
            float wMid = st == "shark" ? 6.2f : st == "whale" ? 7.2f : 5.4f;
            float ext = (st == "arowana" ? len * 1.15f : st == "shark" ? len * 1.08f : len * 0.92f) + e;

            if (st == "arowana")
            {
                // Graceful long swept dragon-fish pectoral ribbon
                PointF[] pts = new PointF[]
                {
                    new PointF(b.X + nx * (wBase + e), b.Y + ny * (wBase + e)),
                    new PointF(b.X + ux * (ext * 0.55f) + nx * (wMid + e), b.Y + uy * (ext * 0.55f) + ny * (wMid + e)),
                    new PointF(b.X + ux * ext + nx * 1.5f, b.Y + uy * ext + ny * 1.5f),
                    new PointF(b.X + ux * (ext * 0.72f) - nx * (wMid * 0.65f + e), b.Y + uy * (ext * 0.72f) - ny * (wMid * 0.65f + e)),
                    new PointF(b.X - nx * (wBase * 0.7f + e), b.Y - ny * (wBase * 0.7f + e))
                };
                using (SolidBrush br = new SolidBrush(isRim ? col : trimCol))
                    g.FillPolygon(br, pts);
                if (!isRim)
                {
                    using (Pen rp = new Pen(Color.FromArgb(145, 255, 224, 128), 1.1f))
                    {
                        rp.StartCap = LineCap.Round; rp.EndCap = LineCap.Round;
                        g.DrawLine(rp, b.X, b.Y, b.X + ux * (ext * 0.88f), b.Y + uy * (ext * 0.88f));
                    }
                }
                return;
            }

            if (st == "shark")
            {
                // Swept fighter-jet shark pectoral fin
                PointF[] pts = new PointF[]
                {
                    new PointF(b.X + nx * (wBase + e), b.Y + ny * (wBase + e)),
                    new PointF(b.X + ux * (ext * 0.52f) + nx * (wMid + e), b.Y + uy * (ext * 0.52f) + ny * (wMid + e)),
                    new PointF(b.X + ux * ext - nx * 1.5f, b.Y + uy * ext - ny * 1.5f),
                    new PointF(b.X + ux * (ext * 0.35f) - nx * (wBase * 0.85f + e), b.Y + uy * (ext * 0.35f) - ny * (wBase * 0.85f + e)),
                    new PointF(b.X - nx * (wBase + e), b.Y - ny * (wBase + e))
                };
                using (SolidBrush br = new SolidBrush(col))
                    g.FillPolygon(br, pts);
                if (!isRim)
                {
                    using (Pen ep = new Pen(trimCol, 1.3f))
                    {
                        ep.StartCap = LineCap.Round; ep.EndCap = LineCap.Round;
                        g.DrawLine(ep, pts[2], pts[3]);
                    }
                }
                return;
            }

            // Whale rounded curved flipper
            float cx = (b.X + tip.X) * 0.5f, cy = (b.Y + tip.Y) * 0.5f;
            float rx = Math.Max(6.5f, ext * 0.62f) + e, ry = wMid + e;
            float ang = (float)(Math.Atan2(uy, ux) * 180.0 / Math.PI);
            GraphicsState gst = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(ang);
            using (SolidBrush br = new SolidBrush(col))
                g.FillEllipse(br, -rx, -ry, rx * 2f, ry * 2f);
            g.Restore(gst);
        }

        private static void DrawSwimmerCaudalFin(Graphics g, Sk sk, Palette pal, float e, Color color, bool isRim)
        {
            if (sk.Tail3Chain == null || sk.Tail3Chain.Length < 2) return;
            string st = pal.Style;
            int last = sk.Tail3Chain.Length - 1;
            V3 tip3 = sk.Tail3Chain[last];
            V3 prev3 = sk.Tail3Chain[last - 1];
            V3 tan = Nrm(Sub(tip3, prev3), Mul(sk.Fwd3, -1f));
            P2 root = Project(tip3);

            if (st == "whale")
            {
                // Broad horizontal twin-lobe tail flukes expanding along +/- SpineLat (pumping UP & DOWN!)
                V3 lat = sk.SpineLat;
                P2 lOuter = Project(Add(Add(tip3, lat, 22.0f + e), tan, 11.0f + e));
                P2 lTrail = Project(Add(Add(tip3, lat, 13.5f + e), tan, 16.0f + e));
                P2 notch = Project(Add(tip3, tan, 6.8f + e * 0.4f));
                P2 rTrail = Project(Add(Add(tip3, lat, -13.5f - e), tan, 16.0f + e));
                P2 rOuter = Project(Add(Add(tip3, lat, -22.0f - e), tan, 11.0f + e));
                P2 lBase = Project(Add(tip3, lat, 4.4f + e * 0.4f));
                P2 rBase = Project(Add(tip3, lat, -4.4f - e * 0.4f));
                PointF[] flukes = new PointF[] { lBase, lOuter, lTrail, notch, rTrail, rOuter, rBase };
                using (SolidBrush br = new SolidBrush(isRim ? color : pal.Base))
                    g.FillPolygon(br, flukes);
                if (!isRim)
                {
                    using (Pen fp = new Pen(pal.Dark, 1.3f))
                    {
                        fp.StartCap = LineCap.Round; fp.EndCap = LineCap.Round;
                        g.DrawLine(fp, lOuter, notch);
                        g.DrawLine(fp, notch, rOuter);
                    }
                }
                return;
            }

            if (st == "shark")
            {
                // Asymmetric crescent forked shark tail fin (longer swept upper lobe, shorter lower lobe)
                V3 up = sk.SpineBack;
                P2 uBase = Project(Add(tip3, up, 3.5f + e * 0.5f));
                P2 dBase = Project(Add(tip3, up, -3.2f - e * 0.5f));
                P2 uTip = Project(Add(Add(tip3, up, 20.5f + e), tan, 14.0f + e));
                P2 uMid = Project(Add(Add(tip3, up, 10.5f), tan, 10.5f));
                P2 notch = Project(Add(tip3, tan, 5.5f));
                P2 lTip = Project(Add(Add(tip3, up, -12.5f - e), tan, 9.5f + e));
                PointF[] pts = new PointF[] { uBase, uMid, uTip, notch, lTip, dBase };
                using (SolidBrush br = new SolidBrush(isRim ? color : pal.Base))
                    g.FillPolygon(br, pts);
                if (!isRim)
                {
                    using (Pen ep = new Pen(pal.Dark, 1.4f))
                    {
                        ep.StartCap = LineCap.Round; ep.EndCap = LineCap.Round;
                        g.DrawLine(ep, uTip, notch);
                        g.DrawLine(ep, notch, lTip);
                    }
                }
                return;
            }

            // Arowana rounded ruby-gold fan tail with molten-gold fin rays
            V3 aUp = sk.SpineBack;
            const int seg = 9;
            PointF[] fan = new PointF[seg + 2];
            fan[0] = Project(Add(tip3, aUp, 4.5f + e));
            for (int i = 0; i < seg; i++)
            {
                float a = Lerp(1.12f, -1.12f, i / (float)(seg - 1));
                float r = 16.5f + 2.5f * (float)Math.Cos(a * 0.8f) + e;
                V3 pt = Add(Add(tip3, tan, (float)Math.Cos(a) * r), aUp, (float)Math.Sin(a) * r * 0.85f);
                fan[i + 1] = Project(pt);
            }
            fan[seg + 1] = Project(Add(tip3, aUp, -4.5f - e));
            using (SolidBrush br = new SolidBrush(isRim ? color : pal.Accent))
                g.FillPolygon(br, fan);
            if (!isRim)
            {
                using (Pen rp = new Pen(Color.FromArgb(200, pal.Light.R, pal.Light.G, pal.Light.B), 1.3f))
                {
                    rp.StartCap = LineCap.Round; rp.EndCap = LineCap.Round;
                    for (int i = 2; i <= seg - 1; i += 2)
                        g.DrawLine(rp, root, fan[i]);
                }
            }
        }

        private static void DrawSwimmerDorsalAndAnal(Graphics g, Sk sk, Palette pal, float e, Color color, bool isRim)
        {
            string st = pal.Style;
            if (st == "shark")
            {
                // Iconic tall swept-back triangular dorsal fin
                V3 bFront = LerpV(sk.Mid3, sk.Che3, 0.58f);
                V3 bRear = LerpV(sk.Pel3, sk.Mid3, 0.48f);
                V3 bTop = Add(Add(LerpV(bRear, bFront, 0.10f), sk.SpineBack, 25.5f + e), sk.Fwd3, -4.5f);
                PointF[] fin = new PointF[]
                {
                    Project(Add(bFront, sk.SpineBack, 9.0f)),
                    Project(bTop),
                    Project(Add(bRear, sk.SpineBack, 8.5f))
                };
                using (SolidBrush br = new SolidBrush(isRim ? color : pal.Base))
                    g.FillPolygon(br, fin);
                if (!isRim)
                {
                    using (Pen ep = new Pen(pal.Dark, 1.5f))
                    {
                        ep.StartCap = LineCap.Round; ep.EndCap = LineCap.Round;
                        g.DrawLine(ep, fin[1], fin[2]);
                    }
                }
                return;
            }

            if (st == "arowana" && sk.Tail3Chain != null && sk.Tail3Chain.Length >= 7)
            {
                // Long flowing ruby-coral rear dorsal ribbon & matching anal ribbon near tail
                PointF[] dorsal = new PointF[6];
                dorsal[0] = Project(Add(sk.Tail3Chain[1], sk.SpineBack, 2.8f));
                dorsal[1] = Project(Add(sk.Tail3Chain[2], sk.SpineBack, 7.6f + e));
                dorsal[2] = Project(Add(sk.Tail3Chain[4], sk.SpineBack, 11.4f + e));
                dorsal[3] = Project(Add(sk.Tail3Chain[6], sk.SpineBack, 8.8f + e));
                dorsal[4] = Project(Add(sk.Tail3Chain[6], sk.SpineBack, 1.8f));
                dorsal[5] = Project(Add(sk.Tail3Chain[1], sk.SpineBack, 1.8f));
                using (SolidBrush br = new SolidBrush(isRim ? color : pal.Accent))
                    g.FillPolygon(br, dorsal);

                PointF[] anal = new PointF[6];
                anal[0] = Project(Add(sk.Tail3Chain[0], sk.SpineBack, -3.2f));
                anal[1] = Project(Add(sk.Tail3Chain[2], sk.SpineBack, -8.2f - e));
                anal[2] = Project(Add(sk.Tail3Chain[4], sk.SpineBack, -11.6f - e));
                anal[3] = Project(Add(sk.Tail3Chain[6], sk.SpineBack, -8.8f - e));
                anal[4] = Project(Add(sk.Tail3Chain[6], sk.SpineBack, -2.0f));
                anal[5] = Project(Add(sk.Tail3Chain[0], sk.SpineBack, -2.0f));
                using (SolidBrush br = new SolidBrush(isRim ? color : pal.Accent))
                    g.FillPolygon(br, anal);

                if (!isRim)
                {
                    using (Pen rp = new Pen(Color.FromArgb(180, pal.Light.R, pal.Light.G, pal.Light.B), 1.1f))
                    {
                        rp.StartCap = LineCap.Round; rp.EndCap = LineCap.Round;
                        for (int i = 1; i <= 5; i += 2)
                        {
                            P2 db = Project(Add(sk.Tail3Chain[i], sk.SpineBack, 3.0f));
                            P2 dt = Project(Add(sk.Tail3Chain[i], sk.SpineBack, 10.0f));
                            g.DrawLine(rp, db, dt);
                            P2 ab = Project(Add(sk.Tail3Chain[i], sk.SpineBack, -3.5f));
                            P2 at = Project(Add(sk.Tail3Chain[i], sk.SpineBack, -10.2f));
                            g.DrawLine(rp, ab, at);
                        }
                    }
                }
            }
        }

        private static void DrawSwimmerTorsoDetails(Graphics g, Sk sk, Palette pal)
        {
            string st = pal.Style;
            V3 bellyN = Mul(sk.SpineBack, -1f);
            float bellyFace = bellyN.Z * CE + bellyN.Y * SE;
            float sideVis = sk.SpineLat.Z * CE + sk.SpineLat.Y * SE;

            if (st == "shark" || st == "whale")
            {
                // Counter-shaded underside belly visible cleanly across side, hero, and belly-up views
                float vis = Smooth(bellyFace, -0.72f, -0.14f);
                if (vis > 0.04f)
                {
                    V3 side = Nrm(sk.SpineLat, new V3(1, 0, 0));
                    V3 anchor = LerpV(sk.Che3, sk.Pel3, 0.34f);
                    V3 ctr = Add(anchor, bellyN, sk.CheR * 0.68f);
                    float rx = sk.CheR * (st == "whale" ? 0.86f : 0.76f);
                    float ry = 20.5f;
                    PointF[] pts = new PointF[20];
                    for (int i = 0; i < 20; i++)
                    {
                        float a = i / 20f * 6.2831853f;
                        pts[i] = Project(Add(Add(ctr, side, (float)Math.Cos(a) * rx), sk.Fwd3, (float)Math.Sin(a) * ry));
                    }
                    using (SolidBrush br = new SolidBrush(Color.FromArgb((int)(250f * vis), pal.Belly.R, pal.Belly.G, pal.Belly.B)))
                        g.FillPolygon(br, pts);

                    // Subtle whale ventral pleats along lower belly
                    if (st == "whale" && vis > 0.25f)
                    {
                        using (Pen pp = new Pen(Color.FromArgb((int)(105f * vis), pal.Dark.R, pal.Dark.G, pal.Dark.B), 1.15f))
                        {
                            pp.StartCap = LineCap.Round; pp.EndCap = LineCap.Round;
                            for (int k = -2; k <= 2; k++)
                            {
                                float ox = k * 4.6f;
                                P2 p0 = Project(Add(Add(ctr, side, ox), sk.Fwd3, -13.0f));
                                P2 p1 = Project(Add(Add(ctr, side, ox), sk.Fwd3, 13.0f));
                                g.DrawLine(pp, p0, p1);
                            }
                        }
                    }
                }

                // Whale soft sunlit highlight oval on dorsal crown
                if (st == "whale")
                {
                    float topVis = sk.SpineBack.Z * CE + sk.SpineBack.Y * SE;
                    float hv = Smooth(topVis, 0.05f, 0.45f);
                    if (hv > 0.05f)
                    {
                        V3 hCtr = Add(sk.Che3, sk.SpineBack, sk.CheR * 0.72f);
                        P2 hp = Project(hCtr);
                        using (SolidBrush hb = new SolidBrush(Color.FromArgb((int)(120f * hv), pal.Light.R, pal.Light.G, pal.Light.B)))
                            g.FillEllipse(hb, hp.X - 11.5f, hp.Y - 6.0f, 23.0f, 12.0f);
                    }
                }
            }
            else if (st == "arowana" && Math.Abs(sideVis) > 0.25f)
            {
                // Golden-red dragon fish shimmering scale crescent arcs on camera-facing flank
                float sgn = sideVis > 0f ? 1f : -1f;
                float sa = Smooth(Math.Abs(sideVis), 0.25f, 0.60f);
                using (Pen lp = new Pen(Color.FromArgb((int)(195f * sa), pal.Light.R, pal.Light.G, pal.Light.B), 1.45f))
                using (Pen dp = new Pen(Color.FromArgb((int)(120f * sa), pal.Dark.R, pal.Dark.G, pal.Dark.B), 1.0f))
                {
                    lp.StartCap = LineCap.Round; lp.EndCap = LineCap.Round;
                    dp.StartCap = LineCap.Round; dp.EndCap = LineCap.Round;
                    for (int row = 0; row < 3; row++)
                    {
                        float vy = (1 - row) * 4.6f;
                        int cols = row == 1 ? 4 : 3;
                        for (int col = 0; col < cols; col++)
                        {
                            float u = 0.20f + (col + (row == 1 ? 0f : 0.4f)) * 0.20f;
                            V3 baseP = LerpV(sk.Pel3, sk.Che3, u);
                            float r = Lerp(sk.PelR, sk.CheR, u) * 0.85f;
                            V3 pt = Add(Add(baseP, sk.SpineLat, sgn * r), sk.SpineBack, vy);
                            P2 sp = Project(pt);
                            g.DrawArc(dp, sp.X - 3.6f, sp.Y - 3.2f, 7.2f, 6.4f, -65f, 130f);
                            g.DrawArc(lp, sp.X - 3.2f, sp.Y - 2.8f, 6.4f, 5.6f, -58f, 116f);
                        }
                    }
                }
            }
        }

        private static void DrawArowanaBarbels(Graphics g, Sk sk, Palette pal, float e, Color col, bool isRim)
        {
            using (Pen bp = new Pen(isRim ? col : pal.Light, 2.5f + 1.6f * e))
            {
                bp.StartCap = LineCap.Round; bp.EndCap = LineCap.Round;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    P2 b = Project(SkullPtW(sk, sd * 5.2f, -5.0f, 22.0f));
                    P2 m = Project(SkullPtW(sk, sd * 8.4f, -2.5f, 27.8f));
                    P2 t = Project(SkullPtW(sk, sd * 11.4f, 1.5f, 32.0f));
                    g.DrawLines(bp, new PointF[] { b, m, t });
                }
            }
        }

        private static void DrawSharkGillSlits(Graphics g, Sk sk, Palette pal)
        {
            float sideVis = sk.SpineLat.Z * CE + sk.SpineLat.Y * SE;
            if (Math.Abs(sideVis) <= 0.22f) return;
            float sgn = sideVis > 0f ? 1f : -1f;
            float ga = Smooth(Math.Abs(sideVis), 0.22f, 0.52f);
            using (Pen gp = new Pen(Color.FromArgb((int)(225f * ga), pal.Dark.R, pal.Dark.G, pal.Dark.B), 1.65f))
            {
                gp.StartCap = LineCap.Round; gp.EndCap = LineCap.Round;
                for (int k = 0; k < 3; k++)
                {
                    V3 c = Add(Add(sk.Che3, sk.Fwd3, -3.5f - k * 3.8f), sk.SpineLat, sgn * (sk.CheR * 0.88f));
                    P2 top = Project(Add(c, sk.SpineBack, 4.6f));
                    P2 mid = Project(Add(Add(c, sk.Fwd3, -1.3f), sk.SpineBack, 0f));
                    P2 bot = Project(Add(c, sk.SpineBack, -4.6f));
                    g.DrawLines(gp, new PointF[] { top, mid, bot });
                }
            }
        }

        private static void DrawSharkSnout(Graphics g, Sk sk, Palette pal, float e, Color col, bool isRim)
        {
            // Streamlined tapered shark nose smoothly blending into the torpedo head
            P2 top = Project(SkullPtW(sk, 0f, 10.5f, 6.0f));
            P2 bot = Project(SkullPtW(sk, 0f, -5.5f, 8.0f));
            P2 left = Project(SkullPtW(sk, -16.5f, -1.0f, 6.0f));
            P2 right = Project(SkullPtW(sk, 16.5f, -1.0f, 6.0f));
            P2 tip = Project(SkullPtW(sk, 0f, 0.2f, 26.8f + e * 0.5f));
            P2 tipU = Project(SkullPtW(sk, 0f, 3.6f, 23.8f + e * 0.4f));
            using (SolidBrush br = new SolidBrush(col))
            {
                g.FillPolygon(br, new PointF[] { left, top, tipU, tip, bot });
                g.FillPolygon(br, new PointF[] { right, top, tipU, tip, bot });
            }
        }

        private static void DrawSwimmerSilhouette(Graphics g, Pen pen, Sk sk, float e, Color color, Palette pal, bool isRim)
        {
            string st = pal.Style;
            bool flFront = sk.FinL3.Z >= sk.Che3.Z;
            bool frFront = sk.FinR3.Z >= sk.Che3.Z;
            Color finCol = isRim ? color : (st == "arowana" ? pal.Accent : pal.Base);
            Color finTrim = isRim ? color : (st == "arowana" ? pal.Accent : pal.Dark);

            // Back pectoral fins
            if (isRim || !flFront) DrawPectoralFin(g, sk.FinLBase, sk.FinLTip, e, finCol, finTrim, st, isRim);
            if (isRim || !frFront) DrawPectoralFin(g, sk.FinRBase, sk.FinRTip, e, finCol, finTrim, st, isRim);

            // Dorsal & anal fins
            DrawSwimmerDorsalAndAnal(g, sk, pal, e, color, isRim);

            // Tail chain (tapered body-to-peduncle) + caudal fin / whale horizontal flukes
            pen.Color = color;
            if (sk.Tail != null && sk.Tail.Length >= 2)
            {
                int tn = sk.Tail.Length - 1;
                for (int i = 1; i <= tn; i++)
                {
                    float u = i / (float)tn;
                    pen.Width = Math.Max(3.0f, SwimmerTailWidth(st, u) + 2f * e);
                    g.DrawLine(pen, sk.Tail[i - 1].X, sk.Tail[i - 1].Y, sk.Tail[i].X, sk.Tail[i].Y);
                }
            }
            DrawSwimmerCaudalFin(g, sk, pal, e, color, isRim);

            // Smooth tapered swimmer torso + neck blending seamlessly into skull
            pen.Color = color;
            float pelW = 2f * sk.PelR, cheW = 2f * sk.CheR, midW = (pelW + cheW) * 0.54f;
            DrawCapsule(g, pen, sk.Pelvis, sk.Mid, (pelW + midW) * 0.5f + 2f * e);
            DrawCapsule(g, pen, sk.Mid, sk.Chest, (midW + cheW) * 0.5f + 2f * e);
            DrawCapsule(g, pen, sk.Chest, sk.Head, cheW * 0.90f + 2f * e);
            if (!isRim) DrawSwimmerTorsoDetails(g, sk, pal);

            DrawScarf(g, sk, pal, e, color, isRim);

            // Head & snout
            DrawHeadEllipse(g, sk, e, color);
            if (st == "shark")
            {
                DrawSharkSnout(g, sk, pal, e, color, isRim);
                if (!isRim) DrawSharkGillSlits(g, sk, pal);
            }
            if (st == "arowana") DrawArowanaBarbels(g, sk, pal, e, color, isRim);

            // Near pectoral fins
            if (!isRim && flFront) DrawPectoralFin(g, sk.FinLBase, sk.FinLTip, 0f, finCol, finTrim, st, false);
            if (!isRim && frFront) DrawPectoralFin(g, sk.FinRBase, sk.FinRTip, 0f, finCol, finTrim, st, false);
        }

        // ---------------------------------------------------------------- Jellyfish drawing

        private static void DrawJellyTentaclesPass(Graphics g, Sk sk, Palette pal, float e, Color color, bool isRim, bool frontPass)
        {
            if (sk.Tentacles == null) return;
            for (int k = 0; k < sk.Tentacles.Length; k++)
            {
                bool isFront = sk.TentacleDepth[k] >= sk.Head.D - 1.0f;
                if (!isRim && isFront != frontPass) continue;
                P2[] ch = sk.Tentacles[k];
                if (ch == null || ch.Length < 2) continue;

                Color tc = isRim ? color : ((k % 2 == 0) ? Color.FromArgb(228, pal.Light.R, pal.Light.G, pal.Light.B) : Color.FromArgb(220, pal.Pink.R, pal.Pink.G, pal.Pink.B));
                using (Pen tp = new Pen(tc, 1f))
                {
                    tp.StartCap = LineCap.Round; tp.EndCap = LineCap.Round; tp.LineJoin = LineJoin.Round;
                    for (int s = 1; s < ch.Length; s++)
                    {
                        float u = s / (float)(ch.Length - 1);
                        tp.Width = Lerp(3.6f, 1.5f, u) + 2f * e;
                        g.DrawLine(tp, ch[s - 1].X, ch[s - 1].Y, ch[s].X, ch[s].Y);
                    }
                }
                if (!isRim)
                {
                    P2 tip = ch[ch.Length - 1];
                    using (SolidBrush tb = new SolidBrush(Color.FromArgb(230, pal.Accent.R, pal.Accent.G, pal.Accent.B)))
                        g.FillEllipse(tb, tip.X - 2.0f, tip.Y - 2.0f, 4.0f, 4.0f);
                }
            }
        }

        private static void DrawJellyBell(Graphics g, Sk sk, Palette pal, float e, Color color, bool isRim)
        {
            float sq = ClampF(sk.Squash, 0.72f, 1.32f);
            float bellW = 24.5f / (float)Math.Sqrt(sq) + e;
            float bellH = 19.5f * sq + e;
            P2 ctr = sk.Head;

            // Tilt along projected upward spine axis (SpineDir: pel -> che) so bell always tracks eyes & turns
            float upX = sk.SpineDir.X;
            float upY = sk.SpineDir.Y * CE - sk.SpineDir.Z * SE;
            float tiltAng = (float)(Math.Atan2(upX, upY) * 180.0 / Math.PI);
            if (Math.Abs(tiltAng) < 95f) tiltAng = ClampF(tiltAng, -28f, 28f);
            tiltAng *= 1f - sk.Swim;   // while swimming the travel view alone aims the bell

            GraphicsState gst = g.Save();
            g.TranslateTransform(ctr.X, ctr.Y);
            g.RotateTransform(tiltAng);

            const int lobes = 4;
            float lobeW = (bellW * 2.0f) / (lobes * 0.88f + 0.12f);
            float lobeH = 9.4f + e * 0.6f;

            if (isRim)
            {
                using (SolidBrush br = new SolidBrush(color))
                {
                    g.FillPie(br, -bellW, -bellH + 4.5f, bellW * 2f, bellH * 2f, 180f, 180f);
                    for (int i = 0; i < lobes; i++)
                    {
                        float lx = -bellW + i * (bellW * 2f - lobeW) / Math.Max(1, lobes - 1);
                        g.FillEllipse(br, lx, 0.0f, lobeW, lobeH);
                    }
                }
                g.Restore(gst);
                return;
            }

            // Two soft ruffled inner oral arms tucked beneath the dome skirt
            using (Pen oa = new Pen(Color.FromArgb(205, pal.Pink.R, pal.Pink.G, pal.Pink.B), 4.6f))
            {
                oa.StartCap = LineCap.Round; oa.EndCap = LineCap.Round;
                float sway = (float)Math.Sin(sk.SwimPhase) * 3.0f;
                g.DrawLines(oa, new PointF[] {
                    new PointF(-4.2f, 4.5f),
                    new PointF(-5.2f + sway * 0.5f, 13.5f),
                    new PointF(-2.6f + sway, 21.0f)
                });
                g.DrawLines(oa, new PointF[] {
                    new PointF(4.2f, 4.5f),
                    new PointF(5.2f + sway * 0.5f, 13.5f),
                    new PointF(2.6f + sway, 21.0f)
                });
            }

            // Translucent layered dome + smooth rounded umbrella scallops matching avatar badge
            using (SolidBrush bodyB = new SolidBrush(Color.FromArgb(244, pal.Base.R, pal.Base.G, pal.Base.B)))
            {
                g.FillPie(bodyB, -bellW, -bellH + 4.5f, bellW * 2f, bellH * 2f, 180f, 180f);
                for (int i = 0; i < lobes; i++)
                {
                    float lx = -bellW + i * (bellW * 2f - lobeW) / Math.Max(1, lobes - 1);
                    g.FillEllipse(bodyB, lx, 0.0f, lobeW, lobeH);
                }
            }
            using (SolidBrush innerB = new SolidBrush(Color.FromArgb(148, pal.Light.R, pal.Light.G, pal.Light.B)))
                g.FillEllipse(innerB, -bellW * 0.68f, -bellH * 0.66f + 3.0f, bellW * 1.36f, bellH * 0.94f);

            // Soft curved underside scallop rim tint
            using (Pen rimP = new Pen(Color.FromArgb(155, pal.Dark.R, pal.Dark.G, pal.Dark.B), 1.25f))
            {
                for (int i = 0; i < lobes; i++)
                {
                    float lx = -bellW + i * (bellW * 2f - lobeW) / Math.Max(1, lobes - 1);
                    g.DrawArc(rimP, lx, 0.0f, lobeW, lobeH, 16f, 148f);
                }
            }

            // Bioluminescent cyan/lilac dome spots & glossy specular highlight
            using (SolidBrush spotB = new SolidBrush(Color.FromArgb(195, pal.Accent.R, pal.Accent.G, pal.Accent.B)))
            {
                g.FillEllipse(spotB, -9.0f, -bellH * 0.52f, 4.4f, 3.6f);
                g.FillEllipse(spotB, 5.2f, -bellH * 0.46f, 3.8f, 3.2f);
                g.FillEllipse(spotB, -1.5f, -bellH * 0.72f, 3.4f, 2.8f);
            }
            using (SolidBrush hiB = new SolidBrush(Color.FromArgb(170, 255, 255, 255)))
                g.FillEllipse(hiB, -bellW * 0.52f, -bellH * 0.64f, 8.2f, 4.2f);

            g.Restore(gst);
        }

        private static void DrawJellySilhouette(Graphics g, Pen pen, Sk sk, float e, Color color, Palette pal, bool isRim)
        {
            if (isRim)
            {
                DrawJellyTentaclesPass(g, sk, pal, e, color, true, false);
                DrawJellyBell(g, sk, pal, e, color, true);
                DrawScarf(g, sk, pal, e, color, true);
                return;
            }
            DrawJellyTentaclesPass(g, sk, pal, 0f, color, false, false);
            DrawJellyBell(g, sk, pal, 0f, color, false);
            DrawScarf(g, sk, pal, 0f, color, false);
            DrawJellyTentaclesPass(g, sk, pal, 0f, color, false, true);
        }

        // ---------------------------------------------------------------- Aquatic faces & whale spout

        private static void DrawWhaleSpout(Graphics g, Sk sk, Palette pal, float strength)
        {
            float s = ClampF(strength, 0f, 1f);
            if (s < 0.04f) return;
            P2 b = Project(SkullPtW(sk, 0f, 18.5f, 2.0f));
            float h = (14.0f + 8.0f * s);
            float spread = 9.0f + 4.5f * s;
            int alpha = (int)(225f * s);

            using (Pen wp = new Pen(Color.FromArgb(alpha, 232, 248, 255), 3.2f))
            using (Pen cp = new Pen(Color.FromArgb(alpha, pal.Accent.R, pal.Accent.G, pal.Accent.B), 1.8f))
            {
                wp.StartCap = LineCap.Round; wp.EndCap = LineCap.Round;
                cp.StartCap = LineCap.Round; cp.EndCap = LineCap.Round;
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    PointF c1 = new PointF(b.X + sd * 1.5f, b.Y - h * 0.78f);
                    PointF c2 = new PointF(b.X + sd * spread * 0.72f, b.Y - h);
                    PointF end = new PointF(b.X + sd * spread, b.Y - h * 0.62f);
                    g.DrawBezier(wp, b, c1, c2, end);
                    g.DrawBezier(cp, b, c1, c2, end);
                }
            }
            using (SolidBrush drop = new SolidBrush(Color.FromArgb(alpha, 242, 252, 255)))
            {
                g.FillEllipse(drop, b.X - spread - 2.2f, b.Y - h * 0.72f, 4.4f, 4.4f);
                g.FillEllipse(drop, b.X + spread - 2.2f, b.Y - h * 0.72f, 4.4f, 4.4f);
                g.FillEllipse(drop, b.X - 2.0f, b.Y - h * 0.96f, 4.0f, 4.0f);
            }
        }

        private static void DrawAquaticFace(Graphics g, Pose p, Sk sk, Palette pal)
        {
            string st = pal.Style;
            float open = ClampF(p.EyeOpen, 0f, 1.25f), hap = ClampF(p.EyeHappy, 0f, 1f), diz = ClampF(p.EyeDizzy, 0f, 1f);
            float lookX = ClampF(p.EyeLookX, -1f, 1f), lookY = ClampF(p.EyeLookY, -1f, 1f);
            float f0;

            if (st == "shark")
            {
                FillDecalEllipse(g, sk, 0f, -0.34f, 13.5f, 8.2f, pal.Belly, 22);
            }
            else if (st == "whale")
            {
                FillDecalEllipse(g, sk, 0f, -0.36f, 16.5f, 9.2f, pal.Belly, 24);
            }
            else if (st == "jellyfish")
            {
                FillDecalEllipse(g, sk, 0.66f, -0.18f, 4.0f, 2.8f, Color.FromArgb(165, pal.Pink.R, pal.Pink.G, pal.Pink.B), 14);
                FillDecalEllipse(g, sk, -0.66f, -0.18f, 4.0f, 2.8f, Color.FromArgb(165, pal.Pink.R, pal.Pink.G, pal.Pink.B), 14);
            }

            float eyeAz = st == "arowana" ? 0.58f : st == "shark" ? 0.52f : st == "whale" ? 0.64f : 0.38f;
            float eyeEl = st == "arowana" ? 0.14f : st == "shark" ? 0.10f : st == "whale" ? -0.10f : -0.04f;
            float eyeR = st == "arowana" ? 5.2f : st == "shark" ? 4.4f : st == "whale" ? 4.0f : 4.2f;

            for (int side = 1; side >= -1; side -= 2)
            {
                float az = side * eyeAz + lookX * 0.05f;
                float el = eyeEl + lookY * 0.05f;
                DecalPoint(sk, az, el, 0f, 0f, out f0);
                float face = Smooth(f0, 0.06f, 0.24f);
                if (face <= 0.001f) continue;
                int alpha = (int)(255f * face);
                Color eyeCol = Color.FromArgb(alpha, pal.Eye.R, pal.Eye.G, pal.Eye.B);

                if (diz > 0.5f)
                {
                    const int n = 24;
                    PointF[] sp = new PointF[n + 1];
                    bool[] ok = new bool[n + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        float tt = i / (float)n, a = tt * 6.2831853f * 2.0f + p.EyePhase * side, r = eyeR * (0.10f + 0.90f * tt);
                        float f;
                        sp[i] = Project(DecalPoint(sk, az, el, (float)Math.Cos(a) * r * side, (float)Math.Sin(a) * r, out f));
                        ok[i] = f > 0.06f;
                    }
                    using (Pen ep = new Pen(eyeCol, 1.65f))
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
                        float t = i / 8f, aq = (t - 0.5f) * eyeR * 1.65f;
                        float cq = isH ? ((float)Math.Sin(Math.PI * t) * 2.6f - 0.5f) : (-(float)Math.Sin(Math.PI * t) * 2.3f + 0.6f);
                        arc[i] = Project(DecalPoint(sk, az, el, aq, cq, out f));
                        aOk[i] = f > 0.06f;
                    }
                    using (Pen ep = new Pen(eyeCol, 1.85f))
                    { ep.StartCap = LineCap.Round; ep.EndCap = LineCap.Round; StrokeRuns(g, ep, arc, aOk, false); }
                }
                else
                {
                    if (st == "arowana")
                        FillDecalEllipse(g, sk, az, el, eyeR + 1.6f, eyeR + 1.6f, pal.Light, 18);
                    FillDecalEllipse(g, sk, az, el, eyeR, eyeR * Lerp(0.40f, 1f, Smooth(open, 0.3f, 0.9f)), pal.Eye, 18);
                    if (open > 0.55f)
                    {
                        P2 gl = Project(DecalPoint(sk, az, el, -eyeR * 0.28f, eyeR * 0.28f, out f0));
                        if (f0 > 0.08f)
                        {
                            using (SolidBrush wb = new SolidBrush(Color.FromArgb(248, 255, 255, 255)))
                                g.FillEllipse(wb, gl.X - 1.4f, gl.Y - 1.4f, 2.8f, 2.8f);
                        }
                    }
                }
            }

            // Species mouths
            float mo = ClampF(p.MouthOpen, 0f, 1.15f);
            if (st == "shark")
            {
                if (mo > 0.15f)
                {
                    FillDecalEllipse(g, sk, 0f, -0.34f, 9.2f, 4.2f * mo + 2.0f, Color.FromArgb(230, 148, 52, 68), 18);
                    FillDecalEllipse(g, sk, 0f, -0.38f, 6.2f, 2.2f * mo + 1.0f, pal.Pink, 14);
                }
                else
                {
                    PointF[] grin = new PointF[9];
                    bool[] gOk = new bool[9];
                    float f;
                    for (int i = 0; i < 9; i++)
                    {
                        float t = i / 8f, aq = (t - 0.5f) * 14.0f;
                        float cq = -(float)Math.Sin(Math.PI * t) * 2.4f + 0.8f;
                        grin[i] = Project(DecalPoint(sk, 0f, -0.30f, aq, cq, out f));
                        gOk[i] = f > 0.06f;
                    }
                    using (Pen mp = new Pen(pal.Dark, 1.6f))
                    { mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round; StrokeRuns(g, mp, grin, gOk, false); }
                }
                // 3 crisp tiny white triangular shark teeth
                float[] txs = new float[] { -3.8f, 0f, 3.8f };
                for (int i = 0; i < 3; i++)
                {
                    P2 l = Project(DecalPoint(sk, 0f, -0.26f, txs[i] - 1.5f, 0.2f, out f0));
                    P2 r = Project(DecalPoint(sk, 0f, -0.26f, txs[i] + 1.5f, 0.2f, out f0));
                    P2 tip = Project(DecalPoint(sk, 0f, -0.26f, txs[i], -2.8f, out f0));
                    if (f0 > 0.12f)
                    {
                        using (SolidBrush tb = new SolidBrush(Color.White))
                            g.FillPolygon(tb, new PointF[] { l, r, tip });
                    }
                }
            }
            else if (st == "arowana")
            {
                PointF[] sm = new PointF[7];
                bool[] sOk = new bool[7];
                float f;
                for (int i = 0; i < 7; i++)
                {
                    float t = i / 6f, aq = (t - 0.5f) * 10.5f;
                    float cq = (float)Math.Abs(t - 0.5f) * 4.0f - 1.0f;
                    sm[i] = Project(DecalPoint(sk, 0f, -0.24f, aq, cq, out f));
                    sOk[i] = f > 0.06f;
                }
                using (Pen mp = new Pen(pal.Dark, 1.5f))
                { mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round; StrokeRuns(g, mp, sm, sOk, false); }
            }
            else if (st == "whale")
            {
                PointF[] sm = new PointF[9];
                bool[] sOk = new bool[9];
                float f;
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f, aq = (t - 0.5f) * 18.0f;
                    float cq = -(float)Math.Sin(Math.PI * t) * 2.8f + 1.0f;
                    sm[i] = Project(DecalPoint(sk, 0f, -0.34f, aq, cq, out f));
                    sOk[i] = f > 0.06f;
                }
                using (Pen mp = new Pen(pal.Dark, 1.55f))
                { mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round; StrokeRuns(g, mp, sm, sOk, false); }

                // Water fountain spout from blowhole during call/hearts + tiny gentle idle puff
                float spout = Math.Max(p.FxMeow, p.FxHearts);
                if (spout < 0.05f && p.EyeOpen > 0.5f)
                {
                    float puff = (float)Math.Sin(sk.SwimPhase);
                    if (puff > 0.72f) spout = (puff - 0.72f) / 0.28f * 0.42f;
                }
                if (spout > 0.04f) DrawWhaleSpout(g, sk, pal, spout);
            }
            else if (st == "jellyfish")
            {
                PointF[] sm = new PointF[7];
                bool[] sOk = new bool[7];
                float f;
                for (int i = 0; i < 7; i++)
                {
                    float t = i / 6f, aq = (t - 0.5f) * 6.4f;
                    float cq = -(float)Math.Sin(Math.PI * t) * 1.9f + 0.6f;
                    sm[i] = Project(DecalPoint(sk, 0f, -0.22f, aq, cq, out f));
                    sOk[i] = f > 0.06f;
                }
                using (Pen mp = new Pen(pal.Dark, 1.35f))
                { mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round; StrokeRuns(g, mp, sm, sOk, false); }
            }
        }

        // ---------------------------------------------------------------- Circular Avatar Badges

        private static void DrawAquaticAppIcon(Graphics g, float s, Palette pal)
        {
            string st = pal.Style;
            using (SolidBrush bb = new SolidBrush(pal.Base))
            using (SolidBrush db = new SolidBrush(pal.Dark))
            using (SolidBrush lb = new SolidBrush(pal.Light))
            using (SolidBrush blb = new SolidBrush(pal.Belly))
            using (SolidBrush pb = new SolidBrush(pal.Pink))
            using (SolidBrush ab = new SolidBrush(pal.Accent))
            using (SolidBrush eb = new SolidBrush(pal.Eye))
            using (SolidBrush wb = new SolidBrush(Color.White))
            {
                if (st == "arowana")
                {
                    // Ruby side fin tips
                    g.FillPolygon(ab, new PointF[] { new PointF(4.2f * s, 14.5f * s), new PointF(9.5f * s, 11.8f * s), new PointF(9.5f * s, 21.0f * s) });
                    g.FillPolygon(ab, new PointF[] { new PointF(27.8f * s, 14.5f * s), new PointF(22.5f * s, 11.8f * s), new PointF(22.5f * s, 21.0f * s) });
                    // Golden-red dragon fish face
                    g.FillEllipse(bb, 6.2f * s, 8.2f * s, 19.6f * s, 17.6f * s);
                    g.FillEllipse(blb, 9.6f * s, 18.0f * s, 12.8f * s, 6.6f * s);
                    // Golden eye rings
                    g.FillEllipse(lb, 8.4f * s, 12.4f * s, 5.8f * s, 5.8f * s);
                    g.FillEllipse(lb, 17.8f * s, 12.4f * s, 5.8f * s, 5.8f * s);
                    g.FillEllipse(eb, 9.5f * s, 13.5f * s, 3.6f * s, 3.6f * s);
                    g.FillEllipse(eb, 18.9f * s, 13.5f * s, 3.6f * s, 3.6f * s);
                    g.FillEllipse(wb, 10.2f * s, 14.0f * s, 1.3f * s, 1.3f * s);
                    g.FillEllipse(wb, 19.6f * s, 14.0f * s, 1.3f * s, 1.3f * s);
                    // Signature twin golden chin barbels
                    using (Pen bp = new Pen(lb, 1.8f * s))
                    {
                        bp.StartCap = LineCap.Round; bp.EndCap = LineCap.Round;
                        g.DrawLine(bp, 13.2f * s, 21.8f * s, 8.2f * s, 25.8f * s);
                        g.DrawLine(bp, 18.8f * s, 21.8f * s, 23.8f * s, 25.8f * s);
                    }
                    using (Pen mp = new Pen(pal.Dark, 1.1f * s))
                    {
                        mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round;
                        g.DrawArc(mp, 12.4f * s, 17.8f * s, 7.2f * s, 4.0f * s, 15f, 150f);
                    }
                    return;
                }

                if (st == "shark")
                {
                    // Peeking dorsal fin on crown
                    g.FillPolygon(bb, new PointF[] { new PointF(13.0f * s, 10.0f * s), new PointF(16.0f * s, 3.2f * s), new PointF(19.6f * s, 10.4f * s) });
                    // Steel-blue head + crisp white lower jaw
                    g.FillEllipse(bb, 5.2f * s, 9.0f * s, 21.6f * s, 17.8f * s);
                    g.FillEllipse(blb, 7.2f * s, 17.6f * s, 17.6f * s, 8.8f * s);
                    // Glossy eyes
                    g.FillEllipse(eb, 9.0f * s, 13.8f * s, 3.6f * s, 3.8f * s);
                    g.FillEllipse(eb, 19.4f * s, 13.8f * s, 3.6f * s, 3.8f * s);
                    g.FillEllipse(wb, 9.8f * s, 14.4f * s, 1.2f * s, 1.2f * s);
                    g.FillEllipse(wb, 20.2f * s, 14.4f * s, 1.2f * s, 1.2f * s);
                    // Cheeky smile + tiny white triangular teeth
                    using (Pen mp = new Pen(pal.Dark, 1.2f * s))
                    {
                        mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round;
                        g.DrawArc(mp, 10.2f * s, 18.0f * s, 11.6f * s, 4.8f * s, 15f, 150f);
                    }
                    g.FillPolygon(wb, new PointF[] { new PointF(12.2f * s, 21.6f * s), new PointF(14.0f * s, 21.6f * s), new PointF(13.1f * s, 23.6f * s) });
                    g.FillPolygon(wb, new PointF[] { new PointF(15.1f * s, 21.9f * s), new PointF(16.9f * s, 21.9f * s), new PointF(16.0f * s, 24.0f * s) });
                    g.FillPolygon(wb, new PointF[] { new PointF(18.0f * s, 21.6f * s), new PointF(19.8f * s, 21.6f * s), new PointF(18.9f * s, 23.6f * s) });
                    return;
                }

                if (st == "whale")
                {
                    // Twin cyan water fountain spout on crown
                    using (Pen sp = new Pen(pal.Accent, 1.8f * s))
                    {
                        sp.StartCap = LineCap.Round; sp.EndCap = LineCap.Round;
                        g.DrawBezier(sp, new PointF(16f * s, 9.6f * s), new PointF(14.8f * s, 4.5f * s), new PointF(11.6f * s, 3.6f * s), new PointF(10.0f * s, 5.4f * s));
                        g.DrawBezier(sp, new PointF(16f * s, 9.6f * s), new PointF(17.2f * s, 4.5f * s), new PointF(20.4f * s, 3.6f * s), new PointF(22.0f * s, 5.4f * s));
                    }
                    // Plump ocean-blue body/head + pale sky-cream belly jaw
                    g.FillEllipse(bb, 4.6f * s, 9.4f * s, 22.8f * s, 17.6f * s);
                    g.FillEllipse(blb, 6.8f * s, 18.6f * s, 18.4f * s, 7.8f * s);
                    // Wide low-set gentle eyes
                    g.FillEllipse(eb, 7.8f * s, 16.0f * s, 3.4f * s, 3.4f * s);
                    g.FillEllipse(eb, 20.8f * s, 16.0f * s, 3.4f * s, 3.4f * s);
                    g.FillEllipse(wb, 8.6f * s, 16.6f * s, 1.1f * s, 1.1f * s);
                    g.FillEllipse(wb, 21.6f * s, 16.6f * s, 1.1f * s, 1.1f * s);
                    using (Pen mp = new Pen(pal.Dark, 1.2f * s))
                    {
                        mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round;
                        g.DrawArc(mp, 10.6f * s, 18.4f * s, 10.8f * s, 4.8f * s, 12f, 156f);
                    }
                    return;
                }

                // Jellyfish: wavy tentacles + glowing scalloped dome bell + cute face
                using (Pen tp = new Pen(pal.Light, 2.0f * s))
                using (Pen tpp = new Pen(pal.Pink, 1.8f * s))
                {
                    tp.StartCap = LineCap.Round; tp.EndCap = LineCap.Round;
                    tpp.StartCap = LineCap.Round; tpp.EndCap = LineCap.Round;
                    g.DrawBezier(tp, new PointF(9.6f * s, 18.6f * s), new PointF(8.0f * s, 22.2f * s), new PointF(11.0f * s, 24.4f * s), new PointF(9.4f * s, 27.6f * s));
                    g.DrawBezier(tpp, new PointF(13.8f * s, 18.6f * s), new PointF(15.2f * s, 22.2f * s), new PointF(12.8f * s, 24.4f * s), new PointF(14.0f * s, 27.8f * s));
                    g.DrawBezier(tp, new PointF(18.2f * s, 18.6f * s), new PointF(16.8f * s, 22.2f * s), new PointF(19.2f * s, 24.4f * s), new PointF(18.0f * s, 27.8f * s));
                    g.DrawBezier(tpp, new PointF(22.4f * s, 18.6f * s), new PointF(24.0f * s, 22.2f * s), new PointF(21.0f * s, 24.4f * s), new PointF(22.6f * s, 27.6f * s));
                }
                g.FillPie(bb, 5.2f * s, 6.2f * s, 21.6f * s, 24.0f * s, 180f, 180f);
                g.FillEllipse(bb, 5.2f * s, 15.8f * s, 6.0f * s, 4.4f * s);
                g.FillEllipse(bb, 10.6f * s, 16.0f * s, 5.6f * s, 4.4f * s);
                g.FillEllipse(bb, 15.8f * s, 16.0f * s, 5.6f * s, 4.4f * s);
                g.FillEllipse(bb, 20.8f * s, 15.8f * s, 6.0f * s, 4.4f * s);
                // Cyan glow spots + white specular
                g.FillEllipse(ab, 10.8f * s, 9.2f * s, 3.0f * s, 2.4f * s);
                g.FillEllipse(ab, 18.2f * s, 10.0f * s, 2.6f * s, 2.2f * s);
                g.FillEllipse(wb, 8.6f * s, 10.4f * s, 2.8f * s, 1.6f * s);
                // Blush + eyes + tiny smile
                using (SolidBrush blsh = new SolidBrush(Color.FromArgb(165, pal.Pink.R, pal.Pink.G, pal.Pink.B)))
                {
                    g.FillEllipse(blsh, 7.6f * s, 15.0f * s, 3.2f * s, 2.0f * s);
                    g.FillEllipse(blsh, 21.2f * s, 15.0f * s, 3.2f * s, 2.0f * s);
                }
                g.FillEllipse(eb, 11.2f * s, 13.0f * s, 3.0f * s, 3.2f * s);
                g.FillEllipse(eb, 17.8f * s, 13.0f * s, 3.0f * s, 3.2f * s);
                g.FillEllipse(wb, 11.9f * s, 13.6f * s, 1.0f * s, 1.0f * s);
                g.FillEllipse(wb, 18.5f * s, 13.6f * s, 1.0f * s, 1.0f * s);
                using (Pen mp = new Pen(pal.Dark, 1.0f * s))
                {
                    mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round;
                    g.DrawArc(mp, 14.0f * s, 14.8f * s, 4.0f * s, 2.4f * s, 15f, 150f);
                }
            }
        }
    }
}
