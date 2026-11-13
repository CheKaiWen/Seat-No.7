using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>Small toy passengers: big round heads, mitten hands, short limbs and one clear signature prop.</summary>
    public sealed class ChibiCharacterBuilder
    {
        readonly CharacterModel m = new CharacterModel();
        readonly CastSpec s;
        readonly bool standing, kid, tall;
        ModelNode node;
        float r, headY, bodyH;
        MeshKit K(string name) => m.Kit(node, name);
        static readonly float[] Sides = { -1f, 1f };

        ChibiCharacterBuilder(CastSpec spec, Kind kind, bool stand)
        {
            s = spec; standing = stand; kid = kind == Kind.Kid; tall = kind == Kind.Tall;
        }

        public static CharacterModel Build(CastSpec spec, Kind kind, bool standing = false) =>
            new ChibiCharacterBuilder(spec, kind, standing).Run();

        CharacterModel Run()
        {
            m.Spec = s;
            r = kid ? 0.215f : 0.235f;
            bodyH = kid ? 0.22f : tall ? 0.41f : 0.29f;
            headY = bodyH + r * 0.86f;
            m.HeadY = headY; m.HeadRadius = r; m.HeadTop = headY + r * 1.1f;
            m.HipHeight = standing ? 0.34f : 0f;
            Material("Skin", s.Skin, Surface.Skin);
            Material("Face", Color.white, Surface.Face);
            Material("Hair", s.Hair, Surface.Toon);
            Material("Top", s.Top, Surface.Toon);
            Material("Trim", s.Trim, Surface.Toon);
            Material("Bottom", s.Bottom, Surface.Toon);
            Material("Shoes", s.Shoe, Surface.Toon);
            Material("White", Geo.Hex("FFF7E9"), Surface.Toon);
            Material("Dark", Geo.Hex("34333D"), Surface.Toon);
            Material("Metal", Geo.Hex("E7BA68"), Surface.Toon);
            Material("Extra", s.Extra, Surface.Toon);

            m.Pose = m.Node("Pose", m.Root, Vector3.up * m.HipHeight);
            node = m.Pose;
            K("Top").Ellipsoid(new Vector3(0f, bodyH * 0.47f, 0f), new Vector3(kid ? 0.12f : 0.14f, bodyH * 0.57f, 0.105f), Quaternion.identity, 16, 10);
            K("Bottom").Ellipsoid(new Vector3(0f, 0.025f, 0.035f), new Vector3(0.135f, 0.07f, 0.11f), Quaternion.identity, 14, 8);
            Legs();
            Arms();
            Clothes();
            Props();
            m.Head = m.Node("Head", m.Pose, new Vector3(0f, headY, 0f));
            node = m.Head;
            Head();
            Hair();
            Headgear();
            return m;
        }

        void Material(string name, Color color, Surface surface)
        {
            var mat = m.Mat(name, surface, color);
            mat.Outline = 0f;
            mat.Shade = surface == Surface.Skin || surface == Surface.Face ? new Color(1f, 0.86f, 0.83f) : new Color(0.8f, 0.8f, 0.88f);
        }

        void RoundLink(string mat, Vector3 a, Vector3 b, float radius)
        {
            K(mat).Ellipsoid((a + b) * 0.5f, new Vector3(radius, radius, (b - a).magnitude * 0.5f + radius * 0.65f), Geo.Look(b - a), 12, 10);
        }

        void Legs()
        {
            float thigh = kid ? 0.13f : 0.17f;
            float shin = kid ? 0.18f : tall ? 0.34f : 0.27f;
            foreach (float side in Sides)
            {
                var hip = new Vector3(side * 0.072f, 0.02f, 0.025f);
                var knee = standing ? hip + Vector3.down * 0.15f : hip + new Vector3(0f, -0.025f, thigh);
                var ankle = standing ? hip + Vector3.down * 0.29f : knee + new Vector3(0f, -shin, 0.025f);
                var leg = m.Node(side < 0 ? "LegL" : "LegR", m.Pose, hip);
                if (side < 0) m.LegL = leg; else m.LegR = leg;
                node = leg;
                bool bare = s.Lower == Lower.Shorts || s.Lower == Lower.Skirt || s.Lower == Lower.LongSkirt || s.Lower == Lower.Coat && s.Female;
                string lower = bare ? "Skin" : "Bottom";
                RoundLink(lower, Vector3.zero, knee - hip, 0.05f);
                RoundLink(lower, knee - hip, ankle - hip, 0.043f);
                K(lower).Ball(knee - hip, 0.047f, 12, 8);
                if (s.Has(Gear.Stockings)) RoundLink("White", Vector3.Lerp(knee, ankle, 0.15f) - hip, ankle - hip, 0.045f);
                if (s.Shoes == Shoes.Boots)
                    RoundLink("Shoes", Vector3.Lerp(knee, ankle, 0.5f) - hip, ankle - hip, 0.05f);
                K("Shoes").Ellipsoid(ankle - hip + new Vector3(0f, -0.02f, 0.035f), new Vector3(0.06f, 0.045f, 0.09f), Quaternion.identity, 12, 8);
            }
            node = m.Pose;
        }

        void Arms()
        {
            foreach (float side in Sides)
            {
                var shoulder = new Vector3(side * 0.135f, bodyH * 0.82f, 0f);
                var elbow = standing ? shoulder + new Vector3(side * 0.035f, -0.10f, 0f) : new Vector3(side * 0.18f, bodyH * 0.32f, 0.06f);
                var hand = standing ? elbow + new Vector3(0f, -0.09f, 0.02f) : new Vector3(side * 0.095f, 0.065f, 0.18f);
                var arm = m.Node(side < 0 ? "ArmL" : "ArmR", m.Pose, shoulder);
                if (side < 0) m.ArmL = arm; else m.ArmR = arm;
                node = arm;
                RoundLink("Top", Vector3.zero, elbow - shoulder, 0.05f);
                RoundLink(s.ShortSleeves ? "Skin" : "Top", elbow - shoulder, hand - shoulder, 0.04f);
                K("Top").Ball(elbow - shoulder, 0.043f, 12, 8);
                K("Skin").Ellipsoid(hand - shoulder, new Vector3(0.042f, 0.028f, 0.041f), Quaternion.identity, 10, 7);
            }
            node = m.Pose;
        }

        void Clothes()
        {
            bool skirt = s.Lower == Lower.Skirt || s.Lower == Lower.LongSkirt || s.Lower == Lower.Coat;
            if (skirt)
            {
                string mat = s.Outfit == Outfit.Cardigan ? "Bottom" : "Top";
                bool longSkirt = s.Lower == Lower.LongSkirt;
                K(mat).Ellipsoid(new Vector3(0f, longSkirt ? -0.045f : 0.025f, standing ? 0f : 0.11f),
                    new Vector3(0.17f, longSkirt ? 0.215f : 0.10f, standing ? 0.12f : 0.18f), Quaternion.identity, 18, 12);
            }
            if (s.Outfit == Outfit.Suit || s.Outfit == Outfit.Vest || s.Outfit == Outfit.Jacket || s.Outfit == Outfit.Cardigan)
            {
                K("White").Ellipsoid(new Vector3(0f, bodyH * 0.61f, 0.095f), new Vector3(0.067f, bodyH * 0.35f, 0.018f), Quaternion.identity, 12, 8);
                if (s.Has(Gear.Tie)) K("Trim").Limb(new Vector3(0f, bodyH * 0.85f, 0.12f), new Vector3(0f, bodyH * 0.43f, 0.12f), 0.014f, 0.01f, 6);
            }
            if (s.Outfit == Outfit.Coat || s.Outfit == Outfit.Raincoat || s.Outfit == Outfit.Uniform)
                for (int i = 0; i < 3; i++) K("Trim").Ball(new Vector3(0f, bodyH * (0.30f + i * 0.22f), 0.112f), 0.012f, 8, 6);
            if (s.Has(Gear.Bow))
                foreach (float side in Sides) K("Trim").Ellipsoid(new Vector3(side * 0.035f, bodyH * 0.87f, 0.105f), new Vector3(0.037f, 0.024f, 0.018f), Quaternion.identity, 10, 6);
            if (s.Has(Gear.Scarf))
            {
                K("Trim").Torus(new Vector3(0f, bodyH * 0.97f, 0f), Vector3.up, 0.075f, 0.032f, 16, 8);
                K("Trim").Limb(new Vector3(-0.045f, bodyH, 0.08f), new Vector3(-0.065f, bodyH * 0.43f, 0.12f), 0.028f, 0.023f, 8);
            }
            if (s.Has(Gear.Capelet))
                K("Trim").Torus(new Vector3(0f, bodyH * 0.82f, -0.015f), Vector3.up, 0.105f, 0.028f, 16, 8, 0.5f);
        }

        void Head()
        {
            const int lon = 28, lat = 20;
            var kit = K("Face");
            for (int i = 0; i <= lat; i++)
                for (int j = 0; j <= lon; j++)
                {
                    float yaw = -180f + 360f * j / lon, pitch = 90f - 180f * i / lat;
                    var n = Geo.Dir(yaw, pitch);
                    var p = new Vector3(n.x, n.y * 0.94f, n.z * 0.94f) * r;
                    kit.AddVertex(p, n, FacePainter.UV(yaw, pitch));
                }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = i * (lon + 1) + j, b = a + 1, c = a + lon + 1, d = c + 1;
                    kit.AddTriangle(a, c, b); kit.AddTriangle(b, c, d);
                }
            foreach (float side in Sides) K("Skin").Ball(new Vector3(side * r * 0.98f, -0.025f, 0f), r * 0.15f, 10, 8);
        }

        void Hair()
        {
            var hair = K("Hair");
            hair.Ellipsoid(new Vector3(0f, 0.015f, -0.01f), new Vector3(r * 1.04f, r, r), Quaternion.identity, 24, 16,
                d => d.y > (d.z > 0.15f ? 0.40f : -0.15f));
            int count = s.HairStyle.Bangs == Bangs.Slick ? 3 : 4;
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                float x = Mathf.Lerp(-r * 0.75f, r * 0.75f, t);
                float endY = s.HairStyle.Bangs == Bangs.Slick ? r * 0.50f : r * (0.15f + (i % 2) * 0.12f);
                var a = new Vector3(x * 0.72f - s.HairStyle.Sweep * 0.03f, r * 0.86f, r * 0.36f);
                var z = new Vector3(x + s.HairStyle.Sweep * 0.025f, endY, Mathf.Sqrt(Mathf.Max(0.001f, r * r - x * x)) * 0.97f);
                hair.Strand(a, a + new Vector3(0f, 0.015f, 0.05f), z + Vector3.up * 0.06f, z, r * 0.34f, 0.026f, Vector3.forward, 5, 6, 0.07f);
            }
            foreach (float side in Sides)
            {
                float length = Mathf.Min(s.HairStyle.SideLength, 1.3f);
                hair.Strand(new Vector3(side * r * 0.8f, r * 0.45f, 0f), new Vector3(side * r * 1.05f, r * 0.12f, 0.02f),
                    new Vector3(side * r, -r * 0.5f, 0.04f), new Vector3(side * r * 0.85f, -r * (0.4f + length * 0.55f), 0.05f), 0.04f, 0.025f, new Vector3(side, 0f, 0.3f), 5, 6);
            }
            if (s.HairStyle.BackLength > 0.7f)
                hair.Ellipsoid(new Vector3(0f, -r * (0.55f + s.HairStyle.BackLength * 0.2f), -r * 0.55f), new Vector3(r * 0.91f, r * (0.7f + s.HairStyle.BackLength * 0.25f), r * 0.43f), Quaternion.identity, 16, 10);
            if (s.HairStyle.Tail == Tail.Twin || s.HairStyle.Tail == Tail.LowTwin)
                foreach (float side in Sides)
                {
                    hair.Ellipsoid(new Vector3(side * r * 1.05f, -r * 0.34f, -r * 0.30f), new Vector3(0.07f, 0.16f, 0.065f), Geo.Euler(0f, 0f, side * 18f), 12, 9);
                    K("Trim").Ball(new Vector3(side * r, r * 0.10f, -r * 0.2f), 0.035f, 10, 7);
                }
            else if (s.HairStyle.Tail != Tail.None)
                hair.Ellipsoid(new Vector3(s.HairStyle.Tail == Tail.SidePony ? r * 0.8f : 0f, -r * 0.45f, -r * 0.85f), new Vector3(0.07f, 0.18f, 0.075f), Geo.Euler(-12f, 0f, -15f), 12, 9);
        }

        void Headgear()
        {
            if (s.Has(Gear.Glasses))
            {
                foreach (float side in Sides) K("Dark").Torus(new Vector3(side * r * 0.38f, -r * 0.05f, r * 0.86f), Vector3.forward, r * 0.25f, 0.008f, 14, 6);
                K("Dark").Limb(new Vector3(-0.035f, 0f, r * 0.94f), new Vector3(0.035f, 0f, r * 0.94f), 0.007f, 0.007f, 6);
            }
            if (s.Has(Gear.FlatCap) || s.Has(Gear.BucketHat) || s.Has(Gear.ConductorCap) || s.Has(Gear.PropellerCap) || s.Has(Gear.Beanie))
            {
                string mat = s.Has(Gear.ConductorCap) ? "Top" : s.Has(Gear.PropellerCap) ? "Bottom" : "Extra";
                float y = r * 0.78f;
                K(mat).Ellipsoid(new Vector3(0f, y, -0.012f), new Vector3(r * 1.08f, r * 0.35f, r), Quaternion.identity, 18, 10);
                if (!s.Has(Gear.Beanie)) K(mat).Ellipsoid(new Vector3(0f, y - 0.02f, 0.045f), new Vector3(r * 1.15f, 0.022f, r * 1.12f), Quaternion.identity, 18, 8);
                else K("White").Ball(new Vector3(0f, r * 1.18f, -0.01f), 0.04f, 10, 8);
                if (s.Has(Gear.ConductorCap)) K("Metal").Ball(new Vector3(0f, y, r * 0.95f), 0.025f, 10, 8);
                if (s.Has(Gear.PropellerCap))
                {
                    m.Propeller = m.Node("Propeller", m.Head, new Vector3(0f, r * 1.25f, 0f));
                    var old = node; node = m.Propeller;
                    K("Metal").Ellipsoid(Vector3.zero, new Vector3(0.14f, 0.012f, 0.028f), Quaternion.identity, 12, 6);
                    node = old;
                }
                m.HeadTop = headY + r * 1.34f;
            }
            if (s.Has(Gear.Headphones))
            {
                foreach (float side in Sides) K("Dark").Ellipsoid(new Vector3(side * r * 1.02f, 0f, 0f), new Vector3(0.045f, 0.07f, 0.055f), Quaternion.identity, 12, 8);
                K("Dark").Strand(new Vector3(-r, 0f, -0.02f), new Vector3(-r, r * 1.5f, -0.02f), new Vector3(r, r * 1.5f, -0.02f), new Vector3(r, 0f, -0.02f), 0.018f, 0.018f, Vector3.forward, 12, 6, 1f, 1f);
            }
            if (s.Has(Gear.CatHood))
            {
                K("Top").Ellipsoid(new Vector3(0f, 0f, -0.02f), new Vector3(r * 1.13f, r * 1.06f, r * 1.02f), Quaternion.identity, 24, 16, d => d.z < 0.35f);
                foreach (float side in Sides)
                    K("Top").Strand(new Vector3(side * r * 0.7f, r * 0.7f, -0.015f), new Vector3(side * r * 0.9f, r, 0f), new Vector3(side * r * 0.9f, r * 1.15f, 0f), new Vector3(side * r * 0.83f, r * 1.4f, 0f), 0.085f, 0.035f, Vector3.forward, 4, 6);
                m.HeadTop = headY + r * 1.4f;
            }
        }

        void Props()
        {
            var lap = new Vector3(0f, 0.085f, 0.22f);
            if (s.Has(Gear.Camera))
            {
                K("Extra").Box(lap + Vector3.up * 0.045f, new Vector3(0.16f, 0.10f, 0.07f));
                K("Dark").Puck(lap + new Vector3(0f, 0.045f, 0.05f), Vector3.forward, 0.045f, 0.025f, 12);
            }
            else if (s.Has(Gear.Plush))
            {
                K("Extra").Ellipsoid(lap, new Vector3(0.065f, 0.09f, 0.05f), Quaternion.identity, 12, 8);
                K("Extra").Ball(lap + Vector3.up * 0.10f, 0.06f, 12, 9);
                foreach (float side in Sides)
                {
                    K("Extra").Ball(lap + new Vector3(side * 0.045f, 0.145f, 0f), 0.024f, 8, 6);
                    K("Dark").Ball(lap + new Vector3(side * 0.022f, 0.11f, 0.053f), 0.007f, 6, 4);
                }
            }
            else if (s.Has(Gear.Briefcase) || s.Has(Gear.Bag))
            {
                K("Extra").Box(lap, new Vector3(s.Has(Gear.Briefcase) ? 0.23f : 0.15f, 0.10f, 0.07f));
                K("Metal").Ball(lap + new Vector3(0f, 0f, 0.038f), 0.012f, 8, 6);
                K("Extra").Torus(lap + Vector3.up * 0.065f, Vector3.forward, 0.04f, 0.009f, 12, 6);
            }
            else if (s.Has(Gear.Book)) K("White").Box(lap, new Vector3(0.18f, 0.035f, 0.12f));
            if (s.Has(Gear.Cane))
            {
                K("Extra").Limb(new Vector3(0.19f, -0.40f, 0.25f), new Vector3(0.19f, 0.14f, 0.25f), 0.014f, 0.014f, 8);
                K("Extra").Limb(new Vector3(0.13f, 0.14f, 0.25f), new Vector3(0.21f, 0.14f, 0.25f), 0.018f, 0.018f, 8);
            }
        }
    }
}
