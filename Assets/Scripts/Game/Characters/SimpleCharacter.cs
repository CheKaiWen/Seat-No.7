using UnityEngine;

namespace SeatSeven
{
    /// <summary>
    /// The toy-like traveller made of Unity primitives: a bean body, a round head with dot eyes,
    /// stubby limbs and a few accessories taken from the cast sheet so everyone is easy to tell apart.
    /// Expressions are done by reshaping the eyes and mouth.
    /// </summary>
    public static class SimpleCharacter
    {
        const float KidScale = 0.72f;
        const float TallStretch = 1.42f;
        const float HeadSize = 0.42f;
        const float LegLength = 0.42f;

        public static CharacterRig Build(Transform parent, CastSpec spec, Kind kind, bool standing)
        {
            var root = new GameObject(spec.Id + " · Passenger").transform;
            root.SetParent(parent, false);

            float h = kind == Kind.Tall ? TallStretch : 1f;
            float scale = kind == Kind.Kid ? KidScale : 1f;
            float hip = standing ? LegLength : 0f;

            var top = Mats.Own(spec.Top);
            var bottom = Mats.Own(spec.Bottom);
            var skin = Mats.Own(spec.Skin);
            var hair = Mats.Lit(spec.Hair);
            var dark = Mats.Lit(Palette.Ink);
            var shoe = Mats.Lit(spec.Shoe);

            var pose = Make.Node("Pose", root, new Vector3(0f, hip, 0f));
            pose.localScale = Vector3.one * scale;

            // Body: one bean, with a skirt flaring over the lap if there is one.
            Make.Pill(pose, new Vector3(0f, 0.36f * h, 0f), new Vector3(0.46f, 0.36f * h, 0.38f), top);
            Make.Ball(pose, new Vector3(0f, 0.08f, 0f), new Vector3(0.47f, 0.2f, 0.39f), bottom);

            var legs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var leg = legs[i] = Make.Node(i == 0 ? "Leg L" : "Leg R", pose, new Vector3(side * 0.11f, 0.05f, 0f));
                var legColour = spec.Lower == Lower.Shorts || spec.Lower == Lower.Skirt ? (spec.Legs.a > 0f ? Mats.Lit(spec.Legs) : skin) : bottom;
                if (standing)
                {
                    Make.Pill(leg, new Vector3(0f, -0.22f, 0f), new Vector3(0.16f, 0.22f, 0.16f), legColour);
                    Make.Box(leg, new Vector3(0f, -0.43f, 0.04f), new Vector3(0.14f, 0.08f, 0.22f), shoe);
                }
                else
                {
                    Make.Pill(leg, new Vector3(0f, 0f, 0.2f), new Vector3(0.17f, 0.17f, 0.17f), bottom).Turn(new Vector3(90f, 0f, 0f));
                    Make.Pill(leg, new Vector3(0f, -0.24f, 0.36f), new Vector3(0.15f, 0.17f, 0.15f), legColour);
                    Make.Box(leg, new Vector3(0f, -0.43f, 0.42f), new Vector3(0.14f, 0.08f, 0.22f), shoe);
                }
            }
            if (spec.Lower == Lower.Skirt || spec.Lower == Lower.LongSkirt)
            {
                float length = spec.Lower == Lower.LongSkirt ? 0.42f : 0.26f;
                Make.Ball(pose, new Vector3(0f, 0.06f, standing ? 0f : 0.16f), new Vector3(0.5f, 0.16f, standing ? 0.42f : length + 0.2f), bottom);
            }

            var armLeft = Arm(pose, -1f, h, top, skin, standing);
            var armRight = Arm(pose, 1f, h, top, skin, standing);

            float headY = 0.72f * h + 0.2f;
            var head = Make.Node("Head", pose, new Vector3(0f, headY, 0.01f));
            Make.Ball(head, Vector3.zero, HeadSize, skin);

            float eyeSize = kind == Kind.Timid ? 0.085f : 0.065f;
            var eyes = new[]
            {
                Make.Ball(head, new Vector3(-0.085f, 0.03f, 0.186f), eyeSize, dark, false).transform,
                Make.Ball(head, new Vector3(0.085f, 0.03f, 0.186f), eyeSize, dark, false).transform,
            };
            var blush = Mats.Lit(Make.Hex("F29C9C"));
            Make.Ball(head, new Vector3(-0.14f, -0.045f, 0.15f), 0.07f, blush, false);
            Make.Ball(head, new Vector3(0.14f, -0.045f, 0.15f), 0.07f, blush, false);
            var mouth = Make.Box(head, new Vector3(0f, -0.085f, 0.192f), new Vector3(0.07f, 0.016f, 0.02f), dark, false).transform;

            float crown = Hair(head, spec, hair);
            Transform propeller = null;
            crown = Gear(head, pose, spec, h, kind, standing, crown, dark, hair, ref propeller);

            return new CharacterRig
            {
                Spec = spec, Root = root, Pose = pose, Head = head, ArmLeft = armLeft, ArmRight = armRight,
                LegLeft = legs[0], LegRight = legs[1], Propeller = propeller,
                Face = Mats.Own(Color.white), Skin = skin, Top = top, Bottom = bottom,
                Scale = scale, HeadY = headY, HeadRadius = HeadSize / 2f, HeadTop = headY + crown, HipHeight = hip,
                Eyes = eyes, Mouth = mouth, EyeSize = eyeSize,
            };
        }

        static Transform Arm(Transform pose, float side, float h, Material top, Material skin, bool standing)
        {
            var pivot = Make.Node(side < 0f ? "Arm L" : "Arm R", pose, new Vector3(side * 0.25f, 0.56f * h, 0.03f));
            float tilt = standing ? -4f : -18f;
            float reach = standing ? 0.02f : 0.1f;
            Make.Pill(pivot, new Vector3(0f, -0.16f, reach / 2f), new Vector3(0.13f, 0.17f, 0.13f), top).Turn(new Vector3(tilt, 0f, 0f));
            Make.Ball(pivot, new Vector3(0f, -0.33f, reach), 0.12f, skin, false);
            return pivot;
        }

        /// <summary>A cap of hair with a fringe, plus whatever tail the cast sheet asks for. Returns how far above the head centre it reaches.</summary>
        static float Hair(Transform head, CastSpec spec, Material hair)
        {
            var style = spec.HairStyle;
            Make.Ball(head, new Vector3(0f, 0.07f, -0.05f), new Vector3(0.45f, 0.4f, 0.42f), hair);
            Make.Ball(head, new Vector3(style.Sweep * 0.04f, 0.13f, 0.12f), new Vector3(0.36f, 0.12f, 0.2f), hair);
            float crown = 0.27f;

            if (style.SideLength >= 0.5f)
                foreach (float side in new[] { -1f, 1f })
                    Make.Pill(head, new Vector3(side * 0.19f, -0.04f - style.SideLength * 0.04f, 0.04f),
                        new Vector3(0.09f, 0.1f + style.SideLength * 0.06f, 0.1f), hair);
            if (style.BackLength >= 0.8f)
                Make.Pill(head, new Vector3(0f, -0.12f - style.BackLength * 0.04f, -0.12f), new Vector3(0.4f, 0.2f + style.BackLength * 0.08f, 0.22f), hair);

            switch (style.Tail)
            {
                case Tail.Bun:
                    Make.Ball(head, new Vector3(0f, 0.2f, -0.13f), 0.2f, hair);
                    crown = 0.31f;
                    break;
                case Tail.Ponytail:
                    Make.Ball(head, new Vector3(0f, 0.08f, -0.24f), 0.12f, hair);
                    Make.Pill(head, new Vector3(0f, -0.08f, -0.27f), new Vector3(0.11f, 0.15f, 0.11f), hair);
                    break;
                case Tail.SidePony:
                    Make.Pill(head, new Vector3(0.2f, -0.12f, -0.08f), new Vector3(0.12f, 0.17f, 0.12f), hair).Turn(new Vector3(0f, 0f, 12f));
                    break;
                case Tail.Twin:
                case Tail.LowTwin:
                    float y = style.Tail == Tail.Twin ? 0.04f : -0.06f;
                    foreach (float side in new[] { -1f, 1f })
                        Make.Ball(head, new Vector3(side * 0.24f, y, -0.04f), 0.15f, hair);
                    break;
                case Tail.Braid:
                    Make.Pill(head, new Vector3(0f, -0.18f, -0.2f), new Vector3(0.09f, 0.2f, 0.09f), hair);
                    break;
            }

            // Spikes and stray tufts would poke through a hat.
            const SeatSeven.Gear hats = SeatSeven.Gear.FlatCap | SeatSeven.Gear.ConductorCap | SeatSeven.Gear.BucketHat | SeatSeven.Gear.Beanie |
                SeatSeven.Gear.CatHood | SeatSeven.Gear.PropellerCap;
            if ((spec.Gear & hats) != 0) return crown;

            for (int i = 0; i < style.Spikes; i++)
            {
                float a = (i + 0.5f) / style.Spikes * Mathf.PI - Mathf.PI / 2f;
                Make.Ball(head, new Vector3(Mathf.Sin(a) * 0.12f, 0.24f, Mathf.Cos(a) * 0.05f - 0.04f), new Vector3(0.08f, 0.14f, 0.08f), hair)
                    .Turn(new Vector3(-20f, 0f, -Mathf.Sin(a) * 30f));
                crown = 0.32f;
            }
            if (style.Ahoge)
            {
                Make.Ball(head, new Vector3(0.02f, 0.29f, 0.02f), new Vector3(0.03f, 0.11f, 0.03f), hair).Turn(new Vector3(0f, 0f, -25f));
                crown = Mathf.Max(crown, 0.33f);
            }
            return crown;
        }

        static float Gear(Transform head, Transform pose, CastSpec spec, float h, Kind kind, bool standing, float crown, Material dark,
            Material hair, ref Transform propeller)
        {
            var accent = Mats.Lit(spec.Trim);
            var extra = Mats.Lit(spec.Extra);
            var white = Mats.Lit(Palette.Paper);

            if (spec.Has(SeatSeven.Gear.Glasses))
            {
                var glass = Mats.Fade(new Color(0.8f, 0.92f, 1f, 0.55f));
                Make.Tube(head, new Vector3(-0.085f, 0.03f, 0.205f), new Vector3(0.11f, 0.005f, 0.11f), glass, false).Turn(new Vector3(90f, 0f, 0f));
                Make.Tube(head, new Vector3(0.085f, 0.03f, 0.205f), new Vector3(0.11f, 0.005f, 0.11f), glass, false).Turn(new Vector3(90f, 0f, 0f));
                Make.Box(head, new Vector3(0f, 0.075f, 0.2f), new Vector3(0.3f, 0.018f, 0.02f), dark, false);
            }
            if ((spec.Marks & FaceMark.Mustache) != 0)
                Make.Box(head, new Vector3(0f, -0.055f, 0.2f), new Vector3(0.17f, 0.04f, 0.03f), hair, false);
            if ((spec.Marks & FaceMark.Stubble) != 0)
                Make.Ball(head, new Vector3(0f, -0.1f, 0.1f), new Vector3(0.3f, 0.18f, 0.2f), hair);

            if (spec.Has(SeatSeven.Gear.Tie))
            {
                Make.Box(pose, new Vector3(0f, 0.5f * h, 0.19f), new Vector3(0.07f, 0.22f, 0.02f), accent, false);
                Make.Box(pose, new Vector3(0f, 0.63f * h, 0.17f), new Vector3(0.18f, 0.05f, 0.04f), Mats.Lit(spec.Shirt), false);
            }
            if (spec.Has(SeatSeven.Gear.Bow))
                Make.Box(pose, new Vector3(0f, 0.64f * h, 0.17f), new Vector3(0.14f, 0.06f, 0.04f), accent, false);
            if (spec.Has(SeatSeven.Gear.Scarf))
                Make.Tube(pose, new Vector3(0f, 0.7f * h, 0.01f), new Vector3(0.38f, 0.045f, 0.36f), accent);
            if (spec.Has(SeatSeven.Gear.Camera))
            {
                Make.Box(pose, new Vector3(0f, 0.42f * h, 0.21f), new Vector3(0.17f, 0.11f, 0.07f), dark, false);
                Make.Tube(pose, new Vector3(0f, 0.42f * h, 0.26f), new Vector3(0.07f, 0.03f, 0.07f), Mats.Lit(Palette.Metal), false).Turn(new Vector3(90f, 0f, 0f));
            }
            if (spec.Has(SeatSeven.Gear.Plush))
            {
                var plush = Make.Node("Plush", pose, new Vector3(0f, 0.24f, 0.27f));
                Make.Ball(plush, Vector3.zero, 0.2f, extra);
                Make.Ball(plush, new Vector3(-0.07f, 0.1f, 0f), 0.07f, extra);
                Make.Ball(plush, new Vector3(0.07f, 0.1f, 0f), 0.07f, extra);
            }
            if (spec.Has(SeatSeven.Gear.Book))
                Make.Box(pose, new Vector3(0f, 0.2f, 0.3f), new Vector3(0.22f, 0.05f, 0.16f), extra).Turn(new Vector3(-20f, 0f, 0f));
            if (!standing && (spec.Has(SeatSeven.Gear.Briefcase) || spec.Has(SeatSeven.Gear.Bag) || spec.Has(SeatSeven.Gear.Satchel)))
                Make.Box(pose, new Vector3(0.36f, 0.02f, 0.12f), new Vector3(0.1f, 0.24f, 0.32f), extra);
            if (spec.Has(SeatSeven.Gear.Cane))
                Make.Tube(pose, new Vector3(-0.34f, -0.08f, 0.32f), new Vector3(0.03f, 0.3f, 0.03f), extra).Turn(new Vector3(-10f, 0f, 0f));

            if (spec.Has(SeatSeven.Gear.Headphones))
            {
                Make.Box(head, new Vector3(0f, 0.25f, -0.02f), new Vector3(0.48f, 0.04f, 0.07f), extra);
                Make.Ball(head, new Vector3(-0.22f, 0f, 0f), 0.13f, accent);
                Make.Ball(head, new Vector3(0.22f, 0f, 0f), 0.13f, accent);
            }
            if (spec.Has(SeatSeven.Gear.Ribbons) || spec.Has(SeatSeven.Gear.Flower) || spec.Has(SeatSeven.Gear.Hairpin))
                Make.Ball(head, new Vector3(0.15f, 0.17f, 0.08f), new Vector3(0.1f, 0.08f, 0.06f), accent);

            if (spec.Has(SeatSeven.Gear.FlatCap) || spec.Has(SeatSeven.Gear.ConductorCap))
            {
                var cap = spec.Has(SeatSeven.Gear.ConductorCap) ? Mats.Lit(spec.Top) : extra;
                Make.Tube(head, new Vector3(0f, 0.2f, -0.02f), new Vector3(0.44f, 0.06f, 0.44f), cap);
                Make.Box(head, new Vector3(0f, 0.17f, 0.2f), new Vector3(0.28f, 0.025f, 0.14f), spec.Has(SeatSeven.Gear.ConductorCap) ? dark : cap);
                if (spec.Has(SeatSeven.Gear.ConductorCap))
                    Make.Box(head, new Vector3(0f, 0.2f, 0.215f), new Vector3(0.08f, 0.06f, 0.02f), Mats.Lit(Palette.Gold), false);
                crown = Mathf.Max(crown, 0.28f);
            }
            if (spec.Has(SeatSeven.Gear.BucketHat))
            {
                Make.Tube(head, new Vector3(0f, 0.2f, 0f), new Vector3(0.42f, 0.08f, 0.42f), extra);
                Make.Tube(head, new Vector3(0f, 0.14f, 0f), new Vector3(0.58f, 0.012f, 0.58f), extra);
                crown = Mathf.Max(crown, 0.3f);
            }
            if (spec.Has(SeatSeven.Gear.Beanie))
            {
                Make.Ball(head, new Vector3(0f, 0.11f, -0.02f), new Vector3(0.46f, 0.34f, 0.46f), extra);
                Make.Ball(head, new Vector3(0f, 0.29f, -0.02f), 0.1f, white);
                crown = Mathf.Max(crown, 0.34f);
            }
            if (spec.Has(SeatSeven.Gear.CatHood))
            {
                Make.Ball(head, new Vector3(0f, 0.04f, -0.07f), new Vector3(0.5f, 0.48f, 0.46f), extra);
                foreach (float side in new[] { -1f, 1f })
                    Make.Ball(head, new Vector3(side * 0.13f, 0.24f, -0.04f), new Vector3(0.1f, 0.14f, 0.06f), extra).Turn(new Vector3(0f, 0f, -side * 20f));
                crown = Mathf.Max(crown, 0.33f);
            }
            if (spec.Has(SeatSeven.Gear.PropellerCap))
            {
                Make.Ball(head, new Vector3(0f, 0.1f, -0.01f), new Vector3(0.46f, 0.3f, 0.46f), extra);
                Make.Box(head, new Vector3(0f, 0.14f, 0.2f), new Vector3(0.24f, 0.02f, 0.12f), extra);
                propeller = Make.Node("Propeller", head, new Vector3(0f, 0.27f, 0f));
                Make.Tube(propeller, Vector3.zero, new Vector3(0.03f, 0.04f, 0.03f), dark, false);
                Make.Box(propeller, new Vector3(0f, 0.04f, 0f), new Vector3(0.34f, 0.015f, 0.06f), Mats.Lit(Palette.Gold), false);
                crown = Mathf.Max(crown, 0.34f);
            }
            return crown;
        }

        /// <summary>Shapes the dot eyes and the mouth into an expression.</summary>
        public static void Show(CharacterRig rig, Face face)
        {
            float s = rig.EyeSize;
            Vector3 eye = Vector3.one * s;
            float lift = 0f, tilt = 0f;
            var mouth = new Vector3(0.07f, 0.016f, 0.02f);
            switch (face)
            {
                case Face.Blink: eye = new Vector3(s, s * 0.15f, s); break;
                case Face.Happy: eye = new Vector3(s * 1.1f, s * 0.35f, s); lift = 0.01f; mouth = new Vector3(0.1f, 0.03f, 0.02f); break;
                case Face.Shock: eye = Vector3.one * s * 1.35f; mouth = new Vector3(0.05f, 0.05f, 0.02f); break;
                case Face.Pain: eye = new Vector3(s * 1.2f, s * 0.12f, s); mouth = new Vector3(0.09f, 0.02f, 0.02f); break;
                case Face.Sad: eye = new Vector3(s, s * 0.6f, s); lift = -0.012f; tilt = 14f; mouth = new Vector3(0.05f, 0.012f, 0.02f); break;
                case Face.Dizzy: eye = Vector3.one * s * 1.15f; mouth = new Vector3(0.06f, 0.03f, 0.02f); break;
                case Face.Angry: eye = new Vector3(s, s * 0.55f, s); tilt = -16f; mouth = new Vector3(0.08f, 0.012f, 0.02f); break;
            }
            for (int i = 0; i < rig.Eyes.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var t = rig.Eyes[i];
                t.localScale = eye;
                t.localPosition = new Vector3(side * 0.085f, 0.03f + lift, 0.186f);
                t.localRotation = Quaternion.Euler(0f, 0f, side * tilt);
            }
            rig.Mouth.localScale = mouth;
        }
    }
}
