using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace CatCursorFree
{
    internal static partial class Renderer
    {
        private static float Clamp01(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
        private static RectangleF ER(float cx, float cy, float w, float h) { return new RectangleF(cx - w * 0.5f, cy - h * 0.5f, w, h); }
        private static bool IsDark(Color c) { return (0.299f * c.R + 0.587f * c.G + 0.114f * c.B) < 110f; }
        private static float SSf(float a, float b, float x) { x = Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

        // Loading wheel laid on the forehead: eight stubby spokes around a small ring, the newest white
        // and older ones fading toward grey as the phase turns.
        private static void DrawSpinner(Graphics g, Sk sk, float phase, float alpha, Palette pal)
        {
            float a = Clamp01(alpha);
            if (a < 0.02f) return;
            if (pal.IsSmallPet || pal.IsZoo)
            {
                float leadDot = phase - (float)Math.Floor(phase);
                const float RD = 6.2f;
                for (int k = 0; k < 8; k++)
                {
                    float ang = k / 8f * 6.2831853f, ca = (float)Math.Sin(ang), sa = (float)Math.Cos(ang);
                    float face;
                    P2 c = Project(DecalPoint(sk, 0f, 0.99f, -(ca * RD), sa * RD, out face));
                    float vis = Smooth(face, 0.16f, 0.42f);
                    if (vis < 0.02f) continue;
                    float age = ((leadDot - k / 8f) % 1f + 1f) % 1f;
                    float g1 = Smooth(age, 0.10f, 0.98f);
                    float rad = 1.65f + (0.95f - 1.65f) * g1;
                    int da = (int)(255f * a * vis * (1f - 0.55f * g1));
                    int ha = (int)(90f * a * vis * (1f - 0.45f * g1));
                    using (SolidBrush halo = new SolidBrush(Color.FromArgb(ha, 30, 28, 36)))
                        g.FillEllipse(halo, c.X - (rad + 0.8f), c.Y - (rad + 0.8f), (rad + 0.8f) * 2f, (rad + 0.8f) * 2f);
                    using (SolidBrush dot = new SolidBrush(Color.FromArgb(da, 255, 255, 255)))
                        g.FillEllipse(dot, c.X - rad, c.Y - rad, rad * 2f, rad * 2f);
                }
                return;
            }
            if (!IsDark(pal.Base))
            {
                float f0;
                P2 hub = Project(DecalPoint(sk, 0f, 0.99f, 0f, 0f, out f0));
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(210f * a), 26, 24, 30)))
                    g.FillEllipse(b, hub.X - 9f, hub.Y - 9f, 18f, 18f);
            }
            float lead = phase - (float)Math.Floor(phase);
            const float R = 7.4f, hl = 0.95f;
            for (int k = 0; k < 8; k++)
            {
                float ang = k / 8f * 6.2831853f, ca = (float)Math.Sin(ang), sa = (float)Math.Cos(ang);
                float face;
                float age = ((lead - k / 8f) % 1f + 1f) % 1f;
                float g1 = Smooth(age, 0.12f, 0.98f);
                int cr = (int)(255f + (70f - 255f) * g1), cg = cr, cb = (int)(255f + (74f - 255f) * g1);
                if (pal.Key != "black") { cr = (int)(255f + (pal.Outline.R - 255f) * g1); cg = (int)(255f + (pal.Outline.G - 255f) * g1); cb = (int)(255f + (pal.Outline.B - 255f) * g1); }
                P2 c = Project(DecalPoint(sk, 0f, 0.99f, -(ca * R), sa * R, out face));
                float vis = Smooth(face, 0.16f, 0.42f);
                if (vis < 0.02f) continue;
                P2 p1 = Project(DecalPoint(sk, 0f, 0.99f, -(ca * R + sa * hl), sa * R - ca * hl, out face));
                P2 p2 = Project(DecalPoint(sk, 0f, 0.99f, -(ca * R - sa * hl), sa * R + ca * hl, out face));
                using (Pen pen = new Pen(Color.FromArgb((int)(255f * a * vis), cr, cg, cb), 2.8f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, p1.X, p1.Y, p2.X, p2.Y);
                }
            }
        }

        private static void DrawPurr(Graphics g, float cx, float cy, float phase, float amount, float half, Palette pal)
        {
            float e = Clamp01(amount);
            if (e < 0.03f) return;
            bool soft = pal != null && (pal.IsSmallPet || pal.IsZoo);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float t = (phase * 2f + i / 3f) % 1f;
                    float a = SSf(0f, 0.25f, t) * (1f - SSf(0.55f, 1f, t)) * e;
                    if (a < 0.02f) continue;
                    float r = 22f + i * 5f + t * 9f;
                    float sx = cx + side * half;
                    RectangleF rr = new RectangleF(sx - r, cy - r * 0.8f, r * 2f, r * 1.6f);
                    if (soft)
                    {
                        using (Pen pOut = new Pen(Color.FromArgb((int)(140f * a), 246, 246, 243), 3.0f))
                        using (Pen pIn = new Pen(Color.FromArgb((int)(185f * a), 128, 132, 142), 1.6f))
                        {
                            pOut.StartCap = LineCap.Round; pOut.EndCap = LineCap.Round;
                            pIn.StartCap = LineCap.Round; pIn.EndCap = LineCap.Round;
                            if (side > 0) { g.DrawArc(pOut, rr, -34f, 68f); g.DrawArc(pIn, rr, -34f, 68f); }
                            else { g.DrawArc(pOut, rr, 146f, 68f); g.DrawArc(pIn, rr, 146f, 68f); }
                        }
                    }
                    else
                    {
                        using (Pen p = new Pen(Color.FromArgb((int)(210f * a), 246, 246, 243), 1.8f))
                        {
                            p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                            if (side > 0) g.DrawArc(p, rr, -34f, 68f);
                            else g.DrawArc(p, rr, 146f, 68f);
                        }
                    }
                }
            }
        }

        private static void DrawHearts(Graphics g, float cx, float cy, float phase, float amount, float spread)
        {
            float e = Clamp01(amount);
            if (e < 0.03f) return;
            for (int i = 0; i < 3; i++)
            {
                float t = (phase + i / 3f) % 1f;
                float a = SSf(0f, 0.22f, t) * (1f - SSf(0.65f, 1f, t)) * e;
                if (a < 0.04f) continue;
                float side = (i == 0 ? -1f : i == 1 ? 1f : 0.15f);
                float hx = cx + side * (spread * (0.75f + 0.35f * t)) + (float)Math.Sin(t * 6.283f + i) * 2.5f;
                float hy = cy - t * 24f - (i == 2 ? 5f : 0f);
                float s = (3.4f + 0.8f * (float)Math.Sin(t * 3.14f)) * (0.75f + 0.25f * e);
                Color col = (i % 2 == 0) ? Color.FromArgb((int)(240f * a), 0xF8, 0xB6, 0xBC) : Color.FromArgb((int)(240f * a), 0xF6, 0xDF, 0xB8);
                using (GraphicsPath hp = new GraphicsPath())
                {
                    hp.AddBezier(hx, hy + s * 1.15f, hx - s * 1.45f, hy + s * 0.15f, hx - s * 1.35f, hy - s * 1.10f, hx, hy - s * 0.35f);
                    hp.AddBezier(hx, hy - s * 0.35f, hx + s * 1.35f, hy - s * 1.10f, hx + s * 1.45f, hy + s * 0.15f, hx, hy + s * 1.15f);
                    hp.CloseFigure();
                    using (SolidBrush br = new SolidBrush(col)) g.FillPath(br, hp);
                }
            }
        }

        private static void DrawMeowBubble(Graphics g, float x, float y, float phase, float amount, float loud, Palette pal)
        {
            float e = Clamp01(amount);
            if (e < 0.04f) return;
            float a = SSf(0.05f, 0.4f, e);
            string word = loud > 0.5f ? pal.CallLoud : pal.CallSoft;
            bool wide = word.Length > 5;
            int alpha = (int)(255f * a);
            using (Font font = new Font("Segoe UI", 9.0f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                float w = 42f, h = 19f;
                if (wide)
                {
                    float tw = g.MeasureString(word, font).Width;
                    w = Math.Max(42f, tw + 15f);
                }
                float wob = (float)Math.Sin(phase * 6.283f * 2f) * 1.2f;
                float bx = x + 2f + wob, by = y - 16f + wob * 0.4f;
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 252, 251, 248)))
                using (Pen edge = new Pen(Color.FromArgb(alpha, 24, 21, 28), 1.6f))
                using (SolidBrush ink = new SolidBrush(Color.FromArgb(alpha, 24, 21, 28)))
                {
                    using (GraphicsPath path = new GraphicsPath())
                    {
                        path.AddArc(bx - w * 0.5f, by - h * 0.5f, 10f, 10f, 180f, 90f);
                        path.AddArc(bx + w * 0.5f - 10f, by - h * 0.5f, 10f, 10f, 270f, 90f);
                        path.AddArc(bx + w * 0.5f - 10f, by + h * 0.5f - 10f, 10f, 10f, 0f, 90f);
                        path.AddLine(bx + w * 0.5f - 5f, by + h * 0.5f, bx + 2f, by + h * 0.5f);
                        path.AddLine(bx + 2f, by + h * 0.5f, bx - 7f, by + h * 0.5f + 9f);
                        path.AddLine(bx - 7f, by + h * 0.5f + 9f, bx - 7f, by + h * 0.5f);
                        path.AddArc(bx - w * 0.5f, by + h * 0.5f - 10f, 10f, 10f, 90f, 90f);
                        path.CloseFigure();
                        g.FillPath(fill, path);
                        g.DrawPath(edge, path);
                    }
                    g.DrawString(word, font, ink, new RectangleF(bx - w * 0.5f, by - h * 0.5f, w, h), sf);
                }
            }
        }

        private static void DrawStars(Graphics g, float cx0, float cy0, float phase, float amount, float orbit)
        {
            float a = Clamp01(amount);
            if (a < 0.03f) a = 0.6f;
            for (int i = 0; i < 3; i++)
            {
                double ang = phase * Math.PI * 2.0 + i * (Math.PI * 2.0 / 3.0);
                float cx = cx0 + (float)Math.Cos(ang) * orbit;
                float cy = cy0 + (float)Math.Sin(ang) * orbit * 0.3f;
                float r = (4.2f + (float)Math.Sin(phase * 18.0 + i) * 0.6f) * (0.6f + 0.4f * a);
                PointF[] pts = new PointF[8];
                double spin = phase * 4.4 + i * 0.7;
                for (int k = 0; k < 8; k++)
                {
                    double ta = spin + k * Math.PI / 4.0;
                    double rr = (k % 2 == 0) ? r : r * 0.42;
                    pts[k] = new PointF(cx + (float)(Math.Cos(ta) * rr), cy + (float)(Math.Sin(ta) * rr));
                }
                int alpha = (int)(255f * a);
                if (alpha < 6) continue;
                using (GraphicsPath sp = new GraphicsPath())
                {
                    sp.AddPolygon(pts);
                    using (Pen pen = new Pen(Color.FromArgb(alpha, 235, 190, 60), 1.6f))
                    {
                        pen.LineJoin = LineJoin.Round;
                        g.DrawPath(pen, sp);
                    }
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, 255, 216, 92))) g.FillPath(b, sp);
                }
            }
        }

        private static void DrawZzz(Graphics g, float phase, float k, float x0, float y0)
        {
            int baseAlpha = (int)(235f * Clamp01(k));
            for (int i = 0; i < 3; i++)
            {
                double t = (phase * 0.9 + i / 3.0) % 1.0;
                float zx = x0 + i * 3.5f + (float)Math.Sin(t * 5.0) * 1.4f;
                float zy = y0 - (float)(t * 26.0) - i * 3.5f;
                float sz = 3.4f + i * 1.2f + (float)t * 1.4f;
                int alpha = (int)((1.0 - t) * baseAlpha);
                if (alpha < 20) continue;
                using (Pen p = new Pen(Color.FromArgb(alpha, 72, 86, 120), 1.9f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                    using (GraphicsPath z = new GraphicsPath())
                    {
                        z.AddLines(new PointF[] { new PointF(zx, zy), new PointF(zx + sz, zy), new PointF(zx, zy + sz), new PointF(zx + sz, zy + sz) });
                        g.DrawPath(p, z);
                    }
                }
            }
        }

        private static void DrawMarker(Graphics g, string style, Color color)
        {
            DrawMarkerAt(g, HotX, HotY + 0.5f, style, color);
        }

        private static void DrawMarkerAt(Graphics g, float hx, float hy, string style, Color color)
        {
            Color oc = Color.FromArgb(31, 27, 32);
            if (style == "dot")
            {
                using (SolidBrush b = new SolidBrush(color)) g.FillEllipse(b, ER(hx, hy, 9.2f, 9.2f));
                using (Pen p = new Pen(oc, 2.2f)) g.DrawEllipse(p, ER(hx, hy, 9.2f, 9.2f));
                using (SolidBrush w = new SolidBrush(Color.FromArgb(170, 255, 255, 255))) g.FillEllipse(w, ER(hx - 1.8f, hy - 1.8f, 2.4f, 2.4f));
            }
            else if (style == "paw")
            {
                float[] tx = new float[] { hx - 6.0f, hx - 2.2f, hx + 2.2f, hx + 6.0f };
                float[] ty = new float[] { hy - 5.2f, hy - 7.6f, hy - 7.6f, hy - 5.2f };
                for (int i = 0; i < 4; i++)
                {
                    using (SolidBrush b = new SolidBrush(color)) g.FillEllipse(b, ER(tx[i], ty[i], 4.8f, 5.6f));
                    using (Pen p = new Pen(oc, 1.5f)) g.DrawEllipse(p, ER(tx[i], ty[i], 4.8f, 5.6f));
                }
                using (SolidBrush b2 = new SolidBrush(color)) g.FillEllipse(b2, ER(hx, hy + 0.4f, 11.2f, 9.0f));
                using (Pen p2 = new Pen(oc, 1.6f)) g.DrawEllipse(p2, ER(hx, hy + 0.4f, 11.2f, 9.0f));
            }
            else if (style == "star")
            {
                PointF[] pts = new PointF[10];
                for (int i = 0; i < 10; i++)
                {
                    double a = -Math.PI * 0.5 + i * Math.PI / 5.0;
                    float r = (i % 2 == 0) ? 9.2f : 4.4f;
                    pts[i] = new PointF(hx + (float)Math.Cos(a) * r, hy + (float)Math.Sin(a) * r);
                }
                using (SolidBrush b = new SolidBrush(color)) g.FillPolygon(b, pts);
                using (Pen p = new Pen(oc, 1.6f)) { p.LineJoin = LineJoin.Round; g.DrawPolygon(p, pts); }
                using (SolidBrush w = new SolidBrush(Color.FromArgb(185, 255, 255, 255))) g.FillEllipse(w, ER(hx - 1.2f, hy - 1.5f, 2.2f, 2.2f));
            }
            else if (style == "heart")
            {
                using (GraphicsPath hp = new GraphicsPath())
                {
                    hp.AddBezier(hx, hy + 7.2f, hx - 9.0f, hy + 1.8f, hx - 8.8f, hy - 6.8f, hx, hy - 2.6f);
                    hp.AddBezier(hx, hy - 2.6f, hx + 8.8f, hy - 6.8f, hx + 9.0f, hy + 1.8f, hx, hy + 7.2f);
                    hp.CloseFigure();
                    using (SolidBrush b = new SolidBrush(color)) g.FillPath(b, hp);
                    using (Pen p = new Pen(oc, 1.6f)) { p.LineJoin = LineJoin.Round; g.DrawPath(p, hp); }
                }
                using (SolidBrush w = new SolidBrush(Color.FromArgb(190, 255, 255, 255))) g.FillEllipse(w, ER(hx - 3.0f, hy - 2.6f, 2.4f, 1.9f));
            }
            else if (style == "arrow")
            {
                PointF[] pts = new PointF[]
                {
                    new PointF(hx, hy),
                    new PointF(hx, hy + 13.5f),
                    new PointF(hx + 3.8f, hy + 10.2f),
                    new PointF(hx + 6.4f, hy + 15.2f),
                    new PointF(hx + 8.6f, hy + 14.1f),
                    new PointF(hx + 6.0f, hy + 9.1f),
                    new PointF(hx + 10.5f, hy + 8.8f)
                };
                using (SolidBrush b = new SolidBrush(color)) g.FillPolygon(b, pts);
                using (Pen p = new Pen(oc, 1.6f)) { p.LineJoin = LineJoin.Round; g.DrawPolygon(p, pts); }
            }
            else if (style == "cross")
            {
                using (Pen op = new Pen(oc, 3.0f))
                using (Pen cp = new Pen(color, 1.5f))
                {
                    op.StartCap = LineCap.Round; op.EndCap = LineCap.Round;
                    cp.StartCap = LineCap.Round; cp.EndCap = LineCap.Round;
                    g.DrawEllipse(op, hx - 6.8f, hy - 6.8f, 13.6f, 13.6f);
                    g.DrawEllipse(cp, hx - 6.8f, hy - 6.8f, 13.6f, 13.6f);
                    float[,] segs = new float[,] { { -9.6f, 0f, -4.8f, 0f }, { 4.8f, 0f, 9.6f, 0f }, { 0f, -9.6f, 0f, -4.8f }, { 0f, 4.8f, 0f, 9.6f } };
                    for (int i = 0; i < 4; i++)
                    {
                        g.DrawLine(op, hx + segs[i, 0], hy + segs[i, 1], hx + segs[i, 2], hy + segs[i, 3]);
                        g.DrawLine(cp, hx + segs[i, 0], hy + segs[i, 1], hx + segs[i, 2], hy + segs[i, 3]);
                    }
                }
                using (SolidBrush b = new SolidBrush(color)) g.FillEllipse(b, ER(hx, hy, 4.2f, 4.2f));
                using (Pen p = new Pen(oc, 1.1f)) g.DrawEllipse(p, ER(hx, hy, 4.2f, 4.2f));
            }
        }

        // Renders a centered miniature marker glyph for Settings UI buttons.
        public static void DrawMarkerGlyph(Graphics g, float cx, float cy, float scale, string style, Color color)
        {
            if (style == "none") return;
            GraphicsState st = g.Save();
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(scale, scale);
            if (style == "arrow") DrawMarkerAt(g, -4.5f, -7.2f, style, color);
            else DrawMarkerAt(g, 0f, style == "paw" ? 1.5f : 0f, style, color);
            g.Restore(st);
        }

        // Static 32-bit premultiplied ARGB hardware cursor bitmap for the click marker so the user's
        // pointer stays crisp at the real cursor position even when the pet walks behind at slow follow speeds.
        public static Bitmap RenderMarkerCursorBitmap(Config cfg, int sizePx, out int hotX, out int hotY)
        {
            if (sizePx < 24) sizePx = 24;
            bool isArrow = cfg.Marker == "arrow";
            float hxFrac = isArrow ? 0.28f : 0.5f;
            float hyFrac = isArrow ? 0.22f : 0.54f;
            Bitmap bmp = new Bitmap(sizePx, sizePx, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                float sc = sizePx / 26f;
                g.TranslateTransform(sizePx * hxFrac, sizePx * hyFrac);
                g.ScaleTransform(sc, sc);
                Color mc = ColorUtil.ParseHex(cfg.MarkerColor, Color.FromArgb(255, 200, 61));
                DrawMarkerAt(g, 0f, 0f, cfg.Marker, mc);
            }
            hotX = (int)Math.Round(sizePx * hxFrac);
            hotY = (int)Math.Round(sizePx * hyFrac);
            return bmp;
        }

        // Tray icon: reuses the scalable sticker-badge renderer so tray and app icons match for every pet/coat.
        public static Icon CreateTrayIcon(Palette pal)
        {
            IntPtr hIcon;
            using (Bitmap bmp = RenderAppIconBitmap(32, pal))
            {
                hIcon = bmp.GetHicon();
            }
            using (Icon tmp = Icon.FromHandle(hIcon))
            {
                Icon clone = (Icon)tmp.Clone();
                Native.DestroyIcon(hIcon);
                return clone;
            }
        }

        // Static 32-bit premultiplied ARGB hardware cursor bitmap matching the active coat/sticker/marker.
        // Used when the pointer enters a higher-band shell surface (Start menu, Search) where the overlay cannot draw.
        public static Bitmap RenderMiniCatCursorBitmap(Config cfg, int sizePx, out int hotX, out int hotY)
        {
            if (sizePx < 32) sizePx = 32;
            const float hero = -3.14159265f / 4f;
            int kind = Palettes.Get(cfg.Coat).Kind;
            Pose p = Clips.Pose("idle", 0.2f, hero, kind);
            p.ShadowAlpha = 0f;
            p.Marker = true;
            p.MarkerStyle = (cfg.Marker == "none" ? "paw" : cfg.Marker);
            p.MarkerColor = ColorUtil.ParseHex(cfg.MarkerColor, Color.FromArgb(255, 200, 61));

            float reach = SpeciesReach(kind);
            float rootX = -reach * (float)Math.Sin(hero);
            float rootZ = -reach * (float)Math.Cos(hero);
            float sc = sizePx / 122f;
            hotX = (int)Math.Round(sizePx * 0.22f);
            hotY = (int)Math.Round(sizePx * 0.84f);
            if (hotX < 1) hotX = 1;
            if (hotX > sizePx - 2) hotX = sizePx - 2;
            if (hotY < 1) hotY = 1;
            if (hotY > sizePx - 2) hotY = sizePx - 2;

            // Format32bppPArgb matches Win32 32-bit alpha cursor BGRA premultiplied memory layout.
            Bitmap bmp = new Bitmap(sizePx, sizePx, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TranslateTransform(hotX - HotX * sc, hotY - HotY * sc);
                g.ScaleTransform(sc, sc);
                Draw(g, p, hero, cfg, rootX, rootZ, 0f, 0f);
            }
            return bmp;
        }

        // Scalable sticker-badge pet face icon used for embedded .exe/.lnk app icons and tray icons across 16..256 px.
        public static Bitmap RenderAppIconBitmap(int size, Palette pal)
        {
            if (size < 16) size = 16;
            float s = size / 32f;
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.Clear(Color.Transparent);

                using (SolidBrush sticker = new SolidBrush(Color.FromArgb(255, 251, 251, 253)))
                    g.FillEllipse(sticker, 1f * s, 1f * s, 30f * s, 30f * s);
                using (Pen border = new Pen(Color.FromArgb(40, 24, 21, 28), Math.Max(1f, 0.8f * s)))
                    g.DrawEllipse(border, 1.2f * s, 1.2f * s, 29.6f * s, 29.6f * s);

                if (pal.IsZoo)
                {
                    DrawZooAppIcon(g, s, pal);
                    return bmp;
                }

                if (pal.IsDog)
                {
                    using (SolidBrush earB = new SolidBrush(pal.Dark))
                    using (SolidBrush headB = new SolidBrush(pal.Base))
                    using (SolidBrush muzB = new SolidBrush(pal.Belly))
                    using (SolidBrush noseB = new SolidBrush(Color.FromArgb(0x1B, 0x15, 0x14)))
                    using (SolidBrush tngB = new SolidBrush(pal.Pink))
                    using (SolidBrush pupB = new SolidBrush(Color.FromArgb(0x1B, 0x14, 0x10)))
                    using (Pen ringP = new Pen(pal.Eye, Math.Max(0.9f, 1.4f * s)))
                    {
                        // Floppy drooping ears
                        g.FillEllipse(earB, 2.8f * s, 10.5f * s, 6.8f * s, 12.2f * s);
                        g.FillEllipse(earB, 22.4f * s, 10.5f * s, 6.8f * s, 12.2f * s);
                        // Round puppy head
                        g.FillEllipse(headB, 6f * s, 7.5f * s, 20f * s, 17.5f * s);
                        // Cream muzzle
                        g.FillEllipse(muzB, 10.2f * s, 16.5f * s, 11.6f * s, 7.8f * s);
                        // Cute pink tongue
                        g.FillEllipse(tngB, 14.0f * s, 21.8f * s, 4.0f * s, 4.8f * s);
                        // Black button nose
                        g.FillEllipse(noseB, 13.7f * s, 17.6f * s, 4.6f * s, 3.0f * s);
                        // Cream-ringed dark eyes
                        g.FillEllipse(pupB, 9.6f * s, 12.0f * s, 4.6f * s, 4.6f * s);
                        g.DrawEllipse(ringP, 9.6f * s, 12.0f * s, 4.6f * s, 4.6f * s);
                        g.FillEllipse(pupB, 17.8f * s, 12.0f * s, 4.6f * s, 4.6f * s);
                        g.DrawEllipse(ringP, 17.8f * s, 12.0f * s, 4.6f * s, 4.6f * s);
                    }
                    return bmp;
                }

                if (pal.IsRabbit)
                {
                    using (SolidBrush bb = new SolidBrush(pal.Base))
                    using (SolidBrush bellyB = new SolidBrush(pal.Belly))
                    using (SolidBrush pinkB = new SolidBrush(pal.Pink))
                    using (SolidBrush eyeB = new SolidBrush(pal.Eye))
                    using (SolidBrush glintB = new SolidBrush(Color.FromArgb(255, 255, 255)))
                    using (Pen op = new Pen(pal.Dark, Math.Max(0.8f, 0.9f * s)))
                    {
                        op.LineJoin = LineJoin.Round;
                        // Sleek tall leaf ears with pink inners
                        PointF[] earL = new PointF[] { new PointF(9.8f * s, 13.0f * s), new PointF(9.6f * s, 4.2f * s), new PointF(11.4f * s, 2.8f * s), new PointF(13.2f * s, 4.6f * s), new PointF(13.5f * s, 12.2f * s) };
                        PointF[] earR = new PointF[] { new PointF(22.2f * s, 13.0f * s), new PointF(22.4f * s, 4.2f * s), new PointF(20.6f * s, 2.8f * s), new PointF(18.8f * s, 4.6f * s), new PointF(18.5f * s, 12.2f * s) };
                        g.FillPolygon(bb, earL); g.DrawPolygon(op, earL);
                        g.FillPolygon(bb, earR); g.DrawPolygon(op, earR);
                        PointF[] inL = new PointF[] { new PointF(10.8f * s, 11.4f * s), new PointF(10.8f * s, 5.4f * s), new PointF(11.4f * s, 4.6f * s), new PointF(12.1f * s, 5.5f * s), new PointF(12.4f * s, 11.4f * s) };
                        PointF[] inR = new PointF[] { new PointF(21.2f * s, 11.4f * s), new PointF(21.2f * s, 5.4f * s), new PointF(20.6f * s, 4.6f * s), new PointF(19.9f * s, 5.5f * s), new PointF(19.6f * s, 11.4f * s) };
                        g.FillPolygon(pinkB, inL);
                        g.FillPolygon(pinkB, inR);
                        // Round gray head
                        g.FillEllipse(bb, 6.4f * s, 10.4f * s, 19.2f * s, 17.6f * s);
                        g.DrawEllipse(op, 6.4f * s, 10.4f * s, 19.2f * s, 17.6f * s);
                        // Wider white lower-cheek patch
                        g.FillEllipse(bellyB, 8.6f * s, 17.2f * s, 14.8f * s, 9.2f * s);
                        // Big glossy black eyes with glints
                        g.FillEllipse(eyeB, 9.0f * s, 14.8f * s, 5.0f * s, 5.4f * s);
                        g.FillEllipse(eyeB, 18.0f * s, 14.8f * s, 5.0f * s, 5.4f * s);
                        g.FillEllipse(glintB, ER(10.6f * s, 16.3f * s, 1.55f * s, 1.55f * s));
                        g.FillEllipse(glintB, ER(19.6f * s, 16.3f * s, 1.55f * s, 1.55f * s));
                        // Dainty pink nose
                        g.FillEllipse(pinkB, 14.3f * s, 19.1f * s, 3.4f * s, 2.3f * s);
                    }
                    return bmp;
                }
                if (pal.IsHamster)
                {
                    using (SolidBrush bb = new SolidBrush(pal.Base))
                    using (SolidBrush bellyB = new SolidBrush(pal.Belly))
                    using (SolidBrush pinkB = new SolidBrush(pal.Pink))
                    using (SolidBrush eyeB = new SolidBrush(pal.Eye))
                    using (SolidBrush glintB = new SolidBrush(Color.FromArgb(255, 255, 255)))
                    using (Pen op = new Pen(pal.Dark, Math.Max(0.8f, 0.9f * s)))
                    using (SolidBrush blushB = new SolidBrush(Color.FromArgb(145, pal.Pink.R, pal.Pink.G, pal.Pink.B)))
                    {
                        op.LineJoin = LineJoin.Round;
                        // Wide-set round corner ears
                        g.FillEllipse(bb, 4.2f * s, 6.8f * s, 6.6f * s, 6.2f * s);
                        g.DrawEllipse(op, 4.2f * s, 6.8f * s, 6.6f * s, 6.2f * s);
                        g.FillEllipse(bb, 21.2f * s, 6.8f * s, 6.6f * s, 6.2f * s);
                        g.DrawEllipse(op, 21.2f * s, 6.8f * s, 6.6f * s, 6.2f * s);
                        g.FillEllipse(pinkB, 5.7f * s, 8.2f * s, 3.6f * s, 3.4f * s);
                        g.FillEllipse(pinkB, 22.7f * s, 8.2f * s, 3.6f * s, 3.4f * s);
                        // Chubby golden head
                        g.FillEllipse(bb, 4.2f * s, 8.8f * s, 23.6f * s, 19.6f * s);
                        g.DrawEllipse(op, 4.2f * s, 8.8f * s, 23.6f * s, 19.6f * s);
                        // Wide scalloped cream cheek-pouch bib
                        g.FillEllipse(bellyB, 6.8f * s, 17.6f * s, 10.2f * s, 8.6f * s);
                        g.FillEllipse(bellyB, 15.0f * s, 17.6f * s, 10.2f * s, 8.6f * s);
                        g.FillEllipse(bellyB, 9.0f * s, 17.0f * s, 14.0f * s, 9.8f * s);
                        // Soft pink cheek blush
                        g.FillEllipse(blushB, 6.2f * s, 19.2f * s, 3.8f * s, 2.5f * s);
                        g.FillEllipse(blushB, 22.0f * s, 19.2f * s, 3.8f * s, 2.5f * s);
                        // Big glossy low-set dark eyes with glints
                        g.FillEllipse(eyeB, 9.2f * s, 14.8f * s, 4.7f * s, 5.0f * s);
                        g.FillEllipse(eyeB, 18.1f * s, 14.8f * s, 4.7f * s, 5.0f * s);
                        g.FillEllipse(glintB, ER(10.7f * s, 16.2f * s, 1.45f * s, 1.45f * s));
                        g.FillEllipse(glintB, ER(19.6f * s, 16.2f * s, 1.45f * s, 1.45f * s));
                        // Dainty pink nose
                        g.FillEllipse(pinkB, 14.6f * s, 19.0f * s, 2.8f * s, 2.0f * s);
                    }
                    return bmp;
                }

                bool dark = IsDark(pal.Base);
                Color strokeCol = pal.PaleContour ? pal.Contour : pal.Outline;
                using (SolidBrush bb = new SolidBrush(pal.Base))
                using (Pen op = new Pen(strokeCol, Math.Max(0.75f, (pal.PaleContour ? 1.1f : 1.2f) * s)))
                using (Pen ep = new Pen(pal.Eye, Math.Max(1f, 1.9f * s)))
                {
                    op.LineJoin = LineJoin.Round;
                    PointF[] earL = new PointF[]
                    {
                        new PointF(6f * s, 16f * s),
                        new PointF(4.5f * s, 4.5f * s),
                        new PointF(14f * s, 11f * s)
                    };
                    PointF[] earR = new PointF[]
                    {
                        new PointF(18f * s, 11f * s),
                        new PointF(27.5f * s, 4.5f * s),
                        new PointF(26f * s, 16f * s)
                    };
                    g.FillPolygon(bb, earL); g.DrawPolygon(op, earL);
                    g.FillPolygon(bb, earR); g.DrawPolygon(op, earR);
                    g.FillEllipse(bb, 5f * s, 11f * s, 22f * s, 17f * s);
                    g.DrawEllipse(op, 5f * s, 11f * s, 22f * s, 17f * s);

                    if (pal.Stripes)
                    {
                        using (Pen sp = new Pen(pal.Dark, Math.Max(0.8f, 1.2f * s)))
                        {
                            sp.StartCap = LineCap.Round; sp.EndCap = LineCap.Round;
                            g.DrawLine(sp, 16f * s, 12.2f * s, 16f * s, 14.8f * s);
                            g.DrawLine(sp, 13.6f * s, 12.8f * s, 14.2f * s, 15.0f * s);
                            g.DrawLine(sp, 18.4f * s, 12.8f * s, 17.8f * s, 15.0f * s);
                        }
                    }

                    if (!dark)
                    {
                        using (SolidBrush pup = new SolidBrush(Color.FromArgb(26, 20, 24)))
                        {
                            g.FillEllipse(pup, 8.2f * s, 15.6f * s, 5.6f * s, 5.6f * s);
                            g.FillEllipse(pup, 18.2f * s, 15.6f * s, 5.6f * s, 5.6f * s);
                        }
                    }
                    g.DrawEllipse(ep, 8.2f * s, 15.6f * s, 5.6f * s, 5.6f * s);
                    g.DrawEllipse(ep, 18.2f * s, 15.6f * s, 5.6f * s, 5.6f * s);
                }
            }
            return bmp;
        }

        // Writes a multi-resolution PNG-in-ICO file (16, 32, 48, 256 px) supported by Windows Vista/10/11.
        public static void SaveAppIcon(string path, Palette pal)
        {
            int[] sizes = new int[] { 16, 32, 48, 256 };
            byte[][] pngs = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++)
            {
                using (Bitmap bmp = RenderAppIconBitmap(sizes[i], pal))
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    pngs[i] = ms.ToArray();
                }
            }
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                bw.Write((short)0);
                bw.Write((short)1);
                bw.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    int sz = sizes[i];
                    bw.Write((byte)(sz >= 256 ? 0 : sz));
                    bw.Write((byte)(sz >= 256 ? 0 : sz));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((short)1);
                    bw.Write((short)32);
                    bw.Write(pngs[i].Length);
                    bw.Write(offset);
                    offset += pngs[i].Length;
                }
                for (int i = 0; i < sizes.Length; i++) bw.Write(pngs[i]);
            }
        }
    }
}
