using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace CatCursorFree
{
    internal sealed class SettingsForm : Form
    {
        public Config Result;
        public bool AutostartResult;

        private readonly Config _live;
        private readonly PreviewCanvas _preview;
        private readonly Label _animalValue;
        private readonly AnimalGrid _grid;
        private readonly LinkLabel _favLink;
        private readonly SegmentedPicker _rotatePicker, _wearPicker, _breakPicker;
        private readonly ModernSlider _sizeSlider, _gapSlider, _speedSlider;
        private readonly ModernSlider _volumeSlider, _clickVolSlider, _voiceVolSlider, _sleepVolSlider, _breakSlider;
        private readonly ModernToggle _sleepToggle, _moodToggle, _quietToggle, _replaceToggle, _stickerToggle, _soundsToggle, _startupToggle;
        private readonly MarkerPicker _markerPicker;
        private static readonly string[] RotateKeys = new string[] { "off", "daily", "random" };
        private static readonly string[] BreakKeys = new string[] { "off", "break", "pomodoro" };
        private readonly Panel _scrollPanel;
        private Icon _formIcon;

        private static readonly Color BgWhite = Color.FromArgb(255, 255, 255, 255);
        private static readonly Color InkDark = Color.FromArgb(255, 36, 34, 41);
        private static readonly Color InkMuted = Color.FromArgb(255, 110, 108, 116);
        private static readonly Color Divider = Color.FromArgb(255, 236, 234, 228);
        private static readonly Color AccentTeal = Color.FromArgb(255, 35, 120, 113);
        private static readonly Color AccentGold = Color.FromArgb(255, 222, 154, 40);

        public SettingsForm(Config cfg) : this(cfg, false)
        {
        }

        public SettingsForm(Config cfg, bool autostart)
        {
            _live = cfg.Clone();
            Result = cfg.Clone();
            AutostartResult = autostart;

            Text = "Cat Cursor Free — Settings";
            BackColor = BgWhite;
            ForeColor = InkDark;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;

            _formIcon = Renderer.CreateTrayIcon(Palettes.Get(_live.Coat));
            Icon = _formIcon;

            int clientW = 456;
            int maxH = Math.Max(560, Screen.PrimaryScreen.WorkingArea.Height - 48);
            int targetH = Math.Min(780, maxH);
            ClientSize = new Size(clientW, targetH);

            int padX = 24;
            int innerW = clientW - padX * 2; // 408

            // Fixed top interactive Live Preview card
            _preview = new PreviewCanvas(_live);
            _preview.Location = new Point(padX, 14);
            _preview.Size = new Size(innerW, 148);
            Controls.Add(_preview);

            // Fixed bottom action bar
            int barH = 56;
            Panel bottomBar = new Panel();
            bottomBar.Location = new Point(0, targetH - barH);
            bottomBar.Size = new Size(clientW, barH);
            bottomBar.BackColor = BgWhite;
            bottomBar.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            bottomBar.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen p = new Pen(Divider, 1f)) pe.Graphics.DrawLine(p, 0, 0, bottomBar.Width, 0);
            };
            Controls.Add(bottomBar);

            LinkLabel resetLink = new LinkLabel();
            resetLink.Text = "Reset defaults";
            resetLink.Font = new Font("Segoe UI", 9.0f, FontStyle.Regular);
            resetLink.LinkColor = InkMuted;
            resetLink.ActiveLinkColor = InkDark;
            resetLink.LinkBehavior = LinkBehavior.HoverUnderline;
            resetLink.AutoSize = true;
            resetLink.Location = new Point(padX, 18);
            resetLink.LinkClicked += delegate { ResetDefaults(); };
            bottomBar.Controls.Add(resetLink);

            RoundedButton cancelBtn = new RoundedButton("Cancel", Color.FromArgb(242, 240, 235), InkDark, Color.FromArgb(228, 225, 218));
            cancelBtn.Size = new Size(88, 34);
            cancelBtn.Location = new Point(clientW - padX - 88 - 10 - 88, 11);
            cancelBtn.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            bottomBar.Controls.Add(cancelBtn);

            RoundedButton saveBtn = new RoundedButton("Save", AccentTeal, Color.White, Color.FromArgb(28, 99, 93));
            saveBtn.Size = new Size(88, 34);
            saveBtn.Location = new Point(clientW - padX - 88, 11);
            saveBtn.Click += OnSave;
            bottomBar.Controls.Add(saveBtn);

            // Scrollable middle settings area
            _scrollPanel = new Panel();
            _scrollPanel.Location = new Point(0, 172);
            _scrollPanel.Size = new Size(clientW, targetH - 172 - barH);
            _scrollPanel.BackColor = BgWhite;
            _scrollPanel.AutoScroll = true;
            Controls.Add(_scrollPanel);

            int y = 4;

            // Animal header + active pet name
            Label animalTitle = MakeLabel("Animal", new Font("Segoe UI", 10.5f, FontStyle.Regular), InkDark);
            animalTitle.Location = new Point(padX, y);
            _scrollPanel.Controls.Add(animalTitle);

            _animalValue = MakeLabel(Palettes.Get(_live.Coat).Label, new Font("Segoe UI", 9.5f, FontStyle.Regular), InkMuted);
            _favLink = new LinkLabel();
            _favLink.Font = new Font("Segoe UI", 9.0f, FontStyle.Regular);
            _favLink.LinkBehavior = LinkBehavior.HoverUnderline;
            _favLink.AutoSize = true;
            _favLink.Location = new Point(padX + 62, y + 2);
            _favLink.LinkClicked += delegate { _live.ToggleFavorite(_live.Coat); ShowFavorites(); };
            _scrollPanel.Controls.Add(_favLink);
            _animalValue.TextAlign = ContentAlignment.MiddleRight;
            _animalValue.AutoSize = false;
            _animalValue.Size = new Size(200, 22);
            _animalValue.Location = new Point(padX + innerW - 200, y);
            _scrollPanel.Controls.Add(_animalValue);
            y += 28;

            // 8-column circular animal picker grid (43 pets => 6 rows)
            _grid = new AnimalGrid(_live.Coat);
            _grid.Location = new Point(padX, y);
            _grid.Size = new Size(innerW, _grid.PreferredHeight);
            _grid.SelectedCoatChanged += delegate(string coat)
            {
                _live.Coat = coat;
                _animalValue.Text = Palettes.Get(coat).Label;
                ShowFavorites();
                _preview.ApplyConfig(_live);
                RefreshIcon();
            };
            _scrollPanel.Controls.Add(_grid);
            _grid.FavoriteToggled += delegate(string coat) { _live.ToggleFavorite(coat); ShowFavorites(); };
            y += _grid.Height + 8;

            _rotatePicker = AddPickerRow("Change pet (favorites first, all when none is starred)",
                new string[] { "Manual", "Daily", "Every " + _live.RotateMinutes + " min" }, Array.IndexOf(RotateKeys, _live.RotateMode), padX, innerW, ref y);
            _rotatePicker.SelectedIndexChanged += delegate { _live.RotateMode = RotateKeys[_rotatePicker.SelectedIndex]; };

            _wearPicker = AddPickerRow("Accessory", Wardrobe.Labels, Array.IndexOf(Wardrobe.Keys, _live.Accessory), padX, innerW, ref y);
            _wearPicker.SelectedIndexChanged += delegate { _live.Accessory = Wardrobe.Keys[_wearPicker.SelectedIndex]; _preview.ApplyConfig(_live); };

            _sizeSlider = AddSliderRow("Size", 50, 220, _live.SizePercent, FormatSizePx, padX, innerW, ref y);
            _sizeSlider.ValueChanged += delegate { _live.SizePercent = _sizeSlider.Value; _preview.ApplyConfig(_live); };
            _gapSlider = AddSliderRow("Pointer gap", 0, 32, _live.PointerGap, FormatPx, padX, innerW, ref y);
            _gapSlider.ValueChanged += delegate { _live.PointerGap = _gapSlider.Value; _preview.ApplyConfig(_live); };
            _speedSlider = AddSliderRow("Max follow speed", 10, 100, _live.FollowSpeedPercent, FormatPercent, padX, innerW, ref y);
            _speedSlider.ValueChanged += delegate { _live.FollowSpeedPercent = _speedSlider.Value; _preview.ApplyConfig(_live); };
            AddDivider(padX, innerW, ref y);

            // Toggle switches
            _sleepToggle = AddToggleRow("Sleep when idle", _live.SleepWhenIdle, padX, innerW, ref y);
            _sleepToggle.CheckedChanged += delegate { _live.SleepWhenIdle = _sleepToggle.Checked; _preview.ApplyConfig(_live); };

            _moodToggle = AddToggleRow("Moods: sleepy at night, weak on low battery", _live.Moods, padX, innerW, ref y);
            _moodToggle.CheckedChanged += delegate { _live.Moods = _moodToggle.Checked; };

            _quietToggle = AddToggleRow("Hide and mute in fullscreen apps", _live.QuietFullscreen, padX, innerW, ref y);
            _quietToggle.CheckedChanged += delegate { _live.QuietFullscreen = _quietToggle.Checked; };

            _replaceToggle = AddToggleRow("Replace cursor", _live.ReplaceCursor, padX, innerW, ref y);
            _replaceToggle.CheckedChanged += delegate { _live.ReplaceCursor = _replaceToggle.Checked; _preview.ApplyConfig(_live); };

            _stickerToggle = AddToggleRow("Sticker outline", _live.Sticker, padX, innerW, ref y);
            _stickerToggle.CheckedChanged += delegate { _live.Sticker = _stickerToggle.Checked; _preview.ApplyConfig(_live); };

            _startupToggle = AddToggleRow("Start with Windows", autostart, padX, innerW, ref y);
            AddDivider(padX, innerW, ref y);

            _soundsToggle = AddToggleRow("Sounds", _live.Sounds, padX, innerW, ref y);
            _soundsToggle.CheckedChanged += delegate { _live.Sounds = _soundsToggle.Checked; EnableVolumes(); };
            _volumeSlider = AddSliderRow("Overall volume", 0, 100, _live.SoundVolume, FormatPercent, padX, innerW, ref y);
            _volumeSlider.ValueChanged += delegate { _live.SoundVolume = _volumeSlider.Value; };
            _volumeSlider.Released += delegate { SoundFx.Apply(_live); SoundFx.PlayClick(); };
            _clickVolSlider = AddSliderRow("Clicks and scroll", 0, 100, _live.ClickVolume, FormatPercent, padX, innerW, ref y);
            _clickVolSlider.ValueChanged += delegate { _live.ClickVolume = _clickVolSlider.Value; };
            _clickVolSlider.Released += delegate { SoundFx.Apply(_live); SoundFx.PlayClick(); };
            _voiceVolSlider = AddSliderRow("Animal voice", 0, 100, _live.VoiceVolume, FormatPercent, padX, innerW, ref y);
            _voiceVolSlider.ValueChanged += delegate { _live.VoiceVolume = _voiceVolSlider.Value; };
            _voiceVolSlider.Released += delegate { SoundFx.Apply(_live); SoundFx.PlayMeow(true, Palettes.Get(_live.Coat)); };
            _sleepVolSlider = AddSliderRow("Sleeping", 0, 100, _live.SleepVolume, FormatPercent, padX, innerW, ref y);
            _sleepVolSlider.ValueChanged += delegate { _live.SleepVolume = _sleepVolSlider.Value; };
            _sleepVolSlider.Released += delegate { SoundFx.Apply(_live); SoundFx.PlaySleepBreath(Palettes.Get(_live.Coat)); };
            AddDivider(padX, innerW, ref y);

            _breakPicker = AddPickerRow("Break reminder", new string[] { "Off", "Regular", "Pomodoro 25/5" }, Array.IndexOf(BreakKeys, _live.BreakMode), padX, innerW, ref y);
            _breakPicker.SelectedIndexChanged += delegate { _live.BreakMode = BreakKeys[_breakPicker.SelectedIndex]; _breakSlider.Enabled = _live.BreakMode == "break"; };
            _breakSlider = AddSliderRow("Remind me every", 15, 120, _live.BreakMinutes, FormatMinutes, padX, innerW, ref y);
            _breakSlider.ValueChanged += delegate { _live.BreakMinutes = _breakSlider.Value; };
            _breakSlider.Enabled = _live.BreakMode == "break";
            AddDivider(padX, innerW, ref y);

            // Click marker 2-row icon + label picker (7 styles)
            y += 4;
            Label mLbl = MakeLabel("Click marker", new Font("Segoe UI", 10.0f, FontStyle.Regular), InkDark);
            mLbl.Location = new Point(padX, y);
            _scrollPanel.Controls.Add(mLbl);
            y += 24;

            _markerPicker = new MarkerPicker(_live.Marker, ColorUtil.ParseHex(_live.MarkerColor, Color.FromArgb(255, 200, 61)));
            _markerPicker.Size = new Size(innerW, 70);
            _markerPicker.Location = new Point(padX, y);
            _markerPicker.SelectedKeyChanged += delegate
            {
                _live.Marker = _markerPicker.SelectedKey;
                _preview.ApplyConfig(_live);
            };
            _scrollPanel.Controls.Add(_markerPicker);
            y += 82;

            _scrollPanel.AutoScrollMinSize = new Size(0, y);
            EnableVolumes();
            ShowFavorites();

            FormClosed += delegate
            {
                _preview.Stop();
                if (_formIcon != null) { _formIcon.Dispose(); _formIcon = null; }
            };
        }

        private static string FormatSizePx(int pct)
        {
            return ((int)Math.Round(pct * 0.49f)) + " px";
        }

        private static string FormatPx(int v) { return v + " px"; }
        private static string FormatPercent(int v) { return v + "%"; }
        private static string FormatMinutes(int v) { return v + " min"; }

        private void ShowFavorites()
        {
            bool on = _live.IsFavorite(_live.Coat);
            _favLink.Text = on ? "\u2605 Favorite" : "\u2606 Add to favorites";
            _favLink.LinkColor = on ? AccentGold : InkMuted;
            _favLink.ActiveLinkColor = InkDark;
            _grid.SetFavorites(_live.Favorites);
        }

        private void EnableVolumes()
        {
            _volumeSlider.Enabled = _clickVolSlider.Enabled = _voiceVolSlider.Enabled = _sleepVolSlider.Enabled = _live.Sounds;
        }

        private void AddDivider(int padX, int innerW, ref int y)
        {
            Panel sep = new Panel();
            sep.Location = new Point(padX, y + 2);
            sep.Size = new Size(innerW, 1);
            sep.BackColor = Divider;
            _scrollPanel.Controls.Add(sep);
            y += 14;
        }

        private ModernSlider AddSliderRow(string title, int min, int max, int initial, Func<int, string> format, int padX, int innerW, ref int y)
        {
            ModernSlider s = new ModernSlider(min, max, initial);
            Label val = MakeValueLabel(format(s.Value), padX + innerW, y);
            _scrollPanel.Controls.Add(MakeSliderTitle(title, padX, y));
            _scrollPanel.Controls.Add(val);
            y += 19;
            s.Location = new Point(padX, y);
            s.Size = new Size(innerW, 22);
            s.ValueChanged += delegate { val.Text = format(s.Value); };
            _scrollPanel.Controls.Add(s);
            y += 28;
            return s;
        }

        private SegmentedPicker AddPickerRow(string title, string[] items, int initial, int padX, int innerW, ref int y)
        {
            _scrollPanel.Controls.Add(MakeSliderTitle(title, padX, y));
            y += 23;
            SegmentedPicker p = new SegmentedPicker(items, Math.Max(0, initial));
            p.Location = new Point(padX, y);
            p.Size = new Size(innerW, 30);
            _scrollPanel.Controls.Add(p);
            y += 40;
            return p;
        }

        private void RefreshIcon()
        {
            Icon old = _formIcon;
            _formIcon = Renderer.CreateTrayIcon(Palettes.Get(_live.Coat));
            Icon = _formIcon;
            if (old != null) old.Dispose();
        }

        private ModernToggle AddToggleRow(string title, bool initial, int padX, int innerW, ref int y)
        {
            Label lbl = MakeLabel(title, new Font("Segoe UI", 10.0f, FontStyle.Regular), InkDark);
            lbl.Location = new Point(padX, y + 2);
            _scrollPanel.Controls.Add(lbl);
            ModernToggle tg = new ModernToggle(initial);
            tg.Location = new Point(padX + innerW - 46, y);
            tg.Size = new Size(46, 26);
            _scrollPanel.Controls.Add(tg);
            y += 38;
            return tg;
        }

        private static Label MakeLabel(string text, Font font, Color color)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = font;
            l.ForeColor = color;
            l.AutoSize = true;
            return l;
        }

        private static Label MakeSliderTitle(string text, int x, int y)
        {
            Label l = MakeLabel(text, new Font("Segoe UI", 10.0f, FontStyle.Regular), InkDark);
            l.Location = new Point(x, y);
            return l;
        }

        private static Label MakeValueLabel(string text, int rightX, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            l.ForeColor = InkMuted;
            l.TextAlign = ContentAlignment.MiddleRight;
            l.AutoSize = false;
            l.Size = new Size(80, 20);
            l.Location = new Point(rightX - 80, y);
            return l;
        }

        private void ResetDefaults()
        {
            Config def = new Config();
            _live.Coat = def.Coat;
            _grid.SetSelectedCoat(_live.Coat);
            _animalValue.Text = Palettes.Get(_live.Coat).Label;
            ShowFavorites();
            // every control writes its value back to _live
            _rotatePicker.SelectedIndex = Array.IndexOf(RotateKeys, def.RotateMode);
            _wearPicker.SelectedIndex = Array.IndexOf(Wardrobe.Keys, def.Accessory);
            _sizeSlider.Value = def.SizePercent;
            _gapSlider.Value = def.PointerGap;
            _speedSlider.Value = def.FollowSpeedPercent;
            _sleepToggle.Checked = def.SleepWhenIdle;
            _moodToggle.Checked = def.Moods;
            _quietToggle.Checked = def.QuietFullscreen;
            _replaceToggle.Checked = def.ReplaceCursor;
            _stickerToggle.Checked = def.Sticker;
            _soundsToggle.Checked = def.Sounds;
            _volumeSlider.Value = def.SoundVolume;
            _clickVolSlider.Value = def.ClickVolume;
            _voiceVolSlider.Value = def.VoiceVolume;
            _sleepVolSlider.Value = def.SleepVolume;
            _breakPicker.SelectedIndex = Array.IndexOf(BreakKeys, def.BreakMode);
            _breakSlider.Value = def.BreakMinutes;
            _markerPicker.SelectedKey = def.Marker;
            _preview.ApplyConfig(_live);
            RefreshIcon();
        }

        private void OnSave(object sender, EventArgs e)
        {
            Result = _live.Clone();
            AutostartResult = _startupToggle.Checked;
            DialogResult = DialogResult.OK;
            Close();
        }

        // Renders the live Settings window offscreen for CLI visual verification (--preview-ui).
        // scroll moves the settings list so every row can be captured.
        public static void RenderPreviewBitmap(Config cfg, bool autostart, string path, int scroll)
        {
            using (SettingsForm f = new SettingsForm(cfg, autostart))
            {
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-2000, -2000);
                f.Show();
                f._scrollPanel.AutoScrollPosition = new Point(0, scroll);
                f._preview.StepDemo(18);
                Application.DoEvents();
                f.Refresh();
                using (Bitmap bmp = new Bitmap(f.Width, f.Height, PixelFormat.Format32bppArgb))
                {
                    f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                    bmp.Save(path, ImageFormat.Png);
                }
                f.Hide();
            }
        }

        // ---------------------------------------------------------------- helper drawing

        private static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180f, 90f);
            p.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
            p.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
            p.CloseFigure();
            return p;
        }

        // ---------------------------------------------------------------- Live Preview Card

        private sealed class PreviewCanvas : Control
        {
            private Config _cfg;
            private CatEngine _engine;
            private readonly Timer _timer;
            private bool _hover;
            private float _clockMs;
            private float _ptrX = 204f, _ptrY = 104f;

            public PreviewCanvas(Config cfg)
            {
                _cfg = cfg.Clone();
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                Palette initPal = Palettes.Get(_cfg.Coat);
                _engine = new CatEngine(initPal.Kind, initPal.Style);
                _engine.SetBounds(408f, 168f);
                _engine.SetSleepAfter(4.5f);
                _engine.SetScale(1.0f);
                _engine.SetPointerGap(_cfg.PointerGap);
                _engine.SetFollowSpeed(_cfg.FollowSpeedPercent);
                _engine.SetSleepEnabled(_cfg.SleepWhenIdle);
                _engine.SetPointer(204f, 108f, 0f);

                _timer = new Timer();
                _timer.Interval = 16;
                _timer.Tick += delegate
                {
                    _clockMs += 16f;
                    if (_hover) _engine.SetPointer(_ptrX, _ptrY, _clockMs);
                    _engine.UpdateAt(0.016f, _clockMs);
                    Invalidate();
                };
                _timer.Start();
            }

            public void Stop() { _timer.Stop(); }

            public void ApplyConfig(Config cfg)
            {
                _cfg = cfg.Clone();
                Palette nextPal = Palettes.Get(_cfg.Coat);
                _engine.SetPet(nextPal.Kind, nextPal.Style);
                _engine.SetPointerGap(_cfg.PointerGap);
                _engine.SetFollowSpeed(_cfg.FollowSpeedPercent);
                _engine.SetSleepEnabled(_cfg.SleepWhenIdle);
                Invalidate();
            }

            public void StepDemo(int ticks)
            {
                for (int i = 0; i < ticks; i++)
                {
                    _clockMs += 16f;
                    _engine.UpdateAt(0.016f, _clockMs);
                }
                Invalidate();
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; _engine.PointerLeave(); }
            protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); _hover = true; _ptrX = e.X; _ptrY = e.Y; }
            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                string side = e.Button == MouseButtons.Right ? "right" : (e.Button == MouseButtons.Middle ? "both" : "left");
                _engine.Press(side);
            }
            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                _engine.Scroll(0f, e.Delta >= 0 ? 120f : -120f);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(BgWhite);

                RectangleF card = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                using (GraphicsPath path = RoundRect(card, 16f))
                {
                    using (LinearGradientBrush bg = new LinearGradientBrush(card,
                        Color.FromArgb(246, 242, 228), Color.FromArgb(229, 239, 232), LinearGradientMode.Horizontal))
                        g.FillPath(bg, path);

                    Region prevClip = g.Clip;
                    g.SetClip(path, CombineMode.Intersect);

                    float sc = 1.05f * (_cfg.SizePercent / 115f);
                    if (sc < 0.72f) sc = 0.72f;
                    if (sc > 1.38f) sc = 1.38f;
                    int kind = Palettes.Get(_cfg.Coat).Kind;

                    if (_hover)
                    {
                        float ptx = _engine.PointerX / sc;
                        float ptz = _engine.PointerY / (sc * Renderer.SE);
                        Pose p = _engine.Pose;
                        p.Marker = false;
                        GraphicsState st = g.Save();
                        g.TranslateTransform(_engine.PointerX - Renderer.HotX * sc, _engine.PointerY - Renderer.HotY * sc);
                        g.ScaleTransform(sc, sc);
                        Renderer.Draw(g, p, _engine.Heading, _cfg, _engine.RootX, _engine.RootZ, ptx, ptz);
                        g.Restore(st);
                    }
                    else
                    {
                        // Parked hero pose + miniature cursor arrow offset by PointerGap (matching reference UI)
                        const float hero = -3.14159265f / 4f;
                        Pose p = Clips.Pose("idle", (_clockMs * 0.00025f) % 1f, hero, kind);
                        p.Marker = false;
                        float cx = Width * 0.5f;
                        float cy = Height * 0.56f + _cfg.PointerGap * 0.45f;
                        GraphicsState st = g.Save();
                        g.TranslateTransform(cx - Renderer.HotX * sc, cy - Renderer.HotY * sc);
                        g.ScaleTransform(sc, sc);
                        Renderer.Draw(g, p, hero, _cfg);
                        g.Restore(st);

                        // Crisp miniature cursor arrow positioned just below-left of the pet
                        float ax = cx - 26f - _cfg.PointerGap * 0.35f;
                        float ay = cy + 6f + _cfg.PointerGap * 0.65f;
                        DrawMiniArrow(g, ax, ay);
                    }

                    g.Clip = prevClip;
                    using (Pen bp = new Pen(Color.FromArgb(234, 232, 223), 1f))
                        g.DrawPath(bp, path);
                }
            }

            private static void DrawMiniArrow(Graphics g, float x, float y)
            {
                PointF[] pts = new PointF[]
                {
                    new PointF(x, y),
                    new PointF(x + 2.5f, y + 21f),
                    new PointF(x + 7.5f, y + 16.5f),
                    new PointF(x + 12f, y + 24f),
                    new PointF(x + 15.2f, y + 22f),
                    new PointF(x + 10.6f, y + 14.5f),
                    new PointF(x + 17.5f, y + 14.0f)
                };
                using (Pen wp = new Pen(Color.White, 3.2f))
                {
                    wp.LineJoin = LineJoin.Round;
                    g.DrawPolygon(wp, pts);
                }
                using (SolidBrush bb = new SolidBrush(Color.FromArgb(28, 28, 34)))
                    g.FillPolygon(bb, pts);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) _timer.Dispose();
                base.Dispose(disposing);
            }
        }

        // ---------------------------------------------------------------- 8-column Circular Animal Picker

        private sealed class AnimalGrid : Control
        {
            private const int Cols = 8;
            private const int Cell = 39;
            private const int Gap = 6;

            public event Action<string> SelectedCoatChanged;
            public event Action<string> FavoriteToggled;
            private List<string> _favorites = new List<string>();
            private string _selected;
            private int _hoverIdx = -1;
            private readonly Bitmap[] _badges;

            public int PreferredHeight
            {
                get
                {
                    int rows = (Palettes.All.Length + Cols - 1) / Cols;
                    return rows * Cell + (rows - 1) * Gap + 4;
                }
            }

            public AnimalGrid(string initialCoat)
            {
                _selected = initialCoat;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
                BackColor = BgWhite;
                Cursor = Cursors.Hand;
                _badges = new Bitmap[Palettes.All.Length];
                for (int i = 0; i < Palettes.All.Length; i++)
                    _badges[i] = Renderer.RenderAppIconBitmap(56, Palettes.All[i]);
            }

            public void SetFavorites(List<string> favorites) { _favorites = favorites; Invalidate(); }

            public void SetSelectedCoat(string coat) { _selected = coat; Invalidate(); }

            private int HitTest(int mx, int my)
            {
                int gridW = Cols * Cell + (Cols - 1) * Gap;
                int startX = Math.Max(0, (Width - gridW) / 2);
                for (int i = 0; i < Palettes.All.Length; i++)
                {
                    int r = i / Cols, c = i % Cols;
                    int x = startX + c * (Cell + Gap);
                    int y = 2 + r * (Cell + Gap);
                    if (mx >= x && mx <= x + Cell && my >= y && my <= y + Cell) return i;
                }
                return -1;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int idx = HitTest(e.X, e.Y);
                if (idx != _hoverIdx) { _hoverIdx = idx; Invalidate(); }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                if (_hoverIdx != -1) { _hoverIdx = -1; Invalidate(); }
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                int idx = HitTest(e.X, e.Y);
                if (idx >= 0)
                {
                    string coat = Palettes.All[idx].Key;
                    if (e.Button == MouseButtons.Right)
                    {
                        if (FavoriteToggled != null) FavoriteToggled(coat);
                        return;
                    }
                    if (_selected != coat)
                    {
                        _selected = coat;
                        Invalidate();
                        if (SelectedCoatChanged != null) SelectedCoatChanged(coat);
                    }
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.Clear(BgWhite);

                int gridW = Cols * Cell + (Cols - 1) * Gap;
                int startX = Math.Max(0, (Width - gridW) / 2);
                for (int i = 0; i < Palettes.All.Length; i++)
                {
                    int r = i / Cols, c = i % Cols;
                    int x = startX + c * (Cell + Gap);
                    int y = 2 + r * (Cell + Gap);
                    bool sel = Palettes.All[i].Key == _selected;
                    bool hov = i == _hoverIdx;

                    using (SolidBrush plate = new SolidBrush(Color.FromArgb(239, 236, 226)))
                        g.FillEllipse(plate, x + 2, y + 2, Cell - 4, Cell - 4);

                    int pad = sel ? 6 : 5;
                    g.DrawImage(_badges[i], new Rectangle(x + pad, y + pad, Cell - pad * 2, Cell - pad * 2));

                    if (sel)
                    {
                        using (Pen ring = new Pen(AccentGold, 2.5f))
                            g.DrawEllipse(ring, x + 1.5f, y + 1.5f, Cell - 3f, Cell - 3f);
                    }
                    else if (hov)
                    {
                        using (Pen hring = new Pen(Color.FromArgb(195, 190, 178), 1.5f))
                            g.DrawEllipse(hring, x + 2f, y + 2f, Cell - 4f, Cell - 4f);
                    }
                    if (_favorites.Contains(Palettes.All[i].Key)) DrawStar(g, x + Cell - 7f, y + 7f, 6.5f);
                }
            }

            private static void DrawStar(Graphics g, float cx, float cy, float r)
            {
                PointF[] pts = new PointF[10];
                for (int i = 0; i < 10; i++)
                {
                    double a = -Math.PI / 2.0 + i * Math.PI / 5.0, d = i % 2 == 0 ? r : r * 0.48;
                    pts[i] = new PointF(cx + (float)(Math.Cos(a) * d), cy + (float)(Math.Sin(a) * d));
                }
                using (Pen halo = new Pen(Color.White, 3f)) { halo.LineJoin = LineJoin.Round; g.DrawPolygon(halo, pts); }
                using (SolidBrush b = new SolidBrush(AccentGold)) g.FillPolygon(b, pts);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    for (int i = 0; i < _badges.Length; i++)
                        if (_badges[i] != null) { _badges[i].Dispose(); _badges[i] = null; }
                }
                base.Dispose(disposing);
            }
        }

        // ---------------------------------------------------------------- Modern Pill Slider

        private sealed class ModernSlider : Control
        {
            public event EventHandler ValueChanged;
            public event EventHandler Released;
            private readonly int _min, _max;
            private int _val;
            private bool _drag;

            public int Value
            {
                get { return _val; }
                set
                {
                    int nv = Config.Clamp(value, _min, _max);
                    if (nv != _val) { _val = nv; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
                }
            }

            public ModernSlider(int min, int max, int initial)
            {
                _min = min; _max = max; _val = Config.Clamp(initial, min, max);
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
                BackColor = BgWhite;
                Cursor = Cursors.Hand;
            }

            private void UpdateFromX(int x)
            {
                float pad = 10f, usable = Math.Max(1f, Width - pad * 2f);
                float u = (x - pad) / usable;
                if (u < 0f) u = 0f; if (u > 1f) u = 1f;
                Value = (int)Math.Round(_min + u * (_max - _min));
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                if (!Enabled || e.Button != MouseButtons.Left) return;
                _drag = true; Capture = true; UpdateFromX(e.X);
            }
            protected override void OnMouseMove(MouseEventArgs e) { if (_drag) UpdateFromX(e.X); }
            protected override void OnMouseUp(MouseEventArgs e)
            {
                bool was = _drag;
                _drag = false; Capture = false;
                if (was && Released != null) Released(this, EventArgs.Empty);
            }
            protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(BgWhite);

                float pad = 10f, cy = Height * 0.5f, trackH = 5.5f;
                float u = (_max == _min) ? 0f : (_val - _min) / (float)(_max - _min);
                float tx = pad + u * (Width - pad * 2f);

                using (GraphicsPath full = RoundRect(new RectangleF(pad, cy - trackH * 0.5f, Width - pad * 2f, trackH), trackH * 0.5f))
                using (SolidBrush fb = new SolidBrush(Color.FromArgb(230, 228, 222)))
                    g.FillPath(fb, full);

                if (tx > pad + 1f)
                {
                    using (GraphicsPath fill = RoundRect(new RectangleF(pad, cy - trackH * 0.5f, tx - pad, trackH), trackH * 0.5f))
                    using (SolidBrush ab = new SolidBrush(Enabled ? Color.FromArgb(155, 154, 150) : Color.FromArgb(205, 204, 200)))
                        g.FillPath(ab, fill);
                }

                float tr = 9.0f;
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(30, 0, 0, 0)))
                    g.FillEllipse(sh, tx - tr, cy - tr + 1.2f, tr * 2f, tr * 2f);
                using (SolidBrush wb = new SolidBrush(Color.White))
                using (Pen tp = new Pen(Enabled ? Color.FromArgb(210, 208, 202) : Color.FromArgb(228, 226, 222), 1.2f))
                {
                    g.FillEllipse(wb, tx - tr, cy - tr, tr * 2f, tr * 2f);
                    g.DrawEllipse(tp, tx - tr, cy - tr, tr * 2f, tr * 2f);
                }
            }
        }

        // ---------------------------------------------------------------- Modern Teal Toggle Switch

        private sealed class ModernToggle : Control
        {
            public event EventHandler CheckedChanged;
            private bool _checked;

            public bool Checked
            {
                get { return _checked; }
                set { if (_checked != value) { _checked = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
            }

            public ModernToggle(bool initial)
            {
                _checked = initial;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
                BackColor = BgWhite;
                Cursor = Cursors.Hand;
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                if (e.Button == MouseButtons.Left) Checked = !_checked;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(BgWhite);

                RectangleF r = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
                using (GraphicsPath path = RoundRect(r, r.Height * 0.5f))
                using (SolidBrush bg = new SolidBrush(_checked ? AccentTeal : Color.FromArgb(212, 210, 204)))
                    g.FillPath(bg, path);

                float pad = 3.0f;
                float d = r.Height - pad * 2f;
                float kx = _checked ? (r.Right - pad - d) : (r.X + pad);
                using (SolidBrush kb = new SolidBrush(Color.White))
                    g.FillEllipse(kb, kx, r.Y + pad, d, d);
            }
        }

        // ---------------------------------------------------------------- 2-Row Click Marker Picker

        private sealed class MarkerPicker : Control
        {
            public event EventHandler SelectedKeyChanged;
            private static readonly string[] Keys = new string[] { "paw", "dot", "star", "heart", "arrow", "cross", "none" };
            private static readonly string[] Labels = new string[] { "Paw", "Dot", "Star", "Heart", "Arrow", "Cross", "None" };
            private readonly Color _markerColor;
            private string _sel;

            public string SelectedKey
            {
                get { return _sel; }
                set
                {
                    string nv = string.IsNullOrEmpty(value) ? "paw" : value;
                    if (nv != _sel)
                    {
                        _sel = nv;
                        Invalidate();
                        if (SelectedKeyChanged != null) SelectedKeyChanged(this, EventArgs.Empty);
                    }
                }
            }

            public MarkerPicker(string initial, Color markerColor)
            {
                _sel = string.IsNullOrEmpty(initial) ? "paw" : initial;
                _markerColor = markerColor;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
                BackColor = BgWhite;
                Cursor = Cursors.Hand;
            }

            private RectangleF CellRect(int idx)
            {
                const int cols = 4;
                const float gap = 6f;
                int row = idx / cols;
                int col = idx % cols;
                float cellW = (Width - gap * (cols - 1)) / cols;
                float cellH = (Height - gap) * 0.5f;
                return new RectangleF(col * (cellW + gap), row * (cellH + gap), cellW, cellH);
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                for (int i = 0; i < Keys.Length; i++)
                {
                    if (CellRect(i).Contains(e.X, e.Y))
                    {
                        SelectedKey = Keys[i];
                        return;
                    }
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(BgWhite);
                Color selBg = Color.FromArgb(232, 244, 242);
                Color idleBg = Color.FromArgb(245, 243, 238);
                Color idleBorder = Color.FromArgb(228, 225, 218);

                using (StringFormat sf = new StringFormat())
                using (Font f = new Font("Segoe UI", 8.8f, FontStyle.Regular))
                {
                    sf.Alignment = StringAlignment.Near;
                    sf.LineAlignment = StringAlignment.Center;
                    for (int i = 0; i < Keys.Length; i++)
                    {
                        RectangleF r = CellRect(i);
                        RectangleF rDraw = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
                        bool active = Keys[i] == _sel;
                        using (GraphicsPath path = RoundRect(rDraw, 8f))
                        using (SolidBrush bg = new SolidBrush(active ? selBg : idleBg))
                        using (Pen bp = new Pen(active ? AccentTeal : idleBorder, active ? 1.6f : 1f))
                        {
                            g.FillPath(bg, path);
                            g.DrawPath(bp, path);
                        }
                        if (Keys[i] == "none")
                        {
                            sf.Alignment = StringAlignment.Center;
                            using (SolidBrush tb = new SolidBrush(active ? AccentTeal : InkMuted))
                                g.DrawString(Labels[i], f, tb, rDraw, sf);
                            sf.Alignment = StringAlignment.Near;
                        }
                        else
                        {
                            Renderer.DrawMarkerGlyph(g, r.X + 18f, r.Y + r.Height * 0.5f, 0.78f, Keys[i], _markerColor);
                            RectangleF tr = new RectangleF(r.X + 31f, r.Y, r.Width - 33f, r.Height);
                            using (SolidBrush tb = new SolidBrush(active ? InkDark : InkMuted))
                                g.DrawString(Labels[i], f, tb, tr, sf);
                        }
                    }
                }
            }
        }

        // ---------------------------------------------------------------- Segmented Pill Picker

        private sealed class SegmentedPicker : Control
        {
            public event EventHandler SelectedIndexChanged;
            private readonly string[] _items;
            private int _sel;

            public int SelectedIndex
            {
                get { return _sel; }
                set
                {
                    int nv = Config.Clamp(value, 0, _items.Length - 1);
                    if (nv != _sel) { _sel = nv; Invalidate(); if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty); }
                }
            }

            public SegmentedPicker(string[] items, int initial)
            {
                _items = items; _sel = initial;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
                BackColor = BgWhite;
                Cursor = Cursors.Hand;
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                int idx = (int)Math.Floor(e.X / (float)Math.Max(1, Width) * _items.Length);
                SelectedIndex = idx;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(BgWhite);

                RectangleF outer = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                using (GraphicsPath op = RoundRect(outer, 10f))
                using (SolidBrush ob = new SolidBrush(Color.FromArgb(242, 240, 235)))
                    g.FillPath(ob, op);

                float segW = (Width - 6f) / _items.Length;
                RectangleF active = new RectangleF(3f + _sel * segW, 3f, segW, Height - 6f);
                using (GraphicsPath ap = RoundRect(active, 7f))
                using (SolidBrush ab = new SolidBrush(Color.White))
                using (Pen bp = new Pen(Color.FromArgb(222, 219, 212), 1f))
                { g.FillPath(ab, ap); g.DrawPath(bp, ap); }

                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                    for (int i = 0; i < _items.Length; i++)
                    {
                        RectangleF rc = new RectangleF(3f + i * segW, 0f, segW, Height);
                        using (SolidBrush tb = new SolidBrush(i == _sel ? InkDark : InkMuted))
                            g.DrawString(_items[i], Font, tb, rc, sf);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- Rounded Action Button

        private sealed class RoundedButton : Control
        {
            private readonly Color _bg, _fg, _hover;
            private bool _isHover;

            public RoundedButton(string text, Color bg, Color fg, Color hover)
            {
                Text = text; _bg = bg; _fg = fg; _hover = hover;
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
                BackColor = BgWhite;
                Cursor = Cursors.Hand;
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _isHover = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _isHover = false; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(BgWhite);

                RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
                using (GraphicsPath p = RoundRect(r, 9f))
                using (SolidBrush b = new SolidBrush(_isHover ? _hover : _bg))
                    g.FillPath(b, p);

                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center;
                    using (SolidBrush tb = new SolidBrush(_fg))
                        g.DrawString(Text, Font, tb, r, sf);
                }
            }
        }
    }
}
