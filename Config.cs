using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace CatCursorFree
{
    // Full-body pose of the cat rig. Units are cat units (standing cat ~ 54 tall at the shoulder),
    // x = the cat's left, y = up, z = the cat's forward. The root yaw is what turns the cat on the
    // floor: moving down the screen is yaw 0 (toward the viewer), up is pi, right is +pi/2.
    // All float fields are blend channels; see PoseReflect.
    internal sealed class Pose
    {
        public const float Deg = 0.017453292f;

        public float RootX, RootY, RootZ, RootYaw, RootPitch, RootRoll, RootPivotY, RootSquash = 1f;
        public float PelX, PelY = 28f, PelZ = -16.5f, PelRoll;
        public float CheX, CheY = 29.5f, CheZ = 14f, CheRoll;
        public float HeadX, HeadY = 53f, HeadZ = 23f, HeadYaw, HeadPitch, HeadRoll;
        public float EarLPitch, EarLSplay = 0.08f, EarRPitch, EarRSplay = 0.08f;
        public float FLx = 9f, FLy, FLz = 17f, FLc;
        public float FRx = -9f, FRy, FRz = 17f, FRc;
        public float BLx = 9.5f, BLy, BLz = -17f, BLc;
        public float BRx = -9.5f, BRy, BRz = -17f, BRc;
        public float TailLift = 50f * Deg, TailSide, TailCurlUp = 55f * Deg, TailCurlSide, TailWave, TailPhase, TailGround = 1f;
        public float EyeOpen = 1f, EyeLookX, EyeLookY, EyeHappy, EyeDizzy, EyePhase;
        public float MouthOpen;
        public float SpinnerAlpha, SpinnerPhase;
        public float ShadowAlpha = 1f, ShadowScale = 1f;
        public float FxZzz, FxHearts, FxStars, FxImpactL, FxImpactR, FxPurr, FxMeow, FxLoud = 1f, FxPhase;
        // Travel view, written by the engine after blending: screen-space rotation of the body (radians,
        // clockwise) and how far the pose has committed to swimming (0..1).
        public float Tilt, Swim;

        // Not animation channels: presentation flags set by the app each frame.
        public bool Marker;
        public string MarkerStyle = "paw";
        public Color MarkerColor = Color.FromArgb(255, 200, 61);
        public PetNote Note;

        public Pose Clone()
        {
            return (Pose)MemberwiseClone();
        }
    }

    // Channel table built once by reflection over the float fields of Pose, so the blender can
    // treat every channel uniformly: angles wrap, phases never blend.
    internal static class PoseReflect
    {
        public static readonly System.Reflection.FieldInfo[] Fields;
        public static readonly bool[] Wrap;
        public static readonly bool[] Raw;

        static PoseReflect()
        {
            System.Reflection.FieldInfo[] all = typeof(Pose).GetFields(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            List<System.Reflection.FieldInfo> list = new List<System.Reflection.FieldInfo>();
            for (int i = 0; i < all.Length; i++)
                if (all[i].FieldType == typeof(float)) list.Add(all[i]);
            list.Sort(delegate(System.Reflection.FieldInfo a, System.Reflection.FieldInfo b)
            {
                return a.MetadataToken.CompareTo(b.MetadataToken);
            });
            Fields = list.ToArray();
            Wrap = new bool[Fields.Length];
            Raw = new bool[Fields.Length];
            for (int i = 0; i < Fields.Length; i++)
            {
                string n = Fields[i].Name;
                Wrap[i] = n == "RootYaw" || n == "RootRoll" || n == "RootPitch" || n == "HeadYaw" || n == "TailPhase";
                Raw[i] = n == "EyePhase" || n == "FxPhase" || n == "SpinnerPhase" || n == "SpinnerAlpha";
            }
        }

        public static void Read(Pose p, float[] dst)
        {
            for (int i = 0; i < Fields.Length; i++) dst[i] = (float)Fields[i].GetValue(p);
        }

        public static void Write(Pose p, float[] src)
        {
            for (int i = 0; i < Fields.Length; i++) Fields[i].SetValue(p, src[i]);
        }
    }

    internal static class Species
    {
        public const int Cat = 0, Dog = 1, Rabbit = 2, Hamster = 3;
        public const int Bear = 4, Giraffe = 5, Bird = 6, Frog = 7;
        public const int Flyer = 8;
        public const int Swimmer = 9, Jelly = 10;
        public const int Count = 11;
    }

    internal sealed class Palette
    {
        public string Key;
        public string Label;
        public Color Base;
        public Color Dark;
        public Color Light;
        public Color Belly;
        public Color Eye;
        public bool SlitPupil;
        public bool Stripes;
        public int Kind = Species.Cat;
        public bool PaleContour;
        public Color Contour = Color.Empty;
        public Color Outline = Color.FromArgb(24, 21, 28);
        public Color Pink = Color.FromArgb(244, 143, 161);
        public string Style = "";
        public Color Accent = Color.Empty;
        public string CallLoud = "MEOW!";
        public string CallSoft = "MEOW";
        public int SoundGroup = 0;

        public bool IsDog { get { return Kind == Species.Dog; } }
        public bool IsRabbit { get { return Kind == Species.Rabbit; } }
        public bool IsHamster { get { return Kind == Species.Hamster; } }
        public bool IsBear { get { return Kind == Species.Bear; } }
        public bool IsGiraffe { get { return Kind == Species.Giraffe; } }
        public bool IsBird { get { return Kind == Species.Bird; } }
        public bool IsFlyer { get { return Kind == Species.Flyer; } }
        public bool IsAvian { get { return Kind == Species.Bird || Kind == Species.Flyer; } }
        public bool IsFrog { get { return Kind == Species.Frog; } }
        public bool IsSwimmer { get { return Kind == Species.Swimmer; } }
        public bool IsJelly { get { return Kind == Species.Jelly; } }
        public bool IsAquatic { get { return Kind == Species.Swimmer || Kind == Species.Jelly || Style == "axolotl"; } }
        public bool IsZoo { get { return Style != null && Style.Length > 0; } }
        public bool IsSmallPet { get { return Kind == Species.Rabbit || Kind == Species.Hamster; } }
        public bool UsesSmallPetBase { get { return Kind == Species.Rabbit || Kind == Species.Hamster || Style == "hedgehog" || Style == "turtle" || Style == "axolotl"; } }
    }

    internal static class Palettes
    {
        // Ordered so the first 32 entries match the 4x8 Settings picker grid position-for-position;
        // row 5 keeps the 4 additional tabby cat coats.
        public static readonly Palette[] All = new Palette[]
        {
            // Row 1
            Make("black", "Black cat", 0x17, 0x17, 0x1E, 0x0A, 0x0A, 0x0E, 0x4C, 0x4C, 0x60, 0x27, 0x27, 0x31, 0xFF, 0xC8, 0x3D, true, false, Species.Cat, false, Color.Empty, Color.FromArgb(244, 143, 161)),
            Make("orange", "Orange tabby", 0xF0, 0x91, 0x2B, 0xC1, 0x5F, 0x12, 0xFF, 0xC9, 0x7A, 0xFF, 0xF3, 0xDE, 0xFF, 0xF5, 0xDF, false, true, Species.Cat, false, Color.Empty, Color.FromArgb(244, 143, 161)),
            Make("dog", "Brown puppy (Dog)", 0x86, 0x53, 0x34, 0x4B, 0x2A, 0x17, 0xA8, 0x70, 0x4B, 0xEE, 0xD2, 0xA5, 0xF7, 0xE8, 0xCE, false, false, Species.Dog, false, Color.Empty, Color.FromArgb(0xEF, 0x7F, 0x93)),
            MakeZoo("fox", "Red fox", 0xE4642C, 0x3B2420, 0xFFFDF9, 0xFFF6EB, 0x1B1410, 0xF08A92, 0x2D2222, Species.Cat, "fox", "YIP!", "yip", 1, false, Color.Empty),
            Make("rabbit", "Gray rabbit (Bunny)", 0x90, 0x9B, 0xA8, 0x66, 0x72, 0x82, 0xF6, 0xF7, 0xF9, 0xF6, 0xF7, 0xF9, 0x17, 0x19, 0x20, false, false, Species.Rabbit, false, Color.Empty, Color.FromArgb(0xF1, 0xA5, 0xAE)),
            MakeZoo("bear", "Brown bear", 0x8B5D3B, 0x593822, 0xB8865C, 0xD7B48A, 0x1B1410, 0xE89296, 0x492E1C, Species.Bear, "bear", "GRRR!", "grrr", 6, false, Color.Empty),
            MakeZoo("panda", "Giant panda", 0xF6F5F0, 0x1C1C22, 0xFFFFFF, 0xFFFFFF, 0x16161A, 0xF0A0A8, 0x1C1C22, Species.Bear, "panda", "MUNCH!", "munch", 6, true, Color.FromArgb(0xC8, 0xCB, 0xD4)),
            MakeZoo("koala", "Koala", 0x9EA9B6, 0x6D7785, 0xECEEF2, 0xF1F3F6, 0x1A1B20, 0xE8A8AE, 0x353840, Species.Bear, "koala", "GRUNT!", "grunt", 6, false, Color.Empty),

            // Row 2
            MakeZoo("tiger", "Tiger", 0xF2912B, 0x241D20, 0xFFE2B0, 0xFFF5E4, 0x1A1410, 0xF08FA1, 0x241D20, Species.Cat, "tiger", "ROAR!", "roar", 1, false, Color.Empty),
            MakeZoo("lion", "Lion", 0xE8AE4C, 0x9E5D22, 0xF6D286, 0xFFF0CC, 0x1A1410, 0xE88B8E, 0xA8581C, Species.Cat, "lion", "ROAR!", "roar", 1, false, Color.Empty),
            MakeZoo("monkey", "Monkey", 0x8D5E3C, 0x593822, 0xC49266, 0xECD0AE, 0x1B1410, 0xF0A0A0, 0xF2CCA2, Species.Cat, "monkey", "OOH!", "ooh", 3, false, Color.Empty),
            MakeZoo("raccoon", "Raccoon", 0x8F96A2, 0x2E3138, 0xECEEF2, 0xE3E5EA, 0x17191E, 0xE89FA6, 0x3B3F48, Species.Cat, "raccoon", "CHITTER!", "chitter", 3, false, Color.Empty),
            MakeZoo("redpanda", "Red panda", 0xC85028, 0x3B231C, 0xF4BA86, 0xFFF4E4, 0x1B1410, 0xEFA0A0, 0x3B231C, Species.Cat, "redpanda", "SQUEAK!", "squeak", 3, false, Color.Empty),
            MakeZoo("squirrel", "Squirrel", 0xB86836, 0x7C3E1C, 0xDC9258, 0xFBE8D0, 0x1B1410, 0xEC9A98, 0x994E22, Species.Rabbit, "squirrel", "CHIRP!", "chirp", 3, false, Color.Empty),
            MakeZoo("mouse", "Field mouse", 0x99A2B3, 0x6A7385, 0xC7CEDB, 0xF3F5F8, 0x171920, 0xF2A7B2, 0xF2A7B2, Species.Hamster, "mouse", "SQUEAK!", "squeak", 3, false, Color.Empty),
            Make("hamster", "Golden hamster", 0xED, 0xBB, 0x72, 0xC0, 0x8A, 0x4A, 0xF6, 0xD7, 0xA7, 0xFF, 0xF3, 0xDC, 0x1D, 0x14, 0x0C, false, false, Species.Hamster, false, Color.Empty, Color.FromArgb(0xF2, 0xA7, 0x9B)),

            // Row 3
            MakeZoo("hedgehog", "Hedgehog", 0xF2DEC2, 0x6A4B34, 0xC8A882, 0xFFF4E4, 0x1A1410, 0xEE9DA4, 0x4A3322, Species.Hamster, "hedgehog", "SNUFFLE!", "snuffle", 3, false, Color.Empty),
            MakeZoo("pig", "Piglet", 0xF6B0BE, 0xD67E92, 0xFFD6DE, 0xFFE4EA, 0x1F181C, 0xEE8EA4, 0x523B40, Species.Bear, "pig", "OINK!", "oink", 6, false, Color.Empty),
            MakeZoo("cow", "Dairy cow", 0xF6F5F0, 0x24232A, 0xFFFFFF, 0xFFFFFF, 0x1A191E, 0xF4B6C0, 0xC49A5E, Species.Bear, "cow", "MOO!", "moo", 6, true, Color.FromArgb(0xC8, 0xCB, 0xD4)),
            MakeZoo("sheep", "Sheep", 0xF5F1E6, 0x4A4346, 0xFFFFFF, 0xEFEADD, 0x161418, 0xEAA2AA, 0x3D363A, Species.Bear, "sheep", "BAA!", "baa", 6, true, Color.FromArgb(0xD2, 0xCB, 0xBE)),
            MakeZoo("deer", "Fawn deer", 0xB57845, 0x6D4222, 0xF5E2C8, 0xFAF0DE, 0x1B1410, 0xEBA0A0, 0x6D4222, Species.Cat, "deer", "BLEAT!", "bleat", 2, false, Color.Empty),
            MakeZoo("giraffe", "Giraffe", 0xF2C864, 0x9E662C, 0xFCE5A6, 0xFFF4D2, 0x1B1410, 0xEBA098, 0x6B421C, Species.Giraffe, "giraffe", "HUM!", "hum", 6, false, Color.Empty),
            MakeZoo("zebra", "Zebra", 0xF4F4F2, 0x22222A, 0xFFFFFF, 0xFFFFFF, 0x15151A, 0xE8A0A8, 0x22222A, Species.Cat, "zebra", "BARK!", "bark", 1, true, Color.FromArgb(0xC8, 0xCB, 0xD4)),
            MakeZoo("elephant", "Elephant", 0x8DA6C6, 0x5F7492, 0xC0CFE2, 0xDCE4EE, 0x1A1D24, 0xEBB0B8, 0xFFFFFF, Species.Bear, "elephant", "TOOT!", "toot", 6, false, Color.Empty),

            // Row 4
            MakeZoo("capybara", "Capybara", 0xA87B54, 0x6A4830, 0xCE9F76, 0xDEC09E, 0x1C1512, 0xE89FA0, 0xF49B26, Species.Bear, "capybara", "CHILL~", "chill", 2, false, Color.Empty),
            MakeZoo("axolotl", "Axolotl", 0xFAC4D8, 0xD67EA2, 0xFFE4EE, 0xFFF2F6, 0x1D1518, 0xEE6E9C, 0xEE6E9C, Species.Hamster, "axolotl", "BLOOP!", "bloop", 5, false, Color.Empty),
            MakeZoo("penguin", "Penguin", 0x31394A, 0x1E232E, 0xF7F8FA, 0xF7F8FA, 0x14161A, 0xF2A4A8, 0xF5A628, Species.Bird, "penguin", "NOOT!", "noot", 4, false, Color.Empty),
            MakeZoo("duck", "Duckling", 0xF8CE48, 0xD49B22, 0xFFE894, 0xFFF0AE, 0x1C1610, 0xF2A29E, 0xF08A28, Species.Bird, "duck", "QUACK!", "quack", 4, false, Color.Empty),
            MakeZoo("chicken", "Chicken", 0xF6EFE2, 0xCBBBA0, 0xFFFFFF, 0xFFFBF2, 0x1C1814, 0xE65A4F, 0xF0A032, Species.Bird, "chicken", "CLUCK!", "cluck", 4, true, Color.FromArgb(0xD6, 0xC8, 0xB4)),
            MakeZoo("owl", "Owl", 0x8C623E, 0x593B22, 0xE8D4B4, 0xF0DFC2, 0x1A1410, 0xE0A084, 0xF2BA3C, Species.Flyer, "owl", "HOOT!", "hoot", 4, false, Color.Empty),
            MakeZoo("frog", "Tree frog", 0x7CC854, 0x4D8A30, 0xC6EE9E, 0xEDF8C8, 0x171F14, 0xF2A2A8, 0x5EA83A, Species.Frog, "frog", "RIBBIT!", "ribbit", 5, false, Color.Empty),
            MakeZoo("turtle", "Turtle", 0x94C864, 0x58823A, 0xC6E498, 0xE8E0B4, 0x1A1E14, 0xEBA0A0, 0x7A6A44, Species.Hamster, "turtle", "SNAP!", "snap", 5, false, Color.Empty),

            // Row 5 (additional classic tabby cat coats)
            Make("white", "White silver tabby", 0xF5, 0xF3, 0xEE, 0xA6, 0xAF, 0xBF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x68, 0xB5, 0xFF, false, true, Species.Cat, true, Color.FromArgb(0xC4, 0xCA, 0xD6), Color.FromArgb(244, 143, 161)),
            Make("gray", "Gray tabby", 0x9C, 0xA3, 0xB2, 0x5F, 0x67, 0x78, 0xC5, 0xCB, 0xD8, 0xEE, 0xF1, 0xF6, 0xFF, 0xE8, 0xA8, false, true, Species.Cat, false, Color.Empty, Color.FromArgb(244, 143, 161)),
            Make("cream", "Cream tabby", 0xF3, 0xD8, 0xA4, 0xC5, 0x92, 0x4E, 0xFF, 0xF0, 0xD2, 0xFF, 0xFB, 0xF0, 0xFF, 0xF8, 0xE8, false, true, Species.Cat, true, Color.FromArgb(0xD8, 0xBD, 0x8B), Color.FromArgb(244, 143, 161)),
            Make("chocolate", "Chocolate tabby", 0x7C, 0x4D, 0x33, 0x4A, 0x2B, 0x1A, 0xA6, 0x6E, 0x4E, 0xE8, 0xD3, 0xBF, 0xFF, 0xE5, 0xA6, false, true, Species.Cat, false, Color.Empty, Color.FromArgb(244, 143, 161)),
            MakeZoo("eagle", "Bald eagle", 0x4E3426, 0x2C1B12, 0xF7F6F2, 0x6B4B36, 0x1A1410, 0xE09622, 0xF4B428, Species.Flyer, "eagle", "SCREECH!", "screech", 4, false, Color.Empty),
            MakeZoo("garuda", "Garuda", 0xD48A22, 0x7A2A1A, 0xFFE07A, 0xFCE6A2, 0x1A120E, 0xC83A2B, 0xF8BE32, Species.Flyer, "garuda", "KRAAK!", "kraak", 4, false, Color.Empty),
            MakeZoo("pigeon", "Pigeon", 0x8A95A6, 0x3A4252, 0xD2D8E2, 0xBCC4D0, 0x181414, 0xE88A92, 0x3CA48E, Species.Flyer, "pigeon", "COO!", "coo", 4, false, Color.Empty),
            MakeZoo("arowana", "Arowana", 0xE87628, 0x9C3812, 0xFCD462, 0xFFF0C2, 0x1A1412, 0xFFE270, 0xDF442A, Species.Swimmer, "arowana", "SPLASH!", "swish", 7, false, Color.Empty),
            MakeZoo("shark", "Shark", 0x5F7E9B, 0x344B63, 0xA3BCD2, 0xF4F7FA, 0x141820, 0xE87C88, 0x344B63, Species.Swimmer, "shark", "CHOMP!", "chomp", 7, false, Color.Empty),
            MakeZoo("whale", "Whale", 0x4B82B8, 0x2C547E, 0x8DC4EE, 0xE4F2FC, 0x161E2B, 0xF2A6B4, 0x6FD3F5, Species.Swimmer, "whale", "WHOOSH!", "whoo~", 7, false, Color.Empty),
            MakeZoo("jellyfish", "Jellyfish", 0xC982EE, 0x8748BA, 0xF6C8FF, 0xFFDFF8, 0x261436, 0xF6A2D0, 0x7CEBFF, Species.Jelly, "jellyfish", "BLOOP!", "bloop~", 7, false, Color.Empty)
        };

        private static Color Hex(int rgb)
        {
            return Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        private static Palette Make(string key, string label,
            byte br, byte bg, byte bb, byte dr, byte dg, byte db, byte lr, byte lg, byte lb,
            byte er, byte eg, byte eb, byte yr, byte yg, byte yb, bool slit, bool stripes,
            int kind, bool paleContour, Color contour, Color pink)
        {
            Palette p = new Palette();
            p.Key = key; p.Label = label;
            p.Base = Color.FromArgb(br, bg, bb);
            p.Dark = Color.FromArgb(dr, dg, db);
            p.Light = Color.FromArgb(lr, lg, lb);
            p.Belly = Color.FromArgb(er, eg, eb);
            p.Eye = Color.FromArgb(yr, yg, yb);
            p.SlitPupil = slit;
            p.Stripes = stripes;
            p.Kind = kind;
            p.PaleContour = paleContour;
            p.Contour = contour;
            p.Pink = pink;
            p.Style = "";
            if (kind == Species.Dog) { p.CallLoud = "WOOF!"; p.CallSoft = "ARF"; p.SoundGroup = 1; }
            else if (kind == Species.Rabbit) { p.CallLoud = "THUMP!"; p.CallSoft = "thump"; p.SoundGroup = 2; }
            else if (kind == Species.Hamster) { p.CallLoud = "SQUEAK!"; p.CallSoft = "squeak"; p.SoundGroup = 3; }
            else { p.CallLoud = "MEOW!"; p.CallSoft = "MEOW"; p.SoundGroup = 0; }
            if (key == "black") p.Outline = Color.FromArgb(5, 5, 8);
            return p;
        }

        private static Palette MakeZoo(string key, string label,
            int baseRgb, int darkRgb, int lightRgb, int bellyRgb, int eyeRgb, int pinkRgb, int accentRgb,
            int kind, string style, string callLoud, string callSoft, int soundGroup,
            bool paleContour, Color contour)
        {
            Palette p = new Palette();
            p.Key = key; p.Label = label;
            p.Base = Hex(baseRgb);
            p.Dark = Hex(darkRgb);
            p.Light = Hex(lightRgb);
            p.Belly = Hex(bellyRgb);
            p.Eye = Hex(eyeRgb);
            p.Pink = Hex(pinkRgb);
            p.Accent = Hex(accentRgb);
            p.Kind = kind;
            p.Style = style;
            p.CallLoud = callLoud;
            p.CallSoft = callSoft;
            p.SoundGroup = soundGroup;
            p.PaleContour = paleContour;
            p.Contour = contour;
            return p;
        }

        public static Palette Get(string key)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Key == key) return All[i];
            return All[0];
        }

        public static bool Exists(string key)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Key == key) return true;
            return false;
        }
    }

    internal static class ColorUtil
    {
        public static Color ParseHex(string s, Color fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            s = s.Trim();
            if (s.StartsWith("#")) s = s.Substring(1);
            if (s.Length != 6) return fallback;
            int v;
            if (!int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) return fallback;
            return Color.FromArgb(255, (v >> 16) & 0xFF, (v >> 8) & 0xFF, v & 0xFF);
        }
    }

    internal sealed class Config
    {
        public string Coat = "black";
        public int SizePercent = 115;
        public int PointerGap = 8;
        public int FollowSpeedPercent = 64;
        public bool SleepWhenIdle = true;
        public string Marker = "paw";
        public string MarkerColor = "#FFC83D";
        public bool Outline = true;
        public bool Sticker = true;
        public bool ReplaceCursor = true;
        public bool Sounds = true;
        public int SoundVolume = 80;
        public bool HideFromCapture = true;
        public int SleepMs = 3200;
        public int ClickVolume = 100, VoiceVolume = 100, SleepVolume = 100;   // shares of SoundVolume
        public bool QuietFullscreen = true;
        public bool Moods = true;
        public string Accessory = "none";
        public List<string> Favorites = new List<string>();
        public string RotateMode = "off";       // off, daily, random
        public int RotateMinutes = 30;
        public string RotatedOn = "";           // day of the last daily change
        public string BreakMode = "off";        // off, break, pomodoro
        public int BreakMinutes = 45;

        public static string Dir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CatCursorFree"); }
        }

        public static string FilePath
        {
            get { return Path.Combine(Dir, "config.ini"); }
        }

        public Config Clone()
        {
            Config c = new Config();
            c.Coat = Coat; c.SizePercent = SizePercent; c.PointerGap = PointerGap;
            c.FollowSpeedPercent = FollowSpeedPercent; c.SleepWhenIdle = SleepWhenIdle;
            c.Marker = Marker; c.MarkerColor = MarkerColor;
            c.Outline = Outline; c.Sticker = Sticker; c.ReplaceCursor = ReplaceCursor; c.Sounds = Sounds;
            c.SoundVolume = SoundVolume;
            c.HideFromCapture = HideFromCapture; c.SleepMs = SleepMs;
            c.ClickVolume = ClickVolume; c.VoiceVolume = VoiceVolume; c.SleepVolume = SleepVolume;
            c.QuietFullscreen = QuietFullscreen; c.Moods = Moods; c.Accessory = Accessory;
            c.Favorites = new List<string>(Favorites);
            c.RotateMode = RotateMode; c.RotateMinutes = RotateMinutes; c.RotatedOn = RotatedOn;
            c.BreakMode = BreakMode; c.BreakMinutes = BreakMinutes;
            return c;
        }

        public static Config Load()
        {
            Config c = new Config();
            string path = FilePath;
            if (!File.Exists(path)) return c;
            string[] lines;
            try { lines = File.ReadAllLines(path); }
            catch (IOException) { return c; }
            catch (UnauthorizedAccessException) { return c; }
            c.Read(lines);
            return c;
        }

        public bool IsFavorite(string coat) { return Favorites.Contains(coat); }

        public void ToggleFavorite(string coat)
        {
            if (!Favorites.Remove(coat)) Favorites.Add(coat);
        }

        private static List<string> ParseCoats(string csv)
        {
            List<string> found = new List<string>();
            string[] parts = csv.ToLowerInvariant().Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string k = parts[i].Trim();
                if (Palettes.Exists(k) && !found.Contains(k)) found.Add(k);
            }
            return found;
        }

        public void Read(string[] lines)
        {
            Config c = this;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                string val = line.Substring(eq + 1).Trim();
                switch (key)
                {
                    case "coat": if (Palettes.Exists(val.ToLowerInvariant())) c.Coat = val.ToLowerInvariant(); break;
                    case "sizepercent": int sp; if (int.TryParse(val, out sp)) c.SizePercent = Clamp(sp, 50, 250); break;
                    case "pointergap": int pg; if (int.TryParse(val, out pg)) c.PointerGap = Clamp(pg, 0, 32); break;
                    case "followspeedpercent": int fs; if (int.TryParse(val, out fs)) c.FollowSpeedPercent = Clamp(fs, 10, 100); break;
                    case "sleepwhenidle": bool swi; if (bool.TryParse(val, out swi)) c.SleepWhenIdle = swi; break;
                    case "marker":
                        if (val == "paw" || val == "dot" || val == "star" || val == "heart" || val == "arrow" || val == "cross" || val == "none")
                            c.Marker = val;
                        break;
                    case "markercolor": c.MarkerColor = ToHex(ColorUtil.ParseHex(val, Color.FromArgb(255, 209, 102))); break;
                    case "outline": bool b; if (bool.TryParse(val, out b)) c.Outline = b; break;
                    case "sticker": bool bs; if (bool.TryParse(val, out bs)) c.Sticker = bs; break;
                    case "replacecursor": bool b2; if (bool.TryParse(val, out b2)) c.ReplaceCursor = b2; break;
                    case "sounds": bool b3; if (bool.TryParse(val, out b3)) c.Sounds = b3; break;
                    case "soundvolume": int sv; if (int.TryParse(val, out sv)) c.SoundVolume = Clamp(sv, 0, 100); break;
                    case "hidefromcapture": bool b4; if (bool.TryParse(val, out b4)) c.HideFromCapture = b4; break;
                    case "sleepms": int sl; if (int.TryParse(val, out sl)) c.SleepMs = Clamp(sl, 1000, 8000); break;
                    case "clickvolume": int cv; if (int.TryParse(val, out cv)) c.ClickVolume = Clamp(cv, 0, 100); break;
                    case "voicevolume": int vv; if (int.TryParse(val, out vv)) c.VoiceVolume = Clamp(vv, 0, 100); break;
                    case "sleepvolume": int slv; if (int.TryParse(val, out slv)) c.SleepVolume = Clamp(slv, 0, 100); break;
                    case "quietfullscreen": bool qf; if (bool.TryParse(val, out qf)) c.QuietFullscreen = qf; break;
                    case "moods": bool md; if (bool.TryParse(val, out md)) c.Moods = md; break;
                    case "accessory": if (Wardrobe.Exists(val)) c.Accessory = val; break;
                    case "favorites": c.Favorites = ParseCoats(val); break;
                    case "rotatemode": if (val == "off" || val == "daily" || val == "random") c.RotateMode = val; break;
                    case "rotateminutes": int rm; if (int.TryParse(val, out rm)) c.RotateMinutes = Clamp(rm, 1, 1440); break;
                    case "rotatedon": c.RotatedOn = val; break;
                    case "breakmode": if (val == "off" || val == "break" || val == "pomodoro") c.BreakMode = val; break;
                    case "breakminutes": int bm; if (int.TryParse(val, out bm)) c.BreakMinutes = Clamp(bm, 15, 120); break;
                }
            }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(FilePath, Lines(), Encoding.UTF8);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public string[] Lines()
        {
            return new string[]
                {
                    "Coat=" + Coat,
                    "SizePercent=" + SizePercent.ToString(CultureInfo.InvariantCulture),
                    "PointerGap=" + PointerGap.ToString(CultureInfo.InvariantCulture),
                    "FollowSpeedPercent=" + FollowSpeedPercent.ToString(CultureInfo.InvariantCulture),
                    "SleepWhenIdle=" + SleepWhenIdle.ToString(),
                    "Marker=" + Marker,
                    "MarkerColor=" + MarkerColor,
                    "Outline=" + Outline.ToString(),
                    "Sticker=" + Sticker.ToString(),
                    "ReplaceCursor=" + ReplaceCursor.ToString(),
                    "Sounds=" + Sounds.ToString(),
                    "SoundVolume=" + SoundVolume.ToString(CultureInfo.InvariantCulture),
                    "HideFromCapture=" + HideFromCapture.ToString(),
                    "SleepMs=" + SleepMs.ToString(CultureInfo.InvariantCulture),
                    "ClickVolume=" + ClickVolume.ToString(CultureInfo.InvariantCulture),
                    "VoiceVolume=" + VoiceVolume.ToString(CultureInfo.InvariantCulture),
                    "SleepVolume=" + SleepVolume.ToString(CultureInfo.InvariantCulture),
                    "QuietFullscreen=" + QuietFullscreen.ToString(),
                    "Moods=" + Moods.ToString(),
                    "Accessory=" + Accessory,
                    "Favorites=" + string.Join(",", Favorites.ToArray()),
                    "RotateMode=" + RotateMode,
                    "RotateMinutes=" + RotateMinutes.ToString(CultureInfo.InvariantCulture),
                    "RotatedOn=" + RotatedOn,
                    "BreakMode=" + BreakMode,
                    "BreakMinutes=" + BreakMinutes.ToString(CultureInfo.InvariantCulture)
                };
        }

        public static string ToHex(Color c)
        {
            return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public static int Clamp(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }
}
