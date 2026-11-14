using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>Legs, shoes, skirts, arms and hands.</summary>
    public sealed partial class CharacterBuilder
    {
        bool BareLegs => s.Lower == Lower.Skirt || s.Lower == Lower.LongSkirt || s.Lower == Lower.Shorts ||
                         (s.Lower == Lower.Coat && !Near(s.Legs, s.Bottom));

        // ---------------------------------------------------------------- Legs

        void Legs()
        {
            float floor = standing ? -m.HipHeight : -SeatHeight;
            lapTop = b.Hip + b.LegR0;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var hip = new Vector3(side * b.HipX, b.Hip, 0f);
                Vector3 knee, ankle;
                if (standing)
                {
                    knee = hip + new Vector3(side * 0.004f, -b.Thigh, 0.012f);
                    ankle = knee + new Vector3(0f, -b.Shin, -0.012f);
                }
                else if (b.Kid)
                {
                    // Too short to reach the floor: the feet dangle.
                    knee = hip + new Vector3(side * 0.012f, -0.012f, b.Thigh);
                    ankle = knee + new Vector3(side * 0.004f, -b.Shin * 0.985f, b.Shin * (0.14f + 0.05f * side));
                }
                else
                {
                    var target = new Vector3(side * (b.HipX + 0.022f), floor + b.Ankle, b.Thigh + (b.Tall ? 0.05f : 0.025f));
                    SolveLeg(hip, target, b.Thigh, b.Shin, out knee, out ankle);
                    knee.x = side * (b.HipX + 0.014f);
                }

                if (standing)
                {
                    var leg = m.Node(i == 0 ? "LegL" : "LegR", m.Pose, hip);
                    if (i == 0) m.LegL = leg;
                    else m.LegR = leg;
                    node = leg;
                    LegMeshes(Vector3.zero, knee - hip, ankle - hip, side);
                    node = m.Pose;
                }
                else LegMeshes(hip, knee, ankle, side);

                if (i == 0) { kneeL = knee; ankleL = ankle; }
                else { kneeR = knee; ankleR = ankle; }
            }
        }

        /// <summary>Two-bone reach in the vertical plane: bends the knee up and forward.</summary>
        static void SolveLeg(Vector3 hip, Vector3 target, float thigh, float shin, out Vector3 knee, out Vector3 ankle)
        {
            var to = new Vector2(target.y - hip.y, target.z - hip.z);
            float d = to.magnitude;
            var dir = to / Mathf.Max(d, 1e-5f);
            if (d >= thigh + shin - 0.002f)
            {
                knee = new Vector3(hip.x, hip.y + dir.x * thigh, hip.z + dir.y * thigh);
                ankle = new Vector3(target.x, hip.y + dir.x * (thigh + shin), hip.z + dir.y * (thigh + shin));
                return;
            }
            float along = (thigh * thigh - shin * shin + d * d) / (2f * d);
            float off = Mathf.Sqrt(Mathf.Max(0f, thigh * thigh - along * along));
            var perp = new Vector2(dir.y, -dir.x);
            if (perp.x + perp.y < 0f) perp = -perp;
            knee = new Vector3(hip.x, hip.y + dir.x * along + perp.x * off, hip.z + dir.y * along + perp.y * off);
            ankle = target;
        }

        void LegMeshes(Vector3 hip, Vector3 knee, Vector3 ankle, float side)
        {
            bool bare = BareLegs;
            bool stockings = bare && s.Has(Gear.Stockings);
            string lower = bare ? "Legs" : "Bottom";
            float cloth = bare ? 0f : 0.006f;

            if (s.Lower == Lower.Shorts)
            {
                var split = Vector3.Lerp(hip, knee, 0.56f);
                K("Bottom").Limb(hip, split, b.LegR0 + 0.012f, Mathf.Lerp(b.LegR0, b.LegR1, 0.56f) + 0.014f, 14);
                K("BottomDark").Torus(split, (knee - hip).normalized, Mathf.Lerp(b.LegR0, b.LegR1, 0.56f) + 0.012f, 0.007f, 16, 6);
                K(stockings ? "Skin" : "Legs").Limb(Vector3.Lerp(hip, knee, 0.5f), knee, Mathf.Lerp(b.LegR0, b.LegR1, 0.5f), b.LegR1, 14);
            }
            else if (stockings)
            {
                var split = Vector3.Lerp(hip, knee, 0.4f);
                float r = Mathf.Lerp(b.LegR0, b.LegR1, 0.4f);
                K("Skin").Limb(hip, split, b.LegR0, r, 14);
                K("Legs").Limb(split, knee, r + 0.002f, b.LegR1 + 0.002f, 14);
                K("Trim").Torus(split, (knee - hip).normalized, r + 0.003f, 0.006f, 16, 6);
            }
            else K(lower).Limb(hip, knee, b.LegR0 + cloth, b.LegR1 + cloth, 14);

            string shinMat = s.Lower == Lower.Shorts && !stockings ? "Legs" : lower;
            if (s.Lower == Lower.Shorts && stockings) shinMat = "Legs";
            float cuff = bare ? 0f : 0.012f;
            K(shinMat).Limb(knee, ankle, b.LegR1 * 0.96f + cloth, b.LegR2 + cloth + cuff, 14);
            if (!bare) K("BottomDark").Torus(Vector3.Lerp(knee, ankle, 0.97f), (ankle - knee).normalized, b.LegR2 + cloth + cuff, 0.006f, 14, 6);
            if (s.Lower == Lower.Shorts && stockings)
                K("Trim").Torus(Vector3.Lerp(knee, ankle, 0.08f), (ankle - knee).normalized, b.LegR1 + 0.003f, 0.006f, 14, 6);

            Shoe(knee, ankle, side);
        }

        // ---------------------------------------------------------------- Shoes

        void Shoe(Vector3 knee, Vector3 ankle, float side)
        {
            float L = b.Foot;
            float sole = L * (s.Shoes == Shoes.Sneakers ? 0.1f : s.Shoes == Shoes.Boots ? 0.085f : 0.06f);
            float bottom = ankle.y - b.Ankle;
            // Feet turn out a touch.
            var turn = Geo.Euler(0f, side * 8f, 0f);
            Vector3 At(float x, float y, float z) => new Vector3(ankle.x, bottom, ankle.z) + turn * new Vector3(x * L, y * L, z * L);

            float[][] shape =
            {
                new[] { -0.27f, 0.20f, 0.125f, 0.13f }, new[] { -0.16f, 0.21f, 0.17f, 0.165f }, new[] { 0.04f, 0.2f, 0.185f, 0.16f },
                new[] { 0.3f, 0.155f, 0.19f, 0.12f }, new[] { 0.52f, 0.125f, 0.185f, 0.1f }, new[] { 0.68f, 0.105f, 0.15f, 0.08f },
            };
            float round = s.Shoes == Shoes.MaryJanes || s.Shoes == Shoes.Sneakers ? 1.08f : 1f;
            var centres = new List<Vector3>();
            var radii = new List<Vector2>();
            foreach (var ring in shape)
            {
                centres.Add(At(0f, ring[1] + sole / L, ring[0]));
                radii.Add(new Vector2(ring[2] * L * round, ring[3] * L * round));
            }
            K("Shoes").Sweep(centres, radii, 14, Vector3.up);

            centres.Clear();
            radii.Clear();
            foreach (var ring in shape)
            {
                centres.Add(At(0f, sole * 0.5f / L, ring[0] * 1.03f));
                radii.Add(new Vector2(ring[2] * L * round * 1.07f, sole * 0.5f));
            }
            K("Sole").Sweep(centres, radii, 14, Vector3.up);

            var up = (knee - ankle).normalized;
            switch (s.Shoes)
            {
                case Shoes.Boots:
                {
                    float height = b.Shin * (s.Female ? 0.42f : 0.3f);
                    var top = ankle + up * height;
                    K("Shoes").Limb(ankle - up * 0.01f, top, b.LegR2 + 0.02f, Mathf.Lerp(b.LegR2, b.LegR1, 0.4f) + 0.02f, 14);
                    K("Sole").Torus(top, up, Mathf.Lerp(b.LegR2, b.LegR1, 0.4f) + 0.021f, 0.008f, 16, 6);
                    for (int i = 0; i < 3; i++)
                        K("Sole").Box(At(0f, 0.3f + sole / L, 0.16f + i * 0.1f) + up * (i * 0.004f), new Vector3(L * 0.2f, 0.006f, 0.012f), turn * Geo.Euler(-35f, 0f, 0f));
                    break;
                }
                case Shoes.Sneakers:
                    K("Sole").Ellipsoid(At(0f, 0.105f + sole / L, 0.62f), new Vector3(L * 0.15f, L * 0.075f, L * 0.11f), turn, 12, 8);
                    for (int i = 0; i < 3; i++)
                        K("White").Box(At(0f, 0.285f + sole / L - i * 0.03f, 0.14f + i * 0.09f), new Vector3(L * 0.2f, 0.006f, 0.012f), turn * Geo.Euler(-28f, 0f, 0f));
                    K("Shoes").Torus(ankle - up * 0.012f, up, b.LegR2 + 0.014f, 0.01f, 14, 6);
                    break;
                case Shoes.MaryJanes:
                    K("Shoes").Limb(At(-0.19f, 0.26f + sole / L, 0.1f), At(0.19f, 0.26f + sole / L, 0.1f), 0.008f, 0.008f, 6);
                    K("Metal").Ball(At(side * 0.19f, 0.26f + sole / L, 0.1f), 0.009f, 8, 6);
                    K("Sole").Box(At(0f, 0.03f, -0.2f), new Vector3(L * 0.2f, L * 0.08f, L * 0.16f), turn);
                    break;
                default:
                    K("Sole").Box(At(0f, 0.035f, -0.19f), new Vector3(L * 0.24f, L * 0.07f, L * 0.2f), turn);
                    K("Sole").Box(At(0f, 0.25f + sole / L, 0.2f), new Vector3(L * 0.2f, 0.008f, L * 0.1f), turn * Geo.Euler(-22f, 0f, 0f));
                    break;
            }
        }

        // ---------------------------------------------------------------- Skirts and coat tails

        void LowerGarment()
        {
            if (standing) return;
            if (s.Lower != Lower.Skirt && s.Lower != Lower.LongSkirt && s.Lower != Lower.Coat) return;
            string material = s.Lower == Lower.Coat || s.Outfit == Outfit.Dress ? "Top" : "Bottom";
            float kneeY = (kneeL.y + kneeR.y) * 0.5f, kneeZ = (kneeL.z + kneeR.z) * 0.5f;
            float across = b.HipX + b.LegR0 + 0.03f;
            float thick(float t) => Mathf.Lerp(b.LegR0, b.LegR1, t) + 0.028f;
            float lapY(float t) => Mathf.Lerp(b.Hip, kneeY, t);

            var waist = TorsoAt(b.Waist);
            var hips = TorsoAt(b.Hip + 0.03f);
            var centres = new List<Vector3>
            {
                new Vector3(0f, b.Waist - 0.004f, waist.z),
                new Vector3(0f, b.Hip + 0.05f, hips.z),
                new Vector3(0f, b.Hip + 0.012f, 0.06f),
                new Vector3(0f, lapY(0.42f), kneeZ * 0.42f),
            };
            var radii = new List<Vector2>
            {
                new Vector2(waist.x + 0.012f, waist.y + 0.012f),
                new Vector2(hips.x + 0.024f, hips.y + 0.022f),
                new Vector2(across + 0.012f, thick(0.1f) + 0.01f),
                new Vector2(across + 0.02f, thick(0.42f)),
            };
            if (s.Lower == Lower.Skirt)
            {
                centres.Add(new Vector3(0f, lapY(0.66f) - 0.006f, kneeZ * 0.66f));
                radii.Add(new Vector2(across + 0.034f, thick(0.66f) + 0.006f));
            }
            else
            {
                centres.Add(new Vector3(0f, lapY(0.72f), kneeZ * 0.72f));
                radii.Add(new Vector2(across + 0.026f, thick(0.72f)));
                centres.Add(new Vector3(0f, kneeY + 0.004f, kneeZ * 0.97f));
                radii.Add(new Vector2(across + 0.03f, thick(1f) + 0.004f));
                centres.Add(new Vector3(0f, kneeY - 0.075f, kneeZ + 0.04f));
                radii.Add(new Vector2(across + 0.036f, thick(1f) + 0.012f));
                if (s.Lower == Lower.LongSkirt)
                {
                    centres.Add(new Vector3(0f, kneeY - b.Shin * 0.42f, kneeZ + 0.05f));
                    radii.Add(new Vector2(across + 0.046f, thick(1f) + 0.03f));
                    centres.Add(new Vector3(0f, kneeY - b.Shin * 0.76f, kneeZ + 0.056f));
                    radii.Add(new Vector2(across + 0.06f, thick(1f) + 0.05f));
                }
            }

            int rings = centres.Count;
            int pleats = s.Lower == Lower.Skirt ? 14 : s.Lower == Lower.LongSkirt ? 12 : 0;
            float depth = s.Lower == Lower.Skirt ? 0.05f : 0.035f;
            System.Func<int, float, float> ripple = null;
            if (pleats > 0)
                ripple = (ring, a) => 1f + depth * Mathf.Clamp01((ring - 1f) / (rings - 2f)) * (0.5f + 0.5f * Mathf.Cos(a * pleats));
            var hint = new Vector3(0f, 1f, 1f).normalized;
            K(material).Sweep(centres, radii, 28, hint, false, false, ripple);
            K(material == "Top" ? "TopDark" : "BottomDark").Sweep(centres, radii, 28, hint, false, false, ripple, true);

            // A hem line in the trim colour.
            if (s.Outfit == Outfit.Dress || s.Lower == Lower.Coat)
            {
                var last = centres[rings - 1];
                var before = centres[rings - 2];
                var axis = (last - before).normalized;
                var hemCentres = new List<Vector3> { last - axis * 0.012f, last + axis * 0.004f };
                var hemRadii = new List<Vector2> { radii[rings - 1] + new Vector2(0.003f, 0.003f), radii[rings - 1] + new Vector2(0.004f, 0.004f) };
                System.Func<int, float, float> hemRipple = ripple == null ? null : (System.Func<int, float, float>)((ring, a) => ripple(rings - 1, a));
                K("Trim").Sweep(hemCentres, hemRadii, 28, hint, false, false, hemRipple);
            }
        }

        // ---------------------------------------------------------------- Arms and hands

        void Arms()
        {
            string sleeve = s.Outfit == Outfit.Vest ? "Shirt" : "Top";
            bool shortSleeve = s.ShortSleeves || s.Outfit == Outfit.Dress || s.Outfit == Outfit.Tee;
            float fat = s.Outfit == Outfit.Sweater ? 0.012f : s.Outfit == Outfit.Hoodie ? 0.009f : s.Outfit == Outfit.Vest || s.Outfit == Outfit.Tee ? 0.004f : 0.007f;
            string cuff = s.Outfit == Outfit.Suit ? "Shirt" : s.Outfit == Outfit.Uniform || s.Outfit == Outfit.Coat || s.Outfit == Outfit.Raincoat ? "Trim" : s.Outfit == Outfit.Vest ? "Shirt" : "TopDark";

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                var shoulder = new Vector3(side * b.ShoulderX, b.Shoulder, -0.02f);
                var wrist = WristTarget(side, shoulder);
                var pole = standing ? new Vector3(side * 0.2f, 0f, -1f) : HoldsSomething ? new Vector3(side * 0.45f, -1f, -0.45f) : new Vector3(side * 0.7f, -0.35f, -0.8f);
                SolveArm(shoulder, wrist, b.UpperArm, b.Forearm, pole, out var elbow, out wrist);

                var arm = m.Node(i == 0 ? "ArmL" : "ArmR", m.Pose, shoulder);
                if (i == 0) m.ArmL = arm;
                else m.ArmR = arm;
                node = arm;
                Vector3 E = elbow - shoulder, W = wrist - shoulder;
                var fore = (W - E).normalized;

                if (shortSleeve)
                {
                    bool puff = s.Outfit == Outfit.Dress;
                    var hem = E * (puff ? 0.34f : 0.48f);
                    K(sleeve).Limb(Vector3.zero, hem, b.ArmR0 + 0.012f, b.ArmR0 + 0.016f, 12);
                    if (puff) K(sleeve).Ellipsoid(E * 0.12f, new Vector3(0.056f, 0.05f, 0.056f) * (b.Kid ? 0.8f : 1f), Quaternion.identity, 14, 10);
                    K("Trim").Torus(hem, E.normalized, b.ArmR0 + 0.014f, 0.007f, 14, 6);
                    K("Skin").Limb(E * 0.3f, E, b.ArmR0 * 0.94f, b.ArmR1, 12);
                    K("Skin").Limb(E, W, b.ArmR1, b.ArmR2, 12);
                }
                else
                {
                    bool loose = s.Outfit == Outfit.Sweater;
                    K(sleeve).Ball(Vector3.zero, b.ArmR0 + fat + 0.001f, 12, 8);
                    K(sleeve).Limb(Vector3.zero, E, b.ArmR0 + fat, b.ArmR1 + fat, 12);
                    var end = loose ? W + fore * 0.03f : W;
                    K(sleeve).Limb(E, end, b.ArmR1 + fat, b.ArmR2 + fat * (loose ? 2.2f : 1.1f), 12);
                    K(cuff).Torus(end - fore * 0.012f, fore, b.ArmR2 + fat * (loose ? 2.2f : 1.1f) + 0.002f, 0.008f, 14, 6);
                    if (s.Outfit == Outfit.Uniform || s.Outfit == Outfit.Coat)
                        K("Trim").Torus(end - fore * 0.045f, fore, b.ArmR2 + fat * 1.1f + 0.004f, 0.004f, 14, 6);
                }

                if (s.Has(Gear.Armband) && i == 0)
                {
                    var at = E * 0.45f;
                    float r = Mathf.Lerp(b.ArmR0, b.ArmR1, 0.45f) + fat + 0.004f;
                    K("Trim").Torus(at, E.normalized, r, 0.012f, 14, 6, 1.6f);
                    K("Glow").Ball(at + new Vector3(side * r, 0f, 0.004f), 0.011f, 8, 6);
                }

                Hand(W, fore, HoldsSomething ? new Vector3(-side, 0.2f, 0f) : Vector3.up, side);
                node = m.Pose;
            }
        }

        bool HoldsSomething => !standing && (s.Has(Gear.Book) || s.Has(Gear.Plush) || s.Has(Gear.Briefcase));

        Vector3 WristTarget(float side, Vector3 shoulder)
        {
            if (standing) return shoulder + new Vector3(side * 0.03f, -(b.UpperArm + b.Forearm) * 0.97f, 0.05f);
            var knee = side < 0f ? kneeL : kneeR;
            float kneeZ = knee.z;
            if (s.Has(Gear.Book)) return new Vector3(side * 0.085f, b.Bust - 0.12f, 0.25f);
            if (s.Has(Gear.Plush)) return new Vector3(side * 0.075f, lapTop + 0.1f, 0.2f);
            if (s.Has(Gear.Briefcase)) return new Vector3(side * 0.14f, lapTop + 0.125f, kneeZ * 0.52f);
            if (s.Has(Gear.Cane) && side > 0f) return new Vector3(0.2f, lapTop + 0.15f, kneeZ * 0.92f);
            var hip = new Vector3(side * b.HipX, b.Hip, 0f);
            var onThigh = Vector3.Lerp(hip, knee, 0.6f);
            return onThigh + new Vector3(side * 0.012f, Mathf.Lerp(b.LegR0, b.LegR1, 0.6f) + 0.03f, 0f);
        }

        static void SolveArm(Vector3 shoulder, Vector3 target, float upper, float fore, Vector3 pole, out Vector3 elbow, out Vector3 wrist)
        {
            var to = target - shoulder;
            float d = Mathf.Min(to.magnitude, (upper + fore) * 0.995f);
            var dir = to.normalized;
            float along = (upper * upper - fore * fore + d * d) / (2f * d);
            float off = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            var perp = pole - dir * Vector3.Dot(pole, dir);
            perp = perp.sqrMagnitude > 1e-8f ? perp.normalized : Vector3.back;
            elbow = shoulder + dir * along + perp * off;
            wrist = shoulder + dir * d;
        }

        /// <summary>A hand with a palm, four fingers and a thumb.</summary>
        void Hand(Vector3 wrist, Vector3 dir, Vector3 upHint, float side)
        {
            float k = b.Hand;
            var up = (upHint - dir * Vector3.Dot(upHint, dir)).normalized;
            var across = Vector3.Cross(up, dir).normalized;
            var skin = K("Skin");
            var palm = wrist + dir * (0.04f * k);
            skin.Ellipsoid(palm, new Vector3(0.036f, 0.014f, 0.046f) * k, Geo.FromBasis(across, up, dir), 12, 8);
            for (int f = 0; f < 4; f++)
            {
                float offset = (f - 1.5f) * 0.0165f * k;
                float length = (f == 0 || f == 3 ? 0.04f : 0.05f) * k;
                var root = palm + across * offset + dir * (0.036f * k);
                var mid = root + (dir - up * 0.18f).normalized * (length * 0.55f);
                var tip = mid + (dir - up * 0.55f).normalized * (length * 0.5f);
                skin.Limb(root, mid, 0.0086f * k, 0.0078f * k, 6);
                skin.Limb(mid, tip, 0.0078f * k, 0.0066f * k, 6);
            }
            // The thumb sits on the inner side of the hand.
            var inner = across * -side;
            var thumbRoot = palm + inner * (0.03f * k) - dir * (0.012f * k);
            var thumbTip = thumbRoot + (dir * 0.8f + inner * 0.5f - up * 0.25f).normalized * (0.042f * k);
            skin.Limb(thumbRoot, thumbTip, 0.0098f * k, 0.0078f * k, 6);
        }
    }
}
