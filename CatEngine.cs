using System;
using System.Collections.Generic;

namespace CatCursorFree
{
    // Floor-plane controller for the cat. The pointer is a hotspot on the floor; the cat's root trails it by
    // one paw reach and its heading chases the pointer through a damped spring, so moving down turns the cat
    // to face the viewer, moving up turns its back, and left/right are real turns on the floor. Feet stay
    // pinned to floor spots and take steps when left behind. State changes never cut: the difference to the
    // last pose shown decays to zero along a quintic that matches position and speed.
    internal sealed class CatEngine
    {
        private const float SE = Renderer.SE;
        private static readonly float DEPTH = (float)Math.Pow(SE, 0.62);
        private const float PI = 3.14159265f, TAU = 6.2831853f, DEG = 0.01745329f;
        private const float Hero = -PI / 4f;

        // following
        private const float Tow = 0.026f, TowMax = 34f, BackSpeed = 200f, BackLag = 0.06f;
        private const float LeadSlow = 0.045f, LeadFast = 0.115f, LookAhead = 0.12f;
        private const float TurnW = 21f, TurnMax = 17f;
        private const float DashTime = 0.3f, JumpPx = 150f;
        // gait
        private const float WalkOn = 20f, WalkOff = 9f, RunOn = 185f, RunOff = 130f, WalkRate = 3.5f, RunRate = 4.6f;
        private const float StretchWalk = 1.32f, StretchRun = 1.8f, EaseWalk = 2.4f, EaseRun = 2.9f;
        private const float StepAt = 9f, StepMax = 17f, SettleAt = 2.2f;
        // rest
        private const float SitAfter = 1f, SleepAfter = 2.2f, FaceAfter = 0.5f;
        private float _sitAfter = SitAfter, _sleepAfter = SleepAfter;
        private const float WakePx = 5f, RunWakePx = 26f, FastWake = 0.26f;
        // shakes
        private const float HardWithin = 1.0f, HardLen = 55f, HardSpeed = 1100f, HardEach = 420f, HardEven = 0.25f;
        private const float SoftMin = 0.45f, SoftWithin = 2.6f, SoftLenMin = 7f, SoftLenMax = 200f, SoftDurMin = 0.06f, SoftDur = 0.36f;
        private const float SoftSpeedMin = 40f, SoftSpeedMax = 1100f, SoftEven = 0.3f, SoftGrow = 1.5f;
        private const float Straight = 1.27f, Cooldown = 1.2f, Quiet = 0.35f;
        // scroll roll
        private const float RollRateSlow = 1.15f, RollRateFast = 3f, RollPxSlow = 250f, RollPxFast = 4500f;
        private const float RollQuiet = 0.16f, RollFinish = 3.3f, RollUp = 0.9f, RollDemo = 1.6f;

        private const int LegFL = 0, LegFR = 1, LegBL = 2, LegBR = 3;
        private static readonly string[] PawClipName = new string[] { "pawLeft", "pawRight", "pawBoth" };
        private static readonly string[] PawSideName = new string[] { "left", "right", "both" };

        // ---------------------------------------------------------------- small types

        private struct Sample { public float X, Y, T; }
        private struct ShakeInfo { public int Kind, N; public float X, Y, Len; }
        private sealed class Stroke { public float Len, Dur, Path, Ux, Uy, T0, T, Mx, My; }
        private sealed class StepState { public float U, Dur, X, Z, Tx, Tz, H; public bool HasTarget; }
        private sealed class FootState
        {
            public float X, Z, Bx, Bz, By, Y, Rx, Rz, H, Curl, Lx, Lz;
            public bool Down = true, WasHit;
            public StepState Step;
        }
        private struct FootDist { public float D; public int Leg; }
        private sealed class GaitInfo
        {
            public float Stride;
            public float[] Mid = new float[4];
            public float[] Air;
            public float AirAt(float ph)
            {
                int m = Air.Length;
                int idx = (int)Math.Floor(Frac(ph) * m) % m;
                if (idx < 0) idx += m;
                return Air[idx];
            }
        }
        private sealed class Lag { public float Vx, Vz, Tx, Tz, Ax, Az; }

        // ---------------------------------------------------------------- pose channel table

        private const int GpRoot = 0, GpPelvis = 1, GpChest = 2, GpHead = 3, GpEarL = 4, GpEarR = 5, GpTail = 6;
        private const int GpLegFL = 7, GpLegFR = 8, GpLegBL = 9, GpLegBR = 10, GpEyes = 11, GpMouth = 12, GpFx = 13, GpOther = 14;
        private static readonly int N;
        private static readonly int[] Group;
        private static readonly string[] FieldName;
        private static readonly int YawIdx = -1;
        private static readonly GaitInfo[] GaitWalkBySpecies = new GaitInfo[Species.Count];
        private static readonly GaitInfo[] GaitRunBySpecies = new GaitInfo[Species.Count];
        private static readonly float SpinRate, Spin0;

        static CatEngine()
        {
            N = PoseReflect.Fields.Length;
            Group = new int[N];
            FieldName = new string[N];
            for (int i = 0; i < N; i++)
            {
                string n = PoseReflect.Fields[i].Name;
                FieldName[i] = n;
                int g = GpOther;
                if (n.StartsWith("Root")) g = GpRoot;
                else if (n.StartsWith("Pel")) g = GpPelvis;
                else if (n.StartsWith("Che")) g = GpChest;
                else if (n.StartsWith("Head")) g = GpHead;
                else if (n.StartsWith("EarL")) g = GpEarL;
                else if (n.StartsWith("EarR")) g = GpEarR;
                else if (n.StartsWith("Tail")) g = GpTail;
                else if (n.StartsWith("FL")) g = GpLegFL;
                else if (n.StartsWith("FR")) g = GpLegFR;
                else if (n.StartsWith("BL")) g = GpLegBL;
                else if (n.StartsWith("BR")) g = GpLegBR;
                else if (n.StartsWith("Eye")) g = GpEyes;
                else if (n.StartsWith("Mouth")) g = GpMouth;
                else if (n.StartsWith("Fx")) g = GpFx;
                Group[i] = g;
            }
            for (int i = 0; i < N; i++) if (FieldName[i] == "RootYaw") YawIdx = i;

            GaitWalkBySpecies[Species.Cat] = StudyGait("walk", Clips.WalkStrideFor(Species.Cat), Species.Cat);
            GaitRunBySpecies[Species.Cat] = StudyGait("run", Clips.RunStrideFor(Species.Cat), Species.Cat);
            GaitWalkBySpecies[Species.Dog] = GaitWalkBySpecies[Species.Cat];
            GaitRunBySpecies[Species.Dog] = GaitRunBySpecies[Species.Cat];
            GaitWalkBySpecies[Species.Rabbit] = StudyGait("walk", Clips.WalkStrideFor(Species.Rabbit), Species.Rabbit);
            GaitRunBySpecies[Species.Rabbit] = StudyGait("run", Clips.RunStrideFor(Species.Rabbit), Species.Rabbit);
            GaitWalkBySpecies[Species.Hamster] = StudyGait("walk", Clips.WalkStrideFor(Species.Hamster), Species.Hamster);
            GaitRunBySpecies[Species.Hamster] = StudyGait("run", Clips.RunStrideFor(Species.Hamster), Species.Hamster);
            GaitWalkBySpecies[Species.Bear] = StudyGait("walk", Clips.WalkStrideFor(Species.Bear), Species.Bear);
            GaitRunBySpecies[Species.Bear] = StudyGait("run", Clips.RunStrideFor(Species.Bear), Species.Bear);
            GaitWalkBySpecies[Species.Giraffe] = StudyGait("walk", Clips.WalkStrideFor(Species.Giraffe), Species.Giraffe);
            GaitRunBySpecies[Species.Giraffe] = StudyGait("run", Clips.RunStrideFor(Species.Giraffe), Species.Giraffe);
            GaitWalkBySpecies[Species.Bird] = StudyGait("walk", Clips.WalkStrideFor(Species.Bird), Species.Bird);
            GaitRunBySpecies[Species.Bird] = StudyGait("run", Clips.RunStrideFor(Species.Bird), Species.Bird);
            GaitWalkBySpecies[Species.Frog] = StudyGait("walk", Clips.WalkStrideFor(Species.Frog), Species.Frog);
            GaitRunBySpecies[Species.Frog] = StudyGait("run", Clips.RunStrideFor(Species.Frog), Species.Frog);
            GaitWalkBySpecies[Species.Flyer] = StudyGait("walk", Clips.WalkStrideFor(Species.Flyer), Species.Flyer);
            GaitRunBySpecies[Species.Flyer] = StudyGait("run", Clips.RunStrideFor(Species.Flyer), Species.Flyer);
            GaitWalkBySpecies[Species.Swimmer] = StudyGait("walk", Clips.WalkStrideFor(Species.Swimmer), Species.Swimmer);
            GaitRunBySpecies[Species.Swimmer] = StudyGait("run", Clips.RunStrideFor(Species.Swimmer), Species.Swimmer);
            GaitWalkBySpecies[Species.Jelly] = StudyGait("walk", Clips.WalkStrideFor(Species.Jelly), Species.Jelly);
            GaitRunBySpecies[Species.Jelly] = StudyGait("run", Clips.RunStrideFor(Species.Jelly), Species.Jelly);
            Spin0 = Clips.Loading(0f).SpinnerPhase;
            SpinRate = Frac(Clips.Loading(0.02f).SpinnerPhase - Spin0) / 0.02f / Clips.Duration("loading");
        }

        private static GaitInfo StudyGait(string name, float stride, int species)
        {
            const int M = 72;
            GaitInfo g = new GaitInfo();
            g.Stride = stride;
            float[] lo = new float[4], hi = new float[4], low = new float[M];
            for (int l = 0; l < 4; l++) { lo[l] = 1e9f; hi[l] = -1e9f; }
            for (int i = 0; i < M; i++)
            {
                Pose p = Clips.Pose(name, i / (float)M, 0f, species);
                float lw = 1e9f;
                for (int l = 0; l < 4; l++)
                {
                    float y = LegGet(p, l, 1), z = LegGet(p, l, 2);
                    if (y < lw) lw = y;
                    if (z < lo[l]) lo[l] = z;
                    if (z > hi[l]) hi[l] = z;
                }
                low[i] = lw;
            }
            for (int l = 0; l < 4; l++) g.Mid[l] = (lo[l] + hi[l]) * 0.5f;
            bool[] up = new bool[M];
            for (int i = 0; i < M; i++) up[i] = low[i] > 0.4f;
            float[] air = new float[M];
            for (int i = 0; i < M; i++)
            {
                if (!up[i]) { air[i] = -1f; continue; }
                int a = 0, b = 0;
                while (a < M && up[(i - a - 1 + M * 2) % M]) a++;
                while (b < M && up[(i + b + 1) % M]) b++;
                air[i] = (a + 0.5f) / (a + b + 1);
            }
            g.Air = air;
            return g;
        }

        private static float LegGet(Pose p, int l, int c)
        {
            switch (l * 4 + c)
            {
                case 0: return p.FLx; case 1: return p.FLy; case 2: return p.FLz; case 3: return p.FLc;
                case 4: return p.FRx; case 5: return p.FRy; case 6: return p.FRz; case 7: return p.FRc;
                case 8: return p.BLx; case 9: return p.BLy; case 10: return p.BLz; case 11: return p.BLc;
                default: return c == 0 ? p.BRx : c == 1 ? p.BRy : c == 2 ? p.BRz : p.BRc;
            }
        }

        private static void LegSet(Pose p, int l, int c, float v)
        {
            switch (l * 4 + c)
            {
                case 0: p.FLx = v; break; case 1: p.FLy = v; break; case 2: p.FLz = v; break; case 3: p.FLc = v; break;
                case 4: p.FRx = v; break; case 5: p.FRy = v; break; case 6: p.FRz = v; break; case 7: p.FRc = v; break;
                case 8: p.BLx = v; break; case 9: p.BLy = v; break; case 10: p.BLz = v; break; case 11: p.BLc = v; break;
                case 12: p.BRx = v; break; case 13: p.BRy = v; break; case 14: p.BRz = v; break; default: p.BRc = v; break;
            }
        }

        private static int[] Hits(string side)
        {
            if (side == "left") return new int[] { LegFL };
            if (side == "right") return new int[] { LegFR };
            return new int[] { LegFL, LegFR };
        }

        private static string PawClip(string side) { return side == "left" ? "pawLeft" : side == "right" ? "pawRight" : "pawBoth"; }

        private static bool Stationary(string n) { return n == "spinFall" || n == "purr360"; }
        private static bool IsRest(string n) { return n == "sit" || n == "lieDown" || n == "sleep"; }

        public static bool IsClip(string n)
        {
            switch (n)
            {
                case "idle": case "walk": case "run": case "sit": case "loading": case "lieDown": case "sleep":
                case "wake": case "pawLeft": case "pawRight": case "pawBoth": case "spinFall": case "purr360":
                case "stretch": case "meow": case "roll":
                    return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- math helpers

        private static float Mix(float a, float b, float t) { return a + (b - a) * t; }
        private static float ClampF(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        private static float Frac(float x) { return x - (float)Math.Floor(x); }
        private static float Sign(float v) { return v > 0f ? 1f : v < 0f ? -1f : 0f; }
        private static float Hypot(float x, float y) { return (float)Math.Sqrt(x * x + y * y); }
        private static float SS(float a, float b, float x) { x = ClampF((x - a) / (b - a), 0f, 1f); return x * x * (3f - 2f * x); }
        private static float Soft(float v, float m) { return m * (float)Math.Tanh(v / m); }
        private static float Wrap(float a) { return Clips.WrapAngle(a); }
        private static float Bump(float t, float c, float w) { float d = Math.Abs(t - c) / w; return d >= 1f ? 0f : (1f + (float)Math.Cos(d * PI)) * 0.5f; }
        // quintic weights of the starting offset and starting speed
        private static void Quintic(float T, float t, out float a, out float b)
        {
            float u = Math.Min(1f, t / T), u3 = u * u * u, u4 = u3 * u, u5 = u4 * u;
            a = 1f - 10f * u3 + 15f * u4 - 6f * u5;
            b = (u - 6f * u3 + 8f * u4 - 3f * u5) * T;
        }

        // ---------------------------------------------------------------- shake recogniser

        private sealed class Shake
        {
            private readonly List<Stroke> _s = new List<Stroke>();
            private bool _hasL;
            private float _lx, _ly, _kpx, _kpy, _kpt, _kex, _key, _ket, _kpath, _kpathE;

            public void Reset() { _s.Clear(); _hasL = false; }

            public bool Add(float x, float y, float t)
            {
                if (!_hasL)
                {
                    _hasL = true; _lx = x; _ly = y;
                    _kpx = x; _kpy = y; _kpt = t; _kex = x; _key = y; _ket = t; _kpath = 0f; _kpathE = 0f;
                    return false;
                }
                float d = Hypot(x - _lx, y - _ly);
                if (d < 2.5f) { if (Hypot(_kex - _kpx, _key - _kpy) < 4f) _kpt = t; return false; }
                _lx = x; _ly = y;
                _kpath += d;
                float cx = _kex - _kpx, cy = _key - _kpy, len = Hypot(cx, cy);
                if (len < 4f) { _kex = x; _key = y; _ket = t; _kpathE = _kpath; return false; }
                float pr = ((x - _kex) * cx + (y - _key) * cy) / len;
                if (pr >= 0f) { _kex = x; _key = y; _ket = t; _kpathE = _kpath; return false; }
                if (-pr < Math.Max(5f, 0.1f * len)) return false;
                Stroke s = new Stroke();
                s.Len = len; s.Dur = Math.Max(0.004f, (_ket - _kpt) / 1000f); s.Path = _kpathE;
                s.Ux = cx / len; s.Uy = cy / len; s.T0 = _kpt; s.T = _ket; s.Mx = (_kex + _kpx) * 0.5f; s.My = (_key + _kpy) * 0.5f;
                _s.Add(s);
                if (_s.Count > 24) _s.RemoveAt(0);
                _kpx = _kex; _kpy = _key; _kpt = _ket;
                _kex = x; _key = y; _ket = t;
                _kpathE = Hypot(x - _kpx, y - _kpy); _kpath = _kpathE;
                return true;
            }

            // newest-first unbroken run of straight back-and-forth strokes
            private List<Stroke> Chain(float lenMin, float durMax)
            {
                List<Stroke> o = new List<Stroke>();
                for (int i = _s.Count - 1; i >= 0; i--)
                {
                    Stroke s = _s[i];
                    if (s.Len < lenMin || s.Dur > durMax || s.Path / s.Len > Straight + (s.Len < 32f ? 4.5f : 1.5f) / s.Len) break;
                    if (o.Count > 0)
                    {
                        Stroke q = o[o.Count - 1];
                        if (s.Ux * q.Ux + s.Uy * q.Uy > -0.78f || q.T0 - s.T > 60f) break;
                    }
                    o.Add(s);
                }
                return o;
            }

            private static float Evenness(List<Stroke> a)
            {
                float mn = float.MaxValue, mx = 0f;
                for (int i = 0; i < a.Count; i++) { if (a[i].Len < mn) mn = a[i].Len; if (a[i].Len > mx) mx = a[i].Len; }
                return mx > 0f ? mn / mx : 0f;
            }

            private static float Sum(List<Stroke> a, int from, int to, bool dur)
            {
                float s = 0f; for (int i = from; i < to; i++) s += dur ? a[i].Dur : a[i].Len; return s;
            }

            // Kind: 0 none, 1 hard (knocked over), 2 soft (purr turn). N = strokes of anything shake-like now.
            public ShakeInfo Read(float t)
            {
                ShakeInfo r = new ShakeInfo();
                List<Stroke> all = Chain(SoftLenMin, 0.6f);
                List<Stroke> live = (all.Count > 0 && t - all[0].T < 420f) ? all : new List<Stroke>();
                r.N = live.Count;
                if (live.Count == 0) return r;
                int two = Math.Min(2, live.Count);
                for (int i = 0; i < two; i++) { r.X += live[i].Mx / two; r.Y += live[i].My / two; if (live[i].Len > r.Len) r.Len = live[i].Len; }
                if (live.Count >= 4)
                {
                    float len = Sum(live, 0, 4, false), dur = Sum(live, 0, 4, true);
                    bool each = true; for (int i = 0; i < 4; i++) if (live[i].Len / live[i].Dur < HardEach) { each = false; break; }
                    if (dur <= HardWithin && len / 4f >= HardLen && len / dur >= HardSpeed && each && Evenness(live.GetRange(0, 4)) >= HardEven) { r.Kind = 1; return r; }
                }
                List<Stroke> a = new List<Stroke>();
                bool prefix = true;
                for (int i = 0; i < live.Count; i++)
                {
                    Stroke s = live[i];
                    bool ok = t - s.T0 < SoftWithin * 1000f && s.Len <= SoftLenMax && s.Dur >= SoftDurMin;
                    if (ok && prefix) a.Add(s); else if (!ok) prefix = false;
                }
                if (a.Count >= 3 && prefix)
                {
                    int n = a.Count;
                    float len = Sum(a, 0, n, false), dur = Sum(a, 0, n, true);
                    float drift = Hypot(a[0].Mx - a[2].Mx, a[0].My - a[2].My);
                    float now = Math.Max(0.03f, (_ket - _kpt) / 1000f), cur = Hypot(_kex - _kpx, _key - _kpy);
                    float first2 = (a[0].Len + a[1].Len) / (a[0].Dur + a[1].Dur);
                    float rest = n > 2 ? Sum(a, 2, n, false) / Sum(a, 2, n, true) : 0f;
                    bool growing = first2 > SoftGrow * rest || (cur > 0.6f * a[0].Len && cur / now > SoftGrow * 1.25f * len / dur);
                    if ((t - a[n - 1].T0) / 1000f >= SoftMin && dur / n <= SoftDur && len / dur >= SoftSpeedMin && len / dur < SoftSpeedMax
                        && first2 < SoftSpeedMax && Evenness(a.GetRange(0, 3)) >= SoftEven && drift < 1.1f * len / n && !growing)
                        r.Kind = 2;
                }
                return r;
            }
        }

        // ---------------------------------------------------------------- state

        private float _now;
        private float _scale = 1f;
        private int _species = Species.Cat;
        private string _style = "";
        private int _pointerGap = 8;
        private const float WeakPace = 0.8f;
        private float _speedMult = 1f, _follow = 1f;
        private bool _sleepy, _weak;
        private bool _sleepEnabled = true;
        private bool _calm;
        private float _W = float.PositiveInfinity, _Hh = float.PositiveInfinity;

        private float ReachD() { return Math.Max(18f, Renderer.SpeciesReach(_species) + (_pointerGap - 8f)); }
        private float MaxTrailD() { return ReachD() + TowMax + 4f; }
        private GaitInfo ActiveWalkGait() { return GaitWalkBySpecies[_species]; }
        private GaitInfo ActiveRunGait() { return GaitRunBySpecies[_species]; }

        // pointer
        private float _ptrX, _ptrY, _ptrT;
        private bool _hasPtrT, _seen;
        private readonly List<Sample> _hist = new List<Sample>();
        private readonly Shake _shake = new Shake();
        private float _hold, _holdX, _holdZ;
        private ShakeInfo _shakeInfo;
        private bool _armed = true;
        private float _lastShakeT = -1e9f, _coolUntil = -1e9f, _coolSoft = -1e9f;
        private string _fired;
        private bool _blockSoft;

        // body
        private float _rx, _rz, _vx, _vz, _yaw, _yawV, _want;
        private int _turnSign;
        private float _hpX, _hpZ;
        private bool _hasDash; private float _dashV, _dashMax;
        private float _pushed; private bool _about; private int _pushSide;
        private bool _hasStroll; private float _strollTo, _strollW;
        private bool _hasAuto; private float _autoT, _autoDur, _autoR, _autoS, _autoYaw, _autoX, _autoZ, _autoPx, _autoPy;
        private string _restNext;
        private float _speed;
        private string _gait = "idle";
        private float _phase, _idleT, _slowT, _fastT, _satur, _hop, _leap;
        // rest
        private float _still, _anchorX, _anchorY, _grace;
        // main clip
        private string _main = "idle";
        private float _mainT;
        private bool _mainFull, _hasMainH; private float _mainHx, _mainHz, _mainLen, _mainFar, _mainV, _mainSum;
        private bool _loading; private float _loadUntil, _spinT, _spinA;
        // paw
        private bool _hasPaw, _pawHit, _pawNow, _pawChained, _hasPawMv; private string _pawSide = "left"; private float _pawT, _pawHx, _pawHz, _pawMv, _pawCx, _pawCz;
        private readonly List<string> _pawQ = new List<string>();
        // far tap: strike when the cat arrives
        private bool _hasWaiting; private readonly List<string> _waiting = new List<string>();
        // cry: the scream laid over the rest
        private bool _hasCry; private float _cryT, _cryClock, _cryLoud, _cryTo;
        // grip: what the front paws hold
        private bool _hasGrip, _gripOn; private float _gripG, _gripH, _gripDy, _gripOff, _gripT, _gripUntil = float.PositiveInfinity, _gripX, _gripZ;
        // scroll wheel
        private float _wheelD, _wheelDir = 1f, _wheelRate, _wheelUntil = -1e9f, _wheelDemo = -1e9f;
        // blending
        private readonly float[] _cur, _prv, _raw, _off, _vel, _tmp;
        private bool _bl, _blFresh; private float _blDur, _blT, _lastDt = 1f / 60f;
        private float _fxPhase, _eyesPhase;
        // secondary motion
        private readonly Lag _lag = new Lag();
        private float _tailX, _tailV, _lookYaw, _lookEx, _lookEy, _lookW = 1f;
        private readonly FootState[] _feet = new FootState[4];
        private readonly List<FootDist> _feetList = new List<FootDist>(4);

        // travel view
        private float _travel, _travelAng, _viewYaw, _tilt, _headTurn;
        private int _faceX = 1;

        private Pose _pose; private bool _hasOut;
        private string _state = "idle";

        public CatEngine() : this(Species.Cat, "")
        {
        }

        public CatEngine(int species) : this(species, "")
        {
        }

        public CatEngine(int species, string style)
        {
            _species = (species >= 0 && species < Species.Count) ? species : Species.Cat;
            _style = style ?? "";
            _cur = new float[N]; _prv = new float[N]; _raw = new float[N]; _off = new float[N]; _vel = new float[N]; _tmp = new float[N];
            _yaw = Hero; _want = Hero;
            Pose init = Clips.Idle(0f, _species);
            PoseReflect.Read(init, _cur);
            Array.Copy(_cur, _prv, N);
            _pose = init;
            float d = ReachD();
            _rx = -d * (float)Math.Sin(_yaw);
            _rz = -d * (float)Math.Cos(_yaw);
        }

        public void SetSpecies(int species)
        {
            SetPet(species, "");
        }

        public void SetPet(int species, string style)
        {
            int next = (species >= 0 && species < Species.Count) ? species : Species.Cat;
            string nextStyle = style ?? "";
            if (next == _species && nextStyle == _style) return;
            _species = next;
            _style = nextStyle;
            for (int i = 0; i < 4; i++) _feet[i] = null;
            _travel = 0f; _tilt = 0f; _headTurn = 0f;
            BlendStart(0.22f);
            ClampToPointer();
        }

        private static float StyleGaitScale(string style)
        {
            switch (style)
            {
                case "turtle": return 0.45f;
                case "axolotl": return 0.62f;
                case "elephant": return 0.76f;
                case "koala":
                case "capybara":
                case "hedgehog": return 0.80f;
                case "whale": return 0.78f;
                case "eagle":
                case "garuda": return 0.82f;
                case "penguin":
                case "owl": return 0.86f;
                case "shark": return 1.05f;
                case "arowana": return 0.92f;
                case "jellyfish": return 0.82f;
                case "squirrel": return 1.12f;
                case "pigeon": return 1.24f;
                default: return 1.0f;
            }
        }

        public void SetPointerGap(int gapPx)
        {
            if (gapPx < 0) gapPx = 0;
            if (gapPx > 32) gapPx = 32;
            _pointerGap = gapPx;
        }

        public void SetFollowSpeed(int percent)
        {
            if (percent < 10) percent = 10;
            if (percent > 100) percent = 100;
            // Nonlinear curve from 10% (calm walk) to 100% (snappy pursuit); 64% -> ~0.87x.
            float t = (percent - 10) / 90f;
            _follow = 0.14f + 1.46f * (float)Math.Pow(t, 1.35);
            _speedMult = _follow * (_weak ? WeakPace : 1f);
        }

        // Sleepy: heavy lids and yawns. Weak: head, ears and tail hang and the pace drops.
        public void SetMood(bool sleepy, bool weak)
        {
            _sleepy = sleepy; _weak = weak;
            _speedMult = _follow * (weak ? WeakPace : 1f);
        }

        public void SetSleepEnabled(bool on)
        {
            _sleepEnabled = on;
            if (!on && (_main == "lieDown" || _main == "sleep")) Up(0.18f);
        }

        // ---------------------------------------------------------------- read-only view

        public Pose Pose { get { return _pose; } }
        public float Heading { get { return _yaw; } }
        public string State { get { return _state; } }
        public string Gait { get { return _gait; } }
        public string Clip { get { return _main; } }
        public float PointerX { get { return _ptrX; } }
        public float PointerY { get { return _ptrY; } }
        public float RootX { get { return _rx; } }
        public float RootZ { get { return _rz; } }
        public bool Loading { get { return _loading; } }
        public bool HasGrip { get { return _hasGrip; } }

        private float Fx(float px) { return px / _scale; }
        private float Fz(float py) { return py / (_scale * SE); }
        private float Sx(float x) { return x * _scale; }
        private float Sy(float z) { return z * _scale * SE; }

        // ---------------------------------------------------------------- settings

        public void SetBounds(float w, float h)
        {
            _W = w > 0f ? w : float.PositiveInfinity;
            _Hh = h > 0f ? h : float.PositiveInfinity;
            float x = ClampF(_ptrX, 0f, _W), y = ClampF(_ptrY, 0f, _Hh);
            if (x != _ptrX || y != _ptrY) { _ptrX = x; _ptrY = y; _hist.Clear(); _shake.Reset(); StartDash(); }
        }

        public void SetScale(float v)
        {
            if (!(v > 0f) || v == _scale) return;
            // about the hotspot
            float ax = Fx(_ptrX), az = Fz(_ptrY);
            _scale = v;
            float kx = Fx(_ptrX) - ax, kz = Fz(_ptrY) - az;
            _rx += kx; _rz += kz; _hpX += kx; _hpZ += kz; _holdX += kx; _holdZ += kz;
            if (_hasMainH) { _mainHx += kx; _mainHz += kz; }
            if (_hasGrip) { _gripX += kx; _gripZ += kz; }
            if (_hasAuto) { _autoX += kx; _autoZ += kz; }
            if (_hasPaw && _pawHit) { _pawHx += kx; _pawHz += kz; }
            for (int l = 0; l < 4; l++)
            {
                FootState f = _feet[l];
                if (f == null) continue;
                f.X += kx; f.Z += kz;
                if (f.Step != null)
                {
                    f.Step.X += kx; f.Step.Z += kz;
                    if (f.Step.HasTarget) { f.Step.Tx += kx; f.Step.Tz += kz; }
                }
            }
        }

        public void SetReducedMotion(bool v)
        {
            if (_calm != v) { _calm = v; BlendStart(0.15f); }
        }

        public void SetLoading(bool v)
        {
            _loading = v;
            if (!v) _loadUntil = 0f;
        }

        // Total idle time before the cat is curled up asleep, split into a first sit and the wait before lying down.
        public void SetSleepAfter(float seconds)
        {
            if (float.IsNaN(seconds) || seconds < 0.5f) seconds = 0.5f;
            _sitAfter = Math.Min(SitAfter, seconds * 0.35f);
            _sleepAfter = Math.Max(0.15f, seconds - _sitAfter);
        }

        // ---------------------------------------------------------------- input

        public void SetPointer(float x, float y) { SetPointer(x, y, float.NaN); }

        public void SetPointer(float x, float y, float tMs)
        {
            if (float.IsNaN(x) || float.IsNaN(y) || float.IsInfinity(x) || float.IsInfinity(y)) return;
            if (float.IsNaN(tMs) || float.IsInfinity(tMs)) tMs = _now;
            x = ClampF(x, 0f, _W); y = ClampF(y, 0f, _Hh);
            float d = Hypot(x - _ptrX, y - _ptrY);
            float gap = !_hasPtrT ? 1e9f : tMs - _ptrT;
            if (gap < 0f) tMs = _ptrT;
            bool firstSeen = !_seen;
            bool jump = d > JumpPx && (gap > 70f || !_seen);
            _ptrX = x; _ptrY = y; _ptrT = tMs; _hasPtrT = true; _seen = true;
            if (firstSeen)
            {
                float dReach = ReachD();
                _rx = Fx(x) - dReach * (float)Math.Sin(_yaw);
                _rz = Fz(y) - dReach * (float)Math.Cos(_yaw);
                _hpX = Fx(x); _hpZ = Fz(y);
            }
            if (jump) { _shake.Reset(); _hist.Clear(); }
            Sample s = new Sample(); s.X = x; s.Y = y; s.T = tMs; _hist.Add(s);
            if (_hist.Count > 400) _hist.RemoveRange(0, 200);
            if (_hasAuto && Hypot(x - _autoPx, y - _autoPy) > 18f) _hasAuto = false;
            if (jump || _hasAuto) return;
            if (_shake.Add(x, y, tMs)) Judge(tMs);
        }

        public void PointerLeave() { _shake.Reset(); _shakeInfo = new ShakeInfo(); _seen = false; }

        public void Press(string side)
        {
            if (side != "left" && side != "right" && side != "both") side = "left";
            _hasAuto = false; _restNext = null; _still = 0f; _anchorX = _ptrX; _anchorY = _ptrY; _grace = 0f;
            if (_main == "spinFall" || (_hasGrip && _gripOn)) return;
            if (_hasWaiting) { _waiting.Add(side); if (_waiting.Count > 3) _waiting.RemoveAt(0); return; }
            if (_hasDash) { Rouse(true); _hasWaiting = true; _waiting.Clear(); _waiting.Add(side); return; }
            Strike(side);
        }

        public void Scroll(float dx, float dy)
        {
            float d = Math.Abs(dy) >= Math.Abs(dx) ? dy : dx;
            if (d == 0f || float.IsNaN(d) || float.IsInfinity(d)) return;
            _wheelD += ClampF(d, -600f, 600f); _wheelDir = Sign(d);
            _wheelUntil = Math.Max(_wheelUntil, _now + RollQuiet * 1000f);
        }

        public void Grab(float height, float dy, float untilMs)
        {
            if (_main == "spinFall") return;
            _hasAuto = false; _hasStroll = false; _restNext = null; _hasWaiting = false; _hasPaw = false; _pawQ.Clear(); _grace = 0f;
            if (_main != "idle") { Go("idle", 0.16f, 0f); _idleT = 0f; _gait = "idle"; }
            if (!_hasGrip) { _gripG = 0f; _gripOff = 0f; _gripT = 0f; _gripX = 0f; _gripZ = 0f; }
            _hasGrip = true; _gripOn = true; _gripH = height; _gripDy = dy;
            _gripUntil = untilMs > 0f ? untilMs : float.PositiveInfinity;
        }

        public void Drop() { if (_hasGrip) _gripOn = false; }

        public void SetGrip(bool on, float height, float dy)
        {
            if (on) { if (!_hasGrip || !_gripOn) Grab(height, dy, float.PositiveInfinity); }
            else Drop();
        }

        // Takes the paw-hit flag: true once per swat, when the paw reaches the hotspot. side is the paw
        // that landed ("left", "right", or "both" for the double-paw swat).
        public bool TakePawHit(out string side)
        {
            side = _pawSide;
            if (!_pawNow) return false;
            _pawNow = false;
            return true;
        }

        private void Rest() { _still = 0f; _anchorX = _ptrX; _anchorY = _ptrY; _grace = 24f; }

        private void Judge(float t)
        {
            ShakeInfo r = _shake.Read(t);
            _shakeInfo = r;
            if (r.N >= 2) _lastShakeT = t;
            if (r.Kind == 0) return;
            if (_main == "spinFall" || _hasGrip || !_armed || t < _coolUntil) return;
            if (r.Kind == 2 && (_blockSoft || t < _coolSoft || _main == "purr360")) return;
            _fired = r.Kind == 1 ? "spinFall" : "purr360";
            _armed = false;
        }

        private void StartDash()
        {
            float d = Hypot(Fx(_ptrX) - _rx, Fz(_ptrY) - _rz) - ReachD();
            _hasDash = true; _dashV = 0f; _dashMax = ClampF((d / DashTime) * _speedMult, 300f, 9000f);
        }

        public void Strike(string side)
        {
            if (_main == "purr360") Go("idle", 0.12f, 0f);
            if (IsRest(_main) || _main == "wake" || _main == "loading" || _main == "roll") { Go("idle", 0.13f, 0f); _idleT = 0f; _gait = "idle"; }
            if (!_hasPaw)
            {
                _hasPaw = true; _pawSide = side; _pawT = 0f; _pawHit = false; _pawNow = false; _pawChained = false; _hasPawMv = false; _pawMv = 0f;
                _pawQ.Clear();
                return;
            }
            if (_pawQ.Count < 3) _pawQ.Add(side); else _pawQ[2] = side;
        }

        private void Up(float d) { Go("idle", d, 0f); _gait = "idle"; _idleT = 0f; }

        // on its feet from whatever it was doing: straight up from sitting, a quick scramble from lying down
        private void Rouse(bool quick)
        {
            string n = _main;
            if (n == "sit" || n == "loading" || n == "roll" || (n == "lieDown" && _mainT < Clips.SitAt + 0.12f)) Up(0.17f);
            else if (n == "purr360") Up(0.14f);
            else if (n == "lieDown" || n == "sleep")
            {
                Go("wake", n == "sleep" ? 0.05f : 0.12f, 0f);
                _mainFull = !quick;
                if (quick && !_calm) _hop = 1f;
            }
            else if (n == "wake" && quick && _mainFull)
            {
                if (_mainT > Clips.RiseAt) Up(0.16f); else _mainFull = false;
            }
        }

        public void Meow(float loud)
        {
            if (_main == "spinFall") return;
            if (float.IsNaN(loud) || float.IsInfinity(loud)) loud = 1f;
            loud = ClampF(loud, 0f, 1f);
            _still = 0f; _grace = 0f; _anchorX = _ptrX; _anchorY = _ptrY;
            if (_main == "lieDown" || _main == "sleep" || _main == "wake") { Go("idle", 0.16f, 0f); _idleT = 0f; _gait = "idle"; }
            if (!_hasCry) { _hasCry = true; _cryT = 0f; _cryClock = 0f; _cryLoud = loud; _cryTo = loud; return; }
            _cryTo = loud;
            if (_cryT > 0.72f)
            {
                float v = MeowAt(_cryT), a = 0.05f, b = 0.17f;
                for (int i = 0; i < 12; i++) { float m = (a + b) * 0.5f; if (MeowAt(m) < v) a = m; else b = m; }
                _cryT = a;
            }
            else if (_cryT > 0.17f) _cryT = 0.17f;
        }

        private static float MeowAt(float t)
        {
            return SS(0.03f, 0.17f, t) * (1f - SS(0.72f, 0.95f, t)) - 0.16f * Bump(t, 0.03f, 0.05f);
        }

        private void SettleInto(string name)
        {
            _restNext = null;
            _still = name == "sleep" ? _sleepAfter : _sitAfter;
            Go(name, name == "lieDown" ? 0.16f : 0.32f, 0f);
        }

        public void Trigger(string name)
        {
            if (_hasGrip && !float.IsInfinity(_gripUntil)) Drop();
            if (!IsClip(name)) return;
            _hasAuto = false; _hasDash = false; _hasStroll = false; _restNext = null;
            string side = name == "pawLeft" ? "left" : name == "pawRight" ? "right" : name == "pawBoth" ? "both" : null;
            if (side != null) { if (_main != "spinFall") { Strike(side); _still = 0f; } return; }
            _hasPaw = false; _pawQ.Clear(); _hasWaiting = false;
            if (Stationary(name)) { _fired = name; _armed = false; Rest(); return; }
            if (name == "meow") { Meow(1f); return; }
            if (name == "stretch") { Rest(); Grab(0f, 0f, _now + 2400f); return; }
            if (name == "roll") { _wheelDir = 1f; _wheelRate = 1800f; _wheelDemo = _now + RollDemo * 1000f; _wheelUntil = _wheelDemo; Rest(); return; }
            if (name == "loading") { _loadUntil = _now + 4000f; Rest(); return; }
            if (name == "walk" || name == "run")
            {
                bool run = name == "run" && !_calm;
                float r = run ? 135f : 46f, v = run ? 340f : 105f;
                float cxs = !float.IsInfinity(_W) ? Fx(_W * 0.5f) - _rx : 1f;
                float czs = !float.IsInfinity(_Hh) ? Fz(_Hh * 0.5f) - _rz : 0f;
                float s = cxs * (float)Math.Cos(_yaw) - czs * (float)Math.Sin(_yaw) >= 0f ? 1f : -1f;
                Rouse(true);
                if (_main == "spinFall") return;
                _hasAuto = true; _autoT = 0f; _autoDur = TAU * r / v; _autoR = r; _autoS = s; _autoYaw = _yaw;
                _autoX = Fx(_ptrX); _autoZ = Fz(_ptrY); _autoPx = _ptrX; _autoPy = _ptrY;
                Rest();
                return;
            }
            Rest();
            if (IsRest(name))
            {
                // turn to show the face first (see Update)
                if (Math.Abs(Wrap(RestYaw() - _yaw)) > 0.05f || _main == "spinFall")
                {
                    if (_main != "idle") { Go("idle", 0.16f, 0f); _idleT = 0f; }
                    _gait = "idle"; _restNext = name;
                    return;
                }
                SettleInto(name);
            }
            else if (name == "idle") Up(0.16f);
            else { Go(name, 0.32f, 0f); _mainFull = true; }
        }

        // ---------------------------------------------------------------- clip changes and blending

        private void BlendStart(float dur) { _bl = true; _blDur = dur; _blT = 0f; _blFresh = true; }

        private void Go(string name, float dur, float t0)
        {
            if (Stationary(_main))
            {
                // hand the clip's own turn over to the heading
                float y = _cur[YawIdx];
                _yaw = Wrap(_yaw + y); _want = Wrap(_want + y);
                _prv[YawIdx] -= y; _cur[YawIdx] = 0f; _yawV = 0f;
            }
            _main = name; _mainT = t0;
            _mainFull = false; _hasMainH = false; _mainHx = 0f; _mainHz = 0f; _mainLen = 0f; _mainFar = 0f; _mainV = 0f; _mainSum = 0f;
            BlendStart(dur);
        }

        // ---------------------------------------------------------------- pointer speed (px/s)

        private void PointerVel(out float vx, out float vy)
        {
            vx = 0f; vy = 0f;
            List<Sample> h = _hist;
            if (h.Count < 2) return;
            float t1 = Math.Max(_now, h[h.Count - 1].T), t0 = t1 - 50f;
            int i = h.Count - 1;
            while (i > 0 && h[i].T > t0) i--;
            float ax = h[i].X, ay = h[i].Y, at = h[i].T;
            if (at < t0 && i + 1 < h.Count)
            {
                Sample b = h[i + 1];
                float gap = Math.Max(1f, b.T - at);
                float u = ClampF((t0 - at) / gap, 0f, 1f);
                if (b.T - at > 120f) { ax = b.X; ay = b.Y; }
                else { ax = Mix(ax, b.X, u); ay = Mix(ay, b.Y, u); }
            }
            Sample l = h[h.Count - 1];
            vx = (l.X - ax) / 0.05f; vy = (l.Y - ay) / 0.05f;
        }

        // ---------------------------------------------------------------- resting direction

        private float RestOff(float a)
        {
            float d = ReachD();
            float x = Sx(Fx(_ptrX) - d * (float)Math.Sin(a)), y = Sy(Fz(_ptrY) - d * (float)Math.Cos(a));
            float off = 0.06f * Math.Max(0f, Math.Max(20f - x / _scale, x / _scale - (_W / _scale - 20f)));
            if (!(y > 60f * _scale && y < _Hh)) off += 50f;
            return off;
        }

        // A resting direction that shows the face and keeps the cat on the page; the curled and sitting
        // poses only read around the hero view.
        private float RestYaw()
        {
            float y0 = Wrap(_yaw), lo = -1.35f, hi = -0.5f;
            if (y0 > lo && y0 < hi && RestOff(y0) == 0f) return y0;
            float best = 0f, bd = 1e9f;
            for (int i = -20; i <= 20; i++)
            {
                float a = i * PI / 20f;
                float d = Math.Abs(Wrap(a - y0)) + 3f * Math.Abs(Wrap(a - ClampF(a, lo + 0.25f, hi - 0.25f))) + RestOff(a);
                if (d < bd) { bd = d; best = a; }
            }
            return best;
        }

        // ---------------------------------------------------------------- root motion, one substep

        private void MoveRoot(float h, float hx, float hz, float vpx, float vpz)
        {
            float reachD = ReachD();
            float dx = hx - _rx, dz = hz - _rz, d = Hypot(dx, dz);
            if (d < 1e-6f) d = 1e-6f;
            float ps = Hypot(vpx, vpz * DEPTH);
            // the pointer has clearly turned back: face that way at once and let it come past
            if (!_about && _pushed > 7f && ps > 110f && _hold == 0f && !_hasStroll) _about = true;
            if (_about && (ps < 70f || _hold > 0f || (dx * vpx + dz * vpz) > 0.3f * reachD * Hypot(vpx, vpz))) _about = false;
            // heading spring
            float lead = Mix(LeadSlow, LeadFast, SS(150f, 420f, ps)) * (1f - _hold);
            float lx = vpx * lead, lz = vpz * lead, ll = Hypot(lx, lz), lm = 1.6f * reachD;
            if (ll > lm) { lx *= lm / ll; lz *= lm / ll; }
            float ax = dx + lx, az = dz + lz;
            if (_hasStroll) _want = Wrap(_want + ClampF(Wrap(_strollTo - _want), -_strollW * h, _strollW * h));
            else if (_about) _want = (float)Math.Atan2(vpx, vpz);
            else if (_hold < 0.3f && Hypot(ax, az) > Mix(0.45f, 0.2f, SS(150f, 420f, ps)) * reachD) _want = (float)Math.Atan2(ax, az);
            float e = Wrap(_want - _yaw);
            if (Math.Abs(e) > 2.6f && _turnSign == 0) _turnSign = (float)Math.Sin(_yaw) > 0f ? -1 : 1;   // about-turn past the viewer
            if (Math.Abs(e) > 2.4f && _turnSign != 0 && Sign(e) != _turnSign) e += TAU * _turnSign;
            else _turnSign = Math.Abs(e) > 0.6f ? (int)Sign(e) : 0;
            float wn = TurnW, acc = wn * wn * e - 2f * wn * _yawV;
            _yawV = ClampF(_yawV + acc * h, -TurnMax, TurnMax);
            _yaw = Wrap(_yaw + _yawV * h);

            // translation
            float ox = _rx, oz = _rz;
            if (_hasStroll)
            {
                // round the paw's spot
                float gx = hx - reachD * (float)Math.Sin(_yaw) - _rx, gz = hz - reachD * (float)Math.Cos(_yaw) - _rz;
                float gl = Hypot(gx, gz); if (gl < 1e-6f) gl = 1e-6f;
                float k = Math.Min(1f, 700f * h / gl);
                _rx += gx * k; _rz += gz * k;
            }
            else if (d > reachD)
            {
                float ex = d - reachD;
                float step;
                if (_hasGrip || _hold > 0.5f)
                {
                    step = ex * (1f - (float)Math.Exp(-h / Tow));
                }
                else
                {
                    // Steady velocity-capped pursuit so fast mouse flicks don't teleport the pet.
                    float maxSpeed = 680f * _speedMult;
                    float desired = ex * (1f - (float)Math.Exp(-h / (0.045f / Math.Max(0.25f, _speedMult))));
                    step = Math.Min(ex, Math.Min(desired, maxSpeed * h));
                }
                _rx += dx / d * step; _rz += dz / d * step;
                _hasDash = false;
            }
            else _hasDash = false;

            if (!_hasStroll && !_hasDash)
            {
                dx = hx - _rx; dz = hz - _rz; d = Hypot(dx, dz);
                if (d < 1e-6f) d = 1e-6f;
                // settle: bring the paw's spot exactly under the pointer, stepping back if need be
                float sY = (float)Math.Sin(_yaw), cY = (float)Math.Cos(_yaw);
                float al = d < 0.45f * reachD ? 1f : SS(-0.1f, 0.7f, (dx * sY + dz * cY) / d);
                float gx = dx - reachD * sY, gz = dz - reachD * cY, gl = Hypot(gx, gz);
                float gd = Hypot(gx, gz * DEPTH); if (gd < 1e-6f) gd = 1e-6f;
                float cap = BackSpeed * _speedMult * (gl / gd) * al * (1f - 0.92f * SS(260f, 700f, ps)) * (d < reachD + 0.5f ? 1f : 0.4f) * (_about ? 0.15f : 1f);
                float skip = SS(4f, 13f, _pushed) * (1f - SS(95f, 125f, ps));
                float f = vpx * sY + vpz * cY;
                float st = (1f - 0.85f * skip * SS(4f, 25f, -f)) * Math.Min(gl * (1f - (float)Math.Exp(-h / BackLag)), cap * h);
                if (gl > 1e-6f) { _rx += gx / gl * st; _rz += gz / gl * st; }
                // pushed backwards for more than a step: skip round the paw the short way
                if (f < -4f)
                {
                    _pushed = Math.Min(60f, _pushed - f * h * Hypot(sY, cY * DEPTH));
                    float sd = vpx * cY - vpz * sY;
                    if (Math.Abs(sd) > 0.3f * ps ? _pushed < 10f : _pushSide == 0)
                        _pushSide = Math.Abs(sd) > 0.3f * ps ? (sd > 0f ? -1 : 1) : (sY > 0f ? 1 : -1);
                    float k = Math.Min(5.5f * skip * -f, 430f) * h;
                    _rx += cY * k * _pushSide; _rz -= sY * k * _pushSide;
                }
                else
                {
                    _pushed = Math.Max(0f, _pushed - 40f * h - Math.Max(0f, f) * h);
                    if (_pushed <= 0f) _pushSide = 0;
                }
            }
            _vx = (_rx - ox) / h; _vz = (_rz - oz) / h;
        }

        // A teleporting pointer would otherwise leave the root far outside the overlay bitmap (which is anchored
        // at the cursor) while the dash or a pinned clip catches up. Keep the root within the canvas envelope.
        private void ClampToPointer()
        {
            float maxTrail = MaxTrailD();
            float ptx = Fx(_ptrX), ptz = Fz(_ptrY);
            float trx = _rx - ptx, trz = _rz - ptz, trl = Hypot(trx, trz);
            if (trl > maxTrail)
            {
                float ck = maxTrail / trl;
                _rx = ptx + trx * ck; _rz = ptz + trz * ck;
            }
        }

        // phase of a gait whose paws are nearest to where the paws are now
        private float MatchPhase(string n)
        {
            float best = 0f, bd = 1e9f;
            float c = (float)Math.Cos(_yaw), s = (float)Math.Sin(_yaw);
            for (int i = 0; i < 24; i++)
            {
                Pose p = Clips.Pose(n, i / 24f, 0f, _species);
                float d = 0f;
                for (int l = 0; l < 4; l++)
                {
                    FootState f = _feet[l];
                    if (f == null) return 0f;
                    float x = f.X - _rx, z = f.Z - _rz, lz = x * s + z * c;
                    float dz = lz - LegGet(p, l, 2), dy = f.Y - LegGet(p, l, 1);
                    d += dz * dz + 2f * dy * dy;
                }
                if (d < bd) { bd = d; best = i / 24f; }
            }
            return best;
        }

        // ---------------------------------------------------------------- one frame

        // Advance by dt seconds, keeping the engine's own clock for events that arrive without a timestamp.
        public void Update(float dt)
        {
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            if (dt > 0.05f) dt = 0.05f;
            _now += dt * 1000f;
            Step(dt);
        }

        // Advance by dt seconds on a clock shared with the caller's input timestamps (milliseconds).
        public void UpdateAt(float dt, float clockMs)
        {
            _now = clockMs;
            Step(dt);
        }

        private void Step(float dt)
        {
            if (float.IsNaN(dt) || dt < 0f) dt = 0f;
            if (dt > 0.05f) dt = 0.05f;
            if (dt < 1e-4f)
            {
                if (_hasOut) return;
                dt = 1e-4f;
            }
            float pvx, pvy;
            PointerVel(out pvx, out pvy);
            float ps = Hypot(pvx, pvy);

            // movement and rest bookkeeping
            float moved = Hypot(_ptrX - _anchorX, _ptrY - _anchorY);
            _still += dt;
            float need = Math.Max(_grace, _main == "sleep" || _main == "lieDown" ? WakePx : IsRest(_main) ? 3.5f : 2.5f);
            bool stirred = moved > need;
            if (_shakeInfo.N != 0 && _now - _lastShakeT > Quiet * 1000f) _shakeInfo = new ShakeInfo();
            if (_now - _lastShakeT > Quiet * 1000f && _now > _coolUntil && !Stationary(_main)) { _armed = true; _blockSoft = false; }
            if (_hasGrip) { _still = 0f; if (_now > _gripUntil) Drop(); }

            // gestures
            if (_fired != null)
            {
                string fn = _fired; _fired = null;
                if (!(fn == "purr360" && _main == "spinFall"))
                {
                    _hasPaw = false; _pawQ.Clear(); _hasWaiting = false; _hasStroll = false; _hasAuto = false; _hasDash = false;
                    Go(fn, 0.1f, 0f);
                    // centre of the shake, if there was one
                    _mainHx = _hold > 0f ? _holdX : _hpX; _mainHz = _hold > 0f ? _holdZ : _hpZ; _hasMainH = true;
                    _mainLen = Fx(_shakeInfo.Len > 0f ? _shakeInfo.Len : 40f);
                    if (fn == "purr360") { _armed = true; _mainFar = 0f; }
                    _blockSoft = true;
                }
            }
            // scrolling: curl up and roll
            if (dt > 0f)
            {
                float wantRate = _now < _wheelDemo ? 1800f : Math.Abs(_wheelD) / dt;
                _wheelRate += (wantRate - _wheelRate) * (1f - (float)Math.Exp(-dt / 0.14f));
            }
            _wheelD = 0f;
            bool rolling = _now < _wheelUntil;
            if (rolling && _main != "roll" && _main != "spinFall" && !_hasPaw && !_hasWaiting && !_hasGrip)
            {
                _hasAuto = false; _hasStroll = false; _restNext = null;
                Go("roll", 0.15f, 0f); _mainV = 0f; _mainSum = 0f;
                // side on, a little toward the viewer: the wheel shows, and so does the face
                float side = 65f * DEG * ((float)Math.Sin(_yaw) > 0f ? 1f : -1f);
                if (!_hasDash && _speed < WalkOn) { _hasStroll = true; _strollTo = side; _strollW = 260f / ReachD(); }
            }

            // main clip
            float alt = _calm && Stationary(_main) ? 1.5f : Clips.Duration(_main);
            if (_main == "spinFall")
            {
                _mainT += dt / alt; _still = 0f; _anchorX = _ptrX; _anchorY = _ptrY;
                if (_mainT >= 1f)
                {
                    Go("idle", 0.12f, 0f); _gait = "idle"; _idleT = 0f;
                    _coolUntil = _now + Cooldown * 1000f; _armed = false;
                    if (Hypot(Fx(_ptrX) - _rx, Fz(_ptrY) - _rz) > ReachD() + 30f) StartDash();
                }
            }
            else if (_main == "purr360")
            {
                _mainT += dt / alt; _still = 0f; _anchorX = _ptrX; _anchorY = _ptrY;
                _mainFar = Hypot(Fx(_ptrX) - _mainHx, Fz(_ptrY) - _mainHz) > Math.Max(80f, _mainLen * 1.2f) ? _mainFar + dt : 0f;
                bool gone = _mainFar > 0.14f;       // the pointer has really left; a swing out and back has not
                if (_mainT >= 1f || gone)
                {
                    Go("idle", gone ? 0.14f : 0.1f, 0f); _gait = "idle"; _idleT = 0f;
                    _coolSoft = _now + Cooldown * 1000f;
                }
            }
            else if (_main == "wake")
            {
                bool fast = !_mainFull;
                _mainT += dt / (fast ? FastWake / Clips.RiseAt : Clips.Duration("wake"));
                if (_mainFull && (moved > Math.Max(RunWakePx, _grace) || (ps > 260f && moved > _grace + 8f))) Rouse(true);
                if (fast ? _mainT >= Clips.RiseAt : _mainT >= 1f)
                {
                    Go("idle", fast ? 0.18f : 0.05f, 0f); _gait = "idle"; _idleT = 0f;
                    _still = 0f; _anchorX = _ptrX; _anchorY = _ptrY; _grace = 0f;
                }
            }
            else if (IsRest(_main))
            {
                _mainT += dt / Clips.Duration(_main);
                if (stirred || (_loading && !_hasPaw)) Rouse(moved > RunWakePx || ps > 260f || _loading);
                else if (!_sleepEnabled && (_main == "lieDown" || _main == "sleep")) Up(0.18f);
                else if (_main == "lieDown" && _mainT >= 1f) Go("sleep", 0.05f, 0f);
                else if (_main == "sit" && _sleepEnabled && _still > _sleepAfter) Go("lieDown", 0.12f, Clips.SitAt);
            }
            else if (_main == "loading") _mainT += dt / Clips.Duration("loading");
            else if (_main == "roll")
            {
                _still = 0f;
                float sv = _mainV > 0f ? 1f : _mainV < 0f ? -1f : 0f;
                float v = rolling
                    ? _wheelDir * Mix(RollRateSlow, RollRateFast, SS(RollPxSlow, RollPxFast, _wheelRate))
                    : (sv != 0f ? sv : 1f) * Math.Max(Math.Abs(_mainV), RollFinish);
                _mainV += (v - _mainV) * (1f - (float)Math.Exp(-dt / 0.07f));
                float p0 = _mainT - RollUp; _mainT += _mainV * dt; _mainSum += Math.Abs(_mainV) * dt;
                // over: finish the turn, then roll up onto the feet
                float p1 = _mainT - RollUp;
                bool landed = (float)Math.Floor(p0) != (float)Math.Floor(p1) || _calm;
                if (!rolling && landed && (_mainSum > 0.6f || _calm))
                {
                    if (!_calm) _mainT = RollUp;
                    Go("idle", 0.26f, 0f); _gait = "idle"; _idleT = 0f; _anchorX = _ptrX; _anchorY = _ptrY; _grace = 0f;
                }
            }
            if (stirred && _main != "wake")
            {
                _still = 0f; _anchorX = _ptrX; _anchorY = _ptrY; _grace = 0f;
                if (_hasStroll && moved > 0f) _hasStroll = false;
            }
            if (_hasPaw || _hasDash || _hasAuto) _still = Math.Min(_still, 0.05f);

            // the point the cat is after
            bool isLoad = _loading || _now < _loadUntil;
            bool shaking = !_hasGrip && _shakeInfo.N >= 2 && !Stationary(_main) && !_hasAuto;
            if (_hasGrip) _gripOff += ((_gripOn ? _gripDy : 0f) - _gripOff) * (1f - (float)Math.Exp(-dt / 0.06f));
            float px = Fx(_ptrX), pz = Fz(_ptrY + (_hasGrip ? _gripOff : 0f));
            float vpx = pvx / _scale, vpz = pvy / (_scale * SE), tx = px, tz = pz;
            if (shaking)
            {
                float hx = Fx(_shakeInfo.X), hz = Fz(_shakeInfo.Y);
                if (_hold < 0.02f) { _holdX = hx; _holdZ = hz; }
                _holdX += (hx - _holdX) * (1f - (float)Math.Exp(-dt / 0.1f));
                _holdZ += (hz - _holdZ) * (1f - (float)Math.Exp(-dt / 0.1f));
                if (Hypot(px - _holdX, pz - _holdZ) > Fx(_shakeInfo.Len) * 1.25f + 40f) _shakeInfo = new ShakeInfo();
            }
            _hold += ((shaking ? 1f : 0f) - _hold) * (1f - (float)Math.Exp(-dt / 0.05f));
            if (_hold < 0.003f) _hold = 0f;
            if (_hold > 0f) { tx = Mix(tx, _holdX, _hold); tz = Mix(tz, _holdZ, _hold); vpx *= 1f - _hold; vpz *= 1f - _hold; }
            if (_main == "purr360") { tx = _mainHx; tz = _mainHz; vpx = 0f; vpz = 0f; }
            if (_hasAuto)
            {
                _autoT += dt;
                float u = Math.Min(1f, _autoT / _autoDur);
                float k = (u - (float)Math.Sin(TAU * u) / TAU * 0.35f) * TAU;
                float cx = _autoX + _autoS * _autoR * (float)Math.Cos(_autoYaw);
                float cz = _autoZ - _autoS * _autoR * (float)Math.Sin(_autoYaw);
                float a0 = _autoYaw - _autoS * PI * 0.5f, a = a0 + _autoS * k;
                float qx = cx + _autoR * (float)Math.Sin(a), qz = cz + _autoR * (float)Math.Cos(a);
                vpx = (qx - _hpX) / dt; vpz = (qz - _hpZ) / dt;
                tx = qx; tz = qz;
                if (u >= 1f) _hasAuto = false;
            }

            // turn to show the face before settling down
            float reachD = ReachD();
            if (_restNext != null && (stirred || _main != "idle")) _restNext = null;
            if (_restNext != null && !_hasStroll && Hypot(px - _rx - reachD * (float)Math.Sin(_yaw), pz - _rz - reachD * (float)Math.Cos(_yaw)) < 6f)
            {
                float y = RestYaw();
                if (Math.Abs(Wrap(y - _yaw)) > 0.05f) { _hasStroll = true; _strollTo = y; _strollW = 150f / reachD; }
                else SettleInto(_restNext);
            }
            bool resting = _main == "idle" && !_hasGrip && !_hasPaw && !_hasDash && _hold == 0f && _gait == "idle" && _restNext == null;
            if (resting && !_hasStroll && !Stationary(_main) && _still > (isLoad ? 0.2f : FaceAfter))
            {
                float y = RestYaw();
                if (Math.Abs(Wrap(y - _yaw)) > 0.25f) { _hasStroll = true; _strollTo = y; _strollW = 95f / reachD; }
            }
            // turn round: the open mouth is the point
            if (resting && !_hasStroll && _hasCry && _cryT < 0.5f && (float)Math.Cos(_yaw) < 0.45f) { _hasStroll = true; _strollTo = RestYaw(); _strollW = 330f / reachD; }
            if (_hasStroll && (Math.Abs(Wrap(_strollTo - _yaw)) < 0.03f || _hasPaw)) _hasStroll = false;

            // root
            if (_main == "spinFall" && _mainT > 0.05f && _mainT < 0.4f)
            {
                // unseen inside the whirl: come out of it facing the viewer
                _yaw = Wrap(_yaw + Wrap(Hero - _yaw) * Math.Min(1f, dt / (0.4f - _mainT) / Clips.Duration("spinFall")));
                _want = _yaw;
            }
            if (_main != "spinFall" && !IsRest(_main) && !(_main == "wake" && _mainFull))
            {
                int nsub = Math.Max(1, (int)Math.Ceiling(dt / 0.006f));
                float h = dt / nsub, vx = 0f, vz = 0f;
                for (int i = 1; i <= nsub; i++)
                {
                    MoveRoot(h, Mix(_hpX, tx, (float)i / nsub), Mix(_hpZ, tz, (float)i / nsub), vpx, vpz);
                    vx += _vx / nsub; vz += _vz / nsub;
                }
                _vx = vx; _vz = vz;
            }
            else
            {
                _vx = 0f; _vz = 0f; _yawV *= (float)Math.Exp(-dt / 0.05f);
                // Pinned clips (spinFall, rest) do not call MoveRoot; still drag the root with a pointer that walks away.
                ClampToPointer();
            }
            _hpX = tx; _hpZ = tz;
            float cyv = (float)Math.Cos(_yaw), syv = (float)Math.Sin(_yaw);
            float deep = Hypot(syv, cyv * 0.72f), fwd = _vx * syv + _vz * cyv, vNow = Hypot(_vx, _vz);
            // sidesteps never turn into a gallop
            _speed += (Hypot(fwd, 0.45f * (_vx * cyv - _vz * syv)) - _speed) * (1f - (float)Math.Exp(-dt / 0.045f));

            // a far tap strikes just as the cat gets there
            if (_hasWaiting)
            {
                float ex = Hypot(px - _rx, pz - _rz) - reachD;
                float eta = _hasDash ? ex / Math.Max(_dashV, 1f) : 0f;
                if (!_hasDash || eta < 0.07f)
                {
                    string[] q = _waiting.ToArray();
                    _hasWaiting = false; _waiting.Clear();
                    for (int i = 0; i < q.Length; i++) Strike(q[i]);
                }
            }

            // gait
            float pace = _speed * deep;      // up and down the page the stride is longer, so the walk holds on longer
            float stretchK = 1f, lp = 0f;
            _satur = 0f;
            if (_main == "idle")
            {
                string was = _gait;
                if (_hasGrip && _gait == "run") _gait = "walk";     // it does not gallop while it holds something
                _slowT = pace < WalkOff ? _slowT + dt : 0f;
                if (_calm) _gait = pace > WalkOn ? "walk" : _slowT > 0.05f ? "idle" : _gait;
                else if (_gait == "run") { if (pace < RunOff) _gait = pace < WalkOn ? "idle" : "walk"; }
                else if (pace > RunOn && !_hasGrip)
                {
                    _fastT += dt;
                    if (_fastT > 0.07f * (1f - SS(190f, 290f, pace))) _gait = "run";
                }
                else if (_gait == "walk") { if (_slowT > 0.05f) _gait = "idle"; }
                else if (pace > WalkOn && !_hasStroll) _gait = "walk";
                if (pace <= RunOn) _fastT = 0f;
                if (_gait != was)
                {
                    if (_gait == "idle") { _idleT = 0f; BlendStart(0.17f); }
                    else { _phase = MatchPhase(_gait); BlendStart(was == "idle" ? 0.13f : 0.11f); }
                }
                if (_gait == "idle") _idleT += dt / Clips.Duration("idle");
            }
            if (_main == "idle" && _gait != "idle")
            {
                GaitInfo G = _gait == "walk" ? ActiveWalkGait() : ActiveRunGait();
                float wRate = _species == Species.Rabbit ? 2.9f : _species == Species.Hamster ? 6.2f
                    : _species == Species.Bear ? 3.1f : _species == Species.Giraffe ? 3.0f
                    : _species == Species.Bird ? 5.0f : _species == Species.Flyer ? 3.0f
                    : _species == Species.Frog ? 2.6f
                    : _species == Species.Swimmer ? 2.6f : _species == Species.Jelly ? 2.0f : WalkRate;
                float rRate = _species == Species.Rabbit ? 3.8f : _species == Species.Hamster ? 8.0f
                    : _species == Species.Bear ? 4.2f : _species == Species.Giraffe ? 4.0f
                    : _species == Species.Bird ? 6.8f : _species == Species.Flyer ? 4.2f
                    : _species == Species.Frog ? 3.4f
                    : _species == Species.Swimmer ? 3.8f : _species == Species.Jelly ? 3.0f : RunRate;
                float eWalk = _species == Species.Rabbit ? 2.1f : _species == Species.Hamster ? 3.8f
                    : _species == Species.Bear ? 2.2f : _species == Species.Giraffe ? 2.3f
                    : _species == Species.Bird ? 3.2f : _species == Species.Flyer ? 2.4f
                    : _species == Species.Frog ? 2.0f
                    : _species == Species.Swimmer ? 2.0f : _species == Species.Jelly ? 1.6f : EaseWalk;
                float eRun = _species == Species.Rabbit ? 2.6f : _species == Species.Hamster ? 4.6f
                    : _species == Species.Bear ? 2.8f : _species == Species.Giraffe ? 2.8f
                    : _species == Species.Bird ? 3.8f : _species == Species.Flyer ? 3.2f
                    : _species == Species.Frog ? 2.5f
                    : _species == Species.Swimmer ? 2.7f : _species == Species.Jelly ? 2.2f : EaseRun;
                float gScale = StyleGaitScale(_style);
                wRate *= gScale; rRate *= gScale; eWalk *= gScale; eRun *= gScale;
                float capR = (_gait == "walk" ? wRate : rRate) * _speedMult;
                float c4 = cyv * cyv * cyv * cyv;
                float longest = Mix(StretchWalk, StretchRun, c4);
                stretchK = ClampF(_speed / (G.Stride * (_gait == "walk" ? eWalk : eRun)), 1f, longest);
                float rate = (Math.Abs(fwd) > 0.4f * vNow ? fwd : 0f) / (G.Stride * stretchK);   // sidesteps are left to the paws
                float top = capR * 1.02f;
                _satur = _gait == "run" || _calm ? SS(1f, 1.25f, Math.Abs(rate) / top) : 0f;     // a walk that cannot keep up takes extra steps
                if (_gait == "run" && _satur > 0f)
                {
                    // long leaps: hurry through the ground contacts, hang in the air
                    float over = ClampF(Math.Abs(rate) / top, 1f, 4f), air = G.AirAt(_phase);
                    rate = Sign(rate) * (air >= 0f ? Mix(top, 2.7f, SS(1f, 2f, over)) : top * Mix(1f, 1.45f, SS(1f, 2f, over)));
                    lp = air >= 0f ? (float)Math.Sin(PI * air) * (_species == Species.Hamster ? 4f : 9f) * SS(1f, 2.4f, over) : 0f;
                }
                else rate = ClampF(rate, -top, top);
                if (_gait == "run" && Math.Abs(rate) < 1.6f) rate = rate < -0.3f ? rate : 1.6f;    // braking: finish the bound
                _phase = Frac(_phase + rate * dt);
            }
            _leap += (lp - _leap) * (1f - (float)Math.Exp(-dt / 0.03f));

            // rest progression and loading
            if (_main == "idle" && !_hasPaw && !_hasWaiting && !_hasDash && !_hasAuto && !_hasStroll && _hold == 0f && _gait == "idle" && _restNext == null && (resting || _calm))
            {
                if (isLoad) { if (_still > 0.22f) Go("loading", 0.3f, 0f); }
                else if (_sleepEnabled && _still > _sitAfter) Go("sit", 0.34f, 0f);
            }
            if (_main == "loading")
            {
                if (stirred) { Go("idle", 0.16f, 0f); _gait = "idle"; _idleT = 0f; }
                else if (!isLoad) { float t0 = _mainT; Go("sit", 0.2f, Frac(t0)); _still = Math.Max(_still, _sitAfter); }
            }

            // ---- pose
            Pose P;
            string n = _main;
            if (n == "idle")
            {
                if (_gait == "idle") P = Clips.Idle(_calm ? 0f : Frac(_idleT), _species);
                else if (_calm && _satur > 0f) P = Clips.Idle(0f, _species);
                else
                {
                    P = _gait == "walk" ? Clips.Walk(_phase, _species) : Clips.Run(_phase, _species);
                    if (stretchK > 1f)
                    {
                        GaitInfo G = _gait == "walk" ? ActiveWalkGait() : ActiveRunGait();
                        for (int l = 0; l < 4; l++)
                        {
                            float z0 = LegGet(P, l, 2);
                            LegSet(P, l, 2, G.Mid[l] + (z0 - G.Mid[l]) * stretchK);
                        }
                    }
                }
            }
            else if (_calm && n == "roll") P = Clips.Roll(0.86f, _species);
            else if (_calm && Stationary(n))
            {
                P = Clips.Pose(n, n == "spinFall" ? 0.74f : 0.5f, _yaw, _species);
                if (n == "purr360") P.RootYaw = 0f;
            }
            else P = Clips.Pose(n, Clips.Loop(n) ? Frac(_mainT) : Math.Min(1f, _mainT), _yaw, _species);

            if (_hasPaw) PawLayer(P, dt);
            if (_hasGrip) LayGrip(P, dt, n, px, pz);
            if (_hasCry)
            {
                _cryT += dt / Clips.Duration("meow"); _cryClock += dt;
                _cryLoud += (_cryTo - _cryLoud) * (1f - (float)Math.Exp(-dt / 0.05f));
                _still = Math.Min(_still, 0.1f);
                if (_cryT >= 1f || n == "spinFall") _hasCry = false;
                else Scream(P, MeowAt(_cryT), _cryLoud, _calm ? 0f : _cryClock);
            }
            int[] legHit;
            if (_hasPaw) legHit = Hits(_pawSide);
            else if (_hasGrip && _gripG > 0.02f) legHit = Hits("both");
            else legHit = new int[0];

            // blend from whatever was on screen
            PoseReflect.Read(P, _raw);
            if (_bl)
            {
                if (_blFresh)
                {
                    _blFresh = false;
                    for (int i = 0; i < N; i++)
                    {
                        if (PoseReflect.Raw[i]) continue;
                        float x = _cur[i] - _raw[i], v = _cur[i] - _prv[i];
                        if (PoseReflect.Wrap[i]) { x = Wrap(x); v = Wrap(v); }
                        v /= _lastDt;
                        float lim = 3f * Math.Abs(x) / _blDur;
                        _off[i] = x;
                        _vel[i] = v * x > 0f ? Sign(v) * Math.Min(Math.Abs(v), lim * 0.5f) : Sign(v) * Math.Min(Math.Abs(v), lim);
                    }
                }
                _blT += dt;
                float qa, qb, qa2, qb2;
                Quintic(_blDur, _blT, out qa, out qb);
                Quintic(_blDur * 1.6f, _blT, out qa2, out qb2);      // the tail takes longer
                for (int i = 0; i < N; i++)
                {
                    if (PoseReflect.Raw[i]) continue;
                    bool tail = Group[i] == GpTail;
                    _raw[i] += _off[i] * (tail ? qa2 : qa) + _vel[i] * (tail ? qb2 : qb);
                }
                PoseReflect.Write(P, _raw);
                P.FxZzz = Unit(P.FxZzz); P.FxHearts = Unit(P.FxHearts); P.FxStars = Unit(P.FxStars);
                P.FxImpactL = Unit(P.FxImpactL); P.FxImpactR = Unit(P.FxImpactR); P.FxPurr = Unit(P.FxPurr);
                P.FxMeow = Unit(P.FxMeow); P.FxLoud = Unit(P.FxLoud);
                P.EyeOpen = Unit(P.EyeOpen); P.EyeHappy = Unit(P.EyeHappy); P.EyeDizzy = Unit(P.EyeDizzy);
                for (int l = 0; l < 4; l++)
                {
                    LegSet(P, l, 3, Unit(LegGet(P, l, 3)));
                    if (P.RootRoll == 0f) { float yv = LegGet(P, l, 1); if (yv < 0f) LegSet(P, l, 1, 0f); }
                }
                if (_blT >= _blDur * 1.6f) _bl = false;
            }
            Array.Copy(_cur, _prv, N); Array.Copy(_raw, _cur, N); _lastDt = dt;

            // phases that must run on through a blend
            bool clipFx = n == "sleep" || n == "spinFall" || n == "purr360";
            _fxPhase = clipFx ? P.FxPhase : Frac(_fxPhase + dt * 0.35f); P.FxPhase = _fxPhase;
            if (n == "spinFall") _eyesPhase = P.EyePhase; else P.EyePhase = _eyesPhase;
            // spinner rides on whatever the cat is doing
            _spinA += ((isLoad ? 1f : 0f) - _spinA) * (1f - (float)Math.Exp(-dt / 0.06f));
            if (_spinA < 0.004f) { _spinA = 0f; _spinT = 0f; } else _spinT += dt * SpinRate;
            P.SpinnerAlpha = Math.Min(1f, _spinA * 1.02f); P.SpinnerPhase = Frac(Spin0 + _spinT);

            Secondary(P, dt, vpx, vpz, px, pz, ps);
            if (!_calm) { Fidget(P, dt, n); Character(P, dt, n); Mood(P, dt, n); }
            if (_species == Species.Flyer && (_gait == "walk" || _gait == "run"))
                P.RootRoll += ClampF(-_yawV * 0.045f, -0.35f, 0.35f);
            else if (_species == Species.Swimmer && (_gait == "walk" || _gait == "run"))
                P.RootRoll += ClampF(-_yawV * 0.055f, -0.40f, 0.40f);
            else if (_species == Species.Jelly && (_gait == "walk" || _gait == "run"))
                P.RootRoll += ClampF(-_yawV * 0.040f, -0.28f, 0.28f);
            // airborne moments
            _hop = Math.Max(0f, _hop - dt / 0.3f);
            float turnHop = _calm ? 0f : 4.5f * SS(9f, 15f, Math.Abs(_yawV)) * (n == "idle" ? 1f : 0f);
            float lift = _calm ? 0f : _leap + 11f * (float)Math.Sin(PI * _hop) + turnHop;
            if (lift > 0f) { P.RootY += lift; P.ShadowScale *= 1f - 0.012f * lift; P.ShadowAlpha *= 1f - 0.015f * lift; }

            PlaceFeet(P, dt, n, legHit, lift);
            TravelView(P, dt, n);

            string s;
            if (n == "spinFall") s = n;
            else if (_hasPaw) s = PawClip(_pawSide);
            else if (_hasGrip && _gripOn) s = "stretch";
            else if (_hasCry) s = "meow";
            else if (n == "purr360" || n == "roll") s = n;
            else if (isLoad) s = "loading";
            else if (n == "idle") s = _hasStroll ? "walk" : _gait;
            else s = n;
            _pose = P; _hasOut = true; _state = s;
        }

        // ---------------------------------------------------------------- travel view

        private const float SwimSideYaw = 1.45f;   // near side-on, a sliver of the face toward the viewer
        private const float BirdSideYaw = 0.95f;   // three-quarter: both wings and the face stay readable
        private const float TravelMinSpeed = 12f;

        private static float Ease(float dt, float tau) { return 1f - (float)Math.Exp(-dt / tau); }

        // Presentation only, applied after blending and foot placement: the floor-plane heading that drives
        // movement is untouched, only how the rig is shown changes.
        private void TravelView(Pose P, float dt, string n)
        {
            float svx = _vx, svy = _vz * Renderer.SE;
            bool travelling = n == "idle" && _gait != "idle" && !_calm;
            if (travelling && Hypot(svx, svy) > TravelMinSpeed)
            {
                float ang = (float)Math.Atan2(svy, svx);
                _travelAng = _travel < 0.02f ? ang : Wrap(_travelAng + Wrap(ang - _travelAng) * Ease(dt, 0.09f));
                float c = (float)Math.Cos(_travelAng);
                if (c > 0.2f) _faceX = 1; else if (c < -0.2f) _faceX = -1;
            }
            if (_travel < 0.02f) _viewYaw = _yaw;
            _travel += ((travelling ? 1f : 0f) - _travel) * Ease(dt, travelling ? 0.10f : 0.20f);

            if (_species == Species.Swimmer)
            {
                // fish and whales: side on, nose along the direction of travel, mirrored for leftward swimming
                float want = travelling ? ClampF(Wrap(_faceX > 0 ? _travelAng : _travelAng - PI), -1.75f, 1.75f) : 0f;
                _tilt += (want - _tilt) * Ease(dt, 0.11f);
                _viewYaw = Wrap(_viewYaw + Wrap(_faceX * SwimSideYaw - _viewYaw) * Ease(dt, 0.09f));
                P.RootYaw += Wrap(_viewYaw - _yaw - P.RootYaw) * _travel;
                P.RootRoll *= 1f - 0.85f * _travel;
                P.ShadowAlpha *= 1f - 0.75f * _travel * Math.Abs((float)Math.Sin(_travelAng));
            }
            else if (_species == Species.Jelly)
            {
                // medusa: bell apex leads, tentacles trail straight behind
                float want = travelling ? Wrap(_travelAng + PI * 0.5f) : 0f;
                _tilt = Wrap(_tilt + Wrap(want - _tilt) * Ease(dt, 0.13f));
                P.RootYaw += Wrap(-_yaw - P.RootYaw) * _travel;
                P.RootRoll *= 1f - _travel;
                P.RootPitch *= 1f - _travel;
                P.ShadowAlpha *= 1f - 0.6f * _travel;
            }
            else if (_species == Species.Bird || _species == Species.Flyer)
            {
                float a = Math.Abs(_yaw), half = PI * 0.5f;
                float shown = a <= half ? a * (BirdSideYaw / half) : BirdSideYaw + (a - half) * ((PI - BirdSideYaw) / half);
                P.RootYaw += Wrap(Sign(_yaw) * shown - _yaw) * _travel;
                // flyers dip or raise the nose on diagonals
                float want = travelling && _species == Species.Flyer ? 0.30f * (float)Math.Sin(2f * _travelAng) : 0f;
                _tilt += (want - _tilt) * Ease(dt, 0.14f);
            }
            else
            {
                // walking side on, the head turns toward the viewer so the face stays visible
                float a = Math.Abs(_yaw);
                float k = SS(0.45f, 1.35f, a) * (1f - SS(1.85f, 2.45f, a));
                float want = travelling ? -Sign(_yaw) * 0.6f * k : 0f;
                _headTurn += (want - _headTurn) * Ease(dt, 0.12f);
                P.HeadYaw += _headTurn;
                _tilt = 0f;
            }

            P.Tilt = _tilt;
            P.Swim = _travel;
        }

        private static float Unit(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }

        private static bool Contains(int[] a, int v) { for (int i = 0; i < a.Length; i++) if (a[i] == v) return true; return false; }

        // ---------------------------------------------------------------- a swat laid over the body

        private void PawLayer(Pose P, float dt)
        {
            string clip = PawClip(_pawSide);
            float hurry = _pawQ.Count > 0 ? 1.7f : 1f;
            _pawT += dt / Clips.Duration(clip) * (_pawT < Clips.Hit ? hurry : hurry * 1.25f);
            if (_pawT >= Clips.Hit && !_pawHit) { _pawHit = true; _pawNow = true; _pawHx = _hpX; _pawHz = _hpZ; }
            if (_pawQ.Count > 0 && _pawHit && !_pawNow && _pawT > Clips.Hit + 0.08f)
            {
                _pawSide = _pawQ[0]; _pawQ.RemoveAt(0);
                _pawT = 0.1f; _pawHit = false; _pawChained = true;
                BlendStart(0.07f);
            }
            if (_pawT >= 1f) { _hasPaw = false; _still = 0f; return; }
            Pose A = Clips.Paw(clip, _pawT, _yaw, _species), Z = Clips.Paw(clip, 0f, _yaw, _species);
            int[] legs = Hits(_pawSide);
            float mv = _gait == "idle" ? 0f : 1f;
            if (!_hasPawMv) { _pawMv = mv; _hasPawMv = true; }
            else _pawMv += (mv - _pawMv) * (1f - (float)Math.Exp(-dt / 0.05f));
            float e = (_pawChained ? 1f : SS(0f, 0.1f, _pawT)) * (1f - SS(0.76f, 1f, _pawT)), q = _pawMv;

            float[] fa = new float[N], fz = new float[N], fp = new float[N];
            PoseReflect.Read(A, fa); PoseReflect.Read(Z, fz); PoseReflect.Read(P, fp);
            for (int i = 0; i < N; i++)
            {
                int g = Group[i];
                if (g == GpOther) continue;                 // spinner, shadow
                bool isLeg = g >= GpLegFL && g <= GpLegBR;
                int leg = g - GpLegFL;
                if (isLeg && Contains(legs, leg)) { fp[i] = Mix(fp[i], fa[i], e); continue; }
                float w;
                if (g == GpFx) w = 1f;
                else if (isLeg) w = 1f - q;
                else if (g == GpPelvis) w = 1f - 0.55f * q;
                else if (g == GpRoot) w = 1f - 0.6f * q;
                else if (g == GpChest) w = 1f - 0.3f * q;
                else w = 1f - 0.15f * q;
                if (g == GpFx && FieldName[i] == "FxPhase") continue;
                fp[i] += (fa[i] - fz[i]) * w;
            }
            PoseReflect.Write(P, fp);
        }

        // ---------------------------------------------------------------- grip: the long stretch over what is held

        private void LayGrip(Pose P, float dt, string n, float px, float pz)
        {
            bool near = !_hasDash && Hypot(px - _rx, pz - _rz) < ReachD() + 34f;   // far away: get there first
            _gripT += dt;
            _gripG += ((_gripOn && near && n == "idle" ? 1f : 0f) - _gripG) * (1f - (float)Math.Exp(-dt / 0.075f));
            if (n == "spinFall" || (!_gripOn && _gripG < 0.01f)) { _hasGrip = false; return; }
            Pose S = Clips.StretchAt(_calm ? 0f : Frac(_gripT / Clips.Duration("stretch")), _gripH, _species);
            float g = _gripG;
            float wp = g * 0.85f, wc = g * 0.9f, wh = g * 0.9f, we = g, wt = g * 0.9f;
            P.PelX = Mix(P.PelX, S.PelX, wp); P.PelY = Mix(P.PelY, S.PelY, wp); P.PelZ = Mix(P.PelZ, S.PelZ, wp);
            P.CheX = Mix(P.CheX, S.CheX, wc); P.CheY = Mix(P.CheY, S.CheY, wc); P.CheZ = Mix(P.CheZ, S.CheZ, wc);
            P.HeadX = Mix(P.HeadX, S.HeadX, wh); P.HeadY = Mix(P.HeadY, S.HeadY, wh); P.HeadZ = Mix(P.HeadZ, S.HeadZ, wh);
            P.EarLPitch = Mix(P.EarLPitch, S.EarLPitch, we); P.EarLSplay = Mix(P.EarLSplay, S.EarLSplay, we);
            P.EarRPitch = Mix(P.EarRPitch, S.EarRPitch, we); P.EarRSplay = Mix(P.EarRSplay, S.EarRSplay, we);
            P.TailLift = Mix(P.TailLift, S.TailLift, wt); P.TailSide = Mix(P.TailSide, S.TailSide, wt);
            P.TailCurlUp = Mix(P.TailCurlUp, S.TailCurlUp, wt); P.TailCurlSide = Mix(P.TailCurlSide, S.TailCurlSide, wt);
            P.TailWave = Mix(P.TailWave, S.TailWave, wt); P.TailPhase = Mix(P.TailPhase, S.TailPhase, wt);
            P.TailGround = Mix(P.TailGround, S.TailGround, wt);
            float pull = _species == Species.Hamster ? -2.5f : -5f;
            P.BLz += pull * g; P.BRz += pull * g;
            for (int l = 0; l < 2; l++)
                for (int c = 0; c < 4; c++)
                    LegSet(P, l, c, Mix(LegGet(P, l, c), LegGet(S, l, c), g));
        }

        // adds the scream, strength e, to pose p; clock in s drives the tremble
        private void Scream(Pose P, float e, float loud, float clock)
        {
            float k = e * (0.6f + 0.4f * loud), o = ClampF(e, 0f, 1f), q = Math.Max(0f, e) * loud;
            if (_species == Species.Hamster)
            {
                P.CheY += 1.8f * k;
                P.HeadY += 3.5f * k; P.HeadZ += 1.8f * k; P.HeadPitch += -16f * DEG * k;
            }
            else if (_species == Species.Rabbit)
            {
                P.CheY += 2.2f * k; P.CheZ += 1.2f * k;
                P.HeadY += 4.2f * k; P.HeadZ += 2.0f * k; P.HeadPitch += -16f * DEG * k;
                float thump = SS(0.04f, 0.08f, _cryT) * (1f - SS(0.14f, 0.18f, _cryT));
                P.BRy += 6.5f * thump * o;
            }
            else if (_species == Species.Swimmer || _species == Species.Jelly)
            {
                P.HeadY += 2.4f * k;
                P.HeadPitch += -12f * DEG * k;
            }
            else
            {
                P.PelY += -1.5f * k;
                P.CheY += 3f * k; P.CheZ += 1.5f * k;
                P.HeadY += 6f * k; P.HeadZ += 3f * k; P.HeadPitch += -19f * DEG * k;
                P.TailLift += 16f * DEG * k; P.TailCurlUp += -22f * DEG * k;
            }
            P.EarLPitch += 20f * DEG * k; P.EarLSplay += 16f * DEG * k;
            P.EarRPitch += 20f * DEG * k; P.EarRSplay += 16f * DEG * k;
            P.MouthOpen = Math.Max(P.MouthOpen, o * (0.62f + 0.38f * loud) * (1f + 0.07f * (float)Math.Sin(clock * 41f)));
            P.HeadX += 0.5f * q * (float)Math.Sin(clock * 67f);
            P.HeadRoll += 1.6f * DEG * q * (float)Math.Sin(clock * 53f);
            P.EyeHappy = Math.Max(P.EyeHappy, SS(0.3f, 0.7f, e));
            P.FxMeow = Math.Max(P.FxMeow, o); P.FxLoud = loud;
        }

        // ---------------------------------------------------------------- weight, tail and gaze: everything arrives a little late

        private void Secondary(Pose P, float dt, float vpx, float vpz, float px, float pz, float ps)
        {
            string n = _main;
            bool free = n == "idle" && !_calm;
            Lag L = _lag;
            float wantW = free ? 1f : (n == "sit" || n == "loading") ? 0.25f : 0f;
            _lookW += (wantW - _lookW) * (1f - (float)Math.Exp(-dt / 0.09f));
            float h = dt * 0.25f;
            float e30 = 1f - (float)Math.Exp(-h / 0.03f);
            for (int i = 0; i < 4; i++)
            {
                L.Vx += (_vx - L.Vx) * e30; L.Vz += (_vz - L.Vz) * e30;
                L.Ax += ((L.Vx - L.Tx) * 300f - L.Ax * 17f) * h; L.Az += ((L.Vz - L.Tz) * 300f - L.Az * 17f) * h;
                L.Tx += L.Ax * h; L.Tz += L.Az * h;
                _tailV += ((ClampF(_yawV, -9f, 9f) * 0.075f - _tailX) * 210f - _tailV * 13f) * h;
                _tailX += _tailV * h;
            }
            if (_calm) return;
            float c = (float)Math.Cos(_yaw), s = (float)Math.Sin(_yaw), ex = L.Tx - L.Vx, ez = L.Tz - L.Vz, w = _lookW;
            // + = body carried onward after a stop
            float lagScale = _species == Species.Jelly ? 0.45f : _species == Species.Hamster ? 0.55f : _species == Species.Rabbit ? 0.75f : 1f;
            float f = Soft((ex * s + ez * c) * 0.02f, 6f) * w * lagScale, sd = Soft((ex * c - ez * s) * 0.016f, 4f) * w * lagScale;
            P.PelZ += f * 0.4f; P.CheZ += f * 0.8f; P.HeadZ += f * 1.35f;
            P.HeadY -= Math.Abs(f) * 0.3f; P.CheY -= Math.Abs(f) * 0.15f; P.HeadPitch += f * 0.022f;
            P.PelX += sd * 0.3f; P.CheX += sd * 0.6f; P.HeadX += sd * 1.1f; P.HeadRoll -= sd * 0.02f;
            if (_species == Species.Rabbit)
            {
                float earLag = ClampF(f * 0.045f, -0.15f, 0.45f);
                P.EarLPitch += earLag; P.EarRPitch += earLag;
            }
            else
            {
                P.EarLPitch += Math.Max(0f, -f) * 0.02f; P.EarRPitch += Math.Max(0f, -f) * 0.02f;
            }
            float q = Soft(_tailX, 0.75f) * w;
            P.TailSide -= q * 0.6f; P.TailCurlSide -= q * 1.5f; P.TailCurlUp += Soft(f * 0.05f, 0.3f);
            // gaze: where the pointer is going
            float reachD = ReachD();
            float gx = px + vpx * LookAhead - _rx, gz = pz + vpz * LookAhead - _rz, gd = Hypot(gx, gz);
            float ty = 0f, tx = 0f, tv = 0f;
            if (free && gd > 0.5f * reachD)
            {
                float a = Wrap((float)Math.Atan2(gx, gz) - _yaw);
                ty = ClampF(a, -0.85f, 0.85f) * (Math.Abs(a) > 2.6f ? 0.3f : 1f);
                tx = ClampF(a * 1.4f, -1f, 1f);
                tv = -ClampF((reachD - gd) / reachD, 0f, 0.6f) + 0.35f * (_hasPaw ? 1f : 0f) * -1f;
            }
            float kq = 1f - (float)Math.Exp(-dt / 0.055f);
            _lookYaw += (ty * 0.8f - _lookYaw) * kq; _lookEx += (tx - _lookEx) * kq; _lookEy += (tv - _lookEy) * kq;
            P.HeadYaw += _lookYaw * w; P.HeadRoll -= _lookYaw * 0.12f * w;
            P.EyeLookX = ClampF(P.EyeLookX + _lookEx * w, -1f, 1f);
            P.EyeLookY = ClampF(P.EyeLookY + _lookEy * w, -1f, 1f);
        }

        // ---------------------------------------------------------------- idle life and species character

        private readonly Random _rng = new Random();
        private float _life, _atEase, _moving, _slumber, _phasePi;
        private float _glanceIn = 2f, _glanceT, _glanceDur, _glanceYaw, _glanceRoll;
        private float _blinkIn = 1.5f, _blinkT = -1f, _flickIn = 1.2f, _flickT = -1f;
        private int _flickEar;

        private float Rnd(float a, float b) { return a + (b - a) * (float)_rng.NextDouble(); }

        // One smooth 0-1-0 pulse; returns -1 to t once it has run out.
        private static float Pulse(ref float t, float dt, float dur)
        {
            if (t < 0f) return 0f;
            t += dt;
            if (t >= dur) { t = -1f; return 0f; }
            float s = (float)Math.Sin(PI * t / dur);
            return s * s;
        }

        // Unscheduled glances, blinks and ear flicks, so a waiting pet never looks like a looping clip.
        private void Fidget(Pose P, float dt, string n)
        {
            _life += dt;
            bool ease = (n == "idle" && _gait == "idle" && !_hasPaw && !_hasGrip && !_hasCry) || n == "sit" || n == "loading";
            _atEase += ((ease ? 1f : 0f) - _atEase) * Ease(dt, 0.18f);

            _glanceIn -= dt;
            if (_glanceIn <= 0f)
            {
                float reach = _style == "owl" ? 1.25f : _species == Species.Bird || _species == Species.Flyer ? 0.55f : 0.38f;
                _glanceDur = Rnd(0.9f, 1.9f); _glanceT = 0f;
                _glanceYaw = Rnd(0.45f, 1f) * reach * (_rng.Next(2) == 0 ? -1f : 1f);
                _glanceRoll = Rnd(-0.12f, 0.12f) * (_style == "owl" ? 2.2f : 1f);
                _glanceIn = _glanceDur + Rnd(1.4f, 4.2f);
            }
            if (_glanceDur > 0f)
            {
                _glanceT += dt;
                float k = SS(0f, 0.22f, _glanceT) * (1f - SS(_glanceDur - 0.28f, _glanceDur, _glanceT)) * _atEase;
                P.HeadYaw += _glanceYaw * k; P.HeadRoll += _glanceRoll * k;
                P.EyeLookX = ClampF(P.EyeLookX + Sign(_glanceYaw) * 0.6f * k, -1f, 1f);
                if (_glanceT >= _glanceDur) _glanceDur = 0f;
            }

            if (n == "sleep" || n == "lieDown" || n == "spinFall") return;
            _blinkIn -= dt;
            if (_blinkIn <= 0f && _blinkT < 0f) { _blinkT = 0f; _blinkIn = _rng.Next(4) == 0 ? 0.28f : Rnd(1.8f, 4.6f); }
            P.EyeOpen *= 1f - Pulse(ref _blinkT, dt, 0.17f);

            _flickIn -= dt;
            if (_flickIn <= 0f && _flickT < 0f) { _flickT = 0f; _flickEar = _rng.Next(2); _flickIn = Rnd(1.6f, 5f); }
            float f = Pulse(ref _flickT, dt, 0.20f) * _atEase;
            if (_flickEar == 0) { P.EarLPitch += 0.38f * f; P.EarLSplay += 0.42f * f; }
            else { P.EarRPitch += 0.38f * f; P.EarRSplay += 0.42f * f; }
        }

        // What each animal adds to the gait and rest it shares with its relatives.
        private void Character(Pose P, float dt, string n)
        {
            bool going = n == "idle" && _gait != "idle";
            _moving += ((going ? 1f : 0f) - _moving) * Ease(dt, 0.12f);
            _slumber += ((n == "sleep" ? 1f : 0f) - _slumber) * Ease(dt, 0.25f);
            float m = _moving, a = TAU * _phase, sa = (float)Math.Sin(a), s2 = (float)Math.Sin(2f * a);
            bool big = _species == Species.Bear || _species == Species.Giraffe || _style == "lion" || _style == "tiger";

            if (_species == Species.Bear || _species == Species.Giraffe || _species == Species.Hamster || _species == Species.Rabbit)
            {
                // these clips carry no tail motion; 10 pi keeps the trunk, which runs at 0.8x, continuous
                _phasePi = (_phasePi + dt * (n == "sleep" ? 0.9f : 2.4f + 3.2f * m)) % (10f * PI);
                P.TailPhase = _phasePi;
                P.TailWave = Mix(0.30f, 0.05f, _slumber);
            }
            if (_slumber > 0.01f && _species != Species.Swimmer && _species != Species.Jelly)
            {
                float rate = big ? 0.28f : _species == Species.Hamster || _species == Species.Bird ? 0.62f : 0.42f;
                P.RootSquash *= 1f + 0.024f * _slumber * (float)Math.Sin(TAU * rate * _life);
            }

            if (n == "sleep") return;

            // quick sniffing in bursts
            float sniff = SS(0.35f, 0.75f, (float)Math.Sin(_life * 1.3f)) * _atEase;
            switch (_style)
            {
                case "lion":
                case "tiger":
                    // prowl: head low and level, shoulders rolling
                    P.HeadY -= 4.5f * m; P.HeadZ += 2f * m; P.HeadPitch -= 0.05f * m;
                    P.CheRoll += 0.07f * (float)Math.Cos(a) * m;
                    break;
                case "fox": P.HeadY -= 2f * m; P.TailWave += 0.20f * m; break;
                case "raccoon":
                case "redpanda": P.RootRoll += 0.045f * sa * m; P.TailWave += 0.25f * m; break;
                case "monkey": P.RootRoll += 0.075f * sa * m; P.CheY += 1.4f * Math.Abs(sa) * m; P.TailWave += 0.30f; break;
                case "deer":
                case "zebra": P.HeadY += 1.6f * s2 * m; P.HeadZ += 1.4f * s2 * m; break;
                case "giraffe": P.HeadZ += 3.2f * s2 * m; P.HeadPitch += 0.05f * s2 * m; break;
                case "elephant":
                    float fan = 0.30f * (0.5f + 0.5f * (float)Math.Sin(_life * 2.1f)) * (0.5f + 0.5f * _atEase);
                    P.EarLSplay += fan; P.EarRSplay += fan;
                    P.HeadRoll += 0.05f * sa * m;
                    break;
                case "bear":
                case "panda":
                case "koala": P.RootRoll += 0.050f * sa * m; P.HeadY -= 1.5f * m; break;
                case "penguin": P.RootRoll += 0.085f * sa * m; break;
                case "chicken":
                    // head holds still in space, then snaps forward
                    P.HeadZ += 3.0f * (float)Math.Sin(2f * a + 0.6f * s2) * m;
                    P.HeadPitch += 0.30f * SS(0.80f, 0.98f, (float)Math.Sin(_life * 1.7f)) * _atEase;
                    break;
                case "turtle": P.HeadZ += 1.8f * s2 * m; break;
                case "squirrel":
                    P.HeadPitch += 0.05f * sniff * (float)Math.Sin(_life * 27f);
                    P.TailWave += 0.5f * sniff;
                    break;
                case "mouse":
                case "hedgehog":
                case "capybara": P.HeadPitch += 0.045f * sniff * (float)Math.Sin(_life * 27f); break;
                case "frog": P.CheY += 0.9f * _atEase * (float)Math.Sin(_life * 7f); break;
                default:
                    if (_species == Species.Rabbit || _species == Species.Hamster)
                        P.HeadPitch += 0.045f * sniff * (float)Math.Sin(_life * 27f);
                    break;
            }
        }

        private const float YawnDur = 1.9f;
        private float _sleepyK, _weakK, _yawnIn = 6f, _yawnT = -1f;

        private void Mood(Pose P, float dt, string n)
        {
            _sleepyK += ((_sleepy ? 1f : 0f) - _sleepyK) * Ease(dt, 0.6f);
            _weakK += ((_weak ? 1f : 0f) - _weakK) * Ease(dt, 0.6f);
            if (_sleepyK < 0.01f && _weakK < 0.01f) return;
            float w = _weakK;
            if (w >= 0.01f)
            {
                P.HeadY -= 4f * w; P.HeadPitch += 0.16f * w;
                P.TailLift = Mix(P.TailLift, -0.35f, 0.8f * w); P.TailCurlUp *= 1f - 0.7f * w; P.TailWave *= 1f - 0.6f * w;
                if (_species != Species.Dog)
                {
                    P.EarLPitch += 0.45f * w; P.EarRPitch += 0.45f * w; P.EarLSplay += 0.35f * w; P.EarRSplay += 0.35f * w;
                }
            }
            if (n == "sleep" || n == "lieDown") return;
            P.EyeOpen *= 1f - 0.40f * Math.Max(_sleepyK, 0.8f * w);

            if (_sleepyK < 0.5f) { _yawnT = -1f; return; }
            _yawnIn -= dt;
            if (_yawnIn <= 0f && _yawnT < 0f && _atEase > 0.9f) { _yawnT = 0f; _yawnIn = Rnd(18f, 45f); }
            float y = Pulse(ref _yawnT, dt, YawnDur) * _atEase;
            P.MouthOpen = Math.Max(P.MouthOpen, 0.95f * y);
            P.EyeOpen *= 1f - 0.95f * y;
            P.HeadPitch -= 0.22f * y;
        }

        // ---------------------------------------------------------------- paws on the floor

        private void PlaceFeet(Pose P, float dt, string n, int[] legHit, float lift)
        {
            if (_species == Species.Swimmer || _species == Species.Jelly) return;
            float reachD = ReachD();
            float y = _yaw + P.RootYaw, c = (float)Math.Cos(y), s = (float)Math.Sin(y), ox = _rx + P.RootX, oz = _rz + P.RootZ;
            bool pinned = n == "idle" || n == "sit" || n == "loading";
            bool airborne = lift > 1.2f || P.RootY > 1.5f || !pinned;
            int busy = 0;
            for (int l = 0; l < 4; l++) if (_feet[l] != null && _feet[l].Step != null) busy++;
            bool calmFeet = _speed < 14f && Math.Abs(_yawV) < 0.6f;
            float vFoot = Hypot(_vx, _vz * DEPTH) + Math.Abs(_yawV) * 20f;
            float dur = _species == Species.Hamster
                ? ClampF(0.11f - vFoot * 0.00015f, 0.06f, 0.11f)
                : ClampF(0.17f - vFoot * 0.0002f, 0.09f, 0.17f);
            _feetList.Clear();
            bool isHopper = _species == Species.Rabbit || _species == Species.Frog;
            bool isBird = _species == Species.Bird || _species == Species.Flyer;
            bool flyerAirborne = _species == Species.Flyer && (_gait == "walk" || _gait == "run" || P.RootY > 5f);
            for (int l = 0; l < 4; l++)
            {
                if (isBird && l < 2) continue; // Avian FL/FR encode wing tips, not floor paws.
                if (flyerAirborne) continue;
                float bx0 = LegGet(P, l, 0), by = LegGet(P, l, 1), bz0 = LegGet(P, l, 2), bcurl = LegGet(P, l, 3);
                float bx = ox + bx0 * c + bz0 * s, bz = oz - bx0 * s + bz0 * c;
                FootState f = _feet[l];
                if (f == null) { f = new FootState(); _feet[l] = f; f.X = bx; f.Z = bz; f.Y = by; f.Down = true; }
                f.Bx = bx; f.Bz = bz; f.Curl = bcurl; f.By = by;
                bool isHit = Contains(legHit, l);
                bool flying = airborne || by > 0.9f || isHit || (isHopper && _gait != "idle" && P.RootY > 0.8f);
                if (flying)
                {
                    f.Step = null; f.Down = false;
                    float tau = isHit ? 0.03f : (isHopper && _gait != "idle" && P.RootY > 0.8f) ? 0.035f : airborne ? 0.05f : 0.04f;
                    float k = (float)Math.Exp(-dt / tau);
                    f.Rx *= k; f.Rz *= k; f.H *= k;
                }
                else if (f.Step != null)
                {
                    StepState q = f.Step;
                    q.U = Math.Min(1f, q.U + dt / q.Dur);
                    float e = SS(0f, 1f, q.U);
                    float k = !q.HasTarget ? 1f : 1f - SS(0.35f, 0.7f, q.U);      // late in the step the landing spot no longer moves
                    float gx = bx + ClampF(_vx * q.Dur * 0.6f, -14f, 14f), gz = bz + ClampF(_vz * q.Dur * 0.6f, -14f, 14f);
                    if (k == 1f) { q.Tx = gx; q.Tz = gz; } else { q.Tx = Mix(q.Tx, gx, k); q.Tz = Mix(q.Tz, gz, k); }
                    q.HasTarget = true;
                    f.Rx = Mix(q.X, q.Tx, e) - bx; f.Rz = Mix(q.Z, q.Tz, e) - bz;
                    f.H = q.H * (float)Math.Sin(PI * q.U); f.Curl = Math.Max(f.Curl, 0.5f * (float)Math.Sin(PI * q.U));
                    if (q.U >= 1f) { f.Step = null; f.Down = true; f.H = 0f; }
                }
                else
                {
                    if (!f.Down) f.Down = true;
                    else { f.Rx = f.X - bx; f.Rz = f.Z - bz; }
                    f.H *= (float)Math.Exp(-dt / 0.03f);
                    if (_satur > 0f && _gait != "idle") { float k = (float)Math.Exp(-dt / 0.05f * _satur); f.Rx *= k; f.Rz *= k; }   // faster than the legs can go
                    FootDist fd = new FootDist(); fd.D = Hypot(f.Rx, f.Rz * DEPTH); fd.Leg = l; _feetList.Add(fd);
                }
            }
            // who steps next: the paw that is furthest off, never both of a pair unless it cannot wait
            _feetList.Sort(delegate(FootDist a, FootDist b) { return b.D.CompareTo(a.D); });
            float stepAt = _species == Species.Hamster ? 5.5f : StepAt;
            float stepMax = _species == Species.Hamster ? 10f : StepMax;
            float settleAt = _species == Species.Hamster ? 1.6f : SettleAt;
            float thr = calmFeet && _gait == "idle" ? settleAt : stepAt, mx = stepMax * (_gait == "run" ? 1.4f : 1f);
            int count = busy;
            for (int i = 0; i < _feetList.Count; i++)
            {
                float d = _feetList[i].D; int l = _feetList[i].Leg; FootState f = _feet[l];
                int other = l == LegFL ? LegFR : l == LegFR ? LegFL : l == LegBL ? LegBR : LegBL;
                if (!(d > mx || (d > thr && count < 2 && _feet[other].Step == null))) continue;
                StepState q = new StepState();
                q.U = 0f; q.Dur = d > mx ? dur * 0.75f : dur; q.X = f.X; q.Z = f.Z; q.H = ClampF(3f + d * 0.35f, 3f, 9f);
                q.HasTarget = false;
                f.Step = q; count++;
            }
            float reachLim = _species == Species.Hamster ? 14f : _species == Species.Rabbit ? 18f : 26f;
            for (int l = 0; l < 4; l++)
            {
                if (isBird && l < 2) continue;
                if (flyerAirborne) continue;
                FootState f = _feet[l];
                float byl = LegGet(P, l, 1);
                float x = f.Bx + f.Rx, z = f.Bz + f.Rz, h = 0f;
                bool isHit = Contains(legHit, l);
                if (_hasGrip && !_hasPaw && isHit)
                {
                    // both paws stay on what they hold
                    float cc = (float)Math.Cos(_yaw), si = (float)Math.Sin(_yaw), w = _gripG;
                    float ex = _hpX - (_rx + reachD * si), ez = _hpZ - (_rz + reachD * cc);
                    float el = Hypot(ex, ez), lim = reachLim;
                    if (el > lim) { ex *= lim / el; ez *= lim / el; }
                    _gripX = _rx + reachD * si + ex; _gripZ = _rz + reachD * cc + ez;
                    x += ex * w; z += ez * w;
                    P.CheX += (ex * cc - ez * si) * 0.15f * w; P.CheZ += (ex * si + ez * cc) * 0.15f * w;
                }
                else if (isHit)
                {
                    // steer the striking paw onto the hotspot
                    Pose k = Clips.Paw(PawClip(_pawSide), Clips.Hit, _yaw, _species);
                    float hpx = LegGet(k, l, 0), hpz = LegGet(k, l, 2);
                    float rx0 = legHit.Length > 1 ? 0f : hpx, rz0 = hpz, part = 0.25f / legHit.Length;   // two paws land either side of it
                    float w = SS(0.12f, Clips.Hit, _pawT) * (1f - SS(0.56f, 0.86f, _pawT));
                    float cc = (float)Math.Cos(_yaw), si = (float)Math.Sin(_yaw), rz = rz0 + 1.8f;
                    float hx = _pawHit ? _pawHx : _hpX, hz = _pawHit ? _pawHz : _hpZ;
                    float ex = hx - (_rx + rx0 * cc + rz * si), ez = hz - (_rz - rx0 * si + rz * cc);
                    float el = Hypot(ex, ez), lim = reachLim;
                    if (el > lim) { ex *= lim / el; ez *= lim / el; }
                    _pawCx = ex * w; _pawCz = ez * w; x += _pawCx; z += _pawCz; h = 0f;
                    P.CheX += (_pawCx * cc - _pawCz * si) * part; P.CheZ += (_pawCx * si + _pawCz * cc) * part;
                    f.Lx = x; f.Lz = z; f.WasHit = true;
                }
                else if (f.WasHit) f.WasHit = false;
                f.X = x; f.Z = z; f.Y = byl + f.H + h;
                float dx = x - ox, dz = z - oz;
                LegSet(P, l, 0, dx * c - dz * s); LegSet(P, l, 2, dx * s + dz * c);
                LegSet(P, l, 1, f.Y); LegSet(P, l, 3, f.Curl);
            }
        }
    }
}
