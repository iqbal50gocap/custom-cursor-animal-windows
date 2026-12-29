using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace CatCursorFree
{
    // Text the pet is holding up. View is the visible part of its monitor in floor units, as Renderer.Draw sees it.
    internal sealed class PetNote
    {
        public string Text;
        public float Amount = 1f;
        public RectangleF View;
    }

    // Counts screen time and says when to pause. Time away from the keyboard counts as a break already taken.
    internal sealed class BreakTimer
    {
        public const double FocusMin = 25, ShortRestMin = 5, LongRestMin = 15;
        private const double AwaySec = 300, BackSec = 60;
        private const int RoundsPerLongRest = 4;

        private string _mode = "off";
        private int _minutes = 45;
        private double _elapsed;
        private bool _resting;
        private int _round;

        public void Configure(string mode, int minutes)
        {
            if (mode == _mode && minutes == _minutes) return;
            _mode = mode; _minutes = minutes;
            Restart();
        }

        public void Restart() { _elapsed = 0; _resting = false; _round = 0; }

        private double RestMin { get { return _round % RoundsPerLongRest == 0 ? LongRestMin : ShortRestMin; } }

        private double PhaseSec
        {
            get { return 60.0 * (_mode == "break" ? _minutes : _resting ? RestMin : FocusMin); }
        }

        public string Status
        {
            get
            {
                if (_mode == "off") return "";
                int left = (int)Math.Ceiling(Math.Max(0.0, PhaseSec - _elapsed) / 60.0);
                return (_resting ? "Break: " : _mode == "break" ? "Next break in " : "Focus: ") + left.ToString(CultureInfo.InvariantCulture) + " min" + (_mode == "break" ? "" : " left");
            }
        }

        // Returns the line to say when a phase ends, otherwise null.
        public string Step(double dt, double idleSec)
        {
            if (_mode == "off") return null;
            if (!_resting && idleSec >= AwaySec) { _elapsed = 0; return null; }
            _elapsed += dt;
            if (_elapsed < PhaseSec) return null;
            if (_mode == "break")
            {
                _elapsed = 0;
                return "Time for a break!\n" + _minutes.ToString(CultureInfo.InvariantCulture) + " minutes on screen";
            }
            if (_resting)
            {
                // nobody is back yet: focus starts when they are
                if (idleSec >= BackSec) return null;
                _resting = false; _elapsed = 0;
                return "Back to focus!\n25 minutes, you got this";
            }
            _round++;
            _resting = true; _elapsed = 0;
            return "Break time!\n" + ((int)RestMin).ToString(CultureInfo.InvariantCulture) + " minutes, go stretch";
        }
    }

    // Picks another pet from the favorites, or from everyone when nothing is starred.
    internal static class PetRotation
    {
        public static string Next(List<string> favorites, string current, Random rng)
        {
            List<string> pool = new List<string>();
            if (favorites.Count > 0) pool.AddRange(favorites);
            else for (int i = 0; i < Palettes.All.Length; i++) pool.Add(Palettes.All[i].Key);
            pool.Remove(current);
            return pool.Count == 0 ? current : pool[rng.Next(pool.Count)];
        }

        public static string DayKey(DateTime day) { return day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
    }

    internal static class PetMood
    {
        public const float NightNap = 0.6f;   // at night the pet dozes off after this share of the usual wait
        private const int NightFrom = 22, NightUntil = 5;
        private const float LowBattery = 0.20f;

        public static bool IsNight(DateTime now) { return now.Hour >= NightFrom || now.Hour < NightUntil; }

        // charge is 0..1; Windows reports 2.55 when there is no battery to read
        public static bool IsWeak(float charge, bool onBattery) { return onBattery && charge >= 0f && charge <= LowBattery; }
    }
}
