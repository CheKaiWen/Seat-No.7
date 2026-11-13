using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>The head, hair, hats and things worn on the face.</summary>
    public sealed partial class CharacterBuilder
    {
        float R => b.R;

        // ---------------------------------------------------------------- Head

        /// <summary>
        /// The anime head: a round cranium whose lower half narrows and slides forward into a small
        /// pointed chin, with a little nose. Angles in degrees; the result is in head space.
        /// </summary>
        Vector3 Skull(float yaw, float pitch, float scale = 1f)
        {
            var d = Geo.Dir(yaw, pitch);
            float t = Mathf.Max(0f, -d.y);
            float taper = b.Kid ? 0.27f : b.Female ? 0.35f : 0.31f;
            float x = d.x * 0.93f * (1f - taper * Mathf.Pow(t, 1.5f));
            float y = d.y * (1f + 0.06f * t);
            float z = d.z * (d.z > 0f ? 0.97f : 1f) + (b.Kid ? 0.27f : 0.3f) * t * t;
            float front = Mathf.Clamp01(d.z * 1.5f + 0.2f);
            x *= 1f + (b.Kid ? 0.07f : 0.04f) * Geo.Bell(t, 0.4f, 0.2f) * front;
            float wrapped = Mathf.DeltaAngle(0f, yaw);
            z += 0.055f * Geo.Bell(wrapped, 0f, 7.5f) * Geo.Bell(pitch, -27f, 6.5f);
            return new Vector3(x, y, z) * (R * scale);
        }

        void HeadMesh()
        {
            const int lon = 60, lat = 42;
            const float eps = 0.25f;
            var kit = K("Face");
            var index = new int[lat + 1, lon + 1];
            for (int i = 0; i <= lat; i++)
            {
                float pitch = 90f - 180f * i / lat;
                for (int j = 0; j <= lon; j++)
                {
                    float yaw = -180f + 360f * j / lon;
                    var p = Skull(yaw, pitch);
                    Vector3 n;
                    if (i == 0) n = Vector3.up;
                    else if (i == lat) n = Vector3.down;
                    else
                    {
                        var du = Skull(yaw + eps, pitch) - Skull(yaw - eps, pitch);
                        var dv = Skull(yaw, pitch + eps) - Skull(yaw, pitch - eps);
                        n = Vector3.Cross(du, dv).normalized;
                        if (Vector3.Dot(n, p) < 0f) n = -n;
                    }
                    index[i, j] = kit.AddVertex(p, n, FacePainter.UV(yaw, pitch));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = index[i, j], c = index[i + 1, j], bb = index[i, j + 1], d = index[i + 1, j + 1];
                    kit.AddTriangle(a, c, bb);
                    kit.AddTriangle(bb, c, d);
                }

            foreach (float side in Sides)
            {
                var ear = Skull(side * 90f, -12f, 0.99f) + new Vector3(side * R * 0.02f, 0f, -R * 0.06f);
                K("Skin").Ellipsoid(ear, new Vector3(R * 0.07f, R * 0.2f, R * 0.12f), Geo.Euler(-10f, side * 18f, side * -8f), 10, 8);
            }
        }

        // ---------------------------------------------------------------- Hair

        Vector3 HairCentre => new Vector3(0f, R * 0.03f, -R * 0.03f);

        /// <summary>A point around the head for hair: yaw 0 is the front, pitch 90 the crown.</summary>
        Vector3 P(float yaw, float pitch, float scale)
        {
            var d = Geo.Dir(yaw, pitch);
            return HairCentre + new Vector3(d.x * 0.95f, d.y, d.z * 1.02f) * (R * scale);
        }

        bool Hatted => s.Has(Gear.FlatCap) || s.Has(Gear.BucketHat) || s.Has(Gear.Beanie) || s.Has(Gear.ConductorCap) || s.Has(Gear.PropellerCap) || s.Has(Gear.CatHood);

        void Hair()
        {
            var h = s.HairStyle;
            var hair = K("Hair");
            float V = h.Volume;
            float hairline = h.Bangs == Bangs.Slick ? 50f : 42f;

            // The cap covers the skull and leaves the face open.
            hair.Ellipsoid(HairCentre, new Vector3(0.95f, 1f, 1.02f) * (R * V), Quaternion.identity, 30, 20, d =>
            {
                float yaw = Mathf.Abs(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                float pitch = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
                float edge = Mathf.Lerp(hairline, -40f, Geo.Smooth(62f, 100f, yaw));
                return pitch > edge;
            });

            BangsFor(h, hair);
            SideLocks(h, hair);
            BackHair(h, hair);

            if (!Hatted)
            {
                for (int i = 0; i < h.Spikes; i++)
                {
                    float yaw = -150f + 300f * (i + 0.5f) / h.Spikes + ((i * 53) % 7 - 3) * 5f;
                    float pitch = 38f + 40f * ((i * 37) % 5) / 5f;
                    var outDir = Geo.Dir(yaw, pitch);
                    var root = P(yaw, pitch, V * 0.97f);
                    var tip = root + outDir * (R * 0.42f) + Vector3.up * (R * 0.14f) + Vector3.back * (R * 0.1f);
                    hair.Strand(root, root + outDir * (R * 0.22f) + Vector3.up * (R * 0.04f), tip - outDir * (R * 0.1f) + Vector3.up * (R * 0.05f), tip,
                        R * 0.2f, R * 0.11f, outDir, 8, 8);
                }
                if (h.Ahoge)
                {
                    var root = P(8f, 86f, V);
                    hair.Strand(root, root + new Vector3(-R * 0.1f, R * 0.5f, 0f), root + new Vector3(R * 0.25f, R * 0.62f, R * 0.3f),
                        root + new Vector3(R * 0.42f, R * 0.3f, R * 0.5f), R * 0.065f, R * 0.045f, Vector3.forward, 10, 6);
                }
            }

            TailFor(h, hair);
            HairOrnaments(h);
        }

        void BangsFor(HairSpec h, MeshKit hair)
        {
            float V = h.Volume;
            int n = Mathf.Max(2, h.BangCount);
            float tipPitch = Mathf.Lerp(24f, -10f, h.BangLength);
            switch (h.Bangs)
            {
                case Bangs.Slick:
                    // Combed back: ridges run from the hairline over the crown.
                    for (int i = 0; i < n + 3; i++)
                    {
                        float yaw = Mathf.Lerp(-66f, 66f, (float)i / (n + 2)) + h.Sweep * 10f;
                        float back = 180f - yaw * 0.6f - h.Sweep * 20f;
                        hair.Strand(P(yaw, 46f, V * 0.99f), P(yaw * 0.9f + h.Sweep * 12f, 68f, V * 1.07f), P(back, 84f, V * 1.06f), P(back, 52f, V * 1.0f),
                            R * 0.2f, R * 0.07f, Geo.Dir(yaw, 70f), 10, 8, 0.5f, 0.6f);
                    }
                    break;

                case Bangs.Parted:
                {
                    int half = Mathf.Max(2, n / 2);
                    foreach (float side in Sides)
                        for (int k = 0; k < half; k++)
                        {
                            float t = (float)k / (half - 1);
                            float yawTip = side * Mathf.Lerp(20f, 66f, t);
                            float pitch = tipPitch + Mathf.Lerp(16f, -4f, t);
                            hair.Strand(P(side * 4f, 76f, V), P(side * Mathf.Lerp(10f, 40f, t), 56f, V * 1.12f), P(yawTip * 0.96f, (pitch + 46f) * 0.5f, V * 1.1f),
                                P(yawTip, pitch, V * 1.0f), R * 0.3f, R * 0.085f, Geo.Dir(yawTip, pitch + 25f), 10, 8);
                        }
                    break;
                }

                default:
                {
                    bool swept = h.Bangs == Bangs.Swept;
                    bool longBangs = h.Bangs == Bangs.Long;
                    for (int i = 0; i < n; i++)
                    {
                        float t = (float)i / (n - 1);
                        float centre = 1f - Mathf.Abs(2f * t - 1f);
                        float yawTip = Mathf.Lerp(-60f, 60f, t) + h.Sweep * (swept ? 16f : 8f);
                        float yawRoot = swept ? -h.Sweep * 34f + yawTip * 0.2f : yawTip * 0.42f + h.Sweep * 18f;
                        float pitch = tipPitch + (i % 2 == 0 ? 0f : 6f) + (longBangs ? 0f : 4f * (1f - centre));
                        float width = R * (longBangs ? 0.24f : 0.29f) * (0.85f + 0.3f * centre);
                        hair.Strand(P(yawRoot, 72f, V), P(Mathf.Lerp(yawRoot, yawTip, 0.4f), 54f, V * 1.12f),
                            P(yawTip * 0.97f, (pitch + 48f) * 0.5f, V * 1.09f), P(yawTip + h.Sweep * 5f, pitch, V * 0.985f),
                            width, R * 0.085f, Geo.Dir(yawTip, pitch + 25f), 10, 8);
                    }
                    break;
                }
            }
        }

        void SideLocks(HairSpec h, MeshKit hair)
        {
            if (h.SideLength <= 0f) return;
            float V = h.Volume, L = h.SideLength;
            float tipY = HairCentre.y - R * (0.55f + 0.78f * L);
            foreach (float side in Sides)
            {
                var root = P(side * 70f, 44f, V * 0.98f);
                var tip = new Vector3(side * R * (0.84f - 0.06f * L), tipY, R * (0.4f + 0.14f * L));
                hair.Strand(root, P(side * 82f, 12f, V * 1.06f), new Vector3(side * R * 0.95f, Mathf.Lerp(root.y, tipY, 0.62f), R * 0.42f), tip,
                    R * 0.25f, R * 0.095f, new Vector3(side, 0f, 0.5f).normalized, 12, 8);
                var root2 = P(side * 94f, 42f, V * 0.99f);
                var tip2 = new Vector3(side * R * 0.97f, tipY + R * 0.18f * L, R * 0.04f);
                hair.Strand(root2, P(side * 100f, 10f, V * 1.06f), new Vector3(side * R * 1.02f, Mathf.Lerp(root2.y, tipY, 0.6f), R * 0.06f), tip2,
                    R * 0.24f, R * 0.1f, new Vector3(side, 0f, -0.1f).normalized, 12, 8);
            }
        }

        void BackHair(HairSpec h, MeshKit hair)
        {
            float V = h.Volume, L = h.BackLength;
            if (L <= 0.4f)
            {
                for (int k = 0; k < 8; k++)
                {
                    float yaw = Mathf.Lerp(106f, 254f, k / 7f);
                    hair.Strand(P(yaw, 52f, V), P(yaw, 16f, V * 1.07f), P(yaw, -22f, V * 1.03f), P(yaw, -44f - 12f * L, V * (0.9f + h.Flip * 0.25f)),
                        R * 0.34f, R * 0.11f, Geo.Dir(yaw, 0f), 10, 8);
                }
                return;
            }

            float endY = HairCentre.y - R * (1.1f + 1.45f * (L - 0.4f));
            bool isLong = L > 1.2f;
            int count = isLong ? 11 : 9;
            for (int k = 0; k < count; k++)
            {
                float yaw = Mathf.Lerp(98f, 262f, (float)k / (count - 1));
                var d = Geo.Dir(yaw, 0f);
                float behind = isLong ? Mathf.Min(d.z, -0.78f) : d.z;
                float spread = 1f + h.Flip * 0.35f;
                float jitter = ((k * 37) % 5 - 2) * 0.05f * R;
                var mid = new Vector3(d.x * R * 1.02f, Mathf.Lerp(HairCentre.y, endY, 0.55f), behind * R * 1.05f);
                var tip = new Vector3(d.x * R * 0.92f * spread, endY + jitter, behind * R * (1.0f + h.Flip * 0.3f));
                hair.Strand(P(yaw, 54f, V), P(yaw, 6f, V * 1.07f), mid, tip, R * (isLong ? 0.3f : 0.33f), R * 0.11f, new Vector3(d.x, 0f, behind).normalized, 12, 8);
            }
            // A broad under-layer fills the gaps between the locks.
            K("HairDark").Strand(P(180f, 44f, V * 0.97f), P(180f, 0f, V * 1.0f), new Vector3(0f, Mathf.Lerp(HairCentre.y, endY, 0.6f), -R * 0.98f),
                new Vector3(0f, endY + R * 0.12f, -R * 0.98f), R * 0.86f, R * 0.14f, Vector3.back, 10, 10, 0.75f, 0.9f, 2.5f);
        }

        void TailFor(HairSpec h, MeshKit hair)
        {
            float V = h.Volume;
            switch (h.Tail)
            {
                case Tail.Ponytail:
                {
                    var root = P(180f, 32f, V * 1.0f);
                    hair.Strand(root, root + new Vector3(0f, R * 0.4f, -R * 0.6f), root + new Vector3(0f, -R * 0.9f, -R * 0.9f),
                        root + new Vector3(0f, -R * 2.7f, -R * 0.5f), R * 0.34f, R * 0.28f, Vector3.back, 14, 10, 0.08f, 0.5f);
                    foreach (float side in Sides)
                        hair.Strand(root, root + new Vector3(side * R * 0.25f, R * 0.3f, -R * 0.5f), root + new Vector3(side * R * 0.4f, -R * 0.8f, -R * 0.8f),
                            root + new Vector3(side * R * 0.3f, -R * 2.2f, -R * 0.6f), R * 0.2f, R * 0.14f, new Vector3(side, 0f, -1f).normalized, 12, 8);
                    K("Trim").Torus(root + new Vector3(0f, R * 0.06f, -R * 0.12f), new Vector3(0f, 0.5f, -1f), R * 0.2f, R * 0.07f, 14, 6);
                    break;
                }
                case Tail.SidePony:
                {
                    var root = P(-98f, -26f, V * 0.98f);
                    hair.Strand(root, root + new Vector3(-R * 0.3f, -R * 0.3f, R * 0.1f), new Vector3(-R * 0.92f, -R * 1.75f, R * 0.5f),
                        new Vector3(-R * 0.72f, -R * 3.0f, R * 0.72f), R * 0.34f, R * 0.26f, new Vector3(-1f, 0f, 0.6f).normalized, 14, 10, 0.08f, 0.55f);
                    hair.Strand(root, root + new Vector3(-R * 0.35f, -R * 0.2f, R * 0.2f), new Vector3(-R * 1.0f, -R * 1.5f, R * 0.66f),
                        new Vector3(-R * 0.9f, -R * 2.5f, R * 0.86f), R * 0.2f, R * 0.14f, new Vector3(-0.6f, 0f, 1f).normalized, 12, 8);
                    K("Trim").Torus(root + new Vector3(-R * 0.12f, -R * 0.16f, R * 0.04f), new Vector3(-0.5f, -1f, 0.2f), R * 0.2f, R * 0.065f, 14, 6);
                    break;
                }
                case Tail.Twin:
                    foreach (float side in Sides)
                    {
                        var root = P(side * 100f, 30f, V * 0.99f);
                        var sideways = new Vector3(side, 0f, 0f);
                        hair.Strand(root, root + new Vector3(side * R * 0.62f, R * 0.28f, -R * 0.1f), root + new Vector3(side * R * 0.8f, -R * 1.0f, -R * 0.1f),
                            root + new Vector3(side * R * 0.56f, -R * 2.3f, R * 0.02f), R * 0.3f, R * 0.25f, sideways, 14, 10, 0.08f, 0.5f);
                        hair.Strand(root, root + new Vector3(side * R * 0.5f, R * 0.2f, R * 0.1f), root + new Vector3(side * R * 0.95f, -R * 0.8f, R * 0.12f),
                            root + new Vector3(side * R * 0.86f, -R * 1.8f, R * 0.2f), R * 0.18f, R * 0.13f, new Vector3(side, 0f, 0.6f).normalized, 12, 8);
                        var tie = root + new Vector3(side * R * 0.14f, R * 0.06f, 0f);
                        if (s.Has(Gear.Ribbons)) BowAt("Extra", tie + sideways * (R * 0.06f), Vector3.forward, Vector3.up, sideways, R * 0.42f, true);
                        else K("Trim").Torus(tie, sideways + Vector3.up * 0.3f, R * 0.19f, R * 0.06f, 14, 6);
                    }
                    break;

                case Tail.LowTwin:
                    foreach (float side in Sides)
                    {
                        var root = P(side * 108f, -30f, V * 0.97f);
                        hair.Strand(root, root + new Vector3(side * R * 0.2f, -R * 0.4f, R * 0.05f), new Vector3(side * R * 1.04f, -R * 1.9f, R * 0.3f),
                            new Vector3(side * R * 0.95f, -R * 3.0f, R * 0.5f), R * 0.27f, R * 0.22f, new Vector3(side, 0f, 0.5f).normalized, 14, 10, 0.08f, 0.55f);
                        K("Trim").Torus(root + new Vector3(side * R * 0.1f, -R * 0.3f, R * 0.04f), new Vector3(side * 0.3f, -1f, 0.1f), R * 0.17f, R * 0.055f, 14, 6);
                    }
                    break;

                case Tail.Bun:
                {
                    var at = P(180f, 46f, V * 1.16f);
                    hair.Ball(at, R * 0.4f, 16, 12);
                    for (int i = 0; i < 6; i++)
                    {
                        var around = Geo.Dir(i * 60f, 20f);
                        hair.Strand(at + around * (R * 0.2f), at + around * (R * 0.42f) + Vector3.up * (R * 0.1f), at + Geo.Dir(i * 60f + 40f, 0f) * (R * 0.44f),
                            at + Geo.Dir(i * 60f + 80f, -20f) * (R * 0.36f), R * 0.12f, R * 0.05f, around, 8, 6);
                    }
                    K("Metal").Limb(at + new Vector3(-R * 0.55f, R * 0.2f, 0f), at + new Vector3(R * 0.55f, -R * 0.12f, 0f), R * 0.03f, R * 0.02f, 6);
                    K("Glow").Ball(at + new Vector3(-R * 0.56f, R * 0.2f, 0f), R * 0.06f, 8, 6);
                    break;
                }
                case Tail.Braid:
                {
                    var start = P(100f, -34f, V * 0.97f);
                    var end = new Vector3(R * 0.72f, -R * 3.2f, R * 0.78f);
                    const int beads = 10;
                    for (int i = 0; i < beads; i++)
                    {
                        float t = (i + 0.5f) / beads;
                        var at = Geo.Bezier(start, start + new Vector3(R * 0.3f, -R * 0.5f, R * 0.1f), new Vector3(R * 1.0f, -R * 1.9f, R * 0.5f), end, t);
                        float size = R * 0.2f * (1f - 0.35f * t);
                        hair.Ellipsoid(at + Vector3.right * ((i % 2 == 0 ? 1f : -1f) * size * 0.22f), new Vector3(size, size * 1.15f, size * 0.85f),
                            Geo.Euler(0f, 0f, i % 2 == 0 ? 24f : -24f), 12, 8);
                    }
                    K("Trim").Torus(end + new Vector3(0f, R * 0.14f, 0f), Vector3.up, R * 0.11f, R * 0.045f, 12, 6);
                    hair.Strand(end + Vector3.up * (R * 0.1f), end + new Vector3(0f, -R * 0.1f, R * 0.02f), end + new Vector3(R * 0.04f, -R * 0.3f, R * 0.04f),
                        end + new Vector3(0f, -R * 0.5f, R * 0.02f), R * 0.13f, R * 0.1f, Vector3.forward, 8, 8);
                    break;
                }
            }
        }

        void HairOrnaments(HairSpec h)
        {
            float V = h.Volume;
            if (s.Has(Gear.Hairpin))
            {
                var at = P(52f, 26f, V * 1.1f);
                var look = Geo.Look(Geo.Dir(52f, 26f));
                K("Metal").Box(at, new Vector3(R * 0.34f, R * 0.07f, R * 0.04f), look * Geo.Euler(0f, 0f, 28f));
                K("Glow").Box(at + Vector3.up * (R * 0.14f), new Vector3(R * 0.3f, R * 0.06f, R * 0.04f), look * Geo.Euler(0f, 0f, 28f));
            }
            if (s.Has(Gear.Flower))
            {
                var at = P(-62f, 34f, V * 1.1f);
                var outward = Geo.Dir(-62f, 34f);
                MeshKit.Basis(outward, out var right, out var up);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2f / 5f;
                    var petal = at + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * (R * 0.14f);
                    K("Trim").Ellipsoid(petal, new Vector3(R * 0.1f, R * 0.1f, R * 0.045f), Geo.Look(outward), 10, 6);
                }
                K("Metal").Ball(at + outward * (R * 0.03f), R * 0.06f, 8, 6);
            }
        }

        // ---------------------------------------------------------------- Hats and face gear

        void HeadGear()
        {
            float V = s.HairStyle.Volume;
            float lift = 0f;

            if (s.Has(Gear.Glasses))
            {
                var angles = FacePainter.EyeAngles(s.Face);
                var kit = K("Dark");
                var inner = new Vector3[2];
                for (int k = 0; k < 2; k++)
                {
                    float side = k == 0 ? -1f : 1f;
                    var eye = Skull(side * angles.x, angles.y, 1.07f) + Vector3.forward * (R * 0.02f);
                    float yaw = side * angles.x * Mathf.Deg2Rad;
                    var right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
                    float w = R * 0.29f, top = R * 0.2f, low = R * 0.17f;
                    var c0 = eye - right * w + Vector3.up * top;
                    var c1 = eye + right * w + Vector3.up * top;
                    var c2 = eye + right * w - Vector3.up * low;
                    var c3 = eye - right * w - Vector3.up * low;
                    float thick = R * 0.03f;
                    kit.Limb(c0, c1, thick, thick, 6);
                    kit.Limb(c1, c2, thick, thick, 6);
                    kit.Limb(c2, c3, thick, thick, 6);
                    kit.Limb(c3, c0, thick, thick, 6);
                    kit.Limb(eye + right * (side * w) + Vector3.up * (R * 0.1f), Skull(side * 92f, -2f, 1.04f), thick * 0.9f, thick * 0.9f, 6);
                    inner[k] = eye - right * (side * w) + Vector3.up * (R * 0.08f);
                }
                kit.Limb(inner[0], inner[1], R * 0.026f, R * 0.026f, 6);
            }

            if (s.Has(Gear.Earrings))
                foreach (float side in Sides)
                {
                    var ear = Skull(side * 90f, -30f, 1.0f) + new Vector3(side * R * 0.04f, 0f, -R * 0.04f);
                    K("Metal").Ball(ear, R * 0.045f, 8, 6);
                    K("Glow").Ellipsoid(ear + Vector3.down * (R * 0.14f), new Vector3(R * 0.05f, R * 0.09f, R * 0.05f), Quaternion.identity, 8, 6);
                }

            if (s.Has(Gear.Headphones))
            {
                var band = new List<Vector3>();
                var radii = new List<Vector2>();
                for (int i = 0; i <= 14; i++)
                {
                    float a = Mathf.Lerp(-96f, 96f, i / 14f) * Mathf.Deg2Rad;
                    band.Add(HairCentre + new Vector3(Mathf.Sin(a) * R * (V + 0.08f), Mathf.Cos(a) * R * (V + 0.08f), -R * 0.06f));
                    radii.Add(new Vector2(R * 0.05f, R * 0.1f));
                }
                K("Extra").Sweep(band, radii, 10, Vector3.forward);
                foreach (float side in Sides)
                {
                    var cup = HairCentre + new Vector3(side * R * (V + 0.02f), -R * 0.1f, -R * 0.04f);
                    K("Extra").Puck(cup, Vector3.right, R * 0.3f, R * 0.24f, 16);
                    K("Trim").Puck(cup + Vector3.right * (side * R * 0.13f), Vector3.right, R * 0.2f, R * 0.05f, 14);
                    K("Glow").Torus(cup + Vector3.right * (side * R * 0.15f), Vector3.right, R * 0.12f, R * 0.02f, 14, 5);
                }
                lift = 0.1f;
            }

            if (s.Has(Gear.FlatCap))
            {
                K("Extra").Ellipsoid(HairCentre + new Vector3(0f, R * 0.56f, -R * 0.04f), new Vector3(R * (V + 0.08f), R * 0.42f, R * (V + 0.1f)), Geo.Euler(-6f, 0f, 0f), 24, 14);
                K("Extra").Ellipsoid(HairCentre + new Vector3(0f, R * 0.44f, R * 0.92f), new Vector3(R * 0.62f, R * 0.06f, R * 0.34f), Geo.Euler(12f, 0f, 0f), 16, 8);
                K("Dark").Ball(HairCentre + new Vector3(0f, R * 0.98f, -R * 0.04f), R * 0.06f, 8, 6);
                lift = 0.02f;
            }
            if (s.Has(Gear.BucketHat))
            {
                var profile = new List<Vector2>
                {
                    new Vector2(R * (V + 0.52f), R * 0.3f), new Vector2(R * (V + 0.5f), R * 0.33f), new Vector2(R * (V + 0.08f), R * 0.5f),
                    new Vector2(R * (V + 0.04f), R * 0.9f), new Vector2(R * (V - 0.1f), R * 1.1f), new Vector2(R * 0.3f, R * 1.17f), new Vector2(0.001f, R * 1.18f),
                };
                K("Extra").Lathe(HairCentre + new Vector3(0f, 0f, -R * 0.02f), new Vector3(0f, 1f, 0.1f), profile, 26, false, false);
                // The underside of the brim, seen from below.
                var under = new List<Vector2> { new Vector2(R * (V + 0.06f), R * 0.48f), new Vector2(R * (V + 0.5f), R * 0.31f), new Vector2(R * (V + 0.52f), R * 0.3f) };
                K("TopDark").Lathe(HairCentre + new Vector3(0f, 0f, -R * 0.02f), new Vector3(0f, 1f, 0.1f), under, 26, false, false);
                K("TopDark").Torus(HairCentre + new Vector3(0f, R * 0.55f, R * 0.03f), new Vector3(0f, 1f, 0.1f), R * (V + 0.075f), R * 0.045f, 24, 6);
                lift = 0.14f;
            }
            if (s.Has(Gear.Beanie))
            {
                K("Extra").Ellipsoid(HairCentre + new Vector3(0f, R * 0.2f, -R * 0.03f), new Vector3(R * (V + 0.06f), R * 0.98f, R * (V + 0.08f)), Quaternion.identity, 24, 16, d => d.y > 0.14f);
                K("TopDark").Torus(HairCentre + new Vector3(0f, R * 0.36f, -R * 0.03f), Vector3.up, R * (V + 0.05f), R * 0.1f, 26, 8, 1.3f);
                K("White").Ball(HairCentre + new Vector3(0f, R * 1.24f, -R * 0.08f), R * 0.24f, 14, 10);
                lift = 0.4f;
            }
            if (s.Has(Gear.CatHood))
            {
                K("Top").Ellipsoid(HairCentre + new Vector3(0f, R * 0.02f, -R * 0.06f), new Vector3(R * (V + 0.16f), R * (V + 0.14f), R * (V + 0.16f)), Quaternion.identity, 28, 18, d =>
                {
                    float yaw = Mathf.Abs(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                    float pitch = Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
                    return !(yaw < 64f && pitch < 46f) && pitch > -58f;
                });
                K("Trim").Torus(HairCentre + new Vector3(0f, -R * 0.1f, R * 0.52f), new Vector3(0f, 0.1f, 1f), R * (V + 0.02f), R * 0.06f, 26, 6);
                foreach (float side in Sides)
                {
                    var root = HairCentre + new Vector3(side * R * 0.62f, R * (V - 0.06f), -R * 0.05f);
                    var tip = root + new Vector3(side * R * 0.16f, R * 0.56f, -R * 0.04f);
                    K("Top").Strand(root, root + (tip - root) * 0.33f, root + (tip - root) * 0.66f, tip, R * 0.32f, R * 0.13f, Vector3.forward, 8, 8, 0.08f, 1f, 1.1f);
                    K("Trim").Strand(root + Vector3.forward * (R * 0.08f), root + (tip - root) * 0.3f + Vector3.forward * (R * 0.09f),
                        root + (tip - root) * 0.6f + Vector3.forward * (R * 0.09f), root + (tip - root) * 0.84f + Vector3.forward * (R * 0.07f),
                        R * 0.17f, R * 0.05f, Vector3.forward, 8, 6, 0.08f, 1f, 1.1f);
                }
                lift = 0.62f;
            }
            if (s.Has(Gear.PropellerCap))
            {
                var kit = K("Extra");
                kit.Ellipsoid(HairCentre + new Vector3(0f, R * 0.18f, -R * 0.02f), new Vector3(R * (V + 0.05f), R * 0.94f, R * (V + 0.06f)), Quaternion.identity, 24, 14, d => d.y > 0.2f);
                for (int i = 0; i < 6; i++)
                    K("Trim").Strand(P(i * 60f, 26f, V + 0.07f), P(i * 60f, 50f, V + 0.09f), P(i * 60f, 72f, V + 0.09f), P(i * 60f, 89f, V + 0.085f),
                        R * 0.03f, R * 0.02f, Geo.Dir(i * 60f, 50f), 8, 5, 1f, 1f);
                kit.Ellipsoid(HairCentre + new Vector3(0f, R * 0.42f, R * 0.9f), new Vector3(R * 0.56f, R * 0.055f, R * 0.32f), Geo.Euler(10f, 0f, 0f), 14, 8);
                K("Dark").Cylinder(HairCentre + new Vector3(0f, R * 1.08f, -R * 0.02f), HairCentre + new Vector3(0f, R * 1.3f, -R * 0.02f), R * 0.04f, R * 0.04f, 8);
                m.Propeller = m.Node("Propeller", m.Head, HairCentre + new Vector3(0f, R * 1.32f, -R * 0.02f));
                var saved = node;
                node = m.Propeller;
                K("Metal").Ellipsoid(Vector3.zero, new Vector3(R * 0.66f, R * 0.03f, R * 0.12f), Quaternion.identity, 14, 6);
                K("Trim").Ball(Vector3.zero, R * 0.07f, 8, 6);
                node = saved;
                lift = 0.36f;
            }
            if (s.Has(Gear.ConductorCap))
            {
                var profile = new List<Vector2>
                {
                    new Vector2(R * (V + 0.02f), R * 0.5f), new Vector2(R * (V + 0.03f), R * 0.72f), new Vector2(R * (V + 0.03f), R * 0.72f),
                    new Vector2(R * (V + 0.14f), R * 1.08f), new Vector2(R * (V + 0.14f), R * 1.12f), new Vector2(R * (V + 0.14f), R * 1.12f),
                    new Vector2(R * (V + 0.04f), R * 1.17f), new Vector2(0.001f, R * 1.18f),
                };
                K("Extra").Lathe(HairCentre + new Vector3(0f, 0f, -R * 0.02f), new Vector3(0f, 1f, 0.06f), profile, 26, false, false);
                K("Trim").Torus(HairCentre + new Vector3(0f, R * 0.66f, R * 0.02f), new Vector3(0f, 1f, 0.06f), R * (V + 0.035f), R * 0.04f, 26, 6);
                K("Dark").Ellipsoid(HairCentre + new Vector3(0f, R * 0.52f, R * (V + 0.12f)), new Vector3(R * 0.6f, R * 0.05f, R * 0.32f), Geo.Euler(-10f, 0f, 0f), 16, 8);
                K("Metal").Ellipsoid(HairCentre + new Vector3(0f, R * 0.9f, R * (V + 0.08f)), new Vector3(R * 0.13f, R * 0.15f, R * 0.05f), Geo.Euler(18f, 0f, 0f), 10, 8);
                lift = 0.16f;
            }

            m.HeadTop = b.HeadY + R * (V + 0.06f + lift);
        }
    }
}
