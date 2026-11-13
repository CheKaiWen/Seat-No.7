using UnityEngine;

namespace SeatSeven
{
    /// <summary>Original railwear details sized for the compartment camera, not borrowed character costumes.</summary>
    public sealed partial class CharacterBuilder
    {
        void Couture()
        {
            node = m.Pose;
            float w = b.Waist, c = CollarLine, h = HemLine;
            var stitch = m.Mat("Stitch", Surface.Toon, Geo.Mix(s.Top, s.Trim, 0.48f));
            stitch.Outline = 0f;
            stitch.Shade = new Color(0.8f, 0.76f, 0.86f);
            var enamel = m.Mat("Enamel", Surface.Toon, s.Glow);
            enamel.Outline = 0.0012f;
            enamel.Gloss = 0.35f;

            // Tailored seams sit on the actual curved torso rather than hovering on a flat card.
            if (s.Outfit != Outfit.Tee && s.Outfit != Outfit.Raincoat)
                foreach (float side in Sides)
                {
                    float a = side * (s.Outfit == Outfit.Hoodie ? 54f : 63f);
                    Seam("Stitch", h + 0.02f, c - 0.045f, a, 0.0009f, 0.02f);
                    for (int i = 0; i < 4; i++)
                    {
                        float y = Mathf.Lerp(h + 0.035f, w + 0.055f, i / 3f);
                        K("Stitch").Limb(OnTorso(y, a - 2.3f, 0.021f), OnTorso(y, a + 2.3f, 0.021f), 0.00075f, 0.00075f, 5);
                    }
                }

            switch (s.Id)
            {
                case "lin":
                    // Midnight-blue commuter tailoring, a brass collar chain and enamel tie bar.
                    K("Metal").Box(OnTorso(b.Bust - 0.09f, 0f, 0.03f), new Vector3(0.04f, 0.006f, 0.006f));
                    Chain(OnTorso(c - 0.02f, -28f, 0.024f), OnTorso(b.Bust - 0.04f, -42f, 0.028f), 0.04f);
                    Insignia(b.Bust - 0.03f, -38f, 0.012f);
                    Ticket(w - 0.02f, 43f, 0.043f);
                    break;
                case "rosa":
                    // Copper-haired travelling botanist: leaf clasp and a little embroidered garden.
                    FloralSprig(b.Bust - 0.035f, -36f, 0.8f);
                    foreach (float side in Sides)
                        Seam("Trim", h, c - 0.055f, side * 19f, 0.0018f, 0.03f);
                    Ticket(w - 0.03f, 48f, 0.04f);
                    break;
                case "hu":
                    // An heirloom pocket watch with visible dial, winding crown and chain.
                    var watch = OnTorso(w + 0.025f, -38f, 0.025f);
                    K("Metal").Puck(watch, Vector3.forward, 0.022f, 0.008f, 20);
                    K("Shirt").Puck(watch + Vector3.forward * 0.005f, Vector3.forward, 0.017f, 0.004f, 20);
                    K("Dark").Limb(watch + new Vector3(0f, 0f, 0.009f), watch + new Vector3(0.002f, 0.012f, 0.009f), 0.001f, 0.001f, 5);
                    K("Dark").Limb(watch + new Vector3(0f, 0f, 0.009f), watch + new Vector3(-0.009f, -0.005f, 0.009f), 0.001f, 0.001f, 5);
                    K("Metal").Ball(watch + Vector3.up * 0.025f, 0.004f, 8, 6);
                    break;
                case "may":
                    FloralSprig(b.Bust - 0.025f, 32f, 1.1f);
                    Chain(OnTorso(c - 0.035f, -32f, 0.025f), OnTorso(c - 0.035f, 32f, 0.025f), 0.05f);
                    Insignia(w, 0f, 0.018f);
                    break;
                case "sam":
                    // Urban audio enthusiast: technical harness, music glyph and a bright cuff.
                    Harness(-1f);
                    for (int i = 0; i < 5; i++)
                    {
                        float y = b.Bust - 0.065f;
                        var p = OnTorso(y, -12f + i * 7f, 0.026f);
                        K("Trim").Box(p, new Vector3(0.006f, 0.012f + (i % 3) * 0.008f, 0.003f));
                    }
                    Ticket(w - 0.025f, 42f, 0.042f);
                    break;
                case "kenji":
                    Harness(1f);
                    Insignia(b.Bust - 0.035f, -42f, 0.019f);
                    Ticket(w + 0.025f, 38f, 0.052f);
                    break;
                case "mia":
                    // Weatherproof double shoulder yoke and a cloud-and-star enamel badge.
                    foreach (float side in Sides)
                        Leaf("Trim", c - 0.014f, side * 53f, b.Bust - 0.01f, side * 40f, 0.022f, 0.022f, 0.8f, 0.9f);
                    Insignia(b.Bust - 0.025f, -38f, 0.017f);
                    Ticket(w - 0.025f, 42f, 0.033f);
                    break;
                case "bobo":
                    // A small railway explorer badge and functional suspender straps.
                    foreach (float side in Sides)
                    {
                        Leaf("Extra", b.Hip + 0.02f, side * 35f, c, side * 40f, 0.009f, 0.018f, 1f, 1f);
                        Button("Metal", b.Hip + 0.04f, side * 35f, 0.006f, 0.025f);
                    }
                    Insignia(b.Bust - 0.018f, 0f, 0.025f);
                    break;
                case "leo":
                    // Scarf embroidery and a little moon clasp reinforce his soft, nervous silhouette.
                    Insignia(b.Bust + 0.025f, -25f, 0.016f);
                    Ticket(w - 0.025f, 42f, 0.04f);
                    break;
                case "pip":
                    // The cat-hood traveller has a small bell charm; the plush remains visible in her lap.
                    var bell = OnTorso(c - 0.055f, 0f, 0.055f);
                    K("Metal").Ball(bell, 0.016f, 16, 10);
                    K("Dark").Limb(bell + new Vector3(-0.007f, -0.005f, 0.014f), bell + new Vector3(0.007f, -0.005f, 0.014f), 0.0012f, 0.0012f, 5);
                    FloralSprig(b.Bust - 0.02f, -45f, 0.65f);
                    break;
                case "dan":
                    Harness(-1f);
                    foreach (float side in Sides)
                    {
                        var p = OnTorso(b.Bust - 0.04f, side * 42f, 0.028f);
                        K("Extra").Box(p, new Vector3(0.055f, 0.046f, 0.012f), Geo.Look(TorsoNormal(b.Bust, side * 42f)));
                        Button("Metal", b.Bust - 0.022f, side * 42f, 0.006f, 0.04f);
                    }
                    Insignia(b.Bust + 0.025f, 37f, 0.018f);
                    break;
                case "olga":
                    // Officer-inspired travelling coat: braided aiguillette, shoulder stars, enamel clasp.
                    foreach (float side in Sides)
                    {
                        var p = new Vector3(side * b.ShoulderX * 0.88f, b.Shoulder + 0.025f, 0f);
                        K("Metal").Box(p, new Vector3(0.045f, 0.008f, 0.065f), Geo.Euler(0f, 0f, side * -9f));
                        for (int i = 0; i < 3; i++)
                            K("Trim").Ball(p + new Vector3(0f, 0.009f, -0.018f + i * 0.018f), 0.004f, 8, 6);
                    }
                    for (int i = 0; i < 3; i++)
                        Chain(OnTorso(c - 0.035f, -54f, 0.035f), OnTorso(b.Bust - 0.025f - i * 0.018f, -18f, 0.04f), 0.065f + i * 0.009f);
                    Insignia(w, 0f, 0.021f);
                    break;
                case "nora":
                    // Porcelain-blue dress with an asymmetric silver constellation and ribbon brooch.
                    for (int i = 0; i < 5; i++)
                    {
                        float y = Mathf.Lerp(w + 0.02f, c - 0.04f, i / 4f);
                        float a = Mathf.Lerp(-39f, 27f, i / 4f);
                        Insignia(y, a, i % 2 == 0 ? 0.009f : 0.005f);
                        if (i < 4)
                            K("Metal").Limb(OnTorso(y, a, 0.019f), OnTorso(Mathf.Lerp(w + 0.02f, c - 0.04f, (i + 1) / 4f), Mathf.Lerp(-39f, 27f, (i + 1) / 4f), 0.019f), 0.0009f, 0.0009f, 5);
                    }
                    foreach (float side in Sides)
                        Leaf("White", c - 0.035f, side * 15f, w + 0.005f, side * 38f, 0.012f, 0.018f, 0.2f, 0.8f);
                    break;
                case "felix":
                    Ticket(w + 0.025f, -42f, 0.044f);
                    Insignia(b.Bust - 0.035f, 34f, 0.013f);
                    break;
                case "viv":
                    // Asymmetric street-fashion jacket with silver hardware and diagonal magenta trim.
                    Leaf("Trim", c, -28f, w - 0.015f, 37f, 0.008f, 0.033f, 0.8f, 0.8f);
                    for (int i = 0; i < 3; i++) Button("Metal", b.Bust - i * 0.026f, -42f, 0.005f, 0.035f);
                    Chain(OnTorso(w, -45f, 0.03f), OnTorso(w, 35f, 0.03f), 0.055f);
                    Insignia(b.Bust - 0.03f, 38f, 0.015f);
                    break;
                case "max":
                    // Burgundy club tailoring with a decorative crest and an old-fashioned chain.
                    Insignia(b.Bust - 0.03f, -36f, 0.021f);
                    Ticket(w, 42f, 0.045f);
                    break;
                case "conductor":
                    Insignia(b.Bust + 0.005f, -34f, 0.022f);
                    Ticket(w + 0.015f, 42f, 0.05f);
                    break;
            }
        }

        void Seam(string mat, float y0, float y1, float angle, float radius, float lift)
        {
            for (int i = 0; i < 12; i++)
                K(mat).Limb(OnTorso(Mathf.Lerp(y0, y1, i / 12f), angle, lift), OnTorso(Mathf.Lerp(y0, y1, (i + 1) / 12f), angle, lift), radius, radius, 5);
        }

        void Insignia(float y, float angle, float r)
        {
            var p = OnTorso(y, angle, 0.031f);
            var normal = TorsoNormal(y, angle);
            K("Metal").Puck(p, normal, r, 0.005f, 4, 0.1f);
            K("Enamel").Puck(p + normal * 0.004f, normal, r * 0.65f, 0.003f, 4, 0.1f);
        }

        void Ticket(float y, float angle, float size)
        {
            var p = OnTorso(y, angle, 0.038f);
            var q = Geo.Look(TorsoNormal(y, angle)) * Geo.Euler(0f, 0f, -8f);
            K("Extra").Box(p, new Vector3(size * 0.85f, size * 1.28f, 0.006f), q);
            K("Shirt").Box(p + q * new Vector3(0f, -size * 0.07f, 0.004f), new Vector3(size * 0.67f, size * 0.8f, 0.003f), q);
            K("Metal").Box(p + q * new Vector3(0f, size * 0.44f, 0.006f), new Vector3(size * 0.38f, size * 0.1f, 0.004f), q);
            for (int i = 0; i < 3; i++)
                K("Trim").Box(p + q * new Vector3(0f, -size * 0.18f + i * size * 0.18f, 0.007f), new Vector3(size * (i == 2 ? 0.26f : 0.47f), 0.0018f, 0.002f), q);
        }

        void FloralSprig(float y, float angle, float scale)
        {
            var p = OnTorso(y, angle, 0.033f);
            var q = Geo.Look(TorsoNormal(y, angle));
            var a = p + q * new Vector3(-0.015f, -0.025f, 0f) * scale;
            var z = p + q * new Vector3(0.015f, 0.025f, 0f) * scale;
            K("Metal").Limb(a, z, 0.0014f * scale, 0.001f * scale, 6);
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var c = Vector3.Lerp(a, z, (i + 1) / 5f);
                K("Trim").Ellipsoid(c + q * new Vector3(side * 0.007f, 0.004f, 0.002f) * scale,
                    new Vector3(0.008f, 0.014f, 0.003f) * scale, q * Geo.Euler(0f, 0f, side * -38f), 10, 8);
            }
            K("Enamel").Ball(z, 0.006f * scale, 10, 8);
        }

        void Harness(float side)
        {
            Leaf("Extra", b.Waist - 0.04f, side * -42f, CollarLine - 0.015f, side * 48f, 0.011f, 0.038f, 1f, 1f);
            var p = OnTorso(b.Bust - 0.075f, side * 8f, 0.044f);
            K("Metal").Box(p, new Vector3(0.03f, 0.026f, 0.006f), Geo.Euler(0f, 0f, side * -29f));
            K("Extra").Box(p + Vector3.forward * 0.004f, new Vector3(0.018f, 0.014f, 0.004f), Geo.Euler(0f, 0f, side * -29f));
        }
    }
}
