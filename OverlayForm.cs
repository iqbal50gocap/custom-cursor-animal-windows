using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace CatCursorFree
{
    internal sealed class OverlayForm : Form
    {
        public const int HotkeyId = 0xB001;
        public const int WM_APP_QUIT = 0x8001;
        public Action HotkeyCallback;
        public Action QuitCallback;

        private Bitmap _bmp;
        private Graphics _g;
        private int _bw;
        private int _bh;
        private IntPtr _stuckBlocker = IntPtr.Zero;
        private int _stuckUntilTick;
        private bool _cleared;

        public OverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-32000, -32000);
            Size = new Size(1, 1);
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            Text = "CatCursorFreeOverlay";
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                cp.ExStyle |= 0x00080000; // WS_EX_LAYERED
                cp.ExStyle |= 0x00000020; // WS_EX_TRANSPARENT (click-through)
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                cp.ExStyle |= 0x00000008; // WS_EX_TOPMOST
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Allow --quit and normal WM_CLOSE from standard-integrity processes when running with uiAccess="true".
            try
            {
                Native.ChangeWindowMessageFilterEx(Handle, (uint)WM_APP_QUIT, Native.MSGFLT_ALLOW, IntPtr.Zero);
                Native.ChangeWindowMessageFilterEx(Handle, Native.WM_CLOSE, Native.MSGFLT_ALLOW, IntPtr.Zero);
            }
            catch (EntryPointNotFoundException) { }
            EnsureTopmost();
        }

        // SetWindowPos(HWND_TOPMOST) is a no-op for a window that is already topmost, so any same-band topmost
        // window opened afterwards (a context menu, a shell popup) sits above the overlay. Dropping out of the
        // topmost band and re-entering it moves the overlay back to the head of its band without taking focus.
        // Band filtering avoids thrashing against band-16 system tool windows that cannot be reordered below us.
        public void EnsureTopmost()
        {
            if (!IsHandleCreated) return;
            IntPtr blocker = FindSameBandTopmostAbove();
            if (blocker == IntPtr.Zero)
            {
                _stuckBlocker = IntPtr.Zero;
                return;
            }
            if (blocker == _stuckBlocker && (Environment.TickCount - _stuckUntilTick) < 0) return;

            uint flags = Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_NOOWNERZORDER;
            Native.SetWindowPos(Handle, Native.HWND_NOTOPMOST, 0, 0, 0, 0, flags);
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0, flags);

            IntPtr still = FindSameBandTopmostAbove();
            if (still == blocker)
            {
                _stuckBlocker = blocker;
                _stuckUntilTick = Environment.TickCount + 500;
            }
            else
            {
                _stuckBlocker = IntPtr.Zero;
            }
        }

        private IntPtr FindSameBandTopmostAbove()
        {
            uint myBand = Native.WindowBand(Handle);
            IntPtr h = Native.GetTopWindow(IntPtr.Zero);
            int guard = 0;
            while (h != IntPtr.Zero && h != Handle && guard++ < 2048)
            {
                if (Native.IsWindowVisible(h) && Native.IsTopmost(h) && !Native.IsCloaked(h))
                {
                    if (myBand != 0)
                    {
                        uint b = Native.WindowBand(h);
                        if (b != 0 && b != myBand)
                        {
                            h = Native.GetWindow(h, Native.GW_HWNDNEXT);
                            continue;
                        }
                    }
                    return h;
                }
                h = Native.GetWindow(h, Native.GW_HWNDNEXT);
            }
            return IntPtr.Zero;
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                if (HotkeyCallback != null) HotkeyCallback();
                return;
            }
            if (m.Msg == WM_APP_QUIT)
            {
                // Defer shutdown until WndProc returns; disposing the form inside its own message handler is unsafe.
                if (QuitCallback != null && IsHandleCreated) BeginInvoke(QuitCallback);
                return;
            }
            base.WndProc(ref m);
        }

        public void ApplyCaptureAffinity(bool hide)
        {
            if (!hide || !IsHandleCreated) return;
            // WDA_EXCLUDEFROMCAPTURE needs Windows 10 2004+; older builds ignore it.
            Native.SetWindowDisplayAffinity(Handle, Native.WDA_EXCLUDEFROMCAPTURE);
        }

        private void EnsureSurface(int w, int h)
        {
            if (_bmp != null && _bw == w && _bh == h) return;
            if (_g != null) { _g.Dispose(); _g = null; }
            if (_bmp != null) { _bmp.Dispose(); _bmp = null; }
            _bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            _g = Graphics.FromImage(_bmp);
            _g.SmoothingMode = SmoothingMode.AntiAlias;
            _g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            _g.CompositingQuality = CompositingQuality.HighQuality;
            _g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            _bw = w;
            _bh = h;
        }

        public void RenderFrame(Pose pose, float heading, float scale, float anchorX, float anchorY, float rootX, float rootZ, float ptrX, float ptrZ, Config cfg)
        {
            if (!IsHandleCreated) return;
            int w = (int)Math.Ceiling(Renderer.CanvasW * scale);
            int h = (int)Math.Ceiling(Renderer.CanvasH * scale);
            if (w < 1) w = 1;
            if (h < 1) h = 1;
            EnsureSurface(w, h);
            _g.Clear(Color.Transparent);
            System.Drawing.Drawing2D.GraphicsState state = _g.Save();
            _g.ScaleTransform(scale, scale);
            Renderer.Draw(_g, pose, heading, cfg, rootX, rootZ, ptrX, ptrZ);
            _g.Restore(state);

            Native.POINT dst = new Native.POINT();
            dst.X = (int)Math.Round(anchorX - Renderer.HotX * scale);
            dst.Y = (int)Math.Round(anchorY - Renderer.HotY * scale);
            Native.SIZE size = new Native.SIZE();
            size.cx = w;
            size.cy = h;
            Native.POINT src = new Native.POINT();

            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hBmp = _bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = Native.SelectObject(memDc, hBmp);
            Native.BLENDFUNCTION blend = new Native.BLENDFUNCTION();
            blend.BlendOp = 0;
            blend.BlendFlags = 0;
            blend.SourceConstantAlpha = 255;
            blend.AlphaFormat = 1;
            Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, Native.ULW_ALPHA);
            Native.SelectObject(memDc, old);
            Native.DeleteObject(hBmp);
            Native.DeleteDC(memDc);
            Native.ReleaseDC(IntPtr.Zero, screenDc);
            _cleared = false;
        }

        // Hides the layered surface without destroying the HWND so the global hotkey and message pump stay alive.
        public void ClearFrame()
        {
            if (!IsHandleCreated || _cleared) return;
            EnsureSurface(Math.Max(1, _bw), Math.Max(1, _bh));
            _g.Clear(Color.Transparent);

            Native.POINT dst = new Native.POINT();
            dst.X = -32000;
            dst.Y = -32000;
            Native.SIZE size = new Native.SIZE();
            size.cx = 1;
            size.cy = 1;
            Native.POINT src = new Native.POINT();

            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            IntPtr memDc = Native.CreateCompatibleDC(screenDc);
            IntPtr hBmp = _bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = Native.SelectObject(memDc, hBmp);
            Native.BLENDFUNCTION blend = new Native.BLENDFUNCTION();
            blend.BlendOp = 0;
            blend.BlendFlags = 0;
            blend.SourceConstantAlpha = 0;
            blend.AlphaFormat = 1;
            Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, Native.ULW_ALPHA);
            Native.SelectObject(memDc, old);
            Native.DeleteObject(hBmp);
            Native.DeleteDC(memDc);
            Native.ReleaseDC(IntPtr.Zero, screenDc);
            _cleared = true;
        }
    }
}
