using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    public enum Outfit { Suit, Cardigan, Vest, Dress, Hoodie, Jacket, Raincoat, Tee, Sweater, Coat, Uniform }

    public enum Lower { Pants, Skirt, LongSkirt, Shorts, Coat }

    public enum Shoes { Loafers, Sneakers, Boots, MaryJanes }

    public enum Bangs { Fringe, Swept, Parted, Slick, Long }

    public enum Tail { None, Ponytail, SidePony, Twin, LowTwin, Bun, Braid }

    [Flags]
    public enum Gear
    {
        None = 0, Glasses = 1, Tie = 1 << 1, Bow = 1 << 2, Earrings = 1 << 3, Headphones = 1 << 4, Camera = 1 << 5, Scarf = 1 << 6,
        Plush = 1 << 7, FlatCap = 1 << 8, BucketHat = 1 << 9, Beanie = 1 << 10, CatHood = 1 << 11, PropellerCap = 1 << 12,
        ConductorCap = 1 << 13, Ribbons = 1 << 14, Stockings = 1 << 15, Capelet = 1 << 16, Brooch = 1 << 17, Belt = 1 << 18,
        Choker = 1 << 19, Hairpin = 1 << 20, Briefcase = 1 << 21, Book = 1 << 22, Cane = 1 << 23, Bag = 1 << 24, Flower = 1 << 25,
        Satchel = 1 << 26, Armband = 1 << 27,
    }

    /// <summary>A hairstyle built from parts: a cap, bangs, side locks, back hair, a tail, tufts.</summary>
    public sealed class HairSpec
    {
        public Bangs Bangs = Bangs.Fringe;
        public int BangCount = 7;
        /// <summary>0 ends high on the forehead, 0.5 at the brows, 1 covers the eyes.</summary>
        public float BangLength = 0.5f;
        /// <summary>Sideways sweep of the bangs, -1 to 1.</summary>
        public float Sweep;
        /// <summary>Locks in front of the ears: 0 none, 0.5 to the jaw, 1 to the shoulders, 2 down the chest.</summary>
        public float SideLength = 0.5f;
        /// <summary>0.2 cropped at the nape, 0.6 a bob, 1 to the shoulders, 2 to the waist.</summary>
        public float BackLength = 0.3f;
        public Tail Tail;
        public int Spikes;
        public bool Ahoge;
        public float Volume = 1.08f;
        /// <summary>How much the ends flick outward.</summary>
        public float Flip = 0.15f;
    }

    /// <summary>One traveller's look.</summary>
    public sealed class CastSpec
    {
        public string Id;
        public bool Female;
        public Color Skin = Geo.Hex("FCE4D4");
        public Color Hair;
        /// <summary>If set, hair fades to this colour towards the tips.</summary>
        public Color? HairTip;
        public Color Eyes;
        public Color? EyesLow;
        public Color Top, Trim, Shirt = Geo.Hex("F7F4EE");
        public Color Bottom, Legs, Shoe = Geo.Hex("4A3A34"), Sole = Geo.Hex("2E2A2C");
        public Color Extra = Geo.Hex("2B2B30");
        public Color Metal = Geo.Hex("E8C66A");
        public Color Glow = Geo.Hex("7FE9FF");
        public HairSpec HairStyle = new HairSpec();
        public Outfit Outfit;
        public Lower Lower;
        public Shoes Shoes;
        public Gear Gear;
        public EyeShape EyeShape = EyeShape.Round;
        public FaceMark Marks;
        public bool ShortSleeves;
        /// <summary>1 is average; below is slighter, above is broader.</summary>
        public float Build = 1f;

        FaceStyle face;

        public bool Has(Gear gear) => (Gear & gear) != 0;

        public FaceStyle Face
        {
            get
            {
                if (face != null) return face;
                Color.RGBToHSV(Hair, out float h, out float s, out float v);
                var brows = Color.HSVToRGB(h, Mathf.Clamp01(s * 1.1f), Mathf.Clamp01(v * 0.6f + 0.05f));
                if (v > 0.8f && s < 0.2f) brows = Color.HSVToRGB(h, s, 0.72f);
                Color.RGBToHSV(Eyes, out float eh, out float es, out float ev);
                var low = EyesLow ?? Color.HSVToRGB(Mathf.Repeat(eh + 0.06f, 1f), Mathf.Clamp01(es * 0.75f), Mathf.Clamp01(ev * 1.35f + 0.2f));
                return face = new FaceStyle
                {
                    Skin = Skin, Eyes = Eyes, EyesLow = low, Brows = brows, Female = Female, Shape = EyeShape, Marks = Marks,
                    MarkColor = (Marks & FaceMark.Eyeshadow) != 0 ? Trim : Geo.Mix(Hair, Color.white, 0.3f),
                    Lash = Geo.Mix(Geo.Hex("2A1C22"), brows, 0.3f),
                    Mouth = Female ? Geo.Hex("C85A6A") : Geo.Hex("A5544E"),
                };
            }
        }
    }

    /// <summary>Everyone who rides the train, by passenger id. All designs are original to this game.</summary>
    public static class Cast
    {
        static Dictionary<string, CastSpec> all;

        static Dictionary<string, CastSpec> All => all ?? (all = Build());

        public static CastSpec For(string id) => All.TryGetValue(id, out var spec) ? spec : All["lin"];

        /// <summary>Background travellers for the neighbouring compartments.</summary>
        public static readonly string[] Extras = { "extra1", "extra2", "extra3", "extra4", "extra5", "extra6" };

        static Color H(string hex) => Geo.Hex(hex);

        static Dictionary<string, CastSpec> Build()
        {
            var list = new[]
            {
                // Mr. Lin: a tidy office worker.
                new CastSpec
                {
                    Id = "lin", Hair = H("2A2D3E"), HairTip = H("3F4A6B"), Eyes = H("4A5A78"), Top = H("2F3B5E"), Trim = H("B8323A"),
                    Bottom = H("2A3452"), Shoe = H("3A2A22"), Outfit = Outfit.Suit, Lower = Lower.Pants, Shoes = Shoes.Loafers,
                    Gear = Gear.Glasses | Gear.Tie | Gear.Briefcase | Gear.Belt, EyeShape = EyeShape.Sharp,
                    HairStyle = new HairSpec { Bangs = Bangs.Swept, BangCount = 6, BangLength = 0.3f, Sweep = 0.7f, SideLength = 0.25f, BackLength = 0.22f },
                },
                // Rosa: Mia's mother.
                new CastSpec
                {
                    Id = "rosa", Female = true, Skin = H("FBDCCA"), Hair = H("A2452F"), HairTip = H("D9774A"), Eyes = H("2E8C6A"),
                    Top = H("EE8166"), Trim = H("FFD9A0"), Shirt = H("FFF6E8"), Bottom = H("E6D2B5"), Legs = H("FBDCCA"), Shoe = H("9A5A3C"),
                    Outfit = Outfit.Cardigan, Lower = Lower.LongSkirt, Shoes = Shoes.MaryJanes, Gear = Gear.Earrings | Gear.Brooch | Gear.Bag,
                    EyeShape = EyeShape.Gentle,
                    HairStyle = new HairSpec { Bangs = Bangs.Parted, BangCount = 6, BangLength = 0.55f, SideLength = 1.1f, BackLength = 1f, Tail = Tail.SidePony },
                },
                // Grandpa Hu.
                new CastSpec
                {
                    Id = "hu", Skin = H("F3D6BC"), Hair = H("D5D2CE"), Eyes = H("5A4A40"), Top = H("7C5B40"), Trim = H("C49A5E"), Shirt = H("F1E8D6"),
                    Bottom = H("6B5645"), Shoe = H("3E2C22"), Extra = H("6E5038"), Outfit = Outfit.Vest, Lower = Lower.Pants, Shoes = Shoes.Loafers,
                    Gear = Gear.FlatCap | Gear.Cane | Gear.Bow, EyeShape = EyeShape.Sleepy, Marks = FaceMark.Mustache | FaceMark.Wrinkles,
                    HairStyle = new HairSpec { Bangs = Bangs.Slick, BangCount = 4, BangLength = 0.1f, SideLength = 0.2f, BackLength = 0.2f, Volume = 1.05f },
                },
                // Auntie May.
                new CastSpec
                {
                    Id = "may", Female = true, Skin = H("EEC3A2"), Hair = H("3A2E48"), HairTip = H("7A4E8E"), Eyes = H("8A4A3A"), Top = H("8E5BA8"),
                    Trim = H("F2C14E"), Bottom = H("7A4A94"), Legs = H("EEC3A2"), Shoe = H("54324A"), Outfit = Outfit.Dress, Lower = Lower.Skirt,
                    Shoes = Shoes.MaryJanes, Gear = Gear.Earrings | Gear.Belt | Gear.Bag | Gear.Flower, Marks = FaceMark.Mole,
                    HairStyle = new HairSpec { Bangs = Bangs.Swept, BangCount = 6, BangLength = 0.45f, Sweep = -0.6f, SideLength = 0.6f, BackLength = 0.6f, Volume = 1.12f, Flip = 0.4f },
                },
                // Sam: music never stops.
                new CastSpec
                {
                    Id = "sam", Skin = H("D39A74"), Hair = H("F1CB62"), HairTip = H("F7E9A8"), Eyes = H("3C82E0"), Top = H("4FAE76"), Trim = H("F4F1EA"),
                    Bottom = H("3C4B6E"), Shoe = H("F1F1F1"), Sole = H("E05D5D"), Extra = H("2B2B30"), Outfit = Outfit.Hoodie, Lower = Lower.Pants,
                    Shoes = Shoes.Sneakers, Gear = Gear.Headphones | Gear.Armband,
                    HairStyle = new HairSpec { Bangs = Bangs.Fringe, BangCount = 6, BangLength = 0.4f, Spikes = 10, SideLength = 0.3f, BackLength = 0.3f },
                },
                // Kenji: the tourist.
                new CastSpec
                {
                    Id = "kenji", Hair = H("6A4630"), Eyes = H("7A5A32"), Top = H("2F92A0"), Trim = H("F6F2E8"), Shirt = H("FFF3D6"), Bottom = H("BFA77E"),
                    Shoe = H("70503A"), Extra = H("EBC76C"), Outfit = Outfit.Jacket, Lower = Lower.Pants, Shoes = Shoes.Boots,
                    Gear = Gear.BucketHat | Gear.Camera | Gear.Satchel,
                    HairStyle = new HairSpec { Bangs = Bangs.Fringe, BangCount = 7, BangLength = 0.5f, Sweep = -0.3f, SideLength = 0.35f, BackLength = 0.35f, Spikes = 3 },
                },
                // Mia: Rosa's daughter.
                new CastSpec
                {
                    Id = "mia", Female = true, Hair = H("8A5230"), HairTip = H("D99A5A"), Eyes = H("D08A2E"), Top = H("F7C843"), Trim = H("E8615A"),
                    Bottom = H("F7C843"), Legs = H("FFFFFF"), Shoe = H("E2574F"), Sole = H("B83A36"), Extra = H("E8615A"), Outfit = Outfit.Raincoat,
                    Lower = Lower.Coat, Shoes = Shoes.Boots, Gear = Gear.Ribbons | Gear.Stockings, EyeShape = EyeShape.Big,
                    HairStyle = new HairSpec { Bangs = Bangs.Fringe, BangCount = 7, BangLength = 0.5f, SideLength = 0.4f, BackLength = 0.3f, Tail = Tail.Twin, Ahoge = true },
                },
                // Bobo.
                new CastSpec
                {
                    Id = "bobo", Skin = H("DCA47E"), Hair = H("2A2530"), Eyes = H("5A3A26"), Top = H("F28E4E"), Trim = H("FFE390"), Bottom = H("3F7FDA"),
                    Legs = H("DCA47E"), Shoe = H("F6F6F6"), Sole = H("3F7FDA"), Extra = H("3F7FDA"), Outfit = Outfit.Tee, Lower = Lower.Shorts,
                    Shoes = Shoes.Sneakers, Gear = Gear.PropellerCap, EyeShape = EyeShape.Big, ShortSleeves = true, Marks = FaceMark.Freckles,
                    HairStyle = new HairSpec { Bangs = Bangs.Fringe, BangCount = 5, BangLength = 0.35f, Spikes = 5, SideLength = 0.2f, BackLength = 0.2f },
                },
                // Leo: afraid of the dark.
                new CastSpec
                {
                    Id = "leo", Skin = H("FCE8DC"), Hair = H("D6CEEE"), HairTip = H("A99AE0"), Eyes = H("7E5FC8"), Top = H("A493E2"), Trim = H("E86A6A"),
                    Bottom = H("6E6A7C"), Shoe = H("4C465A"), Extra = H("5F4EA4"), Outfit = Outfit.Sweater, Lower = Lower.Pants, Shoes = Shoes.Sneakers,
                    Gear = Gear.Beanie | Gear.Scarf, EyeShape = EyeShape.Gentle,
                    HairStyle = new HairSpec { Bangs = Bangs.Long, BangCount = 8, BangLength = 0.8f, Sweep = 0.25f, SideLength = 0.6f, BackLength = 0.6f, Volume = 1.1f },
                },
                // Pip.
                new CastSpec
                {
                    Id = "pip", Female = true, Skin = H("FDEEE2"), Hair = H("F2F6F3"), HairTip = H("9ADFCB"), Eyes = H("2FAE9E"), Top = H("83D6BE"),
                    Trim = H("F9ACC4"), Bottom = H("5FB59C"), Legs = H("FDEEE2"), Shoe = H("F9ACC4"), Sole = H("FFFFFF"), Extra = H("EBD5B4"),
                    Outfit = Outfit.Hoodie, Lower = Lower.Shorts, Shoes = Shoes.Sneakers, Gear = Gear.CatHood | Gear.Plush | Gear.Stockings,
                    EyeShape = EyeShape.Gentle,
                    HairStyle = new HairSpec { Bangs = Bangs.Fringe, BangCount = 7, BangLength = 0.6f, SideLength = 0.7f, BackLength = 0.3f },
                },
                // Big Dan.
                new CastSpec
                {
                    Id = "dan", Skin = H("E6B48E"), Hair = H("22222C"), HairTip = H("4A3A52"), Eyes = H("6A4630"), Top = H("C43C30"), Trim = H("2E2E34"),
                    Shirt = H("F1EDE4"), Bottom = H("374A64"), Shoe = H("5C3C24"), Outfit = Outfit.Jacket, Lower = Lower.Pants, Shoes = Shoes.Boots,
                    Gear = Gear.Belt | Gear.Armband, EyeShape = EyeShape.Sharp, Marks = FaceMark.Stubble, Build = 1.12f,
                    HairStyle = new HairSpec { Bangs = Bangs.Fringe, BangCount = 5, BangLength = 0.25f, Spikes = 9, SideLength = 0.25f, BackLength = 0.22f },
                },
                // Olga.
                new CastSpec
                {
                    Id = "olga", Female = true, Skin = H("FDE9DC"), Hair = H("EFCB82"), HairTip = H("F8E7BA"), Eyes = H("5FA2DC"), Top = H("3F5C9C"),
                    Trim = H("E8C66A"), Bottom = H("2F3754"), Shoe = H("2E2A34"), Outfit = Outfit.Coat, Lower = Lower.Coat, Shoes = Shoes.Boots,
                    Gear = Gear.Belt | Gear.Brooch | Gear.Capelet, EyeShape = EyeShape.Sharp,
                    HairStyle = new HairSpec { Bangs = Bangs.Swept, BangCount = 7, BangLength = 0.5f, Sweep = 0.5f, SideLength = 1f, BackLength = 0.9f, Tail = Tail.Braid },
                },
                // Nora: gets carsick.
                new CastSpec
                {
                    Id = "nora", Female = true, Skin = H("FFF0E8"), Hair = H("F4F3FA"), HairTip = H("BFD4F6"), Eyes = H("E57AAC"), Top = H("AED6F2"),
                    Trim = H("5D8FEF"), Bottom = H("AED6F2"), Legs = H("FFFFFF"), Shoe = H("6E82AC"), Outfit = Outfit.Dress, Lower = Lower.LongSkirt,
                    Shoes = Shoes.MaryJanes, Gear = Gear.Bow | Gear.Hairpin | Gear.Stockings | Gear.Choker, EyeShape = EyeShape.Gentle,
                    HairStyle = new HairSpec { Bangs = Bangs.Fringe, BangCount = 9, BangLength = 0.55f, SideLength = 1.6f, BackLength = 2f },
                },
                // Felix: gets carsick too.
                new CastSpec
                {
                    Id = "felix", Skin = H("FDEDE2"), Hair = H("9ECAEA"), HairTip = H("5E8ED0"), Eyes = H("7A8CA6"), Top = H("2F3B5E"), Trim = H("F6F2EA"),
                    Bottom = H("5A627C"), Shoe = H("30303A"), Sole = H("F1F1F1"), Outfit = Outfit.Hoodie, Lower = Lower.Pants, Shoes = Shoes.Sneakers,
                    Gear = Gear.Book, EyeShape = EyeShape.Sleepy,
                    HairStyle = new HairSpec { Bangs = Bangs.Swept, BangCount = 7, BangLength = 0.65f, Sweep = -0.5f, SideLength = 0.45f, BackLength = 0.4f, Ahoge = true },
                },
                // Viv: Max's rival.
                new CastSpec
                {
                    Id = "viv", Female = true, Skin = H("F9DCC8"), Hair = H("FF5FA2"), HairTip = H("FFB3D2"), Eyes = H("F2A541"), Top = H("2E2C34"),
                    Trim = H("FF8FC0"), Shirt = H("FFFFFF"), Bottom = H("2E2C34"), Legs = H("3C3644"), Shoe = H("1F1F24"), Sole = H("FF8FC0"),
                    Outfit = Outfit.Jacket, Lower = Lower.Skirt, Shoes = Shoes.Boots, Gear = Gear.Earrings | Gear.Stockings | Gear.Choker | Gear.Hairpin | Gear.Belt,
                    EyeShape = EyeShape.Sharp, Marks = FaceMark.Eyeshadow,
                    HairStyle = new HairSpec { Bangs = Bangs.Swept, BangCount = 6, BangLength = 0.55f, Sweep = 0.8f, SideLength = 0.5f, BackLength = 0.45f, Spikes = 4, Ahoge = true, Flip = 0.5f },
                },
                // Max: Viv's rival.
                new CastSpec
                {
                    Id = "max", Hair = H("F3D582"), HairTip = H("FBEFC4"), Eyes = H("3E9E6E"), Top = H("2F3B5E"), Trim = H("C0392B"), Shirt = H("FCFBF7"),
                    Bottom = H("CDB88E"), Shoe = H("70402A"), Outfit = Outfit.Vest, Lower = Lower.Pants, Shoes = Shoes.Loafers, Gear = Gear.Bow | Gear.Belt,
                    EyeShape = EyeShape.Sharp,
                    HairStyle = new HairSpec { Bangs = Bangs.Slick, BangCount = 5, BangLength = 0.2f, Sweep = -0.8f, SideLength = 0.25f, BackLength = 0.25f, Volume = 1.06f },
                },
                // The conductor.
                new CastSpec
                {
                    Id = "conductor", Hair = H("3C2C28"), Eyes = H("5A4A3A"), Top = H("24395C"), Trim = H("E8C66A"), Bottom = H("24395C"),
                    Shoe = H("1F1F24"), Extra = H("24395C"), Outfit = Outfit.Uniform, Lower = Lower.Pants, Shoes = Shoes.Loafers,
                    Gear = Gear.ConductorCap | Gear.Tie | Gear.Belt | Gear.Satchel,
                    HairStyle = new HairSpec { Bangs = Bangs.Swept, BangCount = 5, BangLength = 0.3f, Sweep = 0.4f, SideLength = 0.25f, BackLength = 0.2f },
                },

                // ---- Background travellers in the other compartments.
                new CastSpec
                {
                    Id = "extra1", Female = true, Hair = H("3B4A6E"), HairTip = H("7FB2E8"), Eyes = H("5A8CE0"), Top = H("F4F1EA"), Trim = H("3B4A6E"),
                    Bottom = H("3B4A6E"), Legs = H("2E3248"), Shoe = H("3A2E30"), Outfit = Outfit.Dress, Lower = Lower.Skirt, Shoes = Shoes.MaryJanes,
                    Gear = Gear.Bow | Gear.Stockings | Gear.Book,
                    HairStyle = new HairSpec { Bangs = Bangs.Fringe, BangCount = 8, BangLength = 0.55f, SideLength = 1f, BackLength = 1.6f, Tail = Tail.Ponytail },
                },
                new CastSpec
                {
                    Id = "extra2", Hair = H("7A4A32"), Eyes = H("4E7A4A"), Top = H("5A7A4E"), Trim = H("E9DFC8"), Bottom = H("4A4238"), Shoe = H("5C4030"),
                    Outfit = Outfit.Sweater, Lower = Lower.Pants, Shoes = Shoes.Boots, Gear = Gear.Scarf,
                    HairStyle = new HairSpec { Bangs = Bangs.Swept, BangCount = 6, BangLength = 0.45f, Sweep = 0.5f, SideLength = 0.3f, BackLength = 0.3f, Spikes = 4 },
                },
                new CastSpec
                {
                    Id = "extra3", Female = true, Skin = H("F4D2B8"), Hair = H("ECEAF0"), Eyes = H("7A6A9A"), Top = H("B86A7A"), Trim = H("F4E3D0"),
                    Shirt = H("FFF6EC"), Bottom = H("6E5A6A"), Legs = H("F4D2B8"), Shoe = H("5A3E44"), Outfit = Outfit.Cardigan, Lower = Lower.LongSkirt,
                    Shoes = Shoes.MaryJanes, Gear = Gear.Glasses | Gear.Brooch, EyeShape = EyeShape.Gentle, Marks = FaceMark.Wrinkles,
                    HairStyle = new HairSpec { Bangs = Bangs.Parted, BangCount = 6, BangLength = 0.4f, SideLength = 0.4f, BackLength = 0.3f, Tail = Tail.Bun },
                },
                new CastSpec
                {
                    Id = "extra4", Skin = H("C98E6A"), Hair = H("1E1E26"), Eyes = H("C8862E"), Top = H("E0A53A"), Trim = H("2E2E34"), Shirt = H("F1EDE4"),
                    Bottom = H("2E3440"), Shoe = H("EDEDED"), Sole = H("2E2E34"), Outfit = Outfit.Jacket, Lower = Lower.Pants, Shoes = Shoes.Sneakers,
                    Gear = Gear.Headphones, EyeShape = EyeShape.Sharp,
                    HairStyle = new HairSpec { Bangs = Bangs.Fringe, BangCount = 6, BangLength = 0.4f, Spikes = 8, SideLength = 0.25f, BackLength = 0.25f },
                },
                new CastSpec
                {
                    Id = "extra5", Female = true, Hair = H("5A3A6A"), HairTip = H("E88AC0"), Eyes = H("C04A8A"), Top = H("F2E6D0"), Trim = H("C04A8A"),
                    Bottom = H("5A3A6A"), Legs = H("FCE4D4"), Shoe = H("5A3A6A"), Outfit = Outfit.Hoodie, Lower = Lower.Skirt, Shoes = Shoes.Sneakers,
                    Gear = Gear.Hairpin | Gear.Stockings, EyeShape = EyeShape.Round,
                    HairStyle = new HairSpec { Bangs = Bangs.Fringe, BangCount = 7, BangLength = 0.5f, SideLength = 0.8f, BackLength = 0.5f, Tail = Tail.LowTwin },
                },
                new CastSpec
                {
                    Id = "extra6", Hair = H("8E8E98"), Eyes = H("5A6A7A"), Top = H("5A5A66"), Trim = H("8E2E3A"), Shirt = H("F4F1EA"), Bottom = H("44444E"),
                    Shoe = H("2E2A2A"), Outfit = Outfit.Suit, Lower = Lower.Pants, Shoes = Shoes.Loafers, Gear = Gear.Tie | Gear.Glasses,
                    EyeShape = EyeShape.Sleepy, Marks = FaceMark.Wrinkles,
                    HairStyle = new HairSpec { Bangs = Bangs.Slick, BangCount = 4, BangLength = 0.15f, Sweep = 0.6f, SideLength = 0.2f, BackLength = 0.2f, Volume = 1.05f },
                },
            };
            var map = new Dictionary<string, CastSpec>();
            foreach (var spec in list)
            {
                if (spec.Legs == default) spec.Legs = spec.Lower == Lower.Pants || spec.Lower == Lower.Coat ? spec.Bottom : spec.Skin;
                map[spec.Id] = spec;
            }
            return map;
        }
    }
}
