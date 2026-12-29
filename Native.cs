using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace CatCursorFree
{
    internal static class Native
    {
        public const int WH_MOUSE_LL = 14;
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int VK_VOLUME_MUTE = 0xAD;
        public const int VK_VOLUME_DOWN = 0xAE;
        public const int VK_VOLUME_UP = 0xAF;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_NOOWNERZORDER = 0x0200;
        public const int WM_MOUSEMOVE = 0x0200;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_LBUTTONUP = 0x0202;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_RBUTTONUP = 0x0205;
        public const int WM_MBUTTONDOWN = 0x0207;
        public const int WM_MOUSEWHEEL = 0x020A;
        public const int WM_HOTKEY = 0x0312;
        public const uint WM_CLOSE = 0x0010;
        public const uint MSGFLT_ALLOW = 1;
        public const int ULW_ALPHA = 2;
        public const int WDA_EXCLUDEFROMCAPTURE = 0x00000011;
        public const uint GW_HWNDNEXT = 2;
        public const uint GA_ROOT = 2;
        public const int GWL_EXSTYLE = -20;
        public const long WS_EX_TOPMOST = 0x8;
        public const int DWMWA_CLOAKED = 14;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE { public int cx; public int cy; }

        [StructLayout(LayoutKind.Sequential)]
        public struct ICONINFO
        {
            public bool fIcon;
            public int xHotspot;
            public int yHotspot;
            public IntPtr hbmMask;
            public IntPtr hbmColor;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPV5HEADER
        {
            public uint bV5Size;
            public int bV5Width;
            public int bV5Height;
            public ushort bV5Planes;
            public ushort bV5BitCount;
            public uint bV5Compression;
            public uint bV5SizeImage;
            public int bV5XPelsPerMeter;
            public int bV5YPelsPerMeter;
            public uint bV5ClrUsed;
            public uint bV5ClrImportant;
            public uint bV5RedMask;
            public uint bV5GreenMask;
            public uint bV5BlueMask;
            public uint bV5AlphaMask;
            public uint bV5CSType;
            public int bV5EndpointsRx, bV5EndpointsRy, bV5EndpointsRz;
            public int bV5EndpointsGx, bV5EndpointsGy, bV5EndpointsGz;
            public int bV5EndpointsBx, bV5EndpointsBy, bV5EndpointsBz;
            public uint bV5GammaRed;
            public uint bV5GammaGreen;
            public uint bV5GammaBlue;
            public uint bV5Intent;
            public uint bV5ProfileData;
            public uint bV5ProfileSize;
            public uint bV5Reserved;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPV5HEADER pbmi, uint iUsage, out IntPtr ppvBits, IntPtr hSection, uint dwOffset);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateBitmap(int nWidth, int nHeight, uint cPlanes, uint cBitsPerPel, byte[] lpvBits);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetTopWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT pt);

        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hWnd, uint gaFlags);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetWindowBand(IntPtr hWnd, out uint pdwBand);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool ChangeWindowMessageFilterEx(IntPtr hWnd, uint msg, uint action, IntPtr pChangeFilterStruct);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool GetIconInfo(IntPtr hIcon, out ICONINFO piconinfo);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr CreateIconIndirect(ref ICONINFO piconinfo);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr CopyIcon(IntPtr hIcon);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        public static long ExStyle(IntPtr hWnd)
        {
            return IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, GWL_EXSTYLE).ToInt64()
                : (long)GetWindowLong32(hWnd, GWL_EXSTYLE);
        }

        public static bool IsTopmost(IntPtr hWnd)
        {
            return (ExStyle(hWnd) & WS_EX_TOPMOST) != 0;
        }

        public static bool IsCloaked(IntPtr hWnd)
        {
            try
            {
                int cloaked;
                if (DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out cloaked, 4) == 0) return cloaked != 0;
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            return false;
        }

        public static string ClassName(IntPtr hWnd)
        {
            StringBuilder sb = new StringBuilder(160);
            int n = GetClassName(hWnd, sb, sb.Capacity);
            return n > 0 ? sb.ToString() : "";
        }

        public static uint WindowBand(IntPtr hWnd)
        {
            try
            {
                uint band;
                if (GetWindowBand(hWnd, out band)) return band;
            }
            catch (EntryPointNotFoundException) { }
            catch (DllNotFoundException) { }
            return 0;
        }

        // Windows 10/11 Z-order band priority. ZBID_UIACCESS (2) sits above Start, Search, shell popups, and
        // ZBID_SYSTEM_TOOLS (16) even though its numeric ID is smaller.
        private static int BandRank(uint band)
        {
            switch (band)
            {
                case 12: return 0;  // ZBID_IMMERSIVE_BACKGROUND
                case 1: return 10;  // ZBID_DESKTOP
                case 3: return 20;  // ZBID_IMMERSIVE_IHM
                case 4: return 20;  // ZBID_IMMERSIVE_NOTIFICATION
                case 5: return 20;  // ZBID_IMMERSIVE_APPCHROME
                case 6: return 20;  // ZBID_IMMERSIVE_MOGO
                case 7: return 20;  // ZBID_IMMERSIVE_EDGY
                case 8: return 20;  // ZBID_IMMERSIVE_INACTIVEMOBODY
                case 9: return 20;  // ZBID_IMMERSIVE_INACTIVEDOCK
                case 10: return 20; // ZBID_IMMERSIVE_ACTIVEMOBODY
                case 11: return 20; // ZBID_IMMERSIVE_ACTIVEDOCK
                case 13: return 20; // ZBID_IMMERSIVE_SEARCH
                case 15: return 20; // ZBID_IMMERSIVE_RESTRICTED
                case 16: return 25; // ZBID_SYSTEM_TOOLS
                case 2: return 30;  // ZBID_UIACCESS
                case 14: return 40; // ZBID_GENUINE_WINDOWS
                case 17: return 50; // ZBID_LOCK
                case 18: return 60; // ZBID_ABOVELOCK_UX
                default: return 15;
            }
        }

        // Start, search, widgets and some shell overlays live in a higher window band than ordinary desktop
        // topmost windows (band 1). On Windows 11, GetTopWindow still lists band 16 system-tool windows, so we
        // compare visual band rank first, then walk Z-order checking whether our overlay actually sits above root.
        // Call after OverlayForm.EnsureTopmost().
        public static bool IsPointOccludedByHigherWindow(POINT pt, IntPtr overlayHandle)
        {
            IntPtr h = WindowFromPoint(pt);
            if (h == IntPtr.Zero) return false;
            IntPtr root = GetAncestor(h, GA_ROOT);
            if (root == IntPtr.Zero) root = h;
            if (root == overlayHandle) return false;

            uint myBand = WindowBand(overlayHandle);
            uint rootBand = WindowBand(root);
            if (myBand != 0 && rootBand != 0)
            {
                int myRank = BandRank(myBand);
                int rootRank = BandRank(rootBand);
                if (rootRank > myRank) return true;
                if (myRank > rootRank) return false;
            }

            IntPtr w = GetTopWindow(IntPtr.Zero);
            int guard = 0;
            while (w != IntPtr.Zero && guard++ < 4096)
            {
                if (w == overlayHandle) return false;
                if (w == root) return true;
                w = GetWindow(w, GW_HWNDNEXT);
            }
            return myBand != 2;
        }

        // Detects classic and modern Windows 11 popup/context menus so the overlay shrinks smoothly to avoid
        // obscuring menu text while staying above them.
        public static bool IsOverPopupMenu(POINT pt, IntPtr overlayHandle)
        {
            IntPtr h = WindowFromPoint(pt);
            if (h == IntPtr.Zero) return false;
            IntPtr root = GetAncestor(h, GA_ROOT);
            if (root == IntPtr.Zero) root = h;
            if (root == overlayHandle) return false;

            string cls = ClassName(root);
            if (cls == "#32768"
                || cls == "Microsoft.UI.Content.PopupWindowSiteBridge"
                || cls == "Xaml_WindowedPopupClass"
                || cls == "TopLevelWindowForOverflowXamlIsland")
                return true;

            if (IsTopmost(root) && cls != "Shell_TrayWnd" && cls != "Shell_SecondaryTrayWnd")
            {
                RECT r;
                if (GetWindowRect(root, out r))
                {
                    int rw = r.Right - r.Left;
                    int rh = r.Bottom - r.Top;
                    if (rw > 40 && rw < 560 && rh > 40 && rh < 760) return true;
                }
            }
            return false;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();

        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int state);

        public static double IdleSeconds()
        {
            LASTINPUTINFO li = new LASTINPUTINFO();
            li.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
            if (!GetLastInputInfo(ref li)) return 0.0;
            return unchecked((uint)Environment.TickCount - li.dwTime) / 1000.0;
        }

        // A maximized window with a resize frame also reaches the edges when the taskbar auto-hides.
        public static bool FillsScreen(Rectangle window, Rectangle screen, bool maximizedFrame)
        {
            return !maximizedFrame && window.Contains(screen);
        }

        // True while a game, slideshow or fullscreen video owns the screen in front.
        public static bool FullscreenAppInFront()
        {
            const int QUNS_RUNNING_D3D_FULL_SCREEN = 3, QUNS_PRESENTATION_MODE = 4;
            const int GWL_STYLE = -16;
            const long WS_THICKFRAME = 0x00040000;
            int state;
            if (SHQueryUserNotificationState(out state) == 0 && (state == QUNS_RUNNING_D3D_FULL_SCREEN || state == QUNS_PRESENTATION_MODE))
                return true;

            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero || h == GetShellWindow() || !IsWindowVisible(h) || IsCloaked(h)) return false;
            // Start, Search, task view and the like span the monitor from higher bands
            if (WindowBand(h) > 2) return false;
            string cls = ClassName(h);
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Windows.UI.Core.CoreWindow"
                || cls == "XamlExplorerHostIslandWindow" || cls == "MultitaskingViewFrame" || cls == "ForegroundStaging")
                return false;
            RECT r;
            if (!GetWindowRect(h, out r)) return false;
            long style = IntPtr.Size == 8 ? GetWindowLongPtr64(h, GWL_STYLE).ToInt64() : (long)GetWindowLong32(h, GWL_STYLE);
            return FillsScreen(Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom),
                System.Windows.Forms.Screen.FromHandle(h).Bounds, IsZoomed(h) && (style & WS_THICKFRAME) != 0);
        }

        [DllImport("user32.dll")]
        public static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint dwAffinity);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetSystemCursor(IntPtr hcur, uint id);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr CreateCursor(IntPtr hInst, int xHotSpot, int yHotSpot, int nWidth, int nHeight, byte[] pvANDPlane, byte[] pvXORPlane);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyCursor(IntPtr hCursor);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForSystem();
    }

    internal enum CursorMode { Normal, Hidden, MiniCat, Marker }

    internal static class CursorHider
    {
        private static readonly int[] Ids = new int[]
        {
            32512, 32513, 32514, 32515, 32516,
            32642, 32643, 32644, 32645, 32646, 32648, 32649, 32650, 32651
        };

        private static CursorMode _mode = CursorMode.Normal;
        private static IntPtr _miniMaster = IntPtr.Zero;
        private static string _miniKey;
        private static IntPtr _markerMaster = IntPtr.Zero;
        private static string _markerKey;

        public static CursorMode Mode { get { return _mode; } }
        public static bool Hidden { get { return _mode == CursorMode.Hidden; } }

        public static void Hide()
        {
            if (_mode == CursorMode.Hidden) return;
            IntPtr inst = Native.GetModuleHandle(null);
            int ok = 0;
            for (int i = 0; i < Ids.Length; i++)
            {
                // AND mask all ones + XOR mask all zeros leaves the screen untouched = invisible cursor.
                byte[] andPlane = new byte[32 * 4];
                for (int b = 0; b < andPlane.Length; b++) andPlane[b] = 0xFF;
                byte[] xorPlane = new byte[32 * 4];
                IntPtr h = Native.CreateCursor(inst, 0, 0, 32, 32, andPlane, xorPlane);
                if (h == IntPtr.Zero) continue;
                if (Native.SetSystemCursor(h, (uint)Ids[i])) ok++;
                else Native.DestroyCursor(h);
            }
            _mode = ok > 0 ? CursorMode.Hidden : CursorMode.Normal;
        }

        // Hardware fallback cursor shown over higher-band shell surfaces (Start menu, Search) where the
        // desktop-band layered overlay cannot draw. Falls back to Restore() if cursor creation fails.
        public static void ShowMiniCat(Config cfg)
        {
            int sz = Dpi.Scale >= 1.15 ? 64 : 48;
            string key = cfg.Coat + "|" + (cfg.Sticker ? "1" : "0") + "|" + (cfg.Outline ? "1" : "0")
                + "|" + cfg.Marker + "|" + cfg.MarkerColor + "|" + sz;
            if (_mode == CursorMode.MiniCat && _miniMaster != IntPtr.Zero && _miniKey == key) return;

            if (_miniMaster == IntPtr.Zero || _miniKey != key)
            {
                if (_miniMaster != IntPtr.Zero) { Native.DestroyCursor(_miniMaster); _miniMaster = IntPtr.Zero; }
                int hotX, hotY;
                using (Bitmap bmp = Renderer.RenderMiniCatCursorBitmap(cfg, sz, out hotX, out hotY))
                {
                    _miniMaster = CreateArgbCursor(bmp, hotX, hotY);
                }
                _miniKey = key;
            }
            ApplyCachedCursor(_miniMaster, CursorMode.MiniCat);
        }

        // Hardware click-marker cursor shown at the pointer when ReplaceCursor is active and Marker != "none".
        public static void ShowMarker(Config cfg)
        {
            if (cfg.Marker == "none") { Hide(); return; }
            int sz = Dpi.Scale >= 1.15 ? 32 : 24;
            string key = cfg.Marker + "|" + cfg.MarkerColor + "|" + sz;
            if (_mode == CursorMode.Marker && _markerMaster != IntPtr.Zero && _markerKey == key) return;

            if (_markerMaster == IntPtr.Zero || _markerKey != key)
            {
                if (_markerMaster != IntPtr.Zero) { Native.DestroyCursor(_markerMaster); _markerMaster = IntPtr.Zero; }
                int hotX, hotY;
                using (Bitmap bmp = Renderer.RenderMarkerCursorBitmap(cfg, sz, out hotX, out hotY))
                {
                    _markerMaster = CreateArgbCursor(bmp, hotX, hotY);
                }
                _markerKey = key;
            }
            ApplyCachedCursor(_markerMaster, CursorMode.Marker);
        }

        private static void ApplyCachedCursor(IntPtr master, CursorMode targetMode)
        {
            if (master == IntPtr.Zero)
            {
                Restore();
                return;
            }

            int ok = 0;
            for (int i = 0; i < Ids.Length; i++)
            {
                IntPtr copy = Native.CopyIcon(master);
                if (copy == IntPtr.Zero) continue;
                if (Native.SetSystemCursor(copy, (uint)Ids[i])) ok++;
                else Native.DestroyCursor(copy);
            }
            if (ok > 0) _mode = targetMode;
            else Restore();
        }

        public static void Restore()
        {
            if (_mode == CursorMode.Normal) return;
            // SPI_SETCURSORS reloads the user's cursor scheme from the registry.
            Native.SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0);
            _mode = CursorMode.Normal;
        }

        public static void DisposeCache()
        {
            if (_miniMaster != IntPtr.Zero)
            {
                Native.DestroyCursor(_miniMaster);
                _miniMaster = IntPtr.Zero;
            }
            _miniKey = null;
            if (_markerMaster != IntPtr.Zero)
            {
                Native.DestroyCursor(_markerMaster);
                _markerMaster = IntPtr.Zero;
            }
            _markerKey = null;
        }

        // Builds a true 32-bit premultiplied BGRA cursor via CreateDIBSection + all-zero 1bpp mask so Windows 10/11
        // composites anti-aliased white sticker edges without GetHicon()'s 1-bit mask fringe.
        private static IntPtr CreateArgbCursor(Bitmap bmp, int hotX, int hotY)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            Native.BITMAPV5HEADER bi = new Native.BITMAPV5HEADER();
            bi.bV5Size = (uint)Marshal.SizeOf(typeof(Native.BITMAPV5HEADER));
            bi.bV5Width = w;
            bi.bV5Height = -h; // top-down scanlines matching BitmapData.Scan0
            bi.bV5Planes = 1;
            bi.bV5BitCount = 32;
            bi.bV5Compression = 3; // BI_BITFIELDS
            bi.bV5RedMask = 0x00FF0000u;
            bi.bV5GreenMask = 0x0000FF00u;
            bi.bV5BlueMask = 0x000000FFu;
            bi.bV5AlphaMask = 0xFF000000u;

            IntPtr bits;
            IntPtr hbmColor = Native.CreateDIBSection(IntPtr.Zero, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (hbmColor == IntPtr.Zero || bits == IntPtr.Zero)
            {
                if (hbmColor != IntPtr.Zero) Native.DeleteObject(hbmColor);
                return IntPtr.Zero;
            }

            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                int rowBytes = w * 4;
                byte[] row = new byte[rowBytes];
                for (int y = 0; y < h; y++)
                {
                    IntPtr srcRow = IntPtr.Add(bd.Scan0, y * bd.Stride);
                    IntPtr dstRow = IntPtr.Add(bits, y * rowBytes);
                    Marshal.Copy(srcRow, row, 0, rowBytes);
                    Marshal.Copy(row, 0, dstRow, rowBytes);
                }
            }
            finally
            {
                bmp.UnlockBits(bd);
            }

            byte[] maskBits = new byte[((w + 15) / 16) * 2 * h];
            IntPtr hbmMask = Native.CreateBitmap(w, h, 1, 1, maskBits);
            if (hbmMask == IntPtr.Zero)
            {
                Native.DeleteObject(hbmColor);
                return IntPtr.Zero;
            }

            Native.ICONINFO ii = new Native.ICONINFO();
            ii.fIcon = false;
            ii.xHotspot = hotX;
            ii.yHotspot = hotY;
            ii.hbmMask = hbmMask;
            ii.hbmColor = hbmColor;

            IntPtr hCur = Native.CreateIconIndirect(ref ii);
            Native.DeleteObject(hbmColor);
            Native.DeleteObject(hbmMask);
            return hCur;
        }
    }

    internal static class Dpi
    {
        public static double Scale = 1.0;

        public static void Enable()
        {
            try { if (Native.SetProcessDpiAwarenessContext(new IntPtr(-4))) return; }
            catch (EntryPointNotFoundException) { }
            catch (DllNotFoundException) { }
            try { Native.SetProcessDPIAware(); }
            catch (EntryPointNotFoundException) { }
        }

        public static void Read()
        {
            try
            {
                uint dpi = Native.GetDpiForSystem();
                if (dpi >= 72 && dpi <= 480)
                {
                    Scale = dpi / 96.0;
                    return;
                }
            }
            catch (EntryPointNotFoundException) { }
            catch (DllNotFoundException) { }
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                Scale = Math.Max(1.0, g.DpiX / 96.0);
            }
        }
    }
}
