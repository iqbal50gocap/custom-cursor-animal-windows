using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace CatCursorFree
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                int wi = Array.IndexOf(args, "--wear");
                if (wi >= 0 && wi + 1 < args.Length) SelfTest.Wear = args[wi + 1];
                if (Array.IndexOf(args, "--restore-cursors") >= 0)
                {
                    Native.SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0);
                    return 0;
                }
                if (Array.IndexOf(args, "--quit") >= 0)
                {
                    IntPtr hwnd = Native.FindWindow(null, "CatCursorFreeOverlay");
                    if (hwnd == IntPtr.Zero) return 1;
                    return Native.PostMessage(hwnd, OverlayForm.WM_APP_QUIT, IntPtr.Zero, IntPtr.Zero) ? 0 : 1;
                }
                int pi = Array.IndexOf(args, "--selftest");
                if (pi >= 0 && pi + 1 < args.Length)
                {
                    string coat = (pi + 2 < args.Length) ? args[pi + 2] : "black";
                    SelfTest.Render(args[pi + 1], coat);
                    return 0;
                }
                int mi = Array.IndexOf(args, "--motion");
                if (mi >= 0 && mi + 1 < args.Length)
                {
                    string coat = (mi + 2 < args.Length) ? args[mi + 2] : "black";
                    SelfTest.Motion(args[mi + 1], coat);
                    return 0;
                }
                int di = Array.IndexOf(args, "--directions");
                if (di >= 0 && di + 2 < args.Length)
                {
                    SelfTest.Directions(args[di + 1], args[di + 2].Split(','));
                    return 0;
                }
                int ci = Array.IndexOf(args, "--closeup");
                if (ci >= 0 && ci + 2 < args.Length)
                {
                    SelfTest.Closeup(args[ci + 1], args[ci + 2].Split(','));
                    return 0;
                }
                int ti = Array.IndexOf(args, "--sound-timeline");
                if (ti >= 0 && ti + 1 < args.Length) return SelfTest.SoundTimeline(args[ti + 1]);
                int cti = Array.IndexOf(args, "--companion-test");
                if (cti >= 0 && cti + 1 < args.Length) return SelfTest.CompanionTest(args[cti + 1]);
                int mdi = Array.IndexOf(args, "--moods");
                if (mdi >= 0 && mdi + 2 < args.Length)
                {
                    SelfTest.Moods(args[mdi + 1], args[mdi + 2].Split(','));
                    return 0;
                }
                int si = Array.IndexOf(args, "--sweep");
                if (si >= 0 && si + 1 < args.Length)
                {
                    string coat = (si + 2 < args.Length) ? args[si + 2] : "black";
                    return SelfTest.Sweep(args[si + 1], coat);
                }
                int shi = Array.IndexOf(args, "--showcase");
                if (shi >= 0 && shi + 1 < args.Length)
                {
                    string coat = (shi + 2 < args.Length) ? args[shi + 2] : "rabbit";
                    SelfTest.Showcase(args[shi + 1], coat);
                    return 0;
                }
                int zi = Array.IndexOf(args, "--zoo");
                if (zi >= 0 && zi + 1 < args.Length)
                {
                    SelfTest.ZooLineup(args[zi + 1]);
                    return 0;
                }
                int bi = Array.IndexOf(args, "--badges");
                if (bi >= 0 && bi + 1 < args.Length)
                {
                    SelfTest.Badges(args[bi + 1]);
                    return 0;
                }
                int ui = Array.IndexOf(args, "--preview-ui");
                if (ui >= 0 && ui + 1 < args.Length)
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Config ucfg = Config.Load();
                    int scroll = 0;
                    if (ui + 2 < args.Length) int.TryParse(args[ui + 2], out scroll);
                    SettingsForm.RenderPreviewBitmap(ucfg, false, args[ui + 1], scroll);
                    return 0;
                }
                int ii = Array.IndexOf(args, "--make-icon");
                if (ii >= 0 && ii + 1 < args.Length)
                {
                    string coat = (ii + 2 < args.Length) ? args[ii + 2] : "black";
                    Renderer.SaveAppIcon(args[ii + 1], Palettes.Get(coat));
                    return 0;
                }
            }

            Dpi.Enable();
            Dpi.Read();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            AppDomain.CurrentDomain.ProcessExit += OnProcessExit;

            bool createdNew;
            Mutex mutex = null;
            try
            {
                // When a MediumPlus (uiAccess) instance already owns the mutex, a standard-integrity launch gets UnauthorizedAccessException.
                mutex = new Mutex(true, "Local\\CatCursorFree_SingleInstance", out createdNew);
            }
            catch (UnauthorizedAccessException)
            {
                return 0;
            }
            using (mutex)
            {
                if (!createdNew) return 0;
                try
                {
                    using (CursorAppContext ctx = new CursorAppContext())
                    {
                        Application.Run(ctx);
                    }
                }
                finally
                {
                    CursorHider.Restore();
                    try { mutex.ReleaseMutex(); }
                    catch (ApplicationException) { }
                }
            }
            return 0;
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ReportFatal(e.Exception);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            CursorHider.Restore();
            Exception ex = e.ExceptionObject as Exception;
            if (ex != null) WriteLog(ex);
        }

        private static void OnProcessExit(object sender, EventArgs e)
        {
            CursorHider.Restore();
        }

        private static void ReportFatal(Exception ex)
        {
            // A crashed overlay must never leave the system cursors blank.
            CursorHider.Restore();
            WriteLog(ex);
            try
            {
                MessageBox.Show("Cat Cursor Free stopped:\n" + ex.Message, "Cat Cursor Free",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException) { }
            Environment.Exit(1);
        }

        private static void WriteLog(Exception ex)
        {
            try
            {
                Directory.CreateDirectory(Config.Dir);
                File.AppendAllText(Path.Combine(Config.Dir, "error.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + ex.ToString() + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    // Offscreen renders driven by the real clip library and engine, used for checking the rig and motion without the overlay.
    internal static class SelfTest
    {
        private const float PI = 3.14159265f;

        private static void Panel(Graphics g, int cx, int cy, int cw, int ch, Pose p, float heading, string coat, string label, Color bg, float sc, Config cfg, float[] view)
        {
            using (SolidBrush pb = new SolidBrush(bg))
                g.FillRectangle(pb, cx + 6, cy + 6, cw - 12, ch - 12);
            bool light = (bg.R + bg.G + bg.B) > 380;
            float offX = (cw - Renderer.CanvasW * sc) * 0.5f;
            float offY = (ch - Renderer.CanvasH * sc) * 0.5f;

            GraphicsState st = g.Save();
            g.SetClip(new Rectangle(cx + 6, cy + 6, cw - 12, ch - 12));
            g.TranslateTransform(cx + offX, cy + offY);
            g.ScaleTransform(sc, sc);
            if (view == null) Renderer.Draw(g, p, heading, cfg);
            else Renderer.Draw(g, p, heading, cfg, view[0], view[1], view[2], view[3]);
            g.Restore(st);

            using (Font f = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (SolidBrush tb = new SolidBrush(light ? Color.FromArgb(60, 60, 72) : Color.FromArgb(228, 231, 240)))
                g.DrawString(label, f, tb, cx + 14, cy + 12);
        }

        public static string Wear = "none";

        private static Config MakeConfig(string coat)
        {
            Config cfg = new Config();
            cfg.Accessory = Wear;
            cfg.Coat = Palettes.Exists(coat) ? coat : "black";
            cfg.Sticker = true;
            cfg.Outline = true;
            cfg.SizePercent = 100;
            return cfg;
        }

        private static int RowIndex(string coat, int i)
        {
            if (coat == "all") return i % Palettes.All.Length;
            return Palettes.Exists(coat) ? -1 : -1;
        }

        private static Color Bg(int i)
        {
            return (i % 2 == 0) ? Color.FromArgb(255, 246, 243, 236) : Color.FromArgb(255, 42, 46, 58);
        }

        // Every clip plus the same idle seen from six headings: walking down the screen must show the face, not a mirror flip.
        public static void Render(string path, string coat)
        {
            int cols = 6, rows = 4;
            int cw = (int)Renderer.CanvasW + 12, ch = (int)Renderer.CanvasH + 12;
            float sc = 1.00f;
            const float hero = -PI / 4f;

            string[] names = new string[]
            {
                "idle", "idle", "idle", "idle", "idle", "idle",
                "walk", "walk", "walk", "walk", "run", "walk",
                "sit", "loading", "lieDown", "sleep", "wake", "roll",
                "pawLeft", "pawRight", "pawBoth", "spinFall", "purr360", "meow"
            };
            float[] ts = new float[]
            {
                0.2f, 0.2f, 0.2f, 0.2f, 0.2f, 0.2f,
                0.15f, 0.4f, 0.25f, 0.25f, 0.25f, 0.25f,
                0.5f, 0.55f, 0.8f, 0.55f, 0.5f, 0.3f,
                0.42f, 0.42f, 0.45f, 0.45f, 0.4f, 0.4f
            };
            float[] heads = new float[]
            {
                0f, 0.45f, PI / 2f, PI, -PI / 2f, hero,
                PI / 2f, PI / 2f, 0f, PI, PI / 2f, -PI / 2f,
                hero, hero, hero, hero, hero, hero,
                hero, hero, hero, hero, hero, hero
            };
            string[] labels = new string[]
            {
                "idle / down", "idle / down-right", "idle / right", "idle / up", "idle / left", "idle / hero",
                "walk / right", "walk / right", "walk / down", "walk / up", "run / right", "walk / left",
                "sit", "loading", "lie down", "sleep", "wake", "roll",
                "paw left", "paw right", "paw both", "spin fall", "purr 360", "meow"
            };

            using (Bitmap bmp = new Bitmap(cols * cw, rows * ch, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(255, 232, 235, 240));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < names.Length; i++)
                {
                    int cx = (i % cols) * cw;
                    int cy = (i / cols) * ch;
                    Config cfg = MakeConfig(coat);
                    int ci = RowIndex(coat, i);
                    if (ci >= 0) cfg.Coat = Palettes.All[ci].Key;
                    Pose p = Clips.Pose(names[i], ts[i], heads[i], Palettes.Get(cfg.Coat).Kind);
                    Panel(g, cx, cy, cw, ch, p, heads[i], cfg.Coat, labels[i], Bg(i), sc, cfg, null);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        // 16-panel reference verification sheet for inspecting species topology, back view, hop/scurry
        // phases, and every interaction pose on a light neutral studio background.
        public static void Showcase(string path, string coat)
        {
            if (!Palettes.Exists(coat)) coat = "rabbit";
            int cols = 4, rows = 4;
            int cw = (int)Renderer.CanvasW + 12, ch = (int)Renderer.CanvasH + 12;
            float sc = 1.00f;
            const float hero = -PI / 4f;
            int kind = Palettes.Get(coat).Kind;
            Config cfg = MakeConfig(coat);
            Color studio = Color.FromArgb(255, 236, 237, 239);

            string[] names = new string[]
            {
                "idle", "idle", "walk", "walk",
                "walk", "walk", "pawLeft", "pawRight",
                "pawBoth", "stretch", "loading", "roll",
                "meow", "purr360", "spinFall", "sleep"
            };
            float[] ts = new float[]
            {
                0.20f, 0.20f, 0.10f, 0.35f,
                0.50f, 0.78f, 0.42f, 0.42f,
                0.22f, 0.25f, 0.55f, 0.30f,
                0.40f, 0.88f, 0.72f, 0.55f
            };
            float[] heads = new float[]
            {
                hero, PI, PI / 2f, PI / 2f,
                PI / 2f, PI / 2f, hero, hero,
                hero, hero, hero, hero,
                hero, 0.15f, hero, hero
            };
            string[] labels = new string[]
            {
                "hero", "back view", "move t=0.10", "move t=0.35",
                "move t=0.50", "move t=0.78", "left click", "right click",
                "middle click", "drag yarn", "load", "scroll",
                "volume", "shake gently", "shake hard (belly)", "rest"
            };

            using (Bitmap bmp = new Bitmap(cols * cw, rows * ch, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(255, 224, 227, 232));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < names.Length; i++)
                {
                    int cx = (i % cols) * cw;
                    int cy = (i / cols) * ch;
                    Pose p = Clips.Pose(names[i], ts[i], heads[i], kind);
                    Panel(g, cx, cy, cw, ch, p, heads[i], coat, labels[i], (i == 10 || i == 13) ? Color.FromArgb(255, 238, 240, 244) : studio, sc, cfg, null);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        // All 36 animals in hero pose on a warm cream studio grid matching the user's zoo lineup.
        public static void ZooLineup(string path)
        {
            int cols = 6, rows = (Palettes.All.Length + cols - 1) / cols;
            int cw = 210, ch = 166;
            const float hero = -PI / 4f;
            Color bg = Color.FromArgb(255, 243, 241, 229);
            using (Bitmap bmp = new Bitmap(cols * cw, rows * ch, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            using (Font f = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(72, 68, 62)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                g.Clear(bg);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < Palettes.All.Length; i++)
                {
                    Palette pal = Palettes.All[i];
                    int cx = (i % cols) * cw;
                    int cy = (i / cols) * ch;
                    Config cfg = MakeConfig(pal.Key);
                    Pose p = Clips.Pose("idle", 0.2f, hero, pal.Kind);
                    GraphicsState st = g.Save();
                    g.TranslateTransform(cx + cw * 0.5f - Renderer.HotX * 0.92f, cy + ch * 0.62f - Renderer.HotY * 0.92f);
                    g.ScaleTransform(0.92f, 0.92f);
                    Renderer.Draw(g, p, hero, cfg);
                    g.Restore(st);
                    g.DrawString(pal.Label, f, tb, new RectangleF(cx + 4, cy + ch - 26, cw - 8, 22), sf);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        // All 36 circular avatar badges arranged in an 8-column grid matching the Settings picker.
        public static void Badges(string path)
        {
            int cols = 8, rows = (Palettes.All.Length + cols - 1) / cols;
            int cell = 64, gap = 12, pad = 20;
            int w = pad * 2 + cols * cell + (cols - 1) * gap;
            int h = pad * 2 + rows * (cell + 18) + (rows - 1) * gap;
            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            using (Font f = new Font("Segoe UI", 8f, FontStyle.Regular))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(72, 68, 62)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                g.Clear(Color.White);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                for (int i = 0; i < Palettes.All.Length; i++)
                {
                    Palette pal = Palettes.All[i];
                    int x = pad + (i % cols) * (cell + gap);
                    int y = pad + (i / cols) * (cell + 18 + gap);
                    using (SolidBrush plate = new SolidBrush(Color.FromArgb(239, 236, 226)))
                        g.FillEllipse(plate, x + 2, y + 2, cell - 4, cell - 4);
                    using (Bitmap icon = Renderer.RenderAppIconBitmap(96, pal))
                        g.DrawImage(icon, new Rectangle(x + 7, y + 7, cell - 14, cell - 14));
                    if (i == 0)
                    {
                        using (Pen ring = new Pen(Color.FromArgb(222, 154, 40), 3.0f))
                            g.DrawEllipse(ring, x + 1.5f, y + 1.5f, cell - 3f, cell - 3f);
                    }
                    g.DrawString(pal.Key, f, tb, new RectangleF(x - 4, y + cell + 1, cell + 8, 16), sf);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        private sealed class Shot
        {
            public string Label;
            public Pose P;
            public float Heading;
            public bool Marker;
            public float RootX, RootZ, PtrX, PtrZ;
        }

        private static float Lerp(float a, float b, float u) { return a + (b - a) * u; }

        // Pointer position along the scripted path, in engine pixels.
        private static void PathPoint(float t, out float x, out float y)
        {
            if (t < 0.6f) { x = 640f; y = 400f; return; }
            if (t < 1.3f) { float u = (t - 0.6f) / 0.7f; x = Lerp(640f, 960f, u); y = 400f; return; }
            if (t < 2.1f) { float u = (t - 1.3f) / 0.8f; x = 960f; y = Lerp(400f, 700f, u); return; }
            if (t < 2.9f) { float u = (t - 2.1f) / 0.8f; x = 960f; y = Lerp(700f, 340f, u); return; }
            if (t < 3.5f) { float u = (t - 2.9f) / 0.6f; x = Lerp(960f, 1160f, u); y = 340f; return; }
            if (t < 3.9f) { float u = (t - 3.5f) / 0.4f; x = Lerp(1160f, 880f, u); y = 340f; return; }
            if (t < 6.2f) { x = 880f; y = 340f; return; }
            if (t < 6.9f) { float u = (t - 6.2f) / 0.7f; x = Lerp(880f, 1000f, u); y = Lerp(340f, 480f, u); return; }
            x = 1000f; y = 480f;
        }

        private static void AddShot(List<Shot> shots, string label, CatEngine eng, float scale, bool marker)
        {
            Shot s = new Shot();
            s.Label = label; s.P = eng.Pose.Clone(); s.Heading = eng.Heading; s.Marker = marker;
            s.RootX = eng.RootX; s.RootZ = eng.RootZ;
            s.PtrX = eng.PointerX / scale; s.PtrZ = eng.PointerY / (scale * Renderer.SE);
            shots.Add(s);
        }

        // Ten frames from one continuous scripted session run through CatEngine.
        public static void Motion(string path, string coat)
        {
            if (!Palettes.Exists(coat)) coat = "black";
            int cols = 5, rows = 2;
            int cw = (int)Renderer.CanvasW + 12, ch = (int)Renderer.CanvasH + 12;
            float sc = 1.00f;

            Palette spal = Palettes.Get(coat);
            CatEngine eng = new CatEngine(spal.Kind, spal.Style);
            eng.SetBounds(1280f, 800f);
            eng.SetSleepAfter(3.2f);
            float p0x, p0y;
            PathPoint(0f, out p0x, out p0y);
            eng.SetPointer(p0x, p0y, 0f);
            eng.SetScale(1.15f);

            List<Shot> shots = new List<Shot>();
            bool swat = false, grip = false, roll = false;
            bool sit = false, lie = false;
            float sitT = 0f, lieT = 0f, sleepT = 0f;

            const float dt = 1f / 60f;
            float t = 0f;
            while (t < 15f && shots.Count < 10)
            {
                t += dt;
                float px, py;
                PathPoint(t, out px, out py);
                float tMs = t * 1000f;
                eng.SetPointer(px, py, tMs);
                if (!swat && t >= 4.05f) { eng.Press("left"); swat = true; }
                bool gripNow = t >= 4.55f && t < 5.35f;
                eng.SetGrip(gripNow, 0f, 0f);
                if (!grip && gripNow) grip = true;
                if (t >= 5.9f && t < 5.9f + dt)
                {
                    eng.Scroll(0f, -120f); eng.Scroll(0f, -120f); eng.Scroll(0f, -120f);
                }
                eng.UpdateAt(dt, tMs);

                if (shots.Count == 0 && t >= 1.02f) AddShot(shots, "walk right", eng, 1.15f, false);
                else if (shots.Count == 1 && t >= 1.72f) AddShot(shots, "walk down", eng, 1.15f, false);
                else if (shots.Count == 2 && t >= 2.52f) AddShot(shots, "walk up", eng, 1.15f, false);
                else if (shots.Count == 3 && t >= 3.74f) AddShot(shots, "reversal", eng, 1.15f, false);
                else if (shots.Count == 4 && t >= 4.05f + 0.17f) AddShot(shots, "swat", eng, 1.15f, true);
                else if (shots.Count == 5 && t >= 5.15f) AddShot(shots, "grip", eng, 1.15f, true);
                else if (shots.Count == 6 && !roll && t >= 6.02f) { AddShot(shots, "scroll roll", eng, 1.15f, false); roll = true; }
                else if (shots.Count == 7 && t > 7.1f)
                {
                    if (eng.Clip == "sit" && eng.State == "sit") { sitT += dt; if (sitT > 0.45f) { AddShot(shots, "sit", eng, 1.15f, false); sit = true; } }
                }
                else if (shots.Count == 8 && sit)
                {
                    if (eng.Clip == "lieDown") { lieT += dt; if (lieT > 0.9f) { AddShot(shots, "lie down", eng, 1.15f, false); lie = true; } }
                }
                else if (shots.Count == 9 && sit && lie)
                {
                    if (eng.Clip == "sleep") { sleepT += dt; if (sleepT > 1.0f) AddShot(shots, "sleep", eng, 1.15f, false); }
                }
            }

            using (Bitmap bmp = new Bitmap(cols * cw, rows * ch, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(255, 232, 235, 240));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < shots.Count && i < cols * rows; i++)
                {
                    int cx = (i % cols) * cw;
                    int cy = (i / cols) * ch;
                    Shot s = shots[i];
                    s.P.Marker = s.Marker;
                    s.P.MarkerStyle = "paw";
                    s.P.MarkerColor = Color.FromArgb(255, 200, 61);
                    Config cfg = MakeConfig(coat);
                    Panel(g, cx, cy, cw, ch, s.P, s.Heading, coat, s.Label, Color.FromArgb(255, 233, 234, 236), sc, cfg,
                        new float[] { s.RootX, s.RootZ, s.PtrX, s.PtrZ });
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        // One row per coat, one column per travel direction, each frame taken mid-chase from the real engine.
        public static void Directions(string path, string[] coats)
        {
            string[] labels = new string[] { "right", "down-right", "down", "down-left", "left", "up-left", "up", "up-right" };
            const int cw = 150, ch = 140;
            const float dt = 1f / 60f;
            using (Bitmap bmp = new Bitmap(labels.Length * cw, coats.Length * ch, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            using (Font f = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(60, 60, 72)))
            {
                g.Clear(Color.FromArgb(255, 233, 234, 236));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int row = 0; row < coats.Length; row++)
                {
                    Config cfg = MakeConfig(coats[row]);
                    Palette pal = Palettes.Get(cfg.Coat);
                    for (int d = 0; d < labels.Length; d++)
                    {
                        float ux = (float)Math.Cos(d * PI / 4f), uy = (float)Math.Sin(d * PI / 4f);
                        CatEngine eng = new CatEngine(pal.Kind, pal.Style);
                        eng.SetBounds(2000f, 2000f);
                        eng.SetFollowSpeed(64);
                        eng.SetPointer(1000f, 1000f, 0f);
                        for (float t = dt; t <= 1.85f; t += dt)
                        {
                            float s = Math.Max(0f, t - 0.5f) * 170f;
                            eng.SetPointer(1000f + ux * s, 1000f + uy * s, t * 1000f);
                            eng.UpdateAt(dt, t * 1000f);
                        }
                        GraphicsState st = g.Save();
                        g.SetClip(new Rectangle(d * cw, row * ch, cw, ch));
                        g.TranslateTransform(d * cw + cw * 0.5f - Renderer.HotX, row * ch + ch * 0.66f - Renderer.HotY);
                        Renderer.Draw(g, eng.Pose, eng.Heading, cfg, eng.RootX, eng.RootZ, eng.RootX, eng.RootZ);
                        g.Restore(st);
                        g.DrawString(pal.Key + "  " + labels[d], f, tb, d * cw + 4, row * ch + 3);
                        using (Pen ap = new Pen(Color.FromArgb(150, 220, 80, 60), 2f))
                        {
                            ap.EndCap = LineCap.ArrowAnchor;
                            float ax = d * cw + cw - 18f, ay = row * ch + 18f;
                            g.DrawLine(ap, ax - ux * 9f, ay - uy * 9f, ax + ux * 9f, ay + uy * 9f);
                        }
                    }
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        // Large views for judging drawing detail: front, hero, side, back, mid-call and asleep.
        public static void Closeup(string path, string[] coats)
        {
            string[] clips = new string[] { "idle", "idle", "walk", "idle", "meow", "sleep" };
            float[] ts = new float[] { 0.02f, 0.02f, 0.30f, 0.02f, 0.40f, 0.5f };
            float[] heads = new float[] { 0f, -PI / 4f, -PI / 2f, PI, -PI / 4f, -PI / 4f };
            const int cw = 230, ch = 240;
            const float zoom = 2.1f;
            using (Bitmap bmp = new Bitmap(clips.Length * cw, coats.Length * ch, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            using (Font f = new Font("Segoe UI", 9f, FontStyle.Bold))
            {
                g.Clear(Color.FromArgb(255, 222, 226, 232));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int row = 0; row < coats.Length; row++)
                {
                    Config cfg = MakeConfig(coats[row]);
                    Palette pal = Palettes.Get(cfg.Coat);
                    for (int i = 0; i < clips.Length; i++)
                    {
                        Pose p = Clips.Pose(clips[i], ts[i], heads[i], pal.Kind);
                        GraphicsState st = g.Save();
                        g.SetClip(new Rectangle(i * cw, row * ch, cw, ch));
                        g.TranslateTransform(i * cw + cw * 0.5f, row * ch + ch * 0.86f);
                        g.ScaleTransform(zoom, zoom);
                        g.TranslateTransform(-Renderer.HotX, -Renderer.HotY);
                        Renderer.Draw(g, p, heads[i], cfg);
                        g.Restore(st);
                    }
                    g.DrawString(pal.Key, f, Brushes.Black, 6, row * ch + 4);
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        // Mood and speech-bubble views from the real engine: normal, sleepy, yawning, weak, then a reminder in
        // the open, against the top right corner and against the bottom left.
        public static void Moods(string path, string[] coats)
        {
            const int cw = 230, ch = 240, cols = 7;
            const float zoom = 1.6f, dt = 1f / 60f;
            using (Bitmap bmp = new Bitmap(cols * cw, coats.Length * ch, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(255, 222, 226, 232));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int row = 0; row < coats.Length; row++)
                {
                    Config cfg = MakeConfig(coats[row]);
                    Palette pal = Palettes.Get(cfg.Coat);
                    for (int i = 0; i < cols; i++)
                    {
                        CatEngine eng = new CatEngine(pal.Kind, pal.Style);
                        eng.SetBounds(2000f, 2000f);
                        eng.SetSleepEnabled(false);
                        eng.SetMood(i == 1 || i == 2, i == 3);
                        eng.SetPointer(1000f, 1000f, 0f);
                        Pose pose = eng.Pose;
                        for (float t = dt; t < (i == 2 ? 60f : 5f); t += dt)
                        {
                            eng.UpdateAt(dt, t * 1000f);
                            pose = eng.Pose;
                            if (i == 2 && pose.MouthOpen > 0.8f) break;
                        }
                        // the cell is the screen; the pet stands in the middle or pushed into a corner
                        float px = i == 5 ? cw - 45f : i == 6 ? 45f : cw * 0.5f, py = i == 5 ? 70f : ch * 0.80f;
                        if (i >= 4)
                        {
                            PetNote note = new PetNote();
                            note.Text = i == 5 ? "Battery at 18%\nI could use a charger..." : "Time for a break!\n45 minutes on screen";
                            note.View = new RectangleF(eng.RootX - px / zoom, eng.RootZ * Renderer.SE - py / zoom, cw / zoom, ch / zoom);
                            pose.Note = note;
                        }
                        GraphicsState st = g.Save();
                        g.SetClip(new Rectangle(i * cw, row * ch, cw, ch));
                        g.TranslateTransform(i * cw + px, row * ch + py);
                        g.ScaleTransform(zoom, zoom);
                        g.TranslateTransform(-Renderer.HotX, -Renderer.HotY);
                        Renderer.Draw(g, pose, eng.Heading, cfg, eng.RootX, eng.RootZ, eng.RootX, eng.RootZ);
                        g.Restore(st);
                        g.DrawRectangle(Pens.White, i * cw, row * ch, cw - 1, ch - 1);
                    }
                }
                bmp.Save(path, ImageFormat.Png);
            }
        }

        // Rules without a window: reminders, rotation, seasons, moods, fullscreen geometry, volumes and the ini file.
        // Returns 1 and lists the failures when anything is off.
        public static int CompanionTest(string path)
        {
            List<string> bad = new List<string>();
            int checks = 0;
            Action<bool, string> check = delegate(bool ok, string what) { checks++; if (!ok) bad.Add(what); };

            BreakTimer b = new BreakTimer();
            Func<double, double, string> run = delegate(double minutes, double idle)
            {
                string said = null;
                for (int i = 0; i < (int)(minutes * 60); i++) { string s = b.Step(1.0, idle); if (s != null) said = s; }
                return said;
            };
            check(run(200, 0) == null, "off mode speaks");
            b.Configure("break", 45);
            check(run(44.9, 0) == null, "break too early");
            check(run(0.2, 0) != null, "break missing at 45 min");
            check(run(44, 0) == null, "break repeats too early");
            check(run(1, 400) == null && run(44.9, 0) == null, "time away did not count as a break");
            b.Configure("pomodoro", 45);
            for (int round = 1; round <= 5; round++)
            {
                check(run(24.9, 0) == null, "focus ends early, round " + round);
                string s = run(0.2, 0);
                check(s != null && s.StartsWith("Break") && s.Contains(round == 4 ? "15 min" : "5 min") && (round == 4 || !s.Contains("15 min")), "wrong break, round " + round + ": " + s);
                double rest = round == 4 ? 15 : 5;
                check(run(rest - 0.3, 0) == null, "break ends early, round " + round);
                check(run(3, 120) == null, "calls an empty chair, round " + round);
                string back = b.Step(1.0, 0);
                check(back != null && back.StartsWith("Back"), "focus does not resume, round " + round);
            }

            Random rng = new Random(7);
            List<string> fav = new List<string>(new string[] { "fox", "owl", "cow" });
            string cur = "fox";
            for (int i = 0; i < 200; i++)
            {
                string next = PetRotation.Next(fav, cur, rng);
                check(next != cur && fav.Contains(next), "rotation gave " + next);
                cur = next;
            }
            check(PetRotation.Next(new List<string>(new string[] { "fox" }), "fox", rng) == "fox", "single favorite must stay");
            check(PetRotation.Next(new List<string>(), "fox", rng) != "fox", "rotation without favorites stuck");

            check(PetMood.IsNight(new DateTime(2030, 1, 1, 23, 0, 0)) && PetMood.IsNight(new DateTime(2030, 1, 1, 4, 59, 0))
                && !PetMood.IsNight(new DateTime(2030, 1, 1, 5, 0, 0)) && !PetMood.IsNight(new DateTime(2030, 1, 1, 21, 59, 0)), "night hours");
            check(PetMood.IsWeak(0.2f, true) && !PetMood.IsWeak(0.21f, true) && !PetMood.IsWeak(0.1f, false) && !PetMood.IsWeak(2.55f, true), "battery rule");

            for (int m = 1; m <= 12; m++)
                check(!Wardrobe.Exists(Wardrobe.Resolve("season", new DateTime(2030, m, 15))) || m == 1 || m == 11, "season month " + m);
            check(Wardrobe.Resolve("hat", new DateTime(2030, 8, 17)) == "hat", "fixed accessory changed by season");

            Rectangle screen = new Rectangle(0, 0, 1920, 1080);
            check(Native.FillsScreen(screen, screen, false), "borderless game");
            check(!Native.FillsScreen(new Rectangle(-8, -8, 1936, 1096), screen, true), "maximized window");
            check(!Native.FillsScreen(new Rectangle(0, 0, 1920, 1040), screen, false), "window above the taskbar");

            Config c = new Config();
            c.ClickVolume = 10; c.VoiceVolume = 0; c.SleepVolume = 55; c.QuietFullscreen = false; c.Moods = false; c.Accessory = "scarf";
            c.Favorites = fav; c.RotateMode = "daily"; c.RotateMinutes = 90; c.RotatedOn = "2030-01-01"; c.BreakMode = "pomodoro"; c.BreakMinutes = 60;
            Config r = new Config();
            r.Read(c.Lines());
            check(string.Join("|", r.Lines()) == string.Join("|", c.Lines()), "ini round trip");
            check(string.Join("|", c.Clone().Lines()) == string.Join("|", c.Lines()), "clone");
            r = new Config();
            r.Read(new string[] { "Accessory=cape", "Favorites=fox,,dragon,fox,OWL", "BreakMinutes=5", "ClickVolume=900", "RotateMode=x" });
            check(r.Accessory == "none" && string.Join(",", r.Favorites.ToArray()) == "fox,owl" && r.BreakMinutes == 15 && r.ClickVolume == 100 && r.RotateMode == "off", "bad ini values");

            string heard = "";
            float at = 0f;
            DateTime start = new DateTime(2031, 1, 1);
            SoundFx.Clock = delegate { return start.AddSeconds(at); };
            SoundFx.Trace = delegate(string name, double sec) { heard += name + " "; };
            SoundFx.Apply(c);
            Palette cat = Palettes.Get("black"), fish = Palettes.Get("shark");
            SoundFx.PlayMeow(true, cat); SoundFx.PlayPurr(cat); SoundFx.PlayWake(cat);
            check(heard == "", "muted voice still plays: " + heard);
            SoundFx.PlayClick(); at += 5f; SoundFx.PlaySleepBreath(cat); at += 5f; SoundFx.PlayPat("left", fish);
            check(heard.Contains("ui_click") && heard.Contains("breath") && heard.Contains("bubble"), "clicks or sleep went silent: " + heard);
            c.VoiceVolume = 100; c.ClickVolume = 0; c.SleepVolume = 0; heard = ""; at += 10f;
            SoundFx.Apply(c);
            SoundFx.PlayClick(); SoundFx.PlayScroll(); SoundFx.PlayPat("left", fish); SoundFx.PlaySleepIn(cat); SoundFx.PlaySleepBreath(fish);
            check(heard == "", "muted clicks or sleep still play: " + heard);
            SoundFx.PlayMeow(true, cat);
            check(heard.Contains("cat"), "voice went silent: " + heard);
            SoundFx.Trace = null;

            File.WriteAllText(path, "checks=" + checks + " failed=" + bad.Count + Environment.NewLine + string.Join(Environment.NewLine, bad.ToArray()));
            return bad.Count == 0 ? 0 : 1;
        }

        // Runs every coat through walk, settle, sleep and wake at several sleep delays on a virtual clock and
        // logs what the sound layer plays. Returns 1 if two sounds overlap or a coat never breathes.
        public static int SoundTimeline(string path)
        {
            const float dt = 1f / 60f;
            System.Text.StringBuilder log = new System.Text.StringBuilder();
            int overlaps = 0, silent = 0, runs = 0;
            float[] delays = new float[] { 0.6f, 1f, 1.5f, 2f, 3.2f, 5f, 8f };
            DateTime start = new DateTime(2030, 1, 1);
            for (int c = 0; c < Palettes.All.Length; c++)
            {
                Palette pal = Palettes.All[c];
                for (int d = 0; d < delays.Length; d++)
                {
                    start = start.AddMinutes(5);
                    DateTime runStart = start;
                    float t = 0f, wakeAt = float.MaxValue;
                    double busyUntil = 0.0;
                    bool breathed = false;
                    string line = "";
                    SoundFx.Clock = delegate { return runStart.AddSeconds(t); };
                    SoundFx.Trace = delegate(string name, double sec)
                    {
                        // waking is meant to cut the breathing short
                        bool clash = t < busyUntil - 0.001 && t < wakeAt;
                        if (clash) overlaps++;
                        if (name.IndexOf("breath") >= 0 || name.IndexOf("bubble:idle") >= 0) breathed = true;
                        line += string.Format(System.Globalization.CultureInfo.InvariantCulture, "  {0:0.00}-{1:0.00} {2}{3}", t, t + sec, name, clash ? " OVERLAP" : "");
                        busyUntil = t + sec;
                    };
                    CatEngine eng = new CatEngine(pal.Kind, pal.Style);
                    eng.SetBounds(1280f, 800f);
                    eng.SetSleepAfter(delays[d]);
                    eng.SetPointer(600f, 400f, 0f);
                    PetVoice voice = new PetVoice();
                    float slept = 0f;
                    while (t < 22f)
                    {
                        t += dt;
                        if (t < 1f) eng.SetPointer(600f + 200f * t, 400f - 120f * t, t * 1000f);
                        if (eng.Clip == "sleep") slept += dt;
                        if (slept > 1.2f && wakeAt == float.MaxValue) wakeAt = t;
                        if (t >= wakeAt && t < wakeAt + 0.5f) eng.SetPointer(800f - 300f * (t - wakeAt), 280f, t * 1000f);
                        eng.UpdateAt(dt, t * 1000f);
                        voice.Step(eng.State, eng.Clip, t * 1000f, pal, true);
                        if (t > wakeAt + 0.6f) break;
                    }
                    runs++;
                    if (!breathed) silent++;
                    log.AppendLine(pal.Key + " sleep=" + delays[d].ToString(System.Globalization.CultureInfo.InvariantCulture) + line);
                }
            }
            SoundFx.Trace = null;
            string head = "runs=" + runs + " overlaps=" + overlaps + " never_breathed=" + silent;
            File.WriteAllText(path, head + Environment.NewLine + log.ToString());
            return overlaps == 0 && silent == 0 ? 0 : 1;
        }

        // Stress pass for the overlay canvas: violent horizontal and vertical sweeps followed by teleport
        // jumps, rendered 1:1 through the real engine every frame. Any non-transparent pixel touching the
        // bitmap border means the cat got clipped; the returned exit code is 1 in that case.
        public static int Sweep(string path, string coat)
        {
            if (!Palettes.Exists(coat)) coat = "black";
            int w = (int)Renderer.CanvasW, h = (int)Renderer.CanvasH;
            int cols = 5, rows = 2;
            int cw = w + 12, ch = h + 12;
            float sc = 1.00f;

            Palette spal = Palettes.Get(coat);
            CatEngine eng = new CatEngine(spal.Kind, spal.Style);
            eng.SetBounds(1280f, 800f);
            eng.SetSleepAfter(3.2f);
            eng.SetScale(1.0f);

            const float dt = 1f / 60f;
            float[] grabT = new float[] { 0.74f, 0.83f, 0.92f, 1.01f, 1.10f, 2.30f, 3.32f, 3.52f, 4.26f, 4.46f };
            string[] grabL = new string[]
            {
                "fast right", "reverse", "fast left", "reverse", "tow max",
                "revolving sweep", "vertical up", "vertical down", "jump dash", "jump dash 2"
            };
            List<Shot> shots = new List<Shot>();
            int nextGrab = 0;
            int frames = 0, clips = 0, missing = 0;
            float maxL = 0f, maxR = 0f, maxT = 0f, maxB = 0f;
            float nextMeow = 0.70f;
            bool swat1 = false, swat2 = false;

            float lastX = 640f, lastY = 400f;
            float prevSeenX = float.NaN, prevSeenY = float.NaN;
            eng.SetPointer(lastX, lastY, 0f);
            prevSeenX = lastX; prevSeenY = lastY;

            Config cfg = MakeConfig(coat);
            System.Text.StringBuilder diag = new System.Text.StringBuilder();
            Bitmap probe = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            Graphics pg = Graphics.FromImage(probe);
            pg.SmoothingMode = SmoothingMode.AntiAlias;
            pg.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Rectangle rect = new Rectangle(0, 0, w, h);
            byte[] buf = new byte[0];

            float t = 0f;
            while (t < 5.8f)
            {
                t += dt;
                float x = lastX, y = lastY;
                bool moving = false;
                if (t >= 0.6f && t < 3.0f)
                {
                    x = 640f + 450f * (float)Math.Sin((t - 0.6f) * 6.2831853f / 0.36f);
                    y = 400f; moving = true;
                }
                else if (t >= 3.0f && t < 4.0f)
                {
                    x = 640f;
                    y = 400f + 240f * (float)Math.Sin((t - 3.0f) * 6.2831853f / 0.5f);
                    moving = true;
                }
                else if (t >= 4.15f && t < 4.16f) { x = 1220f; y = 700f; moving = true; }
                else if (t >= 4.35f && t < 4.36f) { x = 60f; y = 80f; moving = true; }
                else if (t >= 4.55f && t < 4.56f) { x = 1180f; y = 120f; moving = true; }
                else if (t >= 4.75f && t < 4.76f) { x = 100f; y = 720f; moving = true; }

                if (moving)
                {
                    lastX = x; lastY = y;
                    if (x != prevSeenX || y != prevSeenY)
                    {
                        eng.SetPointer(x, y, t * 1000f);
                        prevSeenX = x; prevSeenY = y;
                    }
                }

                if (t >= nextMeow) { eng.Meow(1f); nextMeow = t + 0.90f; }
                if (!swat1 && t >= 2.0f) { eng.Press("left"); swat1 = true; }
                if (!swat2 && t >= 3.15f) { eng.Press("right"); swat2 = true; }

                eng.UpdateAt(dt, t * 1000f);
                frames++;

                pg.Clear(Color.Transparent);
                GraphicsState st = pg.Save();
                Renderer.Draw(pg, eng.Pose, eng.Heading, cfg, eng.RootX, eng.RootZ, eng.RootX, eng.RootZ);
                pg.Restore(st);

                BitmapData bd = probe.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                int stride = bd.Stride;
                if (buf.Length != stride * h) buf = new byte[stride * h];
                Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
                probe.UnlockBits(bd);

                int minX = w, minY = h, maxX = -1, maxY = -1;
                for (int py = 0; py < h; py++)
                {
                    int row = py * stride;
                    for (int px = 0; px < w; px++)
                    {
                        if (buf[row + px * 4 + 3] > 8)
                        {
                            if (px < minX) minX = px;
                            if (px > maxX) maxX = px;
                            if (py < minY) minY = py;
                            if (py > maxY) maxY = py;
                        }
                    }
                }
                if (maxX < 0)
                {
                    // Nothing drawn at all: the cat left the overlay bitmap entirely (worse than an edge clip).
                    missing++;
                }
                else
                {
                    float l = Renderer.HotX - minX, r = maxX + 1 - Renderer.HotX;
                    float tt = Renderer.HotY - minY, b = maxY + 1 - Renderer.HotY;
                    if (l > maxL) maxL = l;
                    if (r > maxR) maxR = r;
                    if (tt > maxT) maxT = tt;
                    if (b > maxB) maxB = b;
                    if (minX <= 0 || minY <= 0 || maxX >= w - 1 || maxY >= h - 1)
                    {
                        clips++;
                        if (clips <= 40)
                            diag.AppendLine(string.Format(
                                System.Globalization.CultureInfo.InvariantCulture,
                                "clip t={0:0.000} bbox=[{1},{2},{3},{4}] root=({5:0.0},{6:0.0}) ptr=({7:0.0},{8:0.0}) yaw={9:0.00} state={10}/{11}",
                                t, minX, maxX, minY, maxY, eng.RootX, eng.RootZ, eng.PointerX, eng.PointerY,
                                eng.Heading, eng.State, eng.Clip));
                    }
                }

                if (nextGrab < grabT.Length && t >= grabT[nextGrab])
                {
                    AddShot(shots, grabL[nextGrab], eng, 1.0f, false);
                    diag.AppendLine(string.Format(
                        System.Globalization.CultureInfo.InvariantCulture,
                        "shot t={0:0.000} {1} root=({2:0.0},{3:0.0}) ptr=({4:0.0},{5:0.0}) yaw={6:0.00}",
                        t, grabL[nextGrab], eng.RootX, eng.RootZ, eng.PointerX, eng.PointerY, eng.Heading));
                    nextGrab++;
                }
            }
            pg.Dispose();
            probe.Dispose();

            string summary = string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "sweep: frames={0} clipped={1} missing={2} maxL={3:0.0}/{4} maxR={5:0.0}/{6} maxT={7:0.0}/{8} maxB={9:0.0}/{10}",
                frames, clips, missing, maxL, Renderer.HotX, maxR, Renderer.CanvasW - Renderer.HotX,
                maxT, Renderer.HotY, maxB, Renderer.CanvasH - Renderer.HotY);
            // winexe has no console, so the summary lands next to the image for the CLI check.
            try { File.WriteAllText(path + ".txt", summary + Environment.NewLine + diag.ToString()); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            using (Bitmap bmp = new Bitmap(cols * cw, rows * ch, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(255, 232, 235, 240));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < shots.Count && i < cols * rows; i++)
                {
                    int cx = (i % cols) * cw;
                    int cy = (i / cols) * ch;
                    Shot s = shots[i];
                    Config scfg = MakeConfig(coat);
                    Panel(g, cx, cy, cw, ch, s.P, s.Heading, coat, s.Label, Color.FromArgb(255, 233, 234, 236), sc, scfg,
                        new float[] { s.RootX, s.RootZ, s.PtrX, s.PtrZ });
                }
                bmp.Save(path, ImageFormat.Png);
            }
            return (clips == 0 && missing == 0) ? 0 : 1;
        }
    }
}
