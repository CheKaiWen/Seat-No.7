using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>A built character: the model plus the joints the game animates.</summary>
    public sealed class CharacterModel : Model
    {
        public CastSpec Spec;
        public ModelNode Pose, Head, ArmL, ArmR, LegL, LegR, Propeller;
        /// <summary>Height of the centre of the head above the seat (or above the hips when standing).</summary>
        public float HeadY;
        public float HeadRadius;
        /// <summary>Top of the hair or hat, in the same space as HeadY.</summary>
        public float HeadTop;
        /// <summary>For standing characters: how high the pose sits above the floor.</summary>
        public float HipHeight;
    }

    /// <summary>
    /// Builds an anime-style traveller: about six heads tall, with a shaped torso, jointed limbs,
    /// fingers, layered clothes, shoes, a head with a painted face, and hair made of layered locks.
    /// Characters face +z and sit with y = 0 at the seat surface. Plain maths only, so it runs in
    /// Unity and in the preview tool alike.
    /// </summary>
    public sealed partial class CharacterBuilder
    {
        public const float SeatHeight = 0.46f;

        /// <summary>Body measurements for one build.</summary>
        sealed class Body
        {
            public bool Female, Kid, Tall;
            public float R, NeckR, HeadY;
            public float Hip, Waist, Bust, Shoulder, NeckBase, ShoulderX;
            public float[][] Rings;
            public int WaistRing;
            public float UpperArm, Forearm, ArmR0, ArmR1, ArmR2, Hand;
            public float Thigh, Shin, LegR0, LegR1, LegR2, Foot, HipX, Ankle;
        }

        static readonly float[][] FemaleRings =
        {
            new[] { 0.000f, 0.105f, 0.085f, -0.020f }, new[] { 0.040f, 0.140f, 0.108f, -0.018f }, new[] { 0.090f, 0.146f, 0.112f, -0.016f },
            new[] { 0.150f, 0.125f, 0.095f, -0.014f }, new[] { 0.205f, 0.104f, 0.080f, -0.012f }, new[] { 0.260f, 0.110f, 0.084f, -0.008f },
            new[] { 0.315f, 0.124f, 0.096f, 0.000f }, new[] { 0.365f, 0.130f, 0.102f, 0.006f }, new[] { 0.410f, 0.134f, 0.092f, 0.000f },
            new[] { 0.445f, 0.140f, 0.078f, -0.010f }, new[] { 0.470f, 0.110f, 0.064f, -0.016f }, new[] { 0.490f, 0.060f, 0.050f, -0.018f },
        };

        static readonly float[][] MaleRings =
        {
            new[] { 0.000f, 0.105f, 0.085f, -0.020f }, new[] { 0.040f, 0.136f, 0.104f, -0.018f }, new[] { 0.095f, 0.140f, 0.108f, -0.016f },
            new[] { 0.160f, 0.130f, 0.100f, -0.014f }, new[] { 0.225f, 0.126f, 0.096f, -0.012f }, new[] { 0.290f, 0.140f, 0.102f, -0.008f },
            new[] { 0.350f, 0.156f, 0.106f, -0.004f }, new[] { 0.410f, 0.166f, 0.104f, -0.006f }, new[] { 0.455f, 0.172f, 0.090f, -0.012f },
            new[] { 0.488f, 0.170f, 0.076f, -0.016f }, new[] { 0.512f, 0.120f, 0.064f, -0.018f }, new[] { 0.532f, 0.066f, 0.054f, -0.018f },
        };

        static readonly float[][] KidRings =
        {
            new[] { 0.000f, 0.085f, 0.075f, -0.015f }, new[] { 0.030f, 0.105f, 0.090f, -0.014f }, new[] { 0.070f, 0.108f, 0.092f, -0.012f },
            new[] { 0.120f, 0.098f, 0.086f, -0.010f }, new[] { 0.165f, 0.094f, 0.082f, -0.008f }, new[] { 0.210f, 0.098f, 0.084f, -0.006f },
            new[] { 0.250f, 0.102f, 0.082f, -0.006f }, new[] { 0.285f, 0.106f, 0.072f, -0.010f }, new[] { 0.305f, 0.085f, 0.060f, -0.012f },
            new[] { 0.322f, 0.050f, 0.044f, -0.014f },
        };

        static Body Measure(CastSpec spec, Kind kind)
        {
            var b = new Body { Female = spec.Female, Kid = kind == Kind.Kid, Tall = kind == Kind.Tall };
            float[][] source = b.Kid ? KidRings : b.Female ? FemaleRings : MaleRings;
            float tall = b.Tall ? 1.36f : 1f;
            float limb = b.Tall ? 1.25f : 1f;
            float wide = spec.Build * (b.Tall ? 1.06f : 1f);
            b.Rings = new float[source.Length][];
            for (int i = 0; i < source.Length; i++)
                b.Rings[i] = new[] { source[i][0] * tall, source[i][1] * wide, source[i][2] * wide, source[i][3] };

            if (b.Kid)
            {
                b.R = 0.128f; b.NeckR = 0.028f; b.WaistRing = 4;
                b.Hip = 0.06f; b.Waist = 0.165f; b.Bust = 0.23f; b.Shoulder = 0.272f; b.ShoulderX = 0.112f;
                b.UpperArm = 0.165f; b.Forearm = 0.15f; b.ArmR0 = 0.03f; b.ArmR1 = 0.026f; b.ArmR2 = 0.021f; b.Hand = 0.72f;
                b.Thigh = 0.25f; b.Shin = 0.26f; b.LegR0 = 0.054f; b.LegR1 = 0.042f; b.LegR2 = 0.029f; b.Foot = 0.155f; b.HipX = 0.058f;
            }
            else if (b.Female)
            {
                b.R = 0.146f; b.NeckR = 0.033f; b.WaistRing = 4;
                b.Hip = 0.08f; b.Waist = 0.205f; b.Bust = 0.365f; b.Shoulder = 0.43f; b.ShoulderX = 0.148f;
                b.UpperArm = 0.245f; b.Forearm = 0.215f; b.ArmR0 = 0.034f; b.ArmR1 = 0.029f; b.ArmR2 = 0.023f; b.Hand = 0.9f;
                b.Thigh = 0.40f; b.Shin = 0.42f; b.LegR0 = 0.07f; b.LegR1 = 0.05f; b.LegR2 = 0.032f; b.Foot = 0.2f; b.HipX = 0.075f;
            }
            else
            {
                b.R = 0.146f; b.NeckR = 0.04f; b.WaistRing = 4;
                b.Hip = 0.08f; b.Waist = 0.225f; b.Bust = 0.41f; b.Shoulder = 0.455f; b.ShoulderX = 0.172f;
                b.UpperArm = 0.27f; b.Forearm = 0.24f; b.ArmR0 = 0.041f; b.ArmR1 = 0.035f; b.ArmR2 = 0.028f; b.Hand = 1f;
                b.Thigh = 0.43f; b.Shin = 0.45f; b.LegR0 = 0.074f; b.LegR1 = 0.055f; b.LegR2 = 0.037f; b.Foot = 0.23f; b.HipX = 0.08f;
            }

            b.Waist *= tall; b.Bust *= tall; b.Shoulder *= tall;
            b.ShoulderX *= wide;
            b.UpperArm *= limb; b.Forearm *= limb; b.Thigh *= limb; b.Shin *= limb;
            b.ArmR0 *= spec.Build; b.ArmR1 *= spec.Build; b.LegR0 *= spec.Build; b.LegR1 *= spec.Build;
            b.NeckBase = b.Rings[b.Rings.Length - 1][0];
            b.HeadY = b.NeckBase + (b.Kid ? 0.03f : 0.035f) + 0.95f * b.R;
            b.Ankle = b.Foot * 0.36f;
            return b;
        }

        readonly CharacterModel m = new CharacterModel();
        readonly CastSpec s;
        readonly Body b;
        readonly bool standing;
        ModelNode node;
        Vector3 kneeL, kneeR, ankleL, ankleR;
        float lapTop;

        CharacterBuilder(CastSpec spec, Kind kind, bool standing)
        {
            s = spec;
            b = Measure(spec, kind);
            this.standing = standing;
            m.Spec = spec;
        }

        /// <summary>
        /// Which cast to use. False (the default) builds the six-heads-tall anime travellers in
        /// code; true loads the baked chibi prefabs instead. Both sets stay in the project.
        /// </summary>
        public static bool Chibi;

        /// <summary>True: the game uses the simple primitive characters in SimpleCharacter. False: the modelled ones (anime, or chibi if Chibi is on).</summary>
        public static bool Simple = true;

        public static CharacterModel Build(CastSpec spec, Kind kind, bool standing = false) =>
            Chibi ? ChibiCharacterBuilder.Build(spec, kind, standing) : new CharacterBuilder(spec, kind, standing).Run();

        MeshKit K(string material) => m.Kit(node, material);

        CharacterModel Run()
        {
            Materials();
            float legLength = b.Thigh + b.Shin + b.Ankle;
            m.HipHeight = standing ? legLength - b.Hip : 0f;
            m.Pose = m.Node("Pose", m.Root, standing ? new Vector3(0f, m.HipHeight, 0f) : Vector3.zero);
            m.HeadY = b.HeadY;
            m.HeadRadius = b.R;
            m.HeadTop = b.HeadY + b.R * (s.HairStyle.Volume + 0.06f);

            node = m.Pose;
            Legs();
            Torso();
            Clothes();
            LowerGarment();
            Neck();
            Arms();

            m.Head = m.Node("Head", m.Pose, new Vector3(0f, b.HeadY, -0.012f));
            node = m.Head;
            HeadMesh();
            Hair();
            HeadGear();

            node = m.Pose;
            Props();
            Couture();
            return m;
        }

        // ---------------------------------------------------------------- Materials

        void Materials()
        {
            var warm = new Color(1f, 0.8f, 0.79f);
            var cool = new Color(0.74f, 0.71f, 0.86f);
            MatSpec Toon(string name, Color color, Surface surface = Surface.Toon, float outline = 0.0032f)
            {
                var spec = m.Mat(name, surface, color);
                spec.Shade = surface == Surface.Skin || surface == Surface.Face ? warm : cool;
                spec.Outline = outline;
                return spec;
            }

            Toon("Skin", s.Skin, Surface.Skin, 0.0026f);
            Toon("Face", Color.white, Surface.Face, 0.0024f);
            var hair = Toon("Hair", s.Hair, Surface.Hair, 0.0032f);
            hair.Shade = Geo.Mix(new Color(0.66f, 0.62f, 0.86f), Color.white, 0.12f);
            hair.Gloss = 0.6f;
            hair.RingY = b.R * 0.5f;
            hair.RingWidth = b.R * 0.17f;
            hair.Tip = s.HairTip;
            var under = Toon("HairDark", Geo.Tone(s.Hair, 0.78f), Surface.Toon, 0.003f);
            under.Shade = hair.Shade;

            Toon("Top", s.Top);
            Toon("TopDark", Geo.Tone(s.Top, 0.76f));
            Toon("Trim", s.Trim);
            Toon("Shirt", s.Shirt);
            Toon("Bottom", s.Bottom);
            Toon("BottomDark", Geo.Tone(s.Bottom, 0.76f));
            bool bare = Near(s.Legs, s.Skin);
            Toon("Legs", s.Legs, bare ? Surface.Skin : Surface.Toon, bare ? 0.0026f : 0.003f);
            Toon("Shoes", s.Shoe);
            Toon("Sole", s.Sole);
            Toon("Extra", s.Extra);
            Toon("Dark", Geo.Hex("2D2A33"));
            Toon("White", Geo.Hex("F8F6F1"));
            var metal = Toon("Metal", s.Metal, Surface.Toon, 0.0024f);
            metal.Gloss = 0.9f;
            metal.Shade = new Color(0.82f, 0.66f, 0.5f);
            var glow = m.Mat("Glow", Surface.Glow, s.Glow);
            glow.Emission = s.Glow;
            glow.Outline = 0f;
        }

        static bool Near(Color a, Color c) => Mathf.Abs(a.r - c.r) + Mathf.Abs(a.g - c.g) + Mathf.Abs(a.b - c.b) < 0.02f;

        // ---------------------------------------------------------------- Torso

        /// <summary>Half width, half depth and forward offset of the torso at a height.</summary>
        Vector3 TorsoAt(float y)
        {
            var rings = b.Rings;
            if (y <= rings[0][0]) return new Vector3(rings[0][1], rings[0][2], rings[0][3]);
            for (int i = 1; i < rings.Length; i++)
                if (y <= rings[i][0])
                {
                    float t = Mathf.InverseLerp(rings[i - 1][0], rings[i][0], y);
                    t = t * t * (3f - 2f * t);
                    return new Vector3(Mathf.Lerp(rings[i - 1][1], rings[i][1], t), Mathf.Lerp(rings[i - 1][2], rings[i][2], t), Mathf.Lerp(rings[i - 1][3], rings[i][3], t));
                }
            var last = rings[rings.Length - 1];
            return new Vector3(last[1], last[2], last[3]);
        }

        /// <summary>A point on the torso: angle 0 is the front, 90 the character's right side.</summary>
        Vector3 OnTorso(float y, float angle, float lift = 0f)
        {
            var t = TorsoAt(y);
            float a = angle * Mathf.Deg2Rad;
            return new Vector3((t.x + lift) * Mathf.Sin(a), y, t.z + (t.y + lift) * Mathf.Cos(a));
        }

        Vector3 TorsoNormal(float y, float angle)
        {
            var t = TorsoAt(y);
            float a = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) / t.x, 0f, Mathf.Cos(a) / t.y).normalized;
        }

        bool ShirtUnder => s.Outfit == Outfit.Suit || s.Outfit == Outfit.Cardigan || s.Outfit == Outfit.Vest || s.Outfit == Outfit.Jacket;

        bool OnePiece => s.Outfit == Outfit.Dress || s.Outfit == Outfit.Raincoat || s.Outfit == Outfit.Coat;

        void Torso()
        {
            float puff = s.Outfit == Outfit.Sweater || s.Outfit == Outfit.Hoodie ? 0.008f : 0f;
            var centres = new List<Vector3>();
            var radii = new List<Vector2>();
            for (int i = 0; i <= b.WaistRing; i++)
            {
                centres.Add(new Vector3(0f, b.Rings[i][0], b.Rings[i][3]));
                radii.Add(new Vector2(b.Rings[i][1], b.Rings[i][2]));
            }
            K(OnePiece ? "Top" : "Bottom").Sweep(centres, radii, 24, Vector3.back, true, false);

            centres.Clear();
            radii.Clear();
            for (int i = b.WaistRing; i < b.Rings.Length; i++)
            {
                float grow = i < b.Rings.Length - 2 ? puff : 0f;
                centres.Add(new Vector3(0f, b.Rings[i][0], b.Rings[i][3]));
                radii.Add(new Vector2(b.Rings[i][1] + grow, b.Rings[i][2] + grow));
            }
            K(ShirtUnder ? "Shirt" : "Top").Sweep(centres, radii, 24, Vector3.back, false, true);
        }

        /// <summary>A band hugging the torso, such as a belt, hem or waistband.</summary>
        void Band(string material, float y, float height, float lift, float bulge = 0.004f)
        {
            var centres = new List<Vector3>();
            var radii = new List<Vector2>();
            float[] ts = { -0.5f, -0.3f, 0.3f, 0.5f };
            float[] grow = { 0f, bulge, bulge, 0f };
            for (int i = 0; i < ts.Length; i++)
            {
                float yy = y + ts[i] * height;
                var t = TorsoAt(yy);
                centres.Add(new Vector3(0f, yy, t.z));
                radii.Add(new Vector2(t.x + lift + grow[i], t.y + lift + grow[i]));
            }
            K(material).Sweep(centres, radii, 24, Vector3.back, false, false);
        }

        /// <summary>
        /// A garment panel wrapped round the torso between two heights, open at the front by "gap"
        /// degrees each side of centre (which can change from bottom to top for a V neck).
        /// </summary>
        void Shell(string material, float y0, float y1, float gap0, float gap1, float lift, int rows = 10, float flare = 0f)
        {
            K(material).Sheet(26, rows, (u, v) =>
            {
                float y = Mathf.Lerp(y0, y1, v);
                float gap = Mathf.Lerp(gap0, gap1, v * v);
                float angle = Mathf.Lerp(gap, 360f - gap, u);
                return OnTorso(y, angle, lift + flare * (1f - v));
            }, false, true);
        }

        /// <summary>A flat tapered piece lying on the torso, for lapels, collars and ties.</summary>
        void Leaf(string material, float y0, float a0, float y1, float a1, float width, float lift = 0.012f, float tip = 0.25f, float root = 0.6f)
        {
            var p0 = OnTorso(y0, a0, lift);
            var p3 = OnTorso(y1, a1, lift);
            var mid = (y0 + y1) * 0.5f;
            var p1 = OnTorso(Mathf.Lerp(y0, y1, 0.33f), Mathf.Lerp(a0, a1, 0.33f), lift + 0.004f);
            var p2 = OnTorso(Mathf.Lerp(y0, y1, 0.66f), Mathf.Lerp(a0, a1, 0.66f), lift + 0.004f);
            K(material).Strand(p0, p1, p2, p3, width, 0.006f, TorsoNormal(mid, (a0 + a1) * 0.5f), 8, 8, tip, root, 1.2f);
        }

        void Button(string material, float y, float angle, float size = 0.011f, float lift = 0.012f)
        {
            var p = OnTorso(y, angle, lift);
            K(material).Puck(p, TorsoNormal(y, angle), size, size * 0.7f, 10);
        }

        void Neck()
        {
            var bottom = new Vector3(0f, b.NeckBase - 0.03f, -0.018f);
            var top = new Vector3(0f, b.HeadY - b.R * 0.72f, -0.014f);
            K("Skin").Limb(bottom, top, b.NeckR * 1.06f, b.NeckR, 12);
        }
    }
}
