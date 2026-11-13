using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    public enum Outfit { Suit, Cardigan, Vest, Dress, Hoodie, Jacket, Raincoat, Tee, Sweater, Coat, Uniform }

    public enum Lower { Pants, Skirt, LongSkirt, Shorts, Coat }

    public enum Tail { None, Ponytail, SidePony, Twin, Bun, Braid }

    [Flags]
    public enum Gear
    {
        None = 0, Glasses = 1, Tie = 2, Bow = 4, Earrings = 8, Headphones = 16, Camera = 32, Scarf = 64, Plush = 128,
        FlatCap = 256, BucketHat = 512, Beanie = 1024, CatHood = 2048, PropellerCap = 4096, ConductorCap = 8192,
        Boots = 16384, Ribbons = 32768,
    }

    /// <summary>A hairstyle built from parts: a cap, bangs, side locks, back hair, a tail, spikes.</summary>
    public sealed class HairSpec
    {
        public int Bangs = 7;
        /// <summary>0 ends high on the forehead, 1 reaches the eyes.</summary>
        public float BangLength = 0.45f;
        /// <summary>Sideways sweep of the bangs, -1 to 1.</summary>
        public float Sweep;
        /// <summary>0 none, 0.5 to the jaw, 1 to the shoulders, 2 down the chest.</summary>
        public float SideLength;
        /// <summary>0 short at the nape, 1 to the shoulders, 2 long down the back.</summary>
        public float BackLength = 0.3f;
        public Tail Tail;
        public int Spikes;
        public bool Ahoge;
        public float Volume = 1.07f;
    }

    /// <summary>One traveller's look.</summary>
    public sealed class CastSpec
    {
        public string Id;
        public bool Female;
        public Color Skin = Make.Hex("FBE1CF");
        public Color Hair, Eyes;
        public Color Top, Trim, Shirt = Make.Hex("F7F4EE");
        public Color Bottom, Legs, Shoes = Make.Hex("4A3A34");
        public Color Extra = Make.Hex("2B2B30");
        public HairSpec HairStyle = new HairSpec();
        public Outfit Outfit;
        public Lower Lower;
        public Gear Gear;
        public EyeShape EyeShape = EyeShape.Round;
        public FaceMark Marks;
        public bool ShortSleeves;

        FaceStyle face;

        public FaceStyle Face
        {
            get
            {
                if (face != null) return face;
                Color.RGBToHSV(Hair, out float h, out float s, out float v);
                var brows = Color.HSVToRGB(h, Mathf.Clamp01(s * 1.1f), v * 0.62f);
                if (v > 0.8f && s < 0.2f) brows = Color.HSVToRGB(h, s, 0.75f);
                return face = new FaceStyle
                {
                    Skin = Skin, Eyes = Eyes, Brows = brows, Female = Female, Shape = EyeShape, Marks = Marks,
                    MarkColor = Color.Lerp(Hair, Color.white, 0.3f),
                    Lash = Color.Lerp(Make.Hex("2A1C22"), brows, 0.25f),
                };
            }
        }
    }

    /// <summary>Everyone who rides the train, by passenger id.</summary>
    public static class Cast
    {
        static readonly Dictionary<string, CastSpec> All = Build();

        public static CastSpec For(string id) => All.TryGetValue(id, out var spec) ? spec : All["lin"];

        static Color H(string hex) => Make.Hex(hex);

        static Dictionary<string, CastSpec> Build()
        {
            var list = new[]
            {
                new CastSpec
                {
                    Id = "lin", Hair = H("2B2B36"), Eyes = H("5B4A42"), Top = H("2E3A5C"), Trim = H("C0392B"), Bottom = H("2E3A5C"),
                    Shoes = H("3A2A22"), Outfit = Outfit.Suit, Lower = Lower.Pants, Gear = Gear.Glasses | Gear.Tie, EyeShape = EyeShape.Sharp,
                    HairStyle = new HairSpec { Bangs = 6, BangLength = 0.25f, Sweep = 0.7f, BackLength = 0.15f, SideLength = 0.2f, Volume = 1.06f },
                },
                new CastSpec
                {
                    Id = "rosa", Female = true, Skin = H("F6D5C0"), Hair = H("9A3F2C"), Eyes = H("3E8E5E"), Top = H("E8765C"), Trim = H("F2B880"),
                    Shirt = H("FFF4E2"), Bottom = H("D9C3A5"), Legs = H("F6D5C0"), Shoes = H("8A5A3C"), Outfit = Outfit.Cardigan, Lower = Lower.LongSkirt,
                    Gear = Gear.Earrings,
                    HairStyle = new HairSpec { Bangs = 7, BangLength = 0.5f, Sweep = -0.2f, SideLength = 1.1f, BackLength = 1.2f, Tail = Tail.SidePony },
                },
                new CastSpec
                {
                    Id = "hu", Skin = H("F2D3B6"), Hair = H("C9C6C2"), Eyes = H("4E4038"), Top = H("7A5A40"), Trim = H("B08A5A"), Shirt = H("EDE3CF"),
                    Bottom = H("6B5240"), Shoes = H("3A2A22"), Extra = H("6B4F3A"), Outfit = Outfit.Vest, Lower = Lower.Pants, Gear = Gear.FlatCap,
                    EyeShape = EyeShape.Sleepy, Marks = FaceMark.Mustache | FaceMark.Wrinkles,
                    HairStyle = new HairSpec { Bangs = 4, BangLength = 0.1f, Sweep = 0.4f, BackLength = 0.1f, SideLength = 0.15f, Volume = 1.04f },
                },
                new CastSpec
                {
                    Id = "may", Female = true, Skin = H("E8B996"), Hair = H("2E2A36"), Eyes = H("6B3E2E"), Top = H("8E5BA8"), Trim = H("F2C14E"),
                    Bottom = H("6E4488"), Legs = H("E8B996"), Shoes = H("4A2E40"), Outfit = Outfit.Dress, Lower = Lower.Skirt, Gear = Gear.Earrings,
                    HairStyle = new HairSpec { Bangs = 6, BangLength = 0.4f, Sweep = 0.5f, SideLength = 0.55f, BackLength = 0.5f, Volume = 1.12f },
                },
                new CastSpec
                {
                    Id = "sam", Skin = H("C98E68"), Hair = H("F0C75E"), Eyes = H("3C7BD9"), Top = H("4CA36E"), Trim = H("2B2B30"), Bottom = H("3B4A6B"),
                    Shoes = H("EDEDED"), Extra = H("2B2B30"), Outfit = Outfit.Hoodie, Lower = Lower.Pants, Gear = Gear.Headphones,
                    HairStyle = new HairSpec { Bangs = 5, BangLength = 0.35f, Spikes = 9, BackLength = 0.2f, Volume = 1.08f },
                },
                new CastSpec
                {
                    Id = "kenji", Hair = H("5A3A28"), Eyes = H("4A3A30"), Top = H("2E8C9A"), Trim = H("F4F1EA"), Bottom = H("B8A07A"), Shoes = H("6B4A30"),
                    Extra = H("E9C46A"), Outfit = Outfit.Jacket, Lower = Lower.Pants, Gear = Gear.BucketHat | Gear.Camera,
                    HairStyle = new HairSpec { Bangs = 7, BangLength = 0.45f, Sweep = -0.3f, BackLength = 0.3f, SideLength = 0.3f, Spikes = 3 },
                },
                new CastSpec
                {
                    Id = "mia", Female = true, Hair = H("7A4A2A"), Eyes = H("C77D2E"), Top = H("F5C443"), Trim = H("E05D5D"), Bottom = H("F5C443"),
                    Legs = H("FBE1CF"), Shoes = H("E0574F"), Extra = H("E05D5D"), Outfit = Outfit.Raincoat, Lower = Lower.Coat, Gear = Gear.Boots | Gear.Ribbons,
                    EyeShape = EyeShape.Big,
                    HairStyle = new HairSpec { Bangs = 7, BangLength = 0.4f, BackLength = 0.3f, SideLength = 0.3f, Tail = Tail.Twin, Ahoge = true },
                },
                new CastSpec
                {
                    Id = "bobo", Skin = H("D9A07A"), Hair = H("26222A"), Eyes = H("3A2A22"), Top = H("F08A4B"), Trim = H("FFE08A"), Bottom = H("3D7DD8"),
                    Legs = H("D9A07A"), Shoes = H("F4F4F4"), Extra = H("3D7DD8"), Outfit = Outfit.Tee, Lower = Lower.Shorts, Gear = Gear.PropellerCap,
                    EyeShape = EyeShape.Big, ShortSleeves = true,
                    HairStyle = new HairSpec { Bangs = 5, BangLength = 0.3f, Spikes = 4, BackLength = 0.15f },
                },
                new CastSpec
                {
                    Id = "leo", Skin = H("FBE6D8"), Hair = H("D3CAEB"), Eyes = H("7B5CC4"), Top = H("9C8ADE"), Trim = H("E05D5D"), Bottom = H("6B6878"),
                    Shoes = H("4A4458"), Extra = H("5B4A9E"), Outfit = Outfit.Sweater, Lower = Lower.Pants, Gear = Gear.Beanie | Gear.Scarf,
                    EyeShape = EyeShape.Sleepy,
                    HairStyle = new HairSpec { Bangs = 8, BangLength = 0.85f, Sweep = 0.25f, SideLength = 0.5f, BackLength = 0.5f, Volume = 1.1f },
                },
                new CastSpec
                {
                    Id = "pip", Female = true, Skin = H("FDEBDD"), Hair = H("EEF4F0"), Eyes = H("2FA89A"), Top = H("7FD1B9"), Trim = H("F7A8C0"), Bottom = H("5BAF98"),
                    Legs = H("FDEBDD"), Shoes = H("F7A8C0"), Extra = H("E9D2B0"), Outfit = Outfit.Hoodie, Lower = Lower.Shorts, Gear = Gear.CatHood | Gear.Plush,
                    EyeShape = EyeShape.Big,
                    HairStyle = new HairSpec { Bangs = 7, BangLength = 0.55f, SideLength = 0.45f, BackLength = 0.2f },
                },
                new CastSpec
                {
                    Id = "dan", Skin = H("E2AE86"), Hair = H("1F1F26"), Eyes = H("5A3A28"), Top = H("C0392B"), Trim = H("2B2B30"), Bottom = H("34465E"),
                    Shoes = H("5A3A22"), Outfit = Outfit.Jacket, Lower = Lower.Pants, EyeShape = EyeShape.Sharp, Marks = FaceMark.Stubble,
                    HairStyle = new HairSpec { Bangs = 4, BangLength = 0.2f, Spikes = 8, BackLength = 0.15f, Volume = 1.06f },
                },
                new CastSpec
                {
                    Id = "olga", Female = true, Skin = H("FCE6D8"), Hair = H("EDC77E"), Eyes = H("5F9FD8"), Top = H("3D5A99"), Trim = H("E8C66A"),
                    Bottom = H("2E3550"), Shoes = H("2E2A33"), Outfit = Outfit.Coat, Lower = Lower.Coat, EyeShape = EyeShape.Sharp,
                    HairStyle = new HairSpec { Bangs = 7, BangLength = 0.45f, Sweep = 0.5f, SideLength = 0.9f, BackLength = 0.9f, Tail = Tail.Braid },
                },
                new CastSpec
                {
                    Id = "nora", Female = true, Skin = H("FFEFE6"), Hair = H("F3F2F8"), Eyes = H("E07AA8"), Top = H("A9D3F0"), Trim = H("5B8DEF"),
                    Bottom = H("A9D3F0"), Legs = H("FFFFFF"), Shoes = H("6B7FA8"), Outfit = Outfit.Dress, Lower = Lower.LongSkirt, Gear = Gear.Bow,
                    HairStyle = new HairSpec { Bangs = 9, BangLength = 0.55f, SideLength = 1.4f, BackLength = 1.8f, Volume = 1.08f },
                },
                new CastSpec
                {
                    Id = "felix", Skin = H("FDEBE0"), Hair = H("9CC8E8"), Eyes = H("6E7F96"), Top = H("2E3A5C"), Trim = H("F4F1EA"), Bottom = H("58607A"),
                    Shoes = H("2E2E36"), Outfit = Outfit.Hoodie, Lower = Lower.Pants, EyeShape = EyeShape.Sleepy,
                    HairStyle = new HairSpec { Bangs = 7, BangLength = 0.6f, Sweep = -0.5f, SideLength = 0.35f, BackLength = 0.35f, Ahoge = true },
                },
                new CastSpec
                {
                    Id = "viv", Female = true, Skin = H("F7D8C4"), Hair = H("FF5FA2"), Eyes = H("F2A541"), Top = H("2B2B30"), Trim = H("FF8FC0"),
                    Bottom = H("2B2B30"), Legs = H("3A3540"), Shoes = H("1E1E22"), Outfit = Outfit.Jacket, Lower = Lower.Skirt, Gear = Gear.Earrings | Gear.Boots,
                    EyeShape = EyeShape.Sharp,
                    HairStyle = new HairSpec { Bangs = 6, BangLength = 0.5f, Sweep = 0.8f, SideLength = 0.35f, BackLength = 0.25f, Spikes = 3, Ahoge = true },
                },
                new CastSpec
                {
                    Id = "max", Hair = H("F2D27C"), Eyes = H("3E9E6E"), Top = H("2E3A5C"), Trim = H("C0392B"), Shirt = H("FBFAF6"), Bottom = H("C9B48A"),
                    Shoes = H("6B3A22"), Outfit = Outfit.Vest, Lower = Lower.Pants, Gear = Gear.Bow, EyeShape = EyeShape.Sharp,
                    HairStyle = new HairSpec { Bangs = 4, BangLength = 0.15f, Sweep = -0.9f, BackLength = 0.2f, SideLength = 0.15f, Volume = 1.05f },
                },
                new CastSpec
                {
                    Id = "conductor", Hair = H("3A2A26"), Eyes = H("4A3A30"), Top = H("23395B"), Trim = H("E8C66A"), Bottom = H("23395B"),
                    Shoes = H("1E1E22"), Extra = H("23395B"), Outfit = Outfit.Uniform, Lower = Lower.Pants, Gear = Gear.ConductorCap | Gear.Tie,
                    HairStyle = new HairSpec { Bangs = 5, BangLength = 0.25f, Sweep = 0.4f, BackLength = 0.15f },
                },
            };
            var all = new Dictionary<string, CastSpec>();
            foreach (var spec in list)
            {
                if (spec.Legs == default) spec.Legs = spec.Bottom;
                all[spec.Id] = spec;
            }
            return all;
        }
    }
}
