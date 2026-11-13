using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>The moving parts of a built character.</summary>
    public sealed class CharacterRig
    {
        public Transform Pose, Head, ArmLeft, ArmRight, LegLeft, LegRight, Propeller;
        public Material Skin, Top, Bottom, Face;
        public CastSpec Spec;
        /// <summary>Height of the head centre in pose space, before the kid scale.</summary>
        public float HeadY;
        public float HeadRadius;
        public float Scale = 1f;
        /// <summary>For standing characters: how high the hips sit above the feet.</summary>
        public float HipHeight;
    }

    /// <summary>
    /// Builds an anime-style traveller from a CastSpec: a cel-shaded body sitting on the seat (or
    /// standing), a head with a painted face, layered hair strands, clothes and accessories.
    /// Everything faces +z in local space.
    /// </summary>
    public static class CharacterBuilder
    {
        const float KidScale = 0.74f;
        const float TallStretch = 1.4f;

        sealed class Parts
        {
            readonly Dictionary<(Transform, Material), MeshKit> kits = new Dictionary<(Transform, Material), MeshKit>();

            public MeshKit this[Transform node, Material material]
            {
                get
                {
                    if (!kits.TryGetValue((node, material), out var kit)) kits[(node, material)] = kit = new MeshKit();
                    return kit;
                }
            }

            public void Emit(string id)
            {
                foreach (var pair in kits)
                {
                    if (pair.Value.IsEmpty) continue;
                    var go = new GameObject(pair.Key.Item2.name);
                    go.transform.SetParent(pair.Key.Item1, false);
                    go.AddComponent<MeshFilter>().sharedMesh = pair.Value.ToMesh(id + " " + pair.Key.Item2.name);
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = pair.Key.Item2;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }
        }

        public static CharacterRig Build(Transform root, CastSpec spec, Kind kind, bool standing = false)
        {
            var rig = new CharacterRig { Spec = spec };
            float h = kind == Kind.Tall ? TallStretch : 1f;
            float R = kind == Kind.Kid ? 0.218f : 0.2f;
            rig.Scale = kind == Kind.Kid ? KidScale : 1f;
            rig.HeadRadius = R;

            var skin = Named(Mats.Toon(spec.Skin, new Color(0.97f, 0.78f, 0.78f), 0.0028f), "Skin");
            var top = Named(Mats.Toon(spec.Top), "Top");
            var trim = Named(Mats.Toon(spec.Trim), "Trim");
            var shirt = Named(Mats.Toon(spec.Shirt), "Shirt");
            var bottom = Named(Mats.Toon(spec.Bottom), "Bottom");
            var legs = Named(Mats.Toon(spec.Legs, spec.Legs == spec.Skin ? new Color(0.97f, 0.78f, 0.78f) : (Color?)null), "Legs");
            var shoes = Named(Mats.Toon(spec.Shoes), "Shoes");
            var extra = Named(Mats.Toon(spec.Extra), "Extra");
            var hair = Named(Mats.Toon(spec.Hair, HairShade(spec.Hair), 0.003f, 0.6f), "Hair");
            var dark = Named(Mats.Toon(Make.Hex("2B2830")), "Dark");
            var gold = Named(Mats.Toon(Make.Hex("E8C66A"), new Color(0.85f, 0.7f, 0.5f), 0.0025f, 0.8f), "Gold");
            var white = Named(Mats.Toon(Make.Hex("F7F5F0")), "White");
            var face = Named(Mats.Toon(Color.white, new Color(0.97f, 0.8f, 0.8f), 0.0026f), "Face");
            Mats.SetTexture(face, FacePainter.Get(spec.Id, spec.Face, Face.Normal));
            rig.Skin = skin;
            rig.Face = face;
            rig.Top = top;
            rig.Bottom = bottom;

            var parts = new Parts();
            var pose = Make.Node("Pose", root, Vector3.zero);
            pose.localScale = Vector3.one * rig.Scale;
            rig.Pose = pose;

            float shoulder = 0.47f * h;
            float headY = 0.53f * h + 0.3f;
            rig.HeadY = headY;

            // Torso and neck.
            var sleeve = spec.Outfit == Outfit.Vest ? shirt : top;
            Torso(parts[pose, top], spec.Female, h);
            parts[pose, sleeve].Ellipsoid(new Vector3(-0.17f, shoulder, -0.035f), new Vector3(0.072f, 0.068f, 0.072f), Quaternion.identity, 14, 10);
            parts[pose, sleeve].Ellipsoid(new Vector3(0.17f, shoulder, -0.035f), new Vector3(0.072f, 0.068f, 0.072f), Quaternion.identity, 14, 10);
            parts[pose, skin].Limb(new Vector3(0f, 0.5f * h, -0.03f), new Vector3(0f, headY - R * 0.55f, -0.015f), 0.042f, 0.04f, 10);
            Outfits(parts, pose, spec, h, top, trim, shirt, gold, white);

            // Head.
            var head = Make.Node("Head", pose, new Vector3(0f, headY, -0.01f));
            rig.Head = head;
            HeadMesh(parts[head, face], R);
            Hair(parts, head, spec, R, hair, trim, extra);
            HeadGear(parts, head, spec, R, extra, trim, dark, gold, white, top, out rig.Propeller);

            // Arms hang from pivots at the shoulders so reactions can swing them.
            float drop = standing ? 0.46f : shoulder - 0.15f;
            rig.ArmLeft = Arm(parts, pose, -1f, shoulder, drop, standing, spec, sleeve, skin, trim);
            rig.ArmRight = Arm(parts, pose, 1f, shoulder, drop, standing, spec, sleeve, skin, trim);

            // Legs and the clothes over them.
            if (standing) StandingLegs(parts, pose, rig, spec, bottom, legs, shoes);
            else SeatedLegs(parts, pose, kind, h, spec, top, bottom, legs, shoes, skin);

            Props(parts, pose, spec, h, extra, dark, white);
            parts.Emit(spec.Id);
            if (rig.Propeller != null) rig.Propeller.SetAsLastSibling();
            return rig;
        }

        static Material Named(Material material, string name)
        {
            material.name = name;
            return material;
        }

        static Color HairShade(Color hair)
        {
            Color.RGBToHSV(hair, out float hue, out float s, out float v);
            return Color.Lerp(new Color(0.62f, 0.6f, 0.82f), Color.HSVToRGB(hue, Mathf.Clamp01(s + 0.1f), 0.8f), 0.4f);
        }

        // ---------------------------------------------------------------- Body

        static void Torso(MeshKit kit, bool female, float h)
        {
            float[,] rings = female
                ? new[,] { { 0f, 0.168f, 0.14f }, { 0.07f, 0.185f, 0.15f }, { 0.18f, 0.138f, 0.118f }, { 0.3f, 0.155f, 0.132f }, { 0.4f, 0.165f, 0.12f }, { 0.48f, 0.165f, 0.105f }, { 0.535f, 0.11f, 0.08f }, { 0.565f, 0.058f, 0.05f } }
                : new[,] { { 0f, 0.17f, 0.14f }, { 0.07f, 0.18f, 0.15f }, { 0.18f, 0.155f, 0.125f }, { 0.3f, 0.172f, 0.13f }, { 0.4f, 0.19f, 0.122f }, { 0.48f, 0.19f, 0.108f }, { 0.535f, 0.12f, 0.082f }, { 0.565f, 0.062f, 0.055f } };
            var centres = new List<Vector3>();
            var radii = new List<Vector2>();
            for (int i = 0; i < rings.GetLength(0); i++)
            {
                centres.Add(new Vector3(0f, rings[i, 0] * h, -0.03f));
                radii.Add(new Vector2(rings[i, 1], rings[i, 2]));
            }
            kit.Sweep(centres, radii, 20, Vector3.back);
        }

        static Transform Arm(Parts parts, Transform pose, float side, float shoulder, float drop, bool standing, CastSpec spec,
            Material sleeve, Material skin, Material trim)
        {
            var pivot = Make.Node(side < 0f ? "Arm L" : "Arm R", pose, new Vector3(side * 0.19f, shoulder, -0.035f));
            var elbow = standing ? new Vector3(side * 0.03f, -0.24f, 0f) : new Vector3(side * 0.05f, -drop * 0.55f, 0.03f);
            var wrist = standing ? new Vector3(side * 0.02f, -0.46f, 0.05f) : new Vector3(-side * 0.045f, -drop, 0.23f);
            if (spec.ShortSleeves)
            {
                var mid = Vector3.Lerp(Vector3.zero, elbow, 0.55f);
                parts[pivot, sleeve].Limb(Vector3.zero, mid, 0.06f, 0.055f, 12);
                parts[pivot, skin].Limb(mid, elbow, 0.045f, 0.043f, 10);
                parts[pivot, skin].Limb(elbow, wrist, 0.043f, 0.035f, 10);
            }
            else
            {
                parts[pivot, sleeve].Limb(Vector3.zero, elbow, 0.055f, 0.047f, 12);
                parts[pivot, sleeve].Limb(elbow, wrist, 0.046f, 0.04f, 12);
            }
            var dir = (wrist - elbow).normalized;
            parts[pivot, skin].Ellipsoid(wrist + dir * 0.045f, new Vector3(0.036f, 0.028f, 0.05f), Quaternion.LookRotation(dir, Vector3.up), 12, 8);
            return pivot;
        }

        static void SeatedLegs(Parts parts, Transform pose, Kind kind, float h, CastSpec spec, Material top, Material bottom,
            Material legs, Material shoes, Material skin)
        {
            bool kid = kind == Kind.Kid;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var hip = new Vector3(side * 0.085f, 0.07f, -0.02f);
                var knee = new Vector3(side * 0.095f, 0.075f, kid ? 0.29f : 0.34f + (h - 1f) * 0.25f);
                var ankle = new Vector3(side * 0.1f, kid ? -0.3f : -0.4f - (h - 1f) * 0.05f, knee.z + 0.03f);
                var thigh = spec.Lower == Lower.Pants || spec.Lower == Lower.Coat ? bottom : spec.Lower == Lower.Shorts ? bottom : legs;
                var shin = spec.Lower == Lower.Pants || spec.Lower == Lower.Coat ? bottom : legs;
                if (spec.Lower == Lower.Shorts)
                {
                    var mid = Vector3.Lerp(hip, knee, 0.7f);
                    parts[pose, bottom].Limb(hip, mid, 0.095f, 0.085f, 12);
                    parts[pose, legs].Limb(mid, knee, 0.075f, 0.068f, 12);
                }
                else parts[pose, thigh].Limb(hip, knee, 0.088f, 0.072f, 12);
                parts[pose, shin].Limb(knee, ankle, 0.064f, 0.048f, 12);
                parts[pose, shoes].Ellipsoid(ankle + new Vector3(0f, -0.035f, 0.06f), new Vector3(0.062f, 0.046f, 0.105f), Quaternion.identity, 14, 10);
                if ((spec.Gear & Gear.Boots) != 0)
                    parts[pose, shoes].Limb(ankle + Vector3.down * 0.02f, Vector3.Lerp(ankle, knee, 0.45f), 0.058f, 0.066f, 12);
            }

            // Skirts and coats drape over the lap as one rounded piece.
            if (spec.Lower == Lower.Skirt || spec.Lower == Lower.LongSkirt || spec.Lower == Lower.Coat)
            {
                float kneeZ = kid ? 0.29f : 0.34f + (h - 1f) * 0.25f;
                var material = spec.Lower == Lower.Coat ? top : bottom;
                var centres = new List<Vector3>
                {
                    new Vector3(0f, 0.085f, -0.16f), new Vector3(0f, 0.09f, 0f), new Vector3(0f, 0.09f, 0.15f),
                    new Vector3(0f, 0.085f, kneeZ - 0.02f), new Vector3(0f, 0.06f, kneeZ + 0.05f),
                };
                var radii = new List<Vector2>
                {
                    new Vector2(0.19f, 0.105f), new Vector2(0.2f, 0.11f), new Vector2(0.205f, 0.1f), new Vector2(0.212f, 0.092f), new Vector2(0.218f, 0.062f),
                };
                if (spec.Lower != Lower.LongSkirt)
                {
                    centres.Add(new Vector3(0f, -0.03f, kneeZ + 0.08f));
                    radii.Add(new Vector2(0.215f, 0.035f));
                }
                parts[pose, material].Sweep(centres, radii, 18, Vector3.up);
                if (spec.Lower == Lower.LongSkirt)
                    parts[pose, material].Sweep(
                        new List<Vector3> { new Vector3(0f, 0.07f, kneeZ + 0.04f), new Vector3(0f, -0.1f, kneeZ + 0.08f), new Vector3(0f, -0.27f, kneeZ + 0.1f) },
                        new List<Vector2> { new Vector2(0.21f, 0.05f), new Vector2(0.215f, 0.045f), new Vector2(0.22f, 0.035f) }, 16, Vector3.forward);
            }
        }

        static void StandingLegs(Parts parts, Transform pose, CharacterRig rig, CastSpec spec, Material bottom, Material legs, Material shoes)
        {
            rig.HipHeight = 0.9f;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var pivot = Make.Node(i == 0 ? "Leg L" : "Leg R", pose, new Vector3(side * 0.085f, 0.02f, -0.02f));
                var knee = new Vector3(side * 0.005f, -0.42f, 0.01f);
                var ankle = new Vector3(side * 0.005f, -0.82f, 0f);
                parts[pivot, bottom].Limb(Vector3.zero, knee, 0.088f, 0.07f, 12);
                parts[pivot, bottom].Limb(knee, ankle, 0.066f, 0.05f, 12);
                parts[pivot, shoes].Ellipsoid(ankle + new Vector3(0f, -0.035f, 0.06f), new Vector3(0.062f, 0.046f, 0.105f), Quaternion.identity, 14, 10);
                if (i == 0) rig.LegLeft = pivot;
                else rig.LegRight = pivot;
            }
        }

        // ---------------------------------------------------------------- Clothes

        static void Outfits(Parts parts, Transform pose, CastSpec spec, float h, Material top, Material trim, Material shirt, Material gold, Material white)
        {
            var darkTop = Named(Mats.Toon(spec.Top * 0.78f + new Color(0f, 0f, 0f, 1f)), "Top Dark");
            bool collar = spec.Outfit != Outfit.Tee && spec.Outfit != Outfit.Sweater && spec.Outfit != Outfit.Hoodie;
            if (collar)
            {
                var collarMaterial = spec.Outfit == Outfit.Jacket || spec.Outfit == Outfit.Raincoat || spec.Outfit == Outfit.Coat ? darkTop : shirt;
                for (int s = -1; s <= 1; s += 2)
                    parts[pose, collarMaterial].Ellipsoid(new Vector3(s * 0.048f, 0.545f * h, 0.035f), new Vector3(0.048f, 0.02f, 0.042f),
                        Quaternion.Euler(0f, 0f, s * -28f), 12, 8);
            }

            switch (spec.Outfit)
            {
                case Outfit.Suit:
                case Outfit.Uniform:
                    parts[pose, shirt].Ellipsoid(new Vector3(0f, 0.42f * h, 0.088f), new Vector3(0.05f, 0.1f * h, 0.03f), Quaternion.identity, 12, 8);
                    for (int s = -1; s <= 1; s += 2)
                        parts[pose, darkTop].Ellipsoid(new Vector3(s * 0.057f, 0.4f * h, 0.096f), new Vector3(0.032f, 0.12f * h, 0.018f),
                            Quaternion.Euler(0f, 0f, s * 18f), 10, 8);
                    for (int b = 0; b < 3; b++)
                    {
                        float y = (0.12f + b * 0.08f) * h;
                        if (spec.Outfit == Outfit.Uniform)
                            for (int s = -1; s <= 1; s += 2) parts[pose, gold].Ball(new Vector3(s * 0.045f, y, 0.112f), 0.013f, 8, 6);
                        else if (b < 2) parts[pose, darkTop].Ball(new Vector3(0f, y, 0.113f), 0.011f, 8, 6);
                    }
                    break;
                case Outfit.Cardigan:
                    parts[pose, shirt].Ellipsoid(new Vector3(0f, 0.34f * h, 0.096f), new Vector3(0.042f, 0.18f * h, 0.03f), Quaternion.identity, 12, 8);
                    for (int b = 0; b < 3; b++) parts[pose, trim].Ball(new Vector3(0.05f, (0.16f + b * 0.09f) * h, 0.112f), 0.012f, 8, 6);
                    break;
                case Outfit.Vest:
                    parts[pose, shirt].Ellipsoid(new Vector3(0f, 0.43f * h, 0.09f), new Vector3(0.045f, 0.1f * h, 0.03f), Quaternion.identity, 12, 8);
                    for (int b = 0; b < 3; b++) parts[pose, darkTop].Ball(new Vector3(0f, (0.14f + b * 0.075f) * h, 0.113f), 0.011f, 8, 6);
                    break;
                case Outfit.Dress:
                    parts[pose, white].Ellipsoid(new Vector3(0f, 0.505f * h, 0.045f), new Vector3(0.13f, 0.028f, 0.09f), Quaternion.identity, 16, 8);
                    break;
                case Outfit.Hoodie:
                    parts[pose, darkTop].Ellipsoid(new Vector3(0f, 0.53f * h, -0.13f), new Vector3(0.16f, 0.085f, 0.09f), Quaternion.identity, 14, 10);
                    for (int s = -1; s <= 1; s += 2)
                        parts[pose, trim].Limb(new Vector3(s * 0.035f, 0.52f * h, 0.085f), new Vector3(s * 0.04f, 0.38f * h, 0.112f), 0.008f, 0.008f, 6);
                    parts[pose, darkTop].Ellipsoid(new Vector3(0f, 0.16f * h, 0.112f), new Vector3(0.11f, 0.045f, 0.02f), Quaternion.identity, 14, 8);
                    break;
                case Outfit.Jacket:
                    parts[pose, trim].Ellipsoid(new Vector3(0f, 0.33f * h, 0.093f), new Vector3(0.06f, 0.18f * h, 0.03f), Quaternion.identity, 12, 8);
                    for (int s = -1; s <= 1; s += 2)
                        parts[pose, darkTop].Ellipsoid(new Vector3(s * 0.07f, 0.33f * h, 0.1f), new Vector3(0.014f, 0.17f * h, 0.014f), Quaternion.identity, 8, 8);
                    break;
                case Outfit.Raincoat:
                    for (int b = 0; b < 3; b++) parts[pose, trim].Ball(new Vector3(0f, (0.14f + b * 0.1f) * h, 0.115f), 0.015f, 8, 6);
                    parts[pose, darkTop].Ellipsoid(new Vector3(0f, 0.53f * h, -0.13f), new Vector3(0.15f, 0.08f, 0.085f), Quaternion.identity, 14, 10);
                    break;
                case Outfit.Tee:
                    parts[pose, trim].Puck(new Vector3(0f, 0.552f * h, -0.03f), Vector3.up, 0.066f, 0.022f, 16);
                    break;
                case Outfit.Sweater:
                    parts[pose, top].Puck(new Vector3(0f, 0.57f * h, -0.03f), Vector3.up, 0.068f, 0.07f, 16);
                    break;
                case Outfit.Coat:
                    for (int b = 0; b < 3; b++)
                        for (int s = -1; s <= 1; s += 2) parts[pose, gold].Ball(new Vector3(s * 0.045f, (0.15f + b * 0.1f) * h, 0.114f), 0.012f, 8, 6);
                    break;
            }

            if ((spec.Gear & Gear.Tie) != 0)
            {
                parts[pose, trim].Ellipsoid(new Vector3(0f, 0.37f * h, 0.112f), new Vector3(0.022f, 0.11f * h, 0.01f), Quaternion.identity, 10, 8);
                parts[pose, trim].Ball(new Vector3(0f, 0.49f * h, 0.1f), 0.019f, 8, 6);
            }
            if ((spec.Gear & Gear.Bow) != 0)
            {
                for (int s = -1; s <= 1; s += 2)
                    parts[pose, trim].Ellipsoid(new Vector3(s * 0.032f, 0.51f * h, 0.098f), new Vector3(0.032f, 0.021f, 0.012f), Quaternion.Euler(0f, 0f, s * 12f), 10, 6);
                parts[pose, trim].Ball(new Vector3(0f, 0.51f * h, 0.104f), 0.013f, 8, 6);
            }
            if ((spec.Gear & Gear.Scarf) != 0)
            {
                parts[pose, trim].Puck(new Vector3(0f, 0.55f * h, -0.03f), Vector3.up, 0.088f, 0.075f, 18);
                parts[pose, trim].Ellipsoid(new Vector3(0.05f, 0.42f * h, 0.105f), new Vector3(0.036f, 0.1f, 0.018f), Quaternion.Euler(0f, 0f, 10f), 10, 8);
            }
        }

        static void Props(Parts parts, Transform pose, CastSpec spec, float h, Material extra, Material dark, Material white)
        {
            if ((spec.Gear & Gear.Camera) != 0)
            {
                parts[pose, dark].Ellipsoid(new Vector3(0f, 0.3f * h, 0.14f), new Vector3(0.07f, 0.045f, 0.035f), Quaternion.identity, 12, 8);
                parts[pose, white].Puck(new Vector3(0f, 0.3f * h, 0.18f), Vector3.forward, 0.026f, 0.032f, 12);
                for (int s = -1; s <= 1; s += 2)
                    parts[pose, dark].Limb(new Vector3(s * 0.06f, 0.32f * h, 0.12f), new Vector3(s * 0.1f, 0.53f * h, 0f), 0.007f, 0.007f, 6);
            }
            if ((spec.Gear & Gear.Plush) != 0)
            {
                parts[pose, extra].Ball(new Vector3(0f, 0.2f, 0.2f), 0.066f, 14, 10);
                parts[pose, extra].Ball(new Vector3(0f, 0.288f, 0.214f), 0.056f, 14, 10);
                for (int s = -1; s <= 1; s += 2)
                {
                    parts[pose, extra].Strand(new Vector3(s * 0.022f, 0.32f, 0.21f), new Vector3(s * 0.03f, 0.37f, 0.21f),
                        new Vector3(s * 0.036f, 0.41f, 0.2f), new Vector3(s * 0.04f, 0.44f, 0.19f), 0.02f, 0.009f, Vector3.forward, 6, 6, 0.4f);
                    parts[pose, dark].Ball(new Vector3(s * 0.019f, 0.292f, 0.266f), 0.007f, 6, 4);
                }
            }
        }

        // ---------------------------------------------------------------- Head and face

        /// <summary>A slightly egg-shaped head: rounder on top, narrowing to a small chin.</summary>
        static Vector3 HeadShape(Vector3 d)
        {
            var p = d;
            if (d.y < 0f)
            {
                float k = -d.y;
                p.x *= 1f - 0.22f * k * k;
                p.z *= 1f - 0.07f * k * k;
            }
            p.z *= 0.97f;
            p.y *= 1.02f;
            return p;
        }

        static Vector3 HeadPoint(float theta, float phi, float R) =>
            HeadShape(new Vector3(Mathf.Sin(phi) * Mathf.Sin(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Cos(theta))) * R;

        static void HeadMesh(MeshKit kit, float R)
        {
            const int lon = 40, lat = 28;
            const float eps = 0.002f;
            var index = new int[lat + 1, lon + 1];
            for (int i = 0; i <= lat; i++)
            {
                float phi = Mathf.PI * i / lat;
                for (int j = 0; j <= lon; j++)
                {
                    float theta = -Mathf.PI + 2f * Mathf.PI * j / lon;
                    var p = HeadPoint(theta, phi, R);
                    Vector3 n;
                    if (i == 0) n = Vector3.up;
                    else if (i == lat) n = Vector3.down;
                    else
                    {
                        var du = HeadPoint(theta + eps, phi, R) - HeadPoint(theta - eps, phi, R);
                        var dv = HeadPoint(theta, phi + eps, R) - HeadPoint(theta, phi - eps, R);
                        n = Vector3.Cross(du, dv).normalized;
                        if (Vector3.Dot(n, p) < 0f) n = -n;
                    }
                    var uv = FacePainter.UV(theta * Mathf.Rad2Deg, 90f - phi * Mathf.Rad2Deg);
                    index[i, j] = kit.AddVertex(p, n, uv);
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = index[i, j], b = index[i, j + 1], c = index[i + 1, j], d = index[i + 1, j + 1];
                    kit.AddTriangle(a, c, b);
                    kit.AddTriangle(b, c, d);
                }
        }

        // ---------------------------------------------------------------- Hair

        static Vector3 Dir(float yaw, float pitch)
        {
            float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(y) * Mathf.Cos(p), Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p));
        }

        static void Hair(Parts parts, Transform head, CastSpec spec, float R, Material hair, Material trim, Material extra)
        {
            var kit = parts[head, hair];
            var style = spec.HairStyle;
            var centre = new Vector3(0f, R * 0.03f, -R * 0.03f);
            Vector3 P(float yaw, float pitch, float scale) => centre + Dir(yaw, pitch) * (R * scale);
            bool hat = (spec.Gear & (Gear.FlatCap | Gear.BucketHat | Gear.Beanie | Gear.ConductorCap | Gear.PropellerCap | Gear.CatHood)) != 0;

            // The cap covers the skull and leaves the face open.
            kit.Ellipsoid(centre, new Vector3(1f, 0.98f, 1.02f) * (R * style.Volume), Quaternion.identity, 26, 18, d =>
                !(d.z > 0.18f && d.y < 0.42f) && !(d.y < -0.28f && d.z > -0.35f) && d.y > -0.62f);

            // Bangs fan across the forehead.
            int n = style.Bangs;
            float tipPitch = Mathf.Lerp(20f, -6f, style.BangLength);
            for (int i = 0; i < n; i++)
            {
                float t = n == 1 ? 0.5f : (float)i / (n - 1);
                float yawTip = Mathf.Lerp(-62f, 62f, t) + style.Sweep * 12f;
                float yawRoot = yawTip * 0.45f + style.Sweep * 22f;
                float pitch = tipPitch + (i % 2 == 0 ? 0f : 5f) - 4f * (1f - Mathf.Abs(2f * t - 1f));
                kit.Strand(P(yawRoot, 72f, 1f), P(yawRoot * 1.1f + style.Sweep * 8f, 56f, 1.2f), P(yawTip * 0.98f, (pitch + 50f) * 0.5f, 1.16f),
                    P(yawTip, pitch, 1.1f), R * 0.27f * (1.15f - 0.3f * Mathf.Abs(2f * t - 1f)), R * 0.09f, Dir(yawTip, pitch + 20f), 10, 8);
            }

            // Side locks frame the face.
            if (style.SideLength > 0f)
                for (int s = -1; s <= 1; s += 2)
                {
                    float drop = style.SideLength * R * 1.25f;
                    kit.Strand(P(s * 72f, 40f, 1.02f), P(s * 84f, 12f, 1.16f), P(s * 84f, -35f, 1.14f) + Vector3.down * drop * 0.4f,
                        P(s * 76f, -68f, 1.08f) + Vector3.down * drop, R * 0.3f, R * 0.12f, new Vector3(s, 0f, 0.3f), 10, 8);
                    kit.Strand(P(s * 95f, 45f, 1.02f), P(s * 102f, 10f, 1.15f), P(s * 100f, -40f, 1.12f) + Vector3.down * drop * 0.35f,
                        P(s * 96f, -66f, 1.06f) + Vector3.down * drop * 0.85f, R * 0.28f, R * 0.12f, new Vector3(s, 0f, -0.1f), 10, 8);
                }

            // Back hair hangs from the crown.
            float back = style.BackLength * R * 1.7f;
            for (int k = 0; k < 7; k++)
            {
                float yaw = Mathf.Lerp(112f, 248f, k / 6f);
                var outward = Dir(yaw, 0f);
                var behind = new Vector3(outward.x * 0.3f, 0f, -1f).normalized;
                kit.Strand(P(yaw, 58f, 1f), P(yaw, 15f, 1.16f), P(yaw, -35f, 1.13f) + Vector3.down * back * 0.45f + behind * back * 0.1f,
                    P(yaw, -62f, 1.04f) + Vector3.down * back + behind * (R * 0.1f + back * 0.25f), R * 0.36f, R * 0.14f, outward, 10, 8);
            }

            if (!hat)
            {
                for (int i = 0; i < style.Spikes; i++)
                {
                    float yaw = -150f + 300f * (i + 0.5f) / style.Spikes + ((i * 53) % 7 - 3) * 4f;
                    float pitch = 40f + 35f * ((i * 37) % 5) / 5f;
                    var root = P(yaw, pitch, 0.98f);
                    var outDir = Dir(yaw, pitch);
                    var tip = root + outDir * R * 0.5f + Vector3.up * R * 0.15f + Vector3.back * R * 0.08f;
                    kit.Strand(root, root + outDir * R * 0.25f + Vector3.up * R * 0.05f, tip - outDir * R * 0.1f + Vector3.up * R * 0.05f, tip,
                        R * 0.2f, R * 0.12f, outDir, 8, 8);
                }
                if (style.Ahoge)
                {
                    var root = P(10f, 85f, 1f);
                    kit.Strand(root, root + Vector3.up * R * 0.5f, root + Vector3.up * R * 0.6f + Vector3.forward * R * 0.35f,
                        root + Vector3.up * R * 0.25f + Vector3.forward * R * 0.55f, R * 0.07f, R * 0.05f, Vector3.forward, 10, 6);
                }
            }

            switch (style.Tail)
            {
                case Tail.Ponytail:
                {
                    var root = P(180f, 15f, 1.02f);
                    kit.Strand(root, root + Vector3.back * R * 0.6f + Vector3.up * R * 0.1f, root + Vector3.back * R * 0.7f + Vector3.down * R,
                        root + Vector3.back * R * 0.4f + Vector3.down * R * 2.2f, R * 0.42f, R * 0.32f, Vector3.back, 12, 10, 0.1f);
                    parts[head, trim].Puck(root + Vector3.back * R * 0.08f, Vector3.back, R * 0.2f, R * 0.12f, 14);
                    break;
                }
                case Tail.SidePony:
                {
                    var root = P(-78f, -8f, 1.04f);
                    kit.Strand(root, root + Vector3.left * R * 0.35f + Vector3.down * R * 0.25f,
                        root + Vector3.left * R * 0.3f + Vector3.forward * R * 0.45f + Vector3.down * R * 1.1f,
                        root + Vector3.forward * R * 0.55f + Vector3.down * R * 2.1f + Vector3.left * R * 0.1f, R * 0.4f, R * 0.3f, Vector3.left, 12, 10, 0.1f);
                    parts[head, trim].Puck(root + Vector3.left * R * 0.06f, new Vector3(-1f, -0.4f, 0.2f), R * 0.2f, R * 0.12f, 14);
                    break;
                }
                case Tail.Twin:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var root = P(s * 98f, 25f, 1.02f);
                        var side = new Vector3(s, 0f, 0f);
                        kit.Strand(root, root + side * R * 0.5f + Vector3.up * R * 0.2f, root + side * R * 0.6f + Vector3.down * R * 0.9f,
                            root + side * R * 0.35f + Vector3.down * R * 2f + Vector3.back * R * 0.15f, R * 0.36f, R * 0.3f, side, 12, 10, 0.12f);
                        if ((spec.Gear & Gear.Ribbons) != 0)
                        {
                            var at = root + side * R * 0.12f + Vector3.up * R * 0.05f;
                            parts[head, extra].Ellipsoid(at + Vector3.forward * R * 0.12f, new Vector3(R * 0.08f, R * 0.14f, R * 0.06f), Quaternion.Euler(30f, 0f, 0f), 10, 8);
                            parts[head, extra].Ellipsoid(at + Vector3.back * R * 0.12f, new Vector3(R * 0.08f, R * 0.14f, R * 0.06f), Quaternion.Euler(-30f, 0f, 0f), 10, 8);
                            parts[head, extra].Ball(at, R * 0.07f, 8, 6);
                        }
                    }
                    break;
                case Tail.Bun:
                    kit.Ball(P(180f, 45f, 1.15f), R * 0.4f, 16, 12);
                    break;
                case Tail.Braid:
                {
                    var start = P(-100f, -18f, 1.02f);
                    for (int b = 0; b < 7; b++)
                    {
                        var at = start + new Vector3(-0.02f * b * R, -b * R * 0.32f, R * (0.15f + b * 0.06f)) + Vector3.right * ((b % 2 == 0) ? 0.03f : -0.03f) * R;
                        kit.Ellipsoid(at, new Vector3(R * 0.17f, R * 0.2f, R * 0.15f) * (1f - b * 0.06f), Quaternion.Euler(0f, 0f, b % 2 == 0 ? 20f : -20f), 12, 8);
                    }
                    parts[head, trim].Ball(start + new Vector3(-0.14f * R, -7f * R * 0.32f, R * 0.57f), R * 0.1f, 8, 6);
                    break;
                }
            }
        }

        // ---------------------------------------------------------------- Hats and face gear

        static void HeadGear(Parts parts, Transform head, CastSpec spec, float R, Material extra, Material trim, Material dark, Material gold,
            Material white, Material top, out Transform propeller)
        {
            propeller = null;
            var g = spec.Gear;
            var eyeAngles = FacePainter.Angles(FacePainter.EyeCentre(spec.Face));

            if ((g & Gear.Glasses) != 0)
            {
                var kit = parts[head, dark];
                var inner = new Vector3[2];
                for (int k = 0; k < 2; k++)
                {
                    float s = k == 0 ? -1f : 1f;
                    float yaw = s * eyeAngles.x * Mathf.Deg2Rad;
                    var eye = HeadPoint(yaw, (90f - eyeAngles.y) * Mathf.Deg2Rad, R * 1.06f);
                    // Across the face at this eye, and straight up.
                    var right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
                    var up = Vector3.up;
                    var c0 = eye - right * 0.034f + up * 0.026f;
                    var c1 = eye + right * 0.034f + up * 0.026f;
                    var c2 = eye + right * 0.034f - up * 0.022f;
                    var c3 = eye - right * 0.034f - up * 0.022f;
                    kit.Limb(c0, c1, 0.0055f, 0.0055f, 6);
                    kit.Limb(c1, c2, 0.0055f, 0.0055f, 6);
                    kit.Limb(c2, c3, 0.0055f, 0.0055f, 6);
                    kit.Limb(c3, c0, 0.0055f, 0.0055f, 6);
                    var outer = eye + right * (s * 0.034f) + up * 0.016f;
                    kit.Limb(outer, HeadPoint(s * 90f * Mathf.Deg2Rad, 92f * Mathf.Deg2Rad, R * 1.03f), 0.005f, 0.005f, 6);
                    inner[k] = eye - right * (s * 0.034f) + up * 0.012f;
                }
                kit.Limb(inner[0], inner[1], 0.005f, 0.005f, 6);
            }
            if ((g & Gear.Earrings) != 0)
                for (int s = -1; s <= 1; s += 2)
                {
                    var ear = HeadPoint(s * 92f * Mathf.Deg2Rad, 122f * Mathf.Deg2Rad, R * 0.99f);
                    parts[head, gold].Ball(ear, R * 0.06f, 8, 6);
                    parts[head, gold].Ball(ear + Vector3.down * R * 0.15f, R * 0.08f, 8, 6);
                }
            if ((g & Gear.Headphones) != 0)
            {
                var band = new List<Vector3>();
                var radii = new List<Vector2>();
                for (int i = 0; i <= 12; i++)
                {
                    float a = Mathf.Lerp(-95f, 95f, i / 12f) * Mathf.Deg2Rad;
                    band.Add(new Vector3(Mathf.Sin(a) * R * 1.14f, Mathf.Cos(a) * R * 1.14f, -R * 0.08f));
                    radii.Add(new Vector2(R * 0.06f, R * 0.11f));
                }
                parts[head, extra].Sweep(band, radii, 10, Vector3.forward);
                for (int s = -1; s <= 1; s += 2)
                {
                    parts[head, extra].Puck(new Vector3(s * R * 1.08f, -R * 0.08f, -R * 0.06f), Vector3.right, R * 0.28f, R * 0.22f, 16);
                    parts[head, trim].Puck(new Vector3(s * R * 1.2f, -R * 0.08f, -R * 0.06f), Vector3.right, R * 0.2f, R * 0.05f, 14);
                }
            }
            if ((g & Gear.FlatCap) != 0)
            {
                parts[head, extra].Ellipsoid(new Vector3(0f, R * 0.62f, -R * 0.06f), new Vector3(R * 1.1f, R * 0.42f, R * 1.12f), Quaternion.identity, 22, 14);
                parts[head, extra].Ellipsoid(new Vector3(0f, R * 0.5f, R * 0.84f), new Vector3(R * 0.62f, R * 0.07f, R * 0.32f), Quaternion.Euler(10f, 0f, 0f), 16, 8);
            }
            if ((g & Gear.BucketHat) != 0)
            {
                parts[head, extra].Puck(new Vector3(0f, R * 0.74f, -R * 0.02f), Vector3.up, R * 1f, R * 0.62f, 22, 0.4f);
                parts[head, extra].Puck(new Vector3(0f, R * 0.46f, R * 0.02f), new Vector3(0f, 1f, 0.12f), R * 1.4f, R * 0.07f, 24);
            }
            if ((g & Gear.Beanie) != 0)
            {
                parts[head, extra].Ellipsoid(new Vector3(0f, R * 0.22f, -R * 0.04f), new Vector3(R * 1.13f, R * 0.92f, R * 1.15f), Quaternion.identity, 22, 14, d => d.y > 0.12f);
                parts[head, extra].Puck(new Vector3(0f, R * 0.4f, -R * 0.04f), Vector3.up, R * 1.14f, R * 0.24f, 24);
                parts[head, white].Ball(new Vector3(0f, R * 1.14f, -R * 0.1f), R * 0.25f, 14, 10);
            }
            if ((g & Gear.CatHood) != 0)
            {
                parts[head, top].Ellipsoid(new Vector3(0f, R * 0.06f, -R * 0.06f), new Vector3(R * 1.24f, R * 1.2f, R * 1.24f), Quaternion.identity, 24, 16,
                    d => !(d.z > 0.3f && Mathf.Abs(d.y) < 0.6f && Mathf.Abs(d.x) < 0.82f) && d.y > -0.6f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var root = new Vector3(s * R * 0.62f, R * 1.0f, -R * 0.05f);
                    var tip = root + new Vector3(s * R * 0.12f, R * 0.55f, -R * 0.05f);
                    parts[head, top].Strand(root, root + (tip - root) * 0.33f, root + (tip - root) * 0.66f, tip, R * 0.3f, R * 0.12f, Vector3.forward, 6, 8, 0.1f);
                    parts[head, trim].Strand(root + Vector3.forward * R * 0.07f, root + (tip - root) * 0.3f + Vector3.forward * R * 0.08f,
                        root + (tip - root) * 0.6f + Vector3.forward * R * 0.08f, root + (tip - root) * 0.85f + Vector3.forward * R * 0.07f,
                        R * 0.16f, R * 0.05f, Vector3.forward, 6, 6, 0.1f);
                }
            }
            if ((g & Gear.PropellerCap) != 0)
            {
                parts[head, extra].Ellipsoid(new Vector3(0f, R * 0.2f, -R * 0.02f), new Vector3(R * 1.12f, R * 0.88f, R * 1.12f), Quaternion.identity, 22, 14, d => d.y > 0.18f);
                parts[head, extra].Ellipsoid(new Vector3(0f, R * 0.46f, R * 0.86f), new Vector3(R * 0.56f, R * 0.06f, R * 0.3f), Quaternion.identity, 14, 8);
                parts[head, dark].Limb(new Vector3(0f, R * 1.02f, 0f), new Vector3(0f, R * 1.22f, 0f), R * 0.05f, R * 0.05f, 8);
                propeller = Make.Node("Propeller", head, new Vector3(0f, R * 1.24f, 0f));
                parts[propeller, gold].Ellipsoid(Vector3.zero, new Vector3(R * 0.62f, R * 0.035f, R * 0.11f), Quaternion.identity, 14, 6);
            }
            if ((g & Gear.ConductorCap) != 0)
            {
                parts[head, extra].Puck(new Vector3(0f, R * 0.82f, -R * 0.02f), Vector3.up, R * 1.02f, R * 0.44f, 22, 0.3f);
                parts[head, extra].Puck(new Vector3(0f, R * 1.03f, -R * 0.02f), Vector3.up, R * 1.1f, R * 0.08f, 22);
                parts[head, dark].Ellipsoid(new Vector3(0f, R * 0.62f, R * 0.9f), new Vector3(R * 0.56f, R * 0.06f, R * 0.3f), Quaternion.Euler(-8f, 0f, 0f), 14, 8);
                parts[head, gold].Ball(new Vector3(0f, R * 0.86f, R * 1f), R * 0.11f, 10, 8);
            }
        }
    }
}
