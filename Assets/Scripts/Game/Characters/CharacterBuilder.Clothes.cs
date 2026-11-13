using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>Outfits, accessories worn on the body, and things carried.</summary>
    public sealed partial class CharacterBuilder
    {
        float ShoulderLine => b.Rings[b.Rings.Length - 3][0];
        float CollarLine => b.Rings[b.Rings.Length - 2][0];
        float HemLine => b.Hip + 0.05f;

        void Clothes()
        {
            float W = b.Waist, B = b.Bust, S = ShoulderLine, C = CollarLine, N = b.NeckBase, H = HemLine;
            switch (s.Outfit)
            {
                case Outfit.Suit:
                    Shell("Top", H - 0.02f, S + 0.012f, 7f, 27f, 0.012f);
                    Shell("Top", S + 0.01f, C + 0.004f, 29f, 60f, 0.011f, 3);
                    foreach (float side in Sides)
                    {
                        Leaf("TopDark", C + 0.002f, side * 42f, B - 0.035f, side * 9f, 0.036f, 0.019f);
                        Leaf("Shirt", N + 0.006f, side * 70f, C - 0.014f, side * 17f, 0.022f, 0.014f, 0.5f, 0.8f);
                    }
                    Button("TopDark", W + 0.04f, 5f, 0.011f, 0.017f);
                    Button("TopDark", W - 0.012f, 5f, 0.011f, 0.017f);
                    PocketSquare(B - 0.012f, -36f);
                    break;

                case Outfit.Uniform:
                    Shell("Top", H - 0.035f, W, 2f, 2f, 0.01f, 3, 0.012f);
                    Band("Trim", N - 0.004f, 0.034f, 0.007f);
                    Leaf("TopDark", C - 0.01f, 5f, H - 0.02f, 5f, 0.007f, 0.006f, 1f, 1f);
                    for (int row = 0; row < 3; row++)
                        foreach (float side in Sides)
                            Button("Metal", B - 0.03f - row * 0.075f, side * 12f, 0.012f, 0.006f);
                    foreach (float side in Sides)
                        K("Trim").Strand(new Vector3(side * 0.075f, S + 0.03f, -0.016f), new Vector3(side * 0.1f, S + 0.036f, -0.016f),
                            new Vector3(side * 0.13f, b.Shoulder + 0.045f, -0.018f), new Vector3(side * (b.ShoulderX + 0.02f), b.Shoulder + 0.036f, -0.02f),
                            0.022f, 0.008f, Vector3.up, 6, 8, 0.8f, 0.9f);
                    K("Metal").Ball(OnTorso(B + 0.005f, -34f, 0.012f), 0.014f, 10, 8);
                    break;

                case Outfit.Cardigan:
                    Shell("Top", H - 0.03f, S + 0.012f, 17f, 31f, 0.013f);
                    Shell("Top", S + 0.01f, C, 33f, 62f, 0.012f, 3);
                    Shell("TopDark", H - 0.045f, H - 0.026f, 17f, 17f, 0.016f, 1);
                    foreach (float side in Sides)
                        Leaf("White", N + 0.002f, side * 76f, C - 0.024f, side * 15f, 0.03f, 0.013f, 0.7f, 0.85f);
                    for (int i = 0; i < 3; i++) Button("Trim", W - 0.02f + i * 0.06f, 19f + i * 1.5f, 0.012f, 0.018f);
                    break;

                case Outfit.Vest:
                    Shell("Top", W - 0.035f, S - 0.02f, 8f, 31f, 0.01f);
                    Shell("Top", S - 0.03f, C - 0.002f, 35f, 58f, 0.01f, 3);
                    foreach (float side in Sides)
                        Leaf("Shirt", N + 0.006f, side * 70f, C - 0.014f, side * 17f, 0.022f, 0.014f, 0.5f, 0.8f);
                    for (int i = 0; i < 3; i++) Button("Metal", W - 0.012f + i * 0.045f, 4f, 0.009f, 0.015f);
                    Chain(OnTorso(W + 0.03f, 6f, 0.016f), OnTorso(W + 0.005f, 48f, 0.016f), 0.03f);
                    break;

                case Outfit.Dress:
                    foreach (float side in Sides)
                        Leaf("White", N - 0.002f, side * 82f, C - 0.034f, side * 13f, 0.036f, 0.012f, 0.75f, 0.85f);
                    Band("Trim", W, 0.034f, 0.008f);
                    for (int i = 0; i < 2; i++) Button("White", B - 0.05f - i * 0.05f, 0f, 0.008f, 0.006f);
                    BowAt("Trim", OnTorso(W, 180f, 0.02f), Vector3.left, Vector3.up, Vector3.back, 0.07f, true);
                    break;

                case Outfit.Hoodie:
                    Band("TopDark", H - 0.006f, 0.042f, 0.013f);
                    K("TopDark").Ellipsoid(OnTorso(W - 0.004f, 0f, 0.004f), new Vector3(0.088f, 0.046f, 0.02f), Quaternion.identity, 16, 10);
                    Band("Top", N - 0.002f, 0.04f, 0.014f, 0.006f);
                    Hood();
                    foreach (float side in Sides)
                    {
                        var top = OnTorso(C - 0.012f, side * 13f, 0.016f);
                        var end = OnTorso(B - 0.06f, side * 11f, 0.018f);
                        K("Trim").Limb(top, end, 0.0045f, 0.0045f, 6);
                        K("Metal").Limb(end, end + Vector3.down * 0.016f, 0.006f, 0.005f, 6);
                    }
                    K("Trim").Puck(OnTorso(B - 0.012f, 24f, 0.011f), TorsoNormal(B, 24f), 0.022f, 0.006f, 14);
                    break;

                case Outfit.Jacket:
                    Shell("Top", H - 0.02f, S + 0.012f, 20f, 31f, 0.013f);
                    Shell("Top", S + 0.01f, C + 0.006f, 33f, 56f, 0.012f, 3);
                    Shell("TopDark", C - 0.004f, N + 0.034f, 52f, 44f, 0.017f, 2);
                    Shell("Trim", H - 0.042f, H - 0.018f, 20f, 20f, 0.016f, 1);
                    foreach (float side in Sides)
                    {
                        Leaf("Trim", C + 0.002f, side * 33f, H - 0.02f, side * 21.5f, 0.007f, 0.017f, 1f, 1f);
                        var pocket = OnTorso(B - 0.02f, side * 40f, 0.016f);
                        K("TopDark").Box(pocket, new Vector3(0.05f, 0.014f, 0.006f), Geo.Look(TorsoNormal(B, side * 40f)));
                    }
                    Band("Trim", N - 0.008f, 0.014f, 0.003f);
                    break;

                case Outfit.Raincoat:
                    foreach (float side in Sides)
                        Leaf("TopDark", N, side * 76f, C - 0.03f, side * 16f, 0.03f, 0.012f, 0.7f, 0.85f);
                    for (int i = 0; i < 3; i++) Button("Trim", C - 0.05f - i * 0.07f, 0f, 0.016f, 0.008f);
                    Hood();
                    foreach (float side in Sides)
                        K("TopDark").Box(OnTorso(b.Hip + 0.075f, side * 52f, 0.01f), new Vector3(0.055f, 0.016f, 0.006f), Geo.Look(TorsoNormal(b.Hip + 0.07f, side * 52f)));
                    break;

                case Outfit.Tee:
                    Band("Trim", N - 0.006f, 0.016f, 0.004f);
                    Band("TopDark", H - 0.004f, 0.012f, 0.006f);
                    K("Trim").Puck(OnTorso(B - 0.02f, 0f, 0.008f), Vector3.forward, 0.03f, 0.006f, 5, 0.1f);
                    break;

                case Outfit.Sweater:
                    if (!s.Has(Gear.Scarf)) Band("Top", N + 0.014f, 0.052f, 0.015f, 0.006f);
                    Band("TopDark", H - 0.004f, 0.038f, 0.016f);
                    Band("Trim", B - 0.03f, 0.022f, 0.0095f, 0.001f);
                    Band("White", B - 0.06f, 0.008f, 0.0095f, 0.001f);
                    break;

                case Outfit.Coat:
                    foreach (float side in Sides)
                        Leaf("TopDark", C + 0.004f, side * 47f, B - 0.025f, side * 10f, 0.046f, 0.015f, 0.2f, 0.8f);
                    for (int row = 0; row < 3; row++)
                        foreach (float side in Sides)
                            Button("Metal", B - 0.065f - row * 0.085f, side * 10f, 0.011f, 0.006f);
                    break;
            }

            if (s.Has(Gear.Tie) && s.Outfit != Outfit.Uniform)
            {
                Leaf("Trim", C - 0.016f, 0f, W + 0.035f, 0f, 0.02f, 0.013f, 0.5f, 0.7f);
                K("Trim").Ball(OnTorso(C - 0.016f, 0f, 0.016f), 0.016f, 10, 8);
            }
            if (s.Has(Gear.Tie) && s.Outfit == Outfit.Uniform) K("Trim").Ball(OnTorso(C - 0.006f, 0f, 0.012f), 0.014f, 10, 8);
            if (s.Has(Gear.Bow))
                BowAt("Trim", OnTorso(C - 0.03f, 0f, 0.022f), Vector3.right, Vector3.up, Vector3.forward, s.Outfit == Outfit.Dress ? 0.062f : 0.04f, s.Outfit == Outfit.Dress);
            if (s.Has(Gear.Belt)) Belt();
            if (s.Has(Gear.Scarf)) Scarf();
            if (s.Has(Gear.Choker)) Choker();
            if (s.Has(Gear.Capelet)) Capelet();
            if (s.Has(Gear.Brooch)) Brooch(OnTorso(C - (s.Has(Gear.Capelet) ? 0.01f : 0.03f), 0f, s.Has(Gear.Capelet) ? 0.03f : 0.02f));
            if (s.Has(Gear.Satchel)) Satchel();
        }

        static readonly float[] Sides = { -1f, 1f };

        void PocketSquare(float y, float angle)
        {
            var p = OnTorso(y, angle, 0.017f);
            var look = Geo.Look(TorsoNormal(y, angle));
            K("TopDark").Box(p + Vector3.down * 0.012f, new Vector3(0.045f, 0.006f, 0.005f), look);
            K("White").Box(p + Vector3.up * 0.002f, new Vector3(0.03f, 0.018f, 0.004f), look * Geo.Euler(0f, 0f, 12f));
        }

        /// <summary>A sagging chain between two points.</summary>
        void Chain(Vector3 from, Vector3 to, float sag)
        {
            Vector3 last = from;
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f;
                var p = Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t)) + Vector3.forward * 0.004f;
                K("Metal").Limb(last, p, 0.003f, 0.003f, 5);
                last = p;
            }
        }

        /// <summary>A ribbon bow: two loops, a knot, and optionally two tails.</summary>
        void BowAt(string material, Vector3 centre, Vector3 right, Vector3 up, Vector3 outward, float size, bool tails)
        {
            var kit = K(material);
            foreach (float side in Sides)
            {
                var tip = centre + right * (side * size);
                kit.Strand(centre, centre + right * (side * size * 0.4f) + up * (size * 0.5f) + outward * (size * 0.12f),
                    tip + up * (size * 0.42f) + outward * (size * 0.1f), tip + up * (size * 0.04f), size * 0.42f, size * 0.12f, outward, 8, 8, 0.75f, 0.35f, 2.2f);
                kit.Strand(centre, centre + right * (side * size * 0.4f) - up * (size * 0.34f) + outward * (size * 0.1f),
                    tip - up * (size * 0.36f) + outward * (size * 0.08f), tip - up * (size * 0.04f), size * 0.36f, size * 0.12f, outward, 8, 8, 0.75f, 0.35f, 2.2f);
                if (tails)
                    kit.Strand(centre, centre + right * (side * size * 0.25f) - up * (size * 0.5f) + outward * (size * 0.06f),
                        centre + right * (side * size * 0.42f) - up * (size * 1.0f) + outward * (size * 0.04f),
                        centre + right * (side * size * 0.5f) - up * (size * 1.4f), size * 0.22f, size * 0.07f, outward, 8, 8, 0.7f, 0.5f, 2.5f);
            }
            kit.Ball(centre + outward * (size * 0.1f), size * 0.2f, 10, 8);
        }

        void Belt()
        {
            float y = b.Waist - (s.Outfit == Outfit.Coat || s.Outfit == Outfit.Dress ? 0f : 0.014f);
            float lift = s.Outfit == Outfit.Coat ? 0.012f : s.Outfit == Outfit.Suit || s.Outfit == Outfit.Jacket ? 0.004f : 0.007f;
            string material = s.Outfit == Outfit.Coat ? "TopDark" : s.Outfit == Outfit.Dress ? "Trim" : "Dark";
            if (s.Outfit != Outfit.Dress) Band(material, y, 0.03f, lift);
            var front = OnTorso(y, 0f, lift + 0.008f);
            K("Metal").Box(front, new Vector3(0.04f, 0.034f, 0.008f));
            K(material).Box(front + Vector3.forward * 0.003f, new Vector3(0.024f, 0.018f, 0.008f));
            if (s.Outfit == Outfit.Jacket && !s.Female)
            {
                // A pouch on the hip, in the travelling-gear style.
                var hip = OnTorso(y - 0.03f, -62f, lift + 0.02f);
                var look = Geo.Look(TorsoNormal(y, -62f));
                K("Extra").Box(hip, new Vector3(0.06f, 0.07f, 0.03f), look);
                K("TopDark").Box(hip + Vector3.up * 0.022f, new Vector3(0.064f, 0.03f, 0.034f), look);
                K("Metal").Ball(hip + TorsoNormal(y, -62f) * 0.018f + Vector3.up * 0.01f, 0.006f, 6, 4);
            }
        }

        void Scarf()
        {
            float y = b.NeckBase + 0.022f;
            K("Trim").Puck(new Vector3(0f, y, -0.014f), Vector3.up, b.NeckR + 0.046f, 0.07f, 18, 0.45f);
            K("Trim").Torus(new Vector3(0f, y + 0.012f, -0.012f), new Vector3(0f, 1f, 0.2f), b.NeckR + 0.04f, 0.022f, 18, 8);
            Leaf("Trim", b.NeckBase, 22f, b.Bust - 0.11f, 26f, 0.036f, 0.022f, 0.92f, 0.9f);
            var end = OnTorso(b.Bust - 0.11f, 26f, 0.022f);
            for (int i = -1; i <= 1; i++) K("White").Limb(end + Vector3.right * (i * 0.016f), end + Vector3.right * (i * 0.018f) + Vector3.down * 0.022f, 0.004f, 0.003f, 5);
        }

        void Choker()
        {
            float y = (b.NeckBase + b.HeadY - b.R * 0.72f) * 0.5f;
            K("Dark").Torus(new Vector3(0f, y, -0.016f), Vector3.up, b.NeckR + 0.003f, 0.0055f, 16, 6);
            K("Glow").Ball(new Vector3(0f, y - 0.004f, -0.016f + b.NeckR + 0.006f), 0.008f, 8, 6);
        }

        /// <summary>A short cape over the shoulders.</summary>
        void Capelet()
        {
            float top = CollarLine + 0.012f, bottom = b.Shoulder - 0.09f;
            float reach = b.ShoulderX + 0.06f;
            Vector3 Cape(float u, float v, float lift)
            {
                float angle = Mathf.Lerp(26f, 334f, u) * Mathf.Deg2Rad;
                float r = Mathf.Lerp(reach, 0.066f, Mathf.Pow(v, 1.3f)) + lift;
                float y = Mathf.Lerp(bottom, top, v) - 0.012f * Mathf.Abs(Mathf.Cos(angle)) * (1f - v);
                return new Vector3(r * Mathf.Sin(angle), y, -0.02f + r * 0.74f * Mathf.Cos(angle));
            }
            K("TopDark").Sheet(28, 6, (u, v) => Cape(u, v, 0f), false, true);
            K("Trim").Sheet(28, 1, (u, v) => Cape(u, v * 0.07f, 0.003f), false, true);
        }

        void Brooch(Vector3 at)
        {
            K("Metal").Torus(at, Vector3.forward, 0.014f, 0.004f, 14, 6);
            K("Glow").Ellipsoid(at + Vector3.forward * 0.002f, new Vector3(0.011f, 0.011f, 0.007f), Quaternion.identity, 10, 8);
        }

        void Satchel()
        {
            float lift = ShirtUnder ? 0.022f : 0.014f;
            var p0 = OnTorso(ShoulderLine - 0.004f, -44f, lift);
            var p1 = OnTorso(b.Bust, -16f, lift + 0.004f);
            var p2 = OnTorso(b.Waist + 0.04f, 22f, lift + 0.004f);
            var p3 = OnTorso(b.Hip + 0.08f, 68f, lift);
            K("Extra").Strand(p0, p1, p2, p3, 0.015f, 0.005f, Vector3.forward, 10, 6, 1f, 1f);
            var q0 = OnTorso(ShoulderLine - 0.004f, -136f, lift);
            var q1 = OnTorso(b.Bust, -164f, lift + 0.004f);
            var q2 = OnTorso(b.Waist + 0.04f, 158f, lift + 0.004f);
            var q3 = OnTorso(b.Hip + 0.08f, 112f, lift);
            K("Extra").Strand(q0, q1, q2, q3, 0.015f, 0.005f, Vector3.back, 10, 6, 1f, 1f);
            var hips = TorsoAt(b.Hip + 0.05f);
            var bag = new Vector3(hips.x + 0.05f, b.Hip + 0.07f, 0.0f);
            K("Extra").Box(bag, new Vector3(0.07f, 0.13f, 0.17f));
            K("TopDark").Box(bag + new Vector3(0.004f, 0.035f, 0f), new Vector3(0.074f, 0.07f, 0.175f));
            K("Metal").Box(bag + new Vector3(0.04f, 0.005f, 0f), new Vector3(0.008f, 0.024f, 0.03f));
        }

        /// <summary>A hood lying on the back.</summary>
        void Hood()
        {
            float y = CollarLine + 0.012f;
            K("TopDark").Ellipsoid(new Vector3(0f, y, -0.1f), new Vector3(0.112f, 0.07f, 0.066f), Geo.Euler(-18f, 0f, 0f), 16, 12);
            K("Top").Torus(new Vector3(0f, y + 0.026f, -0.075f), new Vector3(0f, 1f, -0.35f), 0.086f, 0.02f, 18, 8);
        }

        // ---------------------------------------------------------------- Things carried

        void Props()
        {
            if (s.Has(Gear.Camera))
            {
                var at = OnTorso(b.Bust - 0.13f, 0f, 0.05f);
                K("Dark").Box(at, new Vector3(0.105f, 0.066f, 0.05f));
                K("Metal").Box(at + new Vector3(-0.03f, 0.04f, 0f), new Vector3(0.03f, 0.014f, 0.03f));
                K("Dark").Cylinder(at + Vector3.forward * 0.02f, at + Vector3.forward * 0.062f, 0.028f, 0.03f, 14);
                K("Metal").Torus(at + Vector3.forward * 0.062f, Vector3.forward, 0.027f, 0.005f, 14, 6);
                K("Glow").Ball(at + Vector3.forward * 0.058f, 0.018f, 10, 8);
                foreach (float side in Sides)
                    K("Extra").Strand(at + new Vector3(side * 0.05f, 0.03f, 0f), OnTorso(b.Bust, side * 22f, 0.03f), OnTorso(ShoulderLine - 0.02f, side * 40f, 0.022f),
                        OnTorso(CollarLine + 0.004f, side * 80f, 0.02f), 0.008f, 0.004f, Vector3.forward, 8, 6, 1f, 1f);
            }

            if (standing) return;
            float kneeY = (kneeL.y + kneeR.y) * 0.5f, kneeZ = (kneeL.z + kneeR.z) * 0.5f;

            if (s.Has(Gear.Plush))
            {
                var at = new Vector3(0f, lapTop + 0.085f, 0.19f);
                K("Extra").Ellipsoid(at, new Vector3(0.062f, 0.07f, 0.055f), Quaternion.identity, 14, 10);
                var headAt = at + new Vector3(0f, 0.095f, 0.012f);
                K("Extra").Ball(headAt, 0.056f, 14, 10);
                K("White").Ellipsoid(headAt + new Vector3(0f, -0.012f, 0.046f), new Vector3(0.026f, 0.02f, 0.018f), Quaternion.identity, 10, 8);
                K("Dark").Ball(headAt + new Vector3(0f, -0.004f, 0.062f), 0.007f, 6, 4);
                foreach (float side in Sides)
                {
                    K("Extra").Ball(headAt + new Vector3(side * 0.042f, 0.042f, 0f), 0.022f, 10, 8);
                    K("Dark").Ball(headAt + new Vector3(side * 0.02f, 0.012f, 0.05f), 0.006f, 6, 4);
                    K("Extra").Limb(at + new Vector3(side * 0.05f, 0.02f, 0.02f), at + new Vector3(side * 0.085f, -0.005f, 0.05f), 0.02f, 0.018f, 8);
                    K("Extra").Limb(at + new Vector3(side * 0.035f, -0.05f, 0.02f), at + new Vector3(side * 0.05f, -0.07f, 0.07f), 0.022f, 0.02f, 8);
                }
                K("Trim").Torus(at + new Vector3(0f, 0.052f, 0.006f), Vector3.up, 0.04f, 0.008f, 14, 6);
            }

            if (s.Has(Gear.Briefcase))
            {
                var at = new Vector3(0f, lapTop + 0.058f, kneeZ * 0.52f);
                K("Extra").Box(at, new Vector3(0.36f, 0.085f, 0.25f));
                K("Dark").Box(at + new Vector3(0f, 0f, 0.127f), new Vector3(0.364f, 0.012f, 0.004f));
                foreach (float side in Sides) K("Metal").Box(at + new Vector3(side * 0.1f, 0.012f, 0.128f), new Vector3(0.03f, 0.022f, 0.006f));
                K("Dark").Torus(at + new Vector3(0f, 0f, 0.14f), Vector3.up, 0.04f, 0.007f, 14, 6);
            }

            if (s.Has(Gear.Book))
            {
                var at = new Vector3(0f, b.Bust - 0.115f, 0.27f);
                var tilt = Geo.Euler(-58f, 0f, 0f);
                foreach (float side in Sides)
                {
                    var page = tilt * Geo.Euler(0f, side * -14f, 0f);
                    var centre = at + tilt * new Vector3(side * 0.05f, 0f, -0.006f);
                    K("Trim").Box(centre + tilt * new Vector3(0f, 0f, 0.006f), new Vector3(0.106f, 0.15f, 0.006f), page);
                    K("White").Box(centre, new Vector3(0.098f, 0.14f, 0.008f), page);
                    for (int line = 0; line < 5; line++)
                        K("Dark").Box(centre + tilt * new Vector3(0f, 0.045f - line * 0.022f, -0.0045f), new Vector3(0.07f, 0.004f, 0.001f), page);
                }
            }

            if (s.Has(Gear.Cane))
            {
                var top = new Vector3(0.2f, lapTop + 0.125f, kneeZ * 0.92f + 0.02f);
                var foot = new Vector3(0.21f, -SeatHeight, kneeZ * 0.92f + 0.07f);
                K("Extra").Cylinder(foot, top, 0.011f, 0.012f, 10);
                K("Metal").Cylinder(foot, foot + (top - foot).normalized * 0.03f, 0.012f, 0.012f, 10);
                K("Extra").Strand(top, top + new Vector3(0f, 0.035f, 0f), top + new Vector3(0f, 0.04f, -0.05f), top + new Vector3(0f, 0.012f, -0.075f),
                    0.013f, 0.013f, Vector3.up, 8, 8, 0.9f, 1f);
                K("Metal").Torus(top - (top - foot).normalized * 0.01f, (top - foot).normalized, 0.0125f, 0.004f, 10, 5);
            }

            if (s.Has(Gear.Bag))
            {
                var at = new Vector3(0f, lapTop + 0.06f, kneeZ * 0.56f);
                K("Extra").Box(at, new Vector3(0.15f, 0.1f, 0.07f));
                K("TopDark").Box(at + new Vector3(0f, 0.03f, 0.004f), new Vector3(0.154f, 0.05f, 0.07f));
                K("Metal").Ball(at + new Vector3(0f, 0.01f, 0.04f), 0.009f, 8, 6);
                K("Extra").Torus(at + new Vector3(0f, 0.05f, 0f), Vector3.forward, 0.05f, 0.006f, 16, 6);
            }
        }
    }
}
