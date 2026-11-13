using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    public enum Face { Normal, Blink, Happy, Shock, Pain, Sad, Dizzy, Angry }

    public enum EyeShape { Round, Big, Sharp, Sleepy }

    [Flags]
    public enum FaceMark { None = 0, Mustache = 1, Stubble = 2, Freckles = 4, Wrinkles = 8 }

    /// <summary>How one character's face is drawn.</summary>
    public sealed class FaceStyle
    {
        public Color Skin = Make.Hex("FBE3D3");
        public Color Eyes = Make.Hex("5B3A2E");
        public Color Brows = Make.Hex("4A2E26");
        public Color Lash = Make.Hex("2A1C22");
        public Color Mouth = Make.Hex("A3474A");
        public Color MarkColor = Color.white;
        public bool Female;
        public EyeShape Shape = EyeShape.Round;
        public FaceMark Marks;
    }

    /// <summary>
    /// Paints anime faces into the head texture: big eyes with a two-tone iris, a pupil and two
    /// highlights, a bold upper lash line, brows, a small mouth and blush. The texture covers the
    /// front of the head; the head mesh maps yaw and pitch to it (see UV).
    /// </summary>
    public static class FacePainter
    {
        public const float YawSpan = 124f;
        public const float PitchLow = -55f;
        public const float PitchHigh = 38f;
        const int Size = 256;
        const float Aspect = YawSpan / (PitchHigh - PitchLow);

        static readonly Dictionary<(string, Face), Texture2D> Cache = new Dictionary<(string, Face), Texture2D>();

        /// <summary>Where a direction on the head lands on the face texture (clamped at the edges).</summary>
        public static Vector2 UV(float yawDegrees, float pitchDegrees) =>
            new Vector2(Mathf.Clamp01(0.5f + yawDegrees / YawSpan), Mathf.Clamp01((pitchDegrees - PitchLow) / (PitchHigh - PitchLow)));

        /// <summary>The yaw and pitch of a feature drawn at face-space point q.</summary>
        public static Vector2 Angles(Vector2 q) => new Vector2(q.x / Aspect * YawSpan, (q.y + 0.5f) * (PitchHigh - PitchLow) + PitchLow);

        public static Vector2 EyeCentre(FaceStyle style) => new Vector2(style.Shape == EyeShape.Big ? 0.2f : 0.215f, style.Shape == EyeShape.Big ? -0.05f : -0.03f);

        public static Texture2D Get(string id, FaceStyle style, Face face)
        {
            if (Cache.TryGetValue((id, face), out var texture) && texture != null) return texture;
            texture = Paint(style, face);
            texture.name = id + " " + face;
            Cache[(id, face)] = texture;
            return texture;
        }

        static Texture2D Paint(FaceStyle style, Face face)
        {
            var pixels = new Color32[Size * Size];
            float px = 1.4f / Size;
            var eye = EyeCentre(style);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var q = new Vector2(((x + 0.5f) / Size - 0.5f) * Aspect, (y + 0.5f) / Size - 0.5f);
                    var c = style.Skin;
                    Marks(style, q, ref c, px, face);
                    Blush(style, q, ref c, face);
                    float side = q.x < 0f ? -1f : 1f;
                    // Eye-local space, mirrored so +x always points to the outer corner.
                    var e = new Vector2((q.x - side * eye.x) * side, q.y - eye.y);
                    var world = new Vector2(q.x - side * eye.x, q.y - eye.y);
                    Eye(style, face, e, world, ref c, px);
                    Brow(style, face, new Vector2((q.x - side * (eye.x - 0.005f)) * side, q.y - (eye.y + EyeSize(style).y + 0.055f)), ref c, px);
                    Mouth(style, face, new Vector2(q.x, q.y + 0.25f + (style.Shape == EyeShape.Big ? 0.01f : 0f)), ref c, px);
                    pixels[y * Size + x] = c;
                }
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 2,
            };
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return texture;
        }

        // ---------------------------------------------------------------- Features

        static Vector2 EyeSize(FaceStyle style)
        {
            switch (style.Shape)
            {
                case EyeShape.Big: return new Vector2(0.105f, 0.135f);
                case EyeShape.Sharp: return new Vector2(0.105f, 0.092f);
                case EyeShape.Sleepy: return new Vector2(0.098f, 0.088f);
                default: return style.Female ? new Vector2(0.098f, 0.12f) : new Vector2(0.095f, 0.105f);
            }
        }

        static void Eye(FaceStyle style, Face face, Vector2 e, Vector2 world, ref Color c, float px)
        {
            var r = EyeSize(style);
            if (Mathf.Abs(e.x) > r.x * 1.6f || Mathf.Abs(e.y) > r.y * 1.6f) return;
            float lashWidth = style.Female ? 0.019f : 0.014f;

            switch (face)
            {
                case Face.Blink:
                {
                    // Lid closed: a soft curve like the lower lid.
                    float line = Mathf.Abs(e.y - (-r.y * 0.25f + 1.7f * e.x * e.x / r.x)) - lashWidth * 0.55f;
                    line = Mathf.Max(line, Mathf.Abs(e.x) - r.x * 1.02f);
                    Over(ref c, style.Lash, Cover(line, px));
                    if (style.Female) Over(ref c, style.Lash, Cover(Segment(e, new Vector2(r.x * 0.9f, -r.y * 0.25f + 1.7f * r.x * 0.81f), new Vector2(r.x * 1.2f, -r.y * 0.05f)) - 0.008f, px));
                    return;
                }
                case Face.Happy:
                {
                    float arc = Mathf.Abs((e - new Vector2(0f, -r.y * 0.45f)).magnitude - r.x * 0.85f) - lashWidth * 0.6f;
                    arc = Mathf.Max(arc, -(e.y + r.y * 0.25f));
                    Over(ref c, style.Lash, Cover(arc, px));
                    return;
                }
                case Face.Pain:
                {
                    float a = Segment(e, new Vector2(r.x * 0.75f, r.y * 0.5f), new Vector2(-r.x * 0.55f, 0f));
                    float b = Segment(e, new Vector2(-r.x * 0.55f, 0f), new Vector2(r.x * 0.75f, -r.y * 0.5f));
                    Over(ref c, style.Lash, Cover(Mathf.Min(a, b) - lashWidth * 0.55f, px));
                    return;
                }
                case Face.Dizzy:
                {
                    float ring1 = Mathf.Abs(e.magnitude - r.x * 0.78f) - 0.009f;
                    float ring2 = Mathf.Abs((e - new Vector2(0.01f, 0.005f)).magnitude - r.x * 0.42f) - 0.009f;
                    float dot = (e - new Vector2(0.015f, 0.01f)).magnitude - 0.014f;
                    Over(ref c, style.Lash, Cover(Mathf.Min(ring1, Mathf.Min(ring2, dot)), px));
                    return;
                }
            }

            // Open eye.
            var size = face == Face.Shock ? r * new Vector2(1.04f, 1.1f) : r;
            float white = Ellipse(e, size);
            // Upper lid: sad droops it, angry slants it down at the inner corner, sleepy eyes are half shut.
            float lid = size.y * 2f;
            if (face == Face.Sad) lid = size.y * 0.35f - e.x * 0.25f;
            else if (face == Face.Angry) lid = size.y * 0.45f + e.x * 0.45f;
            else if (style.Shape == EyeShape.Sleepy) lid = size.y * 0.55f;
            float open = Mathf.Max(white, e.y - lid);

            var sclera = Color.Lerp(new Color(0.99f, 0.98f, 1f), style.Skin * 0.82f, Mathf.Clamp01((e.y - (Mathf.Min(lid, size.y) - size.y * 0.55f)) / (size.y * 0.5f)));
            Over(ref c, sclera, Cover(open, px));

            float irisScale = face == Face.Shock ? 0.48f : 1f;
            var irisR = new Vector2(size.x * 0.8f, size.y * 0.9f) * irisScale;
            var irisC = new Vector2(0f, face == Face.Shock ? -0.005f : -size.y * 0.1f);
            float iris = Ellipse(e - irisC, irisR);
            float inside = Mathf.Max(iris, open);
            float shade = Mathf.Clamp01((e.y - irisC.y) / (irisR.y * 2f) + 0.5f);
            var irisColour = Color.Lerp(style.Eyes * 1.3f + new Color(0.12f, 0.12f, 0.12f), style.Eyes * 0.38f, shade);
            if (iris > -0.012f * irisScale) irisColour *= 0.62f;
            irisColour.a = 1f;
            Over(ref c, irisColour, Cover(inside, px));

            float pupil = Ellipse(e - irisC - new Vector2(0f, 0.004f), new Vector2(irisR.x * 0.42f, irisR.y * 0.5f));
            var pupilColour = style.Eyes * 0.18f;
            pupilColour.a = 1f;
            Over(ref c, pupilColour, Cover(Mathf.Max(pupil, open), px));

            // A glow at the bottom of the iris.
            float glow = Ellipse(e - irisC - new Vector2(0f, -irisR.y * 0.55f), new Vector2(irisR.x * 0.7f, irisR.y * 0.3f));
            var glowColour = Color.Lerp(style.Eyes, Color.white, 0.55f);
            Over(ref c, glowColour, Cover(Mathf.Max(glow, open), px) * 0.6f);

            // Highlights sit on the same side in both eyes, as if lit from one window.
            float h1 = (world - new Vector2(-0.032f * irisScale, size.y * 0.38f)).magnitude - 0.027f * Mathf.Max(irisScale, 0.7f);
            float h2 = (world - new Vector2(0.03f * irisScale, -size.y * 0.42f)).magnitude - 0.012f;
            Over(ref c, Color.white, Cover(Mathf.Max(Mathf.Min(h1, h2), open), px));

            // The bold upper lash, thicker towards the outer corner.
            float topEdge = Mathf.Max(Mathf.Abs(Mathf.Max(white, e.y - lid)) - lashWidth * (0.55f + 0.6f * Mathf.Clamp01(e.x / size.x + 0.3f)), -(e.y - Mathf.Min(lid, size.y) * 0.05f + size.y * 0.25f));
            Over(ref c, style.Lash, Cover(topEdge, px));
            if (face != Face.Shock)
            {
                float flick = Segment(e, new Vector2(size.x * 0.82f, size.y * 0.3f), new Vector2(size.x * 1.28f, size.y * (style.Female ? 0.62f : 0.45f))) - (style.Female ? 0.011f : 0.007f);
                if (Mathf.Min(lid, size.y) > size.y * 0.5f) Over(ref c, style.Lash, Cover(flick, px));
            }
            // A light lower lash on the outer half.
            float lower = Mathf.Max(Mathf.Abs(white) - 0.0045f, Mathf.Max(e.y + size.y * 0.35f, -e.x - size.x * 0.1f));
            Over(ref c, Color.Lerp(style.Lash, style.Skin, 0.4f), Cover(lower, px));
        }

        static void Brow(FaceStyle style, Face face, Vector2 b, ref Color c, float px)
        {
            if (Mathf.Abs(b.x) > 0.12f || Mathf.Abs(b.y) > 0.08f) return;
            float tilt = face == Face.Sad || face == Face.Pain ? -0.38f : face == Face.Angry ? 0.5f : 0f;
            float lift = face == Face.Shock || face == Face.Happy ? 0.022f : 0f;
            float curve = lift + tilt * b.x - 1.6f * b.x * b.x;
            float thick = (style.Female ? 0.008f : 0.012f) * Mathf.Lerp(1.15f, 0.55f, Mathf.Clamp01((b.x + 0.07f) / 0.14f));
            if ((style.Marks & FaceMark.Mustache) != 0) thick *= 1.5f;
            float d = Mathf.Max(Mathf.Abs(b.y - curve) - thick, Mathf.Abs(b.x) - 0.07f);
            Over(ref c, style.Brows, Cover(d, px));
        }

        static void Mouth(FaceStyle style, Face face, Vector2 m, ref Color c, float px)
        {
            if (Mathf.Abs(m.x) > 0.1f || Mathf.Abs(m.y) > 0.09f) return;
            var dark = style.Mouth * 0.62f;
            dark.a = 1f;
            switch (face)
            {
                case Face.Happy:
                {
                    // Open "D" smile with a tongue.
                    float open = Mathf.Max(Ellipse(m - new Vector2(0f, 0.012f), new Vector2(0.06f, 0.05f)), m.y - 0.012f);
                    Over(ref c, dark, Cover(open, px));
                    float tongue = Mathf.Max((m - new Vector2(0f, -0.04f)).magnitude - 0.028f, open);
                    Over(ref c, Color.Lerp(style.Mouth, Color.white, 0.35f), Cover(tongue, px));
                    return;
                }
                case Face.Shock:
                {
                    float o = Ellipse(m, new Vector2(0.026f, 0.034f));
                    Over(ref c, dark, Cover(o, px));
                    return;
                }
                case Face.Angry:
                {
                    float shout = Ellipse(m - new Vector2(0f, -0.004f), new Vector2(0.036f, 0.022f));
                    Over(ref c, dark, Cover(shout, px));
                    return;
                }
                case Face.Pain:
                {
                    float teeth = RoundBox(m, new Vector2(0.05f, 0.017f), 0.012f);
                    Over(ref c, Color.white, Cover(teeth, px));
                    Over(ref c, dark, Cover(Mathf.Abs(teeth) - 0.004f, px));
                    Over(ref c, dark, Cover(Mathf.Max(Mathf.Abs(m.y) - 0.0025f, teeth), px));
                    return;
                }
                case Face.Dizzy:
                {
                    float wave = Mathf.Max(Mathf.Abs(m.y - 0.008f * Mathf.Sin(m.x * 110f)) - 0.0045f, Mathf.Abs(m.x) - 0.05f);
                    Over(ref c, dark, Cover(wave, px));
                    return;
                }
                case Face.Sad:
                {
                    float frown = Mathf.Max(Mathf.Abs(m.y - (0.012f - 3f * m.x * m.x)) - 0.0045f, Mathf.Abs(m.x) - 0.035f);
                    Over(ref c, dark, Cover(frown, px));
                    return;
                }
                default:
                {
                    float smile = Mathf.Max(Mathf.Abs(m.y - (-0.004f + 3.4f * m.x * m.x)) - 0.0045f, Mathf.Abs(m.x) - 0.038f);
                    Over(ref c, dark, Cover(smile, px));
                    return;
                }
            }
        }

        static void Blush(FaceStyle style, Vector2 q, ref Color c, Face face)
        {
            var p = new Vector2(Mathf.Abs(q.x) - 0.27f, q.y + 0.145f);
            if (Mathf.Abs(p.x) > 0.12f || Mathf.Abs(p.y) > 0.08f) return;
            float d = Ellipse(p, new Vector2(0.075f, 0.034f));
            float strength = face == Face.Happy ? 0.5f : face == Face.Pain || face == Face.Dizzy ? 0.15f : 0.3f;
            Over(ref c, new Color(1f, 0.55f, 0.6f), Mathf.Clamp01(-d / 0.03f) * strength);
            if (face == Face.Happy)
                for (int i = -1; i <= 1; i++)
                {
                    float hatch = Segment(p, new Vector2(i * 0.03f - 0.008f, -0.012f), new Vector2(i * 0.03f + 0.008f, 0.012f)) - 0.0035f;
                    Over(ref c, new Color(0.95f, 0.45f, 0.5f), Cover(hatch, 1.4f / Size) * 0.7f);
                }
        }

        static void Marks(FaceStyle style, Vector2 q, ref Color c, float px, Face face)
        {
            if (style.Marks == FaceMark.None) return;
            if ((style.Marks & FaceMark.Stubble) != 0)
            {
                float jaw = Ellipse(q - new Vector2(0f, -0.29f), new Vector2(0.2f, 0.11f));
                Over(ref c, style.Skin * 0.83f, Mathf.Clamp01(-jaw / 0.05f) * 0.55f);
            }
            if ((style.Marks & FaceMark.Mustache) != 0)
            {
                var m = new Vector2(Mathf.Abs(q.x) - 0.045f, q.y + 0.205f);
                float stache = Ellipse(Rotate(m, -0.25f), new Vector2(0.05f, 0.017f));
                Over(ref c, style.MarkColor, Cover(stache, px));
            }
            if ((style.Marks & FaceMark.Freckles) != 0)
            {
                var f = new Vector2(Mathf.Abs(q.x) - 0.27f, q.y + 0.12f);
                for (int i = 0; i < 3; i++)
                {
                    float dot = (f - new Vector2(-0.03f + i * 0.03f, (i % 2) * 0.015f)).magnitude - 0.0055f;
                    Over(ref c, style.Skin * 0.7f, Cover(dot, px));
                }
            }
            if ((style.Marks & FaceMark.Wrinkles) != 0)
            {
                var w = new Vector2(Mathf.Abs(q.x) - 0.33f, q.y + 0.03f);
                float line = Segment(w, new Vector2(0f, 0.005f), new Vector2(0.03f, 0.02f)) - 0.003f;
                float line2 = Segment(w, new Vector2(0f, -0.01f), new Vector2(0.03f, -0.02f)) - 0.003f;
                Over(ref c, style.Skin * 0.7f, Cover(Mathf.Min(line, line2), px));
            }
        }

        // ---------------------------------------------------------------- Shapes

        static float Cover(float d, float px) => Mathf.Clamp01(0.5f - d / px);

        static void Over(ref Color c, Color colour, float alpha)
        {
            if (alpha <= 0f) return;
            c = Color.Lerp(c, new Color(colour.r, colour.g, colour.b, 1f), alpha);
        }

        static float Ellipse(Vector2 p, Vector2 r)
        {
            float k = new Vector2(p.x / r.x, p.y / r.y).magnitude;
            return (k - 1f) * Mathf.Min(r.x, r.y);
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        static float RoundBox(Vector2 p, Vector2 half, float radius)
        {
            var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + new Vector2(radius, radius);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        static Vector2 Rotate(Vector2 p, float angle)
        {
            float s = Mathf.Sin(angle), co = Mathf.Cos(angle);
            return new Vector2(p.x * co - p.y * s, p.x * s + p.y * co);
        }
    }
}
