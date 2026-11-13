using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    public enum Icon { Suitcase, Lamp, Moon, Snow, Heart, Star, StarHollow, Check, Cross, Tall, Seven, Dot, Lock, Glow, Round, Ring, Ticket, Swirl, Bolt, Arrow }

    /// <summary>
    /// Draws the game's icons from signed distance shapes at startup, so there is no art to import.
    /// Icons are white on transparent; UI Images tint them.
    /// </summary>
    public static class IconArt
    {
        const int IconSize = 96;
        const int RoundSize = 64;
        const int RoundRadius = 22;

        static readonly Dictionary<Icon, Sprite> Sprites = new Dictionary<Icon, Sprite>();

        public static Sprite Get(Icon icon)
        {
            if (Sprites.TryGetValue(icon, out var sprite) && sprite != null) return sprite;

            if (icon == Icon.Round) sprite = MakeRound();
            else if (icon == Icon.Glow) sprite = MakeGlow();
            else sprite = MakeIcon(icon);

            Sprites[icon] = sprite;
            return sprite;
        }

        static Sprite MakeIcon(Icon icon)
        {
            var texture = NewTexture(IconSize);
            var pixels = new Color32[IconSize * IconSize];
            float pixel = 2f / IconSize;
            for (int y = 0; y < IconSize; y++)
                for (int x = 0; x < IconSize; x++)
                {
                    var p = new Vector2((x + 0.5f) / IconSize * 2f - 1f, (y + 0.5f) / IconSize * 2f - 1f);
                    float d = Distance(icon, p);
                    float alpha = Mathf.Clamp01(0.5f - d / pixel);
                    pixels[y * IconSize + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, IconSize, IconSize), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>A rounded square for nine-sliced panels and buttons.</summary>
        static Sprite MakeRound()
        {
            var texture = NewTexture(RoundSize);
            var pixels = new Color32[RoundSize * RoundSize];
            float half = RoundSize / 2f;
            for (int y = 0; y < RoundSize; y++)
                for (int x = 0; x < RoundSize; x++)
                {
                    var p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float d = Box(p, Vector2.zero, new Vector2(half, half), RoundRadius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    pixels[y * RoundSize + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            var border = new Vector4(RoundRadius + 2, RoundRadius + 2, RoundRadius + 2, RoundRadius + 2);
            return Sprite.Create(texture, new Rect(0, 0, RoundSize, RoundSize), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
        }

        /// <summary>A soft round glow.</summary>
        static Sprite MakeGlow()
        {
            var texture = NewTexture(IconSize);
            var pixels = new Color32[IconSize * IconSize];
            for (int y = 0; y < IconSize; y++)
                for (int x = 0; x < IconSize; x++)
                {
                    var p = new Vector2((x + 0.5f) / IconSize * 2f - 1f, (y + 0.5f) / IconSize * 2f - 1f);
                    float alpha = Mathf.Clamp01(1f - p.magnitude);
                    alpha = alpha * alpha * (3f - 2f * alpha);
                    pixels[y * IconSize + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, IconSize, IconSize), new Vector2(0.5f, 0.5f), 100f);
        }

        static Texture2D NewTexture(int size) => new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };

        static float Distance(Icon icon, Vector2 p)
        {
            switch (icon)
            {
                case Icon.Suitcase:
                {
                    float body = Box(p, new Vector2(0f, -0.18f), new Vector2(0.82f, 0.56f), 0.16f);
                    body = Mathf.Max(body, -Segment(p, new Vector2(-0.42f, -0.62f), new Vector2(-0.42f, 0.26f), 0.07f));
                    body = Mathf.Max(body, -Segment(p, new Vector2(0.42f, -0.62f), new Vector2(0.42f, 0.26f), 0.07f));
                    float handle = Mathf.Abs(Box(p, new Vector2(0f, 0.5f), new Vector2(0.32f, 0.24f), 0.14f)) - 0.08f;
                    handle = Mathf.Max(handle, -(p.y - 0.36f));
                    return Mathf.Min(body, handle);
                }
                case Icon.Lamp:
                {
                    float cord = Segment(p, new Vector2(0f, 0.95f), new Vector2(0f, 0.3f), 0.06f);
                    float shade = Mathf.Max(Circle(p, new Vector2(0f, -0.12f), 0.72f), -(p.y + 0.12f));
                    float bulb = Circle(p, new Vector2(0f, -0.32f), 0.26f);
                    return Mathf.Min(cord, Mathf.Min(shade, bulb));
                }
                case Icon.Moon:
                    return Mathf.Max(Circle(p, Vector2.zero, 0.78f), -Circle(p, new Vector2(0.42f, 0.3f), 0.62f));

                case Icon.Snow:
                {
                    float d = 10f;
                    for (int arm = 0; arm < 6; arm++)
                    {
                        float angle = arm * Mathf.PI / 3f + Mathf.PI / 2f;
                        var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        var side = new Vector2(-dir.y, dir.x);
                        d = Mathf.Min(d, Segment(p, Vector2.zero, dir * 0.86f, 0.075f));
                        var tick = dir * 0.5f;
                        d = Mathf.Min(d, Segment(p, tick, tick + (dir + side) * 0.22f, 0.06f));
                        d = Mathf.Min(d, Segment(p, tick, tick + (dir - side) * 0.22f, 0.06f));
                    }
                    return d;
                }
                case Icon.Heart:
                    return Heart((p - new Vector2(0f, -0.82f)) / 1.62f) * 1.62f;

                case Icon.Star:
                    return Star5(p - new Vector2(0f, -0.05f), 0.9f, 0.45f);

                case Icon.StarHollow:
                    return Mathf.Abs(Star5(p - new Vector2(0f, -0.05f), 0.82f, 0.45f)) - 0.07f;

                case Icon.Check:
                    return Mathf.Min(Segment(p, new Vector2(-0.62f, 0.02f), new Vector2(-0.16f, -0.46f), 0.14f),
                        Segment(p, new Vector2(-0.16f, -0.46f), new Vector2(0.66f, 0.52f), 0.14f));

                case Icon.Cross:
                    return Mathf.Min(Segment(p, new Vector2(-0.56f, -0.56f), new Vector2(0.56f, 0.56f), 0.14f),
                        Segment(p, new Vector2(-0.56f, 0.56f), new Vector2(0.56f, -0.56f), 0.14f));

                case Icon.Tall:
                {
                    float shaft = Segment(p, new Vector2(0f, -0.78f), new Vector2(0f, 0.4f), 0.11f);
                    float head = Triangle(p, new Vector2(-0.46f, 0.3f), new Vector2(0.46f, 0.3f), new Vector2(0f, 0.92f));
                    float foot = Segment(p, new Vector2(-0.42f, -0.82f), new Vector2(0.42f, -0.82f), 0.09f);
                    return Mathf.Min(shaft, Mathf.Min(head, foot));
                }
                case Icon.Seven:
                    return Mathf.Min(Segment(p, new Vector2(-0.48f, 0.68f), new Vector2(0.5f, 0.68f), 0.15f),
                        Segment(p, new Vector2(0.5f, 0.68f), new Vector2(-0.08f, -0.78f), 0.15f));

                case Icon.Dot:
                    return Circle(p, Vector2.zero, 0.5f);

                case Icon.Ring:
                    return Mathf.Abs(Circle(p, Vector2.zero, 0.78f)) - 0.12f;

                case Icon.Ticket:
                {
                    float body = Box(p, Vector2.zero, new Vector2(0.9f, 0.56f), 0.1f);
                    body = Mathf.Max(body, -Circle(p, new Vector2(-0.9f, 0f), 0.2f));
                    body = Mathf.Max(body, -Circle(p, new Vector2(0.9f, 0f), 0.2f));
                    for (int i = -2; i <= 2; i++)
                        body = Mathf.Max(body, -Circle(p, new Vector2(0.42f, i * 0.2f), 0.05f));
                    return body;
                }
                case Icon.Swirl:
                {
                    float angle = Mathf.Atan2(p.y, p.x);
                    float outer = Mathf.Abs(Circle(p, Vector2.zero, 0.7f)) - 0.1f;
                    if (angle > 1.8f && angle < 3.0f) outer = 1f;
                    float inner = Mathf.Abs(Circle(p, new Vector2(0.08f, 0.02f), 0.36f)) - 0.1f;
                    if (angle < -0.4f && angle > -1.6f) inner = 1f;
                    float dot = Circle(p, new Vector2(0.1f, 0.04f), 0.11f);
                    return Mathf.Min(outer, Mathf.Min(inner, dot));
                }
                case Icon.Bolt:
                    return Mathf.Min(
                        Triangle(p, new Vector2(-0.05f, 0.98f), new Vector2(-0.6f, -0.08f), new Vector2(0.18f, -0.08f)),
                        Triangle(p, new Vector2(-0.18f, 0.12f), new Vector2(0.6f, 0.12f), new Vector2(0.06f, -0.98f)));
                case Icon.Arrow:
                    return Mathf.Min(Segment(p, new Vector2(-0.78f, 0f), new Vector2(0.2f, 0f), 0.15f),
                        Triangle(p, new Vector2(0.08f, 0.55f), new Vector2(0.08f, -0.55f), new Vector2(0.9f, 0f)));
                case Icon.Lock:
                {
                    float body = Box(p, new Vector2(0f, -0.3f), new Vector2(0.62f, 0.48f), 0.12f);
                    float shackle = Mathf.Abs(Box(p, new Vector2(0f, 0.3f), new Vector2(0.36f, 0.42f), 0.36f)) - 0.1f;
                    return Mathf.Min(body, Mathf.Max(shackle, -(p.y - 0.1f)));
                }
            }
            return 1f;
        }

        static float Circle(Vector2 p, Vector2 center, float radius) => (p - center).magnitude - radius;

        static float Box(Vector2 p, Vector2 center, Vector2 half, float radius)
        {
            var q = new Vector2(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)) - half + new Vector2(radius, radius);
            var outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - radius;
        }

        static float Triangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
            Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            var d = Vector2.Min(Vector2.Min(
                    new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        static float Star5(Vector2 p, float r, float rf)
        {
            var k1 = new Vector2(0.809016994375f, -0.587785252292f);
            var k2 = new Vector2(-k1.x, k1.y);
            p.x = Mathf.Abs(p.x);
            p -= 2f * Mathf.Max(Vector2.Dot(k1, p), 0f) * k1;
            p -= 2f * Mathf.Max(Vector2.Dot(k2, p), 0f) * k2;
            p.x = Mathf.Abs(p.x);
            p.y -= r;
            var ba = rf * new Vector2(-k1.y, k1.x) - new Vector2(0f, 1f);
            float h = Mathf.Clamp(Vector2.Dot(p, ba) / Vector2.Dot(ba, ba), 0f, r);
            return (p - ba * h).magnitude * Mathf.Sign(p.y * ba.x - p.x * ba.y);
        }

        static float Heart(Vector2 p)
        {
            p.x = Mathf.Abs(p.x);
            if (p.y + p.x > 1f)
                return (p - new Vector2(0.25f, 0.75f)).magnitude - Mathf.Sqrt(2f) / 4f;
            float a = (p - new Vector2(0f, 1f)).sqrMagnitude;
            float m = 0.5f * Mathf.Max(p.x + p.y, 0f);
            float b = (p - new Vector2(m, m)).sqrMagnitude;
            return Mathf.Sqrt(Mathf.Min(a, b)) * Mathf.Sign(p.x - p.y);
        }
    }
}
