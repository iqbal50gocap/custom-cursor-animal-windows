using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CatCursorFree
{
    internal sealed class CursorAppContext : ApplicationContext
    {
        private const int HotkeyId = 0xB001;
        private const string RunValueName = "CatCursorFree";
        private const float PxPerUnitAt100 = 0.92f;
        private const float HoldGripMs = 110f;

        // Mouse events collected by the low-level hook and drained in order on each tick.
        private struct InputEv
        {
            public int Kind;            // 0 move, 1 press, 2 wheel, 3 volume key (D = 1 up, 0 down/mute)
            public float X, Y, T, D;
            public string Side;
        }

        private Config _cfg;
        private OverlayForm _overlay;
        private NotifyIcon _tray;
        private ContextMenuStrip _menu;
        private Icon _trayIcon;
        private Timer _timer;
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        private Native.LowLevelMouseProc _hookProc;
        private IntPtr _hook = IntPtr.Zero;
        private Native.LowLevelKeyboardProc _kbdProc;
        private IntPtr _kbdHook = IntPtr.Zero;

        private bool _paused;
        private bool _uiAccess;
        private float _lastTickMs;
        private float _downMs;
        private bool _mouseDown;
        private bool _cleaned;

        private CatEngine _engine;
        private float _engineScale;
        private float _menuScale = 1f;
        private string _prevState = "";
        private string _prevClip = "";
        private float _sitAtMs = -1e9f;
        private float _sleepEnteredMs;
        private bool _sleepBreathPlayed;
        private bool _sleepBreathStopped;
        private bool _sitPurrPlayed;

        private int _vsLeft, _vsTop, _vsW, _vsH;

        private readonly Queue<InputEv> _events = new Queue<InputEv>();
        private readonly object _evLock = new object();

        public CursorAppContext()
        {
            _cfg = Config.Load();
            SoundFx.SetVolume(_cfg.SoundVolume);

            _overlay = new OverlayForm();
            _overlay.HotkeyCallback = TogglePause;
            _overlay.QuitCallback = ExitApp;
            // A WM_CLOSE on the overlay (taskkill without /f, installer, shutdown script) exits cleanly and restores cursors.
            _overlay.FormClosed += delegate { if (!_cleaned) ExitApp(); };
            _overlay.Show();
            _uiAccess = Native.WindowBand(_overlay.Handle) == 2;
            _overlay.ApplyCaptureAffinity(_cfg.HideFromCapture);

            SoundFx.Prewarm();
            BuildTray();
            RegisterHotkey();
            InstallHook();

            ReadVirtualScreen();
            _lastTickMs = NowMs();
            _engine = CreateEngine();

            ApplyActiveCursor(false);

            _timer = new Timer();
            _timer.Interval = 15;
            _timer.Tick += OnTick;
            _timer.Start();
        }

        private float NowMs() { return (float)_clock.Elapsed.TotalMilliseconds; }

        private float PxPerUnit()
        {
            return PxPerUnitAt100 * (_cfg.SizePercent / 100f) * (float)Dpi.Scale;
        }

        private void ReadVirtualScreen()
        {
            Rectangle r = SystemInformation.VirtualScreen;
            _vsLeft = r.Left; _vsTop = r.Top; _vsW = Math.Max(1, r.Width); _vsH = Math.Max(1, r.Height);
        }

        private CatEngine CreateEngine()
        {
            Palette pal = Palettes.Get(_cfg.Coat);
            CatEngine e = new CatEngine(pal.Kind, pal.Style);
            e.SetBounds(_vsW, _vsH);
            e.SetSleepAfter(_cfg.SleepMs / 1000f);
            e.SetPointerGap(_cfg.PointerGap);
            e.SetFollowSpeed(_cfg.FollowSpeedPercent);
            e.SetSleepEnabled(_cfg.SleepWhenIdle);
            Native.POINT p;
            if (Native.GetCursorPos(out p))
                e.SetPointer(p.X - _vsLeft, p.Y - _vsTop, NowMs());
            _engineScale = PxPerUnit();
            e.SetScale(_engineScale);
            _prevState = ""; _prevClip = "";
            _sleepBreathPlayed = false;
            _sleepBreathStopped = false;
            _sitPurrPlayed = false;
            return e;
        }

        // ---------- tray & menu ----------

        private void BuildTray()
        {
            _trayIcon = Renderer.CreateTrayIcon(Palettes.Get(_cfg.Coat));
            _menu = new ContextMenuStrip();
            _menu.Opening += delegate { RebuildMenu(); };
            _tray = new NotifyIcon();
            _tray.Icon = _trayIcon;
            _tray.Text = "Cat Cursor Free";
            _tray.ContextMenuStrip = _menu;
            _tray.Visible = true;
            UpdateTrayText();
            _tray.DoubleClick += delegate { OpenSettings(); };
        }

        private void UpdateTrayText()
        {
            if (_paused) _tray.Text = "Cat Cursor Free (paused)";
            else _tray.Text = _uiAccess ? "Cat Cursor Free (Full Overlay)" : "Cat Cursor Free";
        }

        private void RefreshTrayIcon()
        {
            Icon old = _trayIcon;
            _trayIcon = Renderer.CreateTrayIcon(Palettes.Get(_cfg.Coat));
            _tray.Icon = _trayIcon;
            if (old != null) old.Dispose();
        }

        private ToolStripMenuItem CheckItem(string text, bool check, EventHandler onClick)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(text);
            it.Checked = check;
            it.Click += onClick;
            return it;
        }

        private void RebuildMenu()
        {
            _menu.Items.Clear();

            ToolStripMenuItem pause = new ToolStripMenuItem(_paused ? "Resume pet (Ctrl+Alt+C)" : "Pause pet (Ctrl+Alt+C)");
            pause.Click += delegate { TogglePause(); };
            _menu.Items.Add(pause);

            ToolStripMenuItem picker = new ToolStripMenuItem("Choose Animal && Settings...");
            picker.Font = new Font(picker.Font, FontStyle.Bold);
            picker.Click += delegate { OpenSettings(); };
            _menu.Items.Add(picker);
            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem coat = new ToolStripMenuItem("Pet / Coat");
            AddCoatGroup(coat, "Cats (6)", new string[] { "black", "orange", "white", "gray", "cream", "chocolate" });
            AddCoatGroup(coat, "Small & Cute (6)", new string[] { "dog", "rabbit", "hamster", "hedgehog", "mouse", "squirrel" });
            AddCoatGroup(coat, "Wild & Bears (9)", new string[] { "fox", "bear", "panda", "koala", "tiger", "lion", "monkey", "raccoon", "redpanda" });
            AddCoatGroup(coat, "Farm & Safari (8)", new string[] { "pig", "cow", "sheep", "deer", "giraffe", "zebra", "elephant", "capybara" });
            AddCoatGroup(coat, "Birds (7)", new string[] { "penguin", "duck", "chicken", "owl", "eagle", "garuda", "pigeon" });
            AddCoatGroup(coat, "Aquatic & Amphibians (7)", new string[] { "arowana", "shark", "whale", "jellyfish", "axolotl", "frog", "turtle" });
            _menu.Items.Add(coat);

            ToolStripMenuItem size = new ToolStripMenuItem("Size");
            size.DropDownItems.Add(SizeItem("Small (85%)", 85));
            size.DropDownItems.Add(SizeItem("Medium (115%)", 115));
            size.DropDownItems.Add(SizeItem("Large (150%)", 150));
            _menu.Items.Add(size);

            ToolStripMenuItem pointer = new ToolStripMenuItem("Pointer");
            pointer.DropDownItems.Add(CheckItem("Replace cursor (cat is the cursor)", _cfg.ReplaceCursor, delegate
            {
                _cfg.ReplaceCursor = true;
                _cfg.Save();
                ApplyConfig();
            }));
            pointer.DropDownItems.Add(CheckItem("Beside pointer (keep normal arrow)", !_cfg.ReplaceCursor, delegate
            {
                _cfg.ReplaceCursor = false;
                _cfg.Save();
                ApplyConfig();
            }));
            _menu.Items.Add(pointer);

            ToolStripMenuItem marker = new ToolStripMenuItem("Click marker");
            marker.DropDownItems.Add(MarkerItem("Paw print", "paw"));
            marker.DropDownItems.Add(MarkerItem("Dot", "dot"));
            marker.DropDownItems.Add(MarkerItem("Star", "star"));
            marker.DropDownItems.Add(MarkerItem("Heart", "heart"));
            marker.DropDownItems.Add(MarkerItem("Mini arrow", "arrow"));
            marker.DropDownItems.Add(MarkerItem("Crosshair", "cross"));
            marker.DropDownItems.Add(MarkerItem("None", "none"));
            _menu.Items.Add(marker);

            _menu.Items.Add(CheckItem("Sticker outline (white rim)", _cfg.Sticker, delegate
            {
                _cfg.Sticker = !_cfg.Sticker;
                _cfg.Save();
            }));

            _menu.Items.Add(CheckItem("Sounds (pats, pet calls, purr, scroll ticks)", _cfg.Sounds, delegate
            {
                _cfg.Sounds = !_cfg.Sounds;
                _cfg.Save();
                SoundFx.SetVolume(_cfg.SoundVolume);
                if (_cfg.Sounds) SoundFx.PlayClick();
            }));

            ToolStripMenuItem vol = new ToolStripMenuItem("Sound volume");
            vol.DropDownItems.Add(VolumeItem("Low (30%)", 30));
            vol.DropDownItems.Add(VolumeItem("Medium (60%)", 60));
            vol.DropDownItems.Add(VolumeItem("High (80%)", 80));
            vol.DropDownItems.Add(VolumeItem("Max (100%)", 100));
            _menu.Items.Add(vol);

            _menu.Items.Add(CheckItem("Start with Windows", GetAutostart(), delegate
            {
                SetAutostart(!GetAutostart());
            }));

            _menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem settings = new ToolStripMenuItem("Settings...");
            settings.Click += delegate { OpenSettings(); };
            _menu.Items.Add(settings);
            ToolStripMenuItem exit = new ToolStripMenuItem("Exit");
            exit.Click += delegate { ExitApp(); };
            _menu.Items.Add(exit);
        }

        private void AddCoatGroup(ToolStripMenuItem parent, string groupTitle, string[] keys)
        {
            ToolStripMenuItem grp = new ToolStripMenuItem(groupTitle);
            for (int i = 0; i < keys.Length; i++)
            {
                Palette pal = Palettes.Get(keys[i]);
                string key = pal.Key;
                grp.DropDownItems.Add(CheckItem(pal.Label, _cfg.Coat == key, delegate
                {
                    _cfg.Coat = key;
                    _cfg.Save();
                    Palette nextPal = Palettes.Get(_cfg.Coat);
                    if (_engine != null) _engine.SetPet(nextPal.Kind, nextPal.Style);
                    RefreshTrayIcon();
                }));
            }
            parent.DropDownItems.Add(grp);
        }

        private ToolStripMenuItem SizeItem(string label, int pct)
        {
            return CheckItem(label, _cfg.SizePercent == pct, delegate
            {
                _cfg.SizePercent = pct;
                _cfg.Save();
            });
        }

        private ToolStripMenuItem MarkerItem(string label, string value)
        {
            return CheckItem(label, _cfg.Marker == value, delegate
            {
                _cfg.Marker = value;
                _cfg.Save();
                ApplyActiveCursor(false);
            });
        }

        private ToolStripMenuItem VolumeItem(string label, int pct)
        {
            return CheckItem(label, _cfg.SoundVolume == pct, delegate
            {
                _cfg.SoundVolume = pct;
                _cfg.Save();
                SoundFx.SetVolume(pct);
                if (_cfg.Sounds) SoundFx.PlayClick();
            });
        }

        private static bool GetAutostart()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (k == null) return false;
                    object v = k.GetValue(RunValueName);
                    string s = v as string;
                    return s != null && s.Length > 0;
                }
            }
            catch (System.Security.SecurityException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private void SetAutostart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (k == null) return;
                    if (on)
                    {
                        k.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\"");
                        ClearStartupDisabledFlag();
                    }
                    else
                    {
                        k.DeleteValue(RunValueName, false);
                    }
                }
            }
            catch (System.Security.SecurityException ex) { Log("autostart: " + ex.Message); }
            catch (UnauthorizedAccessException ex) { Log("autostart: " + ex.Message); }
        }

        private static void ClearStartupDisabledFlag()
        {
            try
            {
                using (RegistryKey sa = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", true))
                {
                    if (sa != null) sa.DeleteValue(RunValueName, false);
                }
            }
            catch (System.Security.SecurityException) { }
            catch (UnauthorizedAccessException) { }
        }

        // ---------- pause / settings / config ----------

        private void TogglePause()
        {
            SetPaused(!_paused);
        }

        private void SetPaused(bool pause)
        {
            if (_paused == pause) return;
            _paused = pause;
            if (_paused)
            {
                _timer.Stop();
                _mouseDown = false;
                lock (_events) _events.Clear();
                CursorHider.Restore();
                _overlay.Hide();
            }
            else
            {
                lock (_events) _events.Clear();
                _mouseDown = false;
                ReadVirtualScreen();
                _lastTickMs = NowMs();
                _menuScale = 1f;
                _engine = CreateEngine();
                ApplyActiveCursor(false);
                _overlay.Show();
                _timer.Start();
            }
            UpdateTrayText();
        }

        private void ApplyActiveCursor(bool occluded)
        {
            if (!_cfg.ReplaceCursor)
            {
                CursorHider.Restore();
                return;
            }
            if (occluded) CursorHider.ShowMiniCat(_cfg);
            else if (_cfg.Marker != "none") CursorHider.ShowMarker(_cfg);
            else CursorHider.Hide();
        }

        private void ApplyConfig()
        {
            if (_paused) CursorHider.Restore();
            else ApplyActiveCursor(false);
            if (_engine != null)
            {
                _engine.SetSleepAfter(_cfg.SleepMs / 1000f);
                _engine.SetPointerGap(_cfg.PointerGap);
                _engine.SetFollowSpeed(_cfg.FollowSpeedPercent);
                _engine.SetSleepEnabled(_cfg.SleepWhenIdle);
            }
            _overlay.ApplyCaptureAffinity(_cfg.HideFromCapture);
            UpdateTrayText();
        }

        private void OpenSettings()
        {
            bool wasPaused = _paused;
            if (!wasPaused) SetPaused(true);
            try
            {
                using (SettingsForm f = new SettingsForm(_cfg, GetAutostart()))
                {
                    if (f.ShowDialog() == DialogResult.OK)
                    {
                        _cfg = f.Result;
                        _cfg.Save();
                        SetAutostart(f.AutostartResult);
                        SoundFx.SetVolume(_cfg.SoundVolume);
                        RefreshTrayIcon();
                    }
                }
            }
            finally
            {
                if (!wasPaused) SetPaused(false);
            }
        }

        // ---------- hooks & hotkey ----------

        private void RegisterHotkey()
        {
            if (!Native.RegisterHotKey(_overlay.Handle, HotkeyId, 0x0002 | 0x0001 | 0x4000, 0x43))
                Log("RegisterHotKey(Ctrl+Alt+C) failed: " + Marshal.GetLastWin32Error());
        }

        private void InstallHook()
        {
            _hookProc = new Native.LowLevelMouseProc(HookProc);
            _hook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _hookProc, Native.GetModuleHandle(null), 0);
            if (_hook == IntPtr.Zero) Log("SetWindowsHookEx(WH_MOUSE_LL) failed: " + Marshal.GetLastWin32Error());
            _kbdProc = new Native.LowLevelKeyboardProc(KeyboardHookProc);
            _kbdHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _kbdProc, Native.GetModuleHandle(null), 0);
            if (_kbdHook == IntPtr.Zero) Log("SetWindowsHookEx(WH_KEYBOARD_LL) failed: " + Marshal.GetLastWin32Error());
        }

        private void Push(InputEv ev)
        {
            lock (_evLock)
            {
                if (_events.Count >= 1024) _events.Dequeue();
                _events.Enqueue(ev);
            }
        }

        private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                Native.MSLLHOOKSTRUCT info = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.MSLLHOOKSTRUCT));
                float t = NowMs();
                if (msg == Native.WM_MOUSEMOVE)
                {
                    InputEv ev = new InputEv();
                    ev.Kind = 0; ev.X = info.pt.X; ev.Y = info.pt.Y; ev.T = t;
                    Push(ev);
                }
                else if (msg == Native.WM_LBUTTONDOWN || msg == Native.WM_RBUTTONDOWN)
                {
                    _mouseDown = true;
                    _downMs = t;
                    InputEv mv = new InputEv();
                    mv.Kind = 0; mv.X = info.pt.X; mv.Y = info.pt.Y; mv.T = t;
                    Push(mv);
                    InputEv ev = new InputEv();
                    ev.Kind = 1; ev.T = t;
                    ev.Side = msg == Native.WM_LBUTTONDOWN ? "left" : "right";
                    Push(ev);
                }
                else if (msg == Native.WM_LBUTTONUP || msg == Native.WM_RBUTTONUP)
                {
                    _mouseDown = false;
                }
                else if (msg == Native.WM_MBUTTONDOWN)
                {
                    InputEv mv = new InputEv();
                    mv.Kind = 0; mv.X = info.pt.X; mv.Y = info.pt.Y; mv.T = t;
                    Push(mv);
                    InputEv ev = new InputEv();
                    ev.Kind = 1; ev.T = t; ev.Side = "both";
                    Push(ev);
                }
                else if (msg == Native.WM_MOUSEWHEEL)
                {
                    int delta = (short)((info.mouseData >> 16) & 0xFFFF);
                    int notches = Math.Max(1, Math.Abs(delta) / 120);
                    InputEv ev = new InputEv();
                    ev.Kind = 2; ev.T = t; ev.D = 120f * notches * (delta >= 0 ? 1f : -1f);
                    Push(ev);
                    if (_cfg.Sounds) SoundFx.PlayScroll();
                }
            }
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        // Volume keys are observed only; they are passed on to Windows so the system volume still changes.
        private IntPtr KeyboardHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN)
                {
                    Native.KBDLLHOOKSTRUCT info = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                    int vk = (int)info.vkCode;
                    if (vk == Native.VK_VOLUME_UP || vk == Native.VK_VOLUME_DOWN || vk == Native.VK_VOLUME_MUTE)
                    {
                        InputEv ev = new InputEv();
                        ev.Kind = 3; ev.T = NowMs(); ev.D = vk == Native.VK_VOLUME_UP ? 1f : 0f;
                        Push(ev);
                    }
                }
            }
            return Native.CallNextHookEx(_kbdHook, nCode, wParam, lParam);
        }

        // ---------- animation loop ----------

        private void ApplyInput(InputEv ev)
        {
            if (ev.Kind == 0)
                _engine.SetPointer(ev.X - _vsLeft, ev.Y - _vsTop, ev.T);
            else if (ev.Kind == 1)
                _engine.Press(ev.Side);
            else if (ev.Kind == 2)
                _engine.Scroll(0f, ev.D);
            else if (ev.Kind == 3)
            {
                _engine.Meow(ev.D);
                if (_cfg.Sounds) SoundFx.PlayMeow(ev.D > 0.5f, Palettes.Get(_cfg.Coat));
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            Native.POINT pt;
            if (!Native.GetCursorPos(out pt)) return;
            float nowMs = NowMs();
            float dt = (nowMs - _lastTickMs) / 1000f;
            if (dt < 0.001f) dt = 0.001f;
            if (dt > 0.05f) dt = 0.05f;
            _lastTickMs = nowMs;

            // display layout can change while running (monitor plugged in, resolution change)
            Rectangle vs = SystemInformation.VirtualScreen;
            if (vs.Left != _vsLeft || vs.Top != _vsTop || vs.Width != _vsW || vs.Height != _vsH)
            {
                ReadVirtualScreen();
                lock (_events) _events.Clear();
                _engine = CreateEngine();
            }

            // Promote above any same-band topmost menu/popup BEFORE checking occlusion.
            _overlay.EnsureTopmost();
            bool occluded = Native.IsPointOccludedByHigherWindow(pt, _overlay.Handle);

            // Over higher-band shell surfaces (Start menu, Search) the overlay cannot draw on top, so switch to a
            // hardware mini-cat cursor and clear the big overlay. Back in desktop band, hide the system cursor again.
            if (_cfg.ReplaceCursor) ApplyActiveCursor(occluded);

            // Shrink smoothly when hovering over context menus/popups so menu text stays readable.
            bool overMenu = !occluded && Native.IsOverPopupMenu(pt, _overlay.Handle);
            float targetMenuScale = overMenu ? 0.68f : 1f;
            _menuScale += (targetMenuScale - _menuScale) * (1f - (float)Math.Exp(-14f * dt));
            if (Math.Abs(_menuScale - targetMenuScale) < 0.004f) _menuScale = targetMenuScale;

            float scale = PxPerUnit() * _menuScale;
            if (Math.Abs(scale - _engineScale) > 1e-4f)
            {
                _engine.SetScale(scale);
                _engineScale = scale;
            }

            InputEv ev;
            while (true)
            {
                lock (_evLock)
                {
                    if (_events.Count == 0) break;
                    ev = _events.Dequeue();
                }
                ApplyInput(ev);
            }

            float ex = pt.X - _vsLeft, ey = pt.Y - _vsTop;
            if (Math.Abs(ex - _engine.PointerX) > 0.5f || Math.Abs(ey - _engine.PointerY) > 0.5f)
                _engine.SetPointer(ex, ey, nowMs);

            bool holding = _mouseDown && (nowMs - _downMs) > HoldGripMs;
            _engine.SetGrip(holding, 0f, 0f);

            _engine.UpdateAt(dt, nowMs);

            // The pat sounds on the paw's hit frame, matching the web engine's "hit" event; a tap far from the cat
            // lands later when the swat actually connects.
            string hitSide;
            bool hit = _engine.TakePawHit(out hitSide);
            if (hit && _cfg.Sounds) SoundFx.PlayPat(hitSide, Palettes.Get(_cfg.Coat));

            string state = _engine.State, clip = _engine.Clip;
            Palette activePal = Palettes.Get(_cfg.Coat);
            if (_cfg.Sounds)
            {
                if ((state == "spinFall" || state == "purr360") && state != _prevState) SoundFx.PlayShake();
                if (clip == "lieDown" && _prevClip != "lieDown") SoundFx.PlaySleepIn(activePal);
                if (clip == "sleep")
                {
                    if (_prevClip != "sleep")
                    {
                        _sleepEnteredMs = nowMs;
                        _sleepBreathPlayed = false;
                        _sleepBreathStopped = false;
                    }
                    float sleepElapsed = nowMs - _sleepEnteredMs;
                    if (!_sleepBreathPlayed && sleepElapsed >= 150f && sleepElapsed < 3000f)
                    {
                        SoundFx.PlaySleepBreath(activePal);
                        _sleepBreathPlayed = true;
                    }
                    if (!_sleepBreathStopped && sleepElapsed >= 3000f)
                    {
                        SoundFx.StopSleepBreath();
                        _sleepBreathStopped = true;
                    }
                }
                else
                {
                    _sleepBreathPlayed = false;
                    _sleepBreathStopped = false;
                }
                if (_prevClip == "sleep" && clip != "sleep") SoundFx.PlayWake(activePal);
                if (clip == "sit" && state == "sit")
                {
                    if (_prevClip != "sit") { _sitAtMs = nowMs; _sitPurrPlayed = false; }
                    else if (!_sitPurrPlayed && nowMs - _sitAtMs > 350f)
                    {
                        SoundFx.PlayPurr(activePal);
                        _sitPurrPlayed = true;
                    }
                }
                else
                {
                    _sitPurrPlayed = false;
                }
            }
            _prevState = state; _prevClip = clip;

            if (occluded && _cfg.ReplaceCursor)
            {
                _overlay.ClearFrame();
            }
            else
            {
                Pose pose = _engine.Pose;
                pose.Marker = false;
                float petScreenX = _vsLeft + _engine.RootX * scale;
                float petScreenY = _vsTop + _engine.RootZ * Renderer.SE * scale;
                _overlay.RenderFrame(pose, _engine.Heading, scale, petScreenX, petScreenY,
                    _engine.RootX, _engine.RootZ,
                    _engine.RootX, _engine.RootZ, _cfg);
            }
        }

        // ---------- shutdown ----------

        private void ExitApp()
        {
            if (_cleaned) return;
            Cleanup();
            ExitThread();
        }

        private void Cleanup()
        {
            if (_cleaned) return;
            _cleaned = true;
            if (_timer != null) { _timer.Stop(); _timer.Dispose(); }
            CursorHider.Restore();
            CursorHider.DisposeCache();
            if (_hook != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }
            if (_kbdHook != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(_kbdHook);
                _kbdHook = IntPtr.Zero;
            }
            if (_overlay != null && _overlay.IsHandleCreated)
                Native.UnregisterHotKey(_overlay.Handle, HotkeyId);
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
                _tray = null;
            }
            if (_overlay != null)
            {
                _overlay.Close();
                _overlay.Dispose();
                _overlay = null;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Cleanup();
            base.Dispose(disposing);
        }

        private static void Log(string message)
        {
            try
            {
                Directory.CreateDirectory(Config.Dir);
                File.AppendAllText(Path.Combine(Config.Dir, "app.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
