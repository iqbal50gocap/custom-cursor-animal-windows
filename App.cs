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
        private PetVoice _voice = new PetVoice();

        // Slow companion work: fullscreen watch, battery and clock, pet rotation, break reminders.
        private const int SlowMs = 500, MoodEverySlow = 10;
        private const float NoteMs = 9000f;
        private Timer _slowTimer;
        private double _slowLast;
        private int _slowCount;
        private bool _quiet, _fullscreenSeen, _settingsOpen;
        private bool _night, _weak, _weakTold;
        private double _sinceRotation;
        private readonly BreakTimer _breaks = new BreakTimer();
        private readonly Random _rng = new Random();
        private string _note;
        private float _noteShownMs;

        private int _vsLeft, _vsTop, _vsW, _vsH;

        private readonly Queue<InputEv> _events = new Queue<InputEv>();
        private readonly object _evLock = new object();

        public CursorAppContext()
        {
            _cfg = Config.Load();
            SoundFx.Apply(_cfg);
            _breaks.Configure(_cfg.BreakMode, _cfg.BreakMinutes);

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

            _slowTimer = new Timer();
            _slowTimer.Interval = SlowMs;
            _slowTimer.Tick += OnSlowTick;
            _slowTimer.Start();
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

        private float SleepAfterSec() { return _cfg.SleepMs / 1000f * (_night ? PetMood.NightNap : 1f); }

        private CatEngine CreateEngine()
        {
            Palette pal = Palettes.Get(_cfg.Coat);
            CatEngine e = new CatEngine(pal.Kind, pal.Style);
            e.SetBounds(_vsW, _vsH);
            e.SetSleepAfter(SleepAfterSec());
            e.SetMood(_night, _weak);
            e.SetPointerGap(_cfg.PointerGap);
            e.SetFollowSpeed(_cfg.FollowSpeedPercent);
            e.SetSleepEnabled(_cfg.SleepWhenIdle);
            Native.POINT p;
            if (Native.GetCursorPos(out p))
                e.SetPointer(p.X - _vsLeft, p.Y - _vsTop, NowMs());
            _engineScale = PxPerUnit();
            e.SetScale(_engineScale);
            _voice = new PetVoice();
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
            else if (_quiet) _tray.Text = "Cat Cursor Free (hidden: fullscreen app)";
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
            _menu.Items.Add(FavoritesMenu());

            ToolStripMenuItem wear = new ToolStripMenuItem("Accessory");
            for (int i = 0; i < Wardrobe.Keys.Length; i++)
            {
                string key = Wardrobe.Keys[i];
                wear.DropDownItems.Add(CheckItem(Wardrobe.Labels[i], _cfg.Accessory == key, delegate { _cfg.Accessory = key; _cfg.Save(); }));
            }
            _menu.Items.Add(wear);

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
                if (_cfg.Sounds) SoundFx.PlayClick();
            }));

            ToolStripMenuItem vol = new ToolStripMenuItem("Sound volume");
            vol.DropDownItems.Add(VolumeItem("Low (30%)", 30));
            vol.DropDownItems.Add(VolumeItem("Medium (60%)", 60));
            vol.DropDownItems.Add(VolumeItem("High (80%)", 80));
            vol.DropDownItems.Add(VolumeItem("Max (100%)", 100));
            _menu.Items.Add(vol);

            ToolStripMenuItem rest = new ToolStripMenuItem("Break reminder");
            rest.DropDownItems.Add(BreakItem("Off", "off"));
            rest.DropDownItems.Add(BreakItem("Every " + _cfg.BreakMinutes + " minutes", "break"));
            rest.DropDownItems.Add(BreakItem("Pomodoro (25 / 5)", "pomodoro"));
            if (_cfg.BreakMode != "off")
            {
                rest.DropDownItems.Add(new ToolStripSeparator());
                ToolStripMenuItem left = new ToolStripMenuItem(_breaks.Status);
                left.Enabled = false;
                rest.DropDownItems.Add(left);
                ToolStripMenuItem again = new ToolStripMenuItem("Restart timer");
                again.Click += delegate { _breaks.Restart(); };
                rest.DropDownItems.Add(again);
            }
            _menu.Items.Add(rest);

            _menu.Items.Add(CheckItem("Hide in fullscreen apps", _cfg.QuietFullscreen, delegate
            {
                _cfg.QuietFullscreen = !_cfg.QuietFullscreen;
                _cfg.Save();
            }));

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

        private ToolStripMenuItem BreakItem(string label, string mode)
        {
            return CheckItem(label, _cfg.BreakMode == mode, delegate
            {
                _cfg.BreakMode = mode;
                _cfg.Save();
                _breaks.Configure(_cfg.BreakMode, _cfg.BreakMinutes);
            });
        }

        private ToolStripMenuItem FavoritesMenu()
        {
            ToolStripMenuItem fav = new ToolStripMenuItem("Favorites");
            for (int i = 0; i < _cfg.Favorites.Count; i++)
            {
                string key = _cfg.Favorites[i];
                fav.DropDownItems.Add(CheckItem(Palettes.Get(key).Label, _cfg.Coat == key, delegate { SetCoat(key); }));
            }
            if (_cfg.Favorites.Count > 0) fav.DropDownItems.Add(new ToolStripSeparator());
            string now = _cfg.Coat;
            fav.DropDownItems.Add(CheckItem("Star " + Palettes.Get(now).Label, _cfg.IsFavorite(now), delegate { _cfg.ToggleFavorite(now); _cfg.Save(); }));
            fav.DropDownItems.Add(new ToolStripSeparator());
            fav.DropDownItems.Add(RotateItem("Change manually", "off"));
            fav.DropDownItems.Add(RotateItem("Change every day", "daily"));
            fav.DropDownItems.Add(RotateItem("Change every " + _cfg.RotateMinutes + " minutes", "random"));
            ToolStripMenuItem next = new ToolStripMenuItem("Next pet now");
            next.Click += delegate { Rotate(); };
            fav.DropDownItems.Add(next);
            return fav;
        }

        private ToolStripMenuItem RotateItem(string label, string mode)
        {
            return CheckItem(label, _cfg.RotateMode == mode, delegate
            {
                _cfg.RotateMode = mode;
                _cfg.RotatedOn = PetRotation.DayKey(DateTime.Now);
                _sinceRotation = 0;
                _cfg.Save();
            });
        }

        private void Rotate()
        {
            _sinceRotation = 0;
            _cfg.RotatedOn = PetRotation.DayKey(DateTime.Now);
            SetCoat(PetRotation.Next(_cfg.Favorites, _cfg.Coat, _rng));
        }

        private void SetCoat(string key)
        {
            _cfg.Coat = key;
            _cfg.Save();
            Palette next = Palettes.Get(key);
            _engine.SetPet(next.Kind, next.Style);
            RefreshTrayIcon();
        }

        private void AddCoatGroup(ToolStripMenuItem parent, string groupTitle, string[] keys)
        {
            ToolStripMenuItem grp = new ToolStripMenuItem(groupTitle);
            for (int i = 0; i < keys.Length; i++)
            {
                Palette pal = Palettes.Get(keys[i]);
                string key = pal.Key;
                grp.DropDownItems.Add(CheckItem(pal.Label, _cfg.Coat == key, delegate { SetCoat(key); }));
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
                SoundFx.Apply(_cfg);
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
            ShowPet(!_paused && !_quiet);
        }

        // A game or slideshow in front gets the normal arrow, no overlay window and no sound.
        private void SetQuiet(bool quiet)
        {
            if (_quiet == quiet) return;
            _quiet = quiet;
            ShowPet(!_paused && !_quiet);
        }

        private void ShowPet(bool show)
        {
            lock (_evLock) _events.Clear();
            _mouseDown = false;
            if (!show)
            {
                _timer.Stop();
                CursorHider.Restore();
                _overlay.Hide();
            }
            else if (!_timer.Enabled)
            {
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

        private void OnSlowTick(object sender, EventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds, dt = now - _slowLast;
            _slowLast = now;
            if (_settingsOpen) return;

            // two looks in a row, so a window that merely flashes past does not hide the pet
            bool full = _cfg.QuietFullscreen && Native.FullscreenAppInFront();
            SetQuiet(full && _fullscreenSeen);
            _fullscreenSeen = full;

            if (_slowCount++ % MoodEverySlow == 0) ReadMood();

            string say = _breaks.Step(dt, Native.IdleSeconds());
            if (say != null) Say(say);

            _sinceRotation += dt;
            if (_paused || _quiet) return;
            if (_cfg.RotateMode == "random" && _sinceRotation >= _cfg.RotateMinutes * 60.0) Rotate();
            else if (_cfg.RotateMode == "daily" && _cfg.RotatedOn != PetRotation.DayKey(DateTime.Now)) Rotate();
        }

        private void ReadMood()
        {
            PowerStatus ps = SystemInformation.PowerStatus;
            bool night = _cfg.Moods && PetMood.IsNight(DateTime.Now);
            bool weak = _cfg.Moods && PetMood.IsWeak(ps.BatteryLifePercent, ps.PowerLineStatus == PowerLineStatus.Offline);
            if (weak && !_weakTold) Say("Battery at " + (int)Math.Round(ps.BatteryLifePercent * 100f) + "%\nI could use a charger...");
            _weakTold = weak;
            if (night == _night && weak == _weak) return;
            _night = night; _weak = weak;
            _engine.SetMood(night, weak);
            _engine.SetSleepAfter(SleepAfterSec());
        }

        // The pet says it as soon as it is on screen; a newer line replaces one still waiting.
        private void Say(string text) { _note = text; _noteShownMs = 0f; }

        private PetNote StepNote(float dt, float scale)
        {
            if (_note == null) return null;
            if (_noteShownMs == 0f)
            {
                _engine.Meow(0.5f);
                if (_cfg.Sounds) SoundFx.PlayMeow(false, Palettes.Get(_cfg.Coat));
            }
            _noteShownMs += dt * 1000f;
            if (_noteShownMs >= NoteMs) { _note = null; return null; }
            PetNote n = new PetNote();
            n.Text = _note;
            n.Amount = Math.Min(1f, Math.Min(_noteShownMs / 250f, (NoteMs - _noteShownMs) / 400f));
            Rectangle b = Screen.FromPoint(Cursor.Position).Bounds;
            n.View = new RectangleF((b.Left - _vsLeft) / scale, (b.Top - _vsTop) / scale, b.Width / scale, b.Height / scale);
            return n;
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
                _engine.SetSleepAfter(SleepAfterSec());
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
            _settingsOpen = true;
            try
            {
                using (SettingsForm f = new SettingsForm(_cfg, GetAutostart()))
                {
                    if (f.ShowDialog() == DialogResult.OK)
                    {
                        // switching rotation on keeps today's pet
                        if (f.Result.RotateMode != _cfg.RotateMode)
                        {
                            f.Result.RotatedOn = PetRotation.DayKey(DateTime.Now);
                            _sinceRotation = 0;
                        }
                        _cfg = f.Result;
                        _cfg.Save();
                        SetAutostart(f.AutostartResult);
                        _breaks.Configure(_cfg.BreakMode, _cfg.BreakMinutes);
                        ReadMood();
                        RefreshTrayIcon();
                    }
                }
            }
            finally
            {
                _settingsOpen = false;
                SoundFx.Apply(_cfg);   // the sliders preview their level while the window is open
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
            if (nCode >= 0 && _timer != null && _timer.Enabled)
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
            if (nCode >= 0 && _timer != null && _timer.Enabled)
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
            _voice.Step(state, clip, nowMs, activePal, _cfg.Sounds);

            if (occluded && _cfg.ReplaceCursor)
            {
                _overlay.ClearFrame();
            }
            else
            {
                Pose pose = _engine.Pose;
                pose.Marker = false;
                pose.Note = StepNote(dt, scale);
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
            if (_slowTimer != null) { _slowTimer.Stop(); _slowTimer.Dispose(); }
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
