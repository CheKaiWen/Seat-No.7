using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    public enum Face { Normal, Blink, Happy, Shock, Pain, Sad, Dizzy, Angry }

    public enum EyeShape { Round, Big, Sharp, Sleepy, Gentle }

    [Flags]
    public enum FaceMark { None = 0, Mustache = 1, Stubble = 2, Freckles = 4, Wrinkles = 8, Mole = 16, Eyeshadow = 32 }

    /// <summary>How one character's face is drawn.</summary>
    public sealed class FaceStyle
    {
        public Color Skin = Geo.Hex("FBE3D3");
        public Color Eyes = Geo.Hex("5B3A2E");
        /// <summary>A second iris colour that the bottom of the eye fades to.</summary>
        public Color EyesLow = Geo.Hex("C98A5E");
        public Color Brows = Geo.Hex("4A2E26");
        public Color Lash = Geo.Hex("2A1C22");
        public Color Mouth = Geo.Hex("B4505A");
        public Color MarkColor = Color.white;
        public bool Female;
        public EyeShape Shape = EyeShape.Round;
        public FaceMark Marks;
    }

    /// <summary>
    /// Paints anime faces for the head texture: large eyes with a graded iris, pupil, rim and two
    /// highlights, a bold upper lash with a flick, a lid crease, fine brows, a tiny nose and mouth,
    /// blush, and the shadow the fringe casts on the forehead. The texture wraps the front of the
    /// head by angle: one unit of face space is AnglePerUnit degrees, both across and up.
    /// </summary>
    public static class FacePainter
    {
        public const float YawSpan = 130f;
        public const float PitchLow = -64f;
        public const float PitchHigh = 40f;
        public const float AnglePerUnit = PitchHigh - PitchLow;
        public const int Size = 256;
        const float Aspect = YawSpan / AnglePerUnit;

        static readonly Dictionary<(string, Face), Color32[]> PixelCache = new Dictionary<(string, Face), Color32[]>();
        static readonly Dictionary<(string, Face), Texture2D> Cache = new Dictionary<(string, Face), Texture2D>();

        /// <summary>Where a direction on the head lands on the face texture (clamped at the edges).</summary>
        public static Vector2 UV(float yawDegrees, float pitchDegrees) =>
            new Vector2(Mathf.Clamp01(0.5f + yawDegrees / YawSpan), Mathf.Clamp01((pitchDegrees - PitchLow) / AnglePerUnit));

        /// <summary>Face-space point for a yaw and pitch in degrees.</summary>
        public static Vector2 At(float yaw, float pitch) => new Vector2(yaw / AnglePerUnit, (pitch - PitchLow) / AnglePerUnit - 0.5f);

        /// <summary>Yaw and pitch, in degrees, of the centre of the right eye (+x side).</summary>
        public static Vector2 EyeAngles(FaceStyle style) =>
            style.Shape == EyeShape.Big ? new Vector2(24f, -11f) : new Vector2(23f, -9f);

        public static void Register(string id, Face face, Texture2D texture)
        {
            if (texture != null) Cache[(id, face)] = texture;
        }

        public static Texture2D Get(string id, FaceStyle style, Face face)
        {
            if (Cache.TryGetValue((id, face), out var texture) && texture != null) return texture;
            var painted = Pixels(id, style, face);
            int side = Mathf.RoundToInt(Mathf.Sqrt(painted.Length));
            texture = new Texture2D(side, side, TextureFormat.RGBA32, true)
            {
                name = id + " " + face,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
            };
            texture.SetPixels32(painted);
            texture.Apply(true);
            Cache[(id, face)] = texture;
            return texture;
        }

        /// <summary>The painted face as raw pixels, bottom row first.</summary>
        public static Color32[] Pixels(string id, FaceStyle style, Face face)
        {
            if (CharacterBuilder.Chibi) return ChibiFacePainter.Pixels(style, face);
            if (PixelCache.TryGetValue((id, face), out var cached)) return cached;
            const int size = 512;
            var pixels = new Color32[size * size];
            float px = 1.3f / size;
            var eyeAngles = EyeAngles(style);
            var eye = At(eyeAngles.x, eyeAngles.y);
            var eyeSize = EyeSize(style);
            float slant = Slant(style);
            float cs = Mathf.Cos(slant), sn = Mathf.Sin(slant);
            var shadow = SkinShade(style.Skin);
            var mouthAt = At(0f, style.Shape == EyeShape.Big ? -43f : -41.5f);

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var q = new Vector2(((x + 0.5f) / size - 0.5f) * Aspect, (y + 0.5f) / size - 0.5f);
                    var c = style.Skin;

                    // The fringe and side locks shade the forehead and temples with a crisp edge.
                    float zig = Mathf.Abs(Mathf.Repeat(q.x * 6.5f + 0.25f, 1f) - 0.5f);
                    float fringe = q.y - (0.335f - zig * 0.05f);
                    Over(ref c, shadow, Cover(-fringe, px));
                    Over(ref c, shadow, Cover(0.585f - Mathf.Abs(q.x) + (q.y + 0.1f) * 0.12f, px));
                    Over(ref c, shadow, Geo.Smooth(-0.40f, -0.5f, q.y) * 0.5f);

                    Marks(style, q, ref c, px, face, eye, eyeSize);
                    Blush(style, q, ref c, face, px);
                    Nose(style, q, ref c, px);

                    float side = q.x < 0f ? -1f : 1f;
                    var local = new Vector2((q.x - side * eye.x) * side, q.y - eye.y);
                    // Slant: lifts the outer corner for sharp eyes, lowers it for gentle ones.
                    var e = new Vector2(local.x * cs + local.y * sn, -local.x * sn + local.y * cs);
                    Eye(style, face, e, side, eyeSize, ref c, px);
                    Brow(style, face, new Vector2(local.x, local.y - (eyeSize.y + 0.062f)), ref c, px);
                    Mouth(style, face, q - mouthAt, ref c, px);
                    pixels[y * size + x] = c;
                }
            PixelCache[(id, face)] = pixels;
            return pixels;
        }

        public static Color SkinShade(Color skin) => new Color(skin.r * 0.95f, skin.g * 0.85f, skin.b * 0.84f, 1f);

        // ---------------------------------------------------------------- Eyes

        static Vector2 EyeSize(FaceStyle style)
        {
            switch (style.Shape)
            {
                case EyeShape.Big: return new Vector2(0.118f, 0.142f);
                case EyeShape.Sharp: return style.Female ? new Vector2(0.112f, 0.1f) : new Vector2(0.108f, 0.086f);
                case EyeShape.Sleepy: return new Vector2(0.106f, 0.1f);
                case EyeShape.Gentle: return new Vector2(0.108f, 0.118f);
                default: return style.Female ? new Vector2(0.108f, 0.124f) : new Vector2(0.104f, 0.102f);
            }
        }

        static float Slant(FaceStyle style)
        {
            switch (style.Shape)
            {
                case EyeShape.Sharp: return 0.16f;
                case EyeShape.Gentle: return -0.12f;
                case EyeShape.Sleepy: return -0.08f;
                default: return 0.04f;
            }
        }

        static void Eye(FaceStyle style, Face face, Vector2 e, float side, Vector2 r, ref Color c, float px)
        {
            if (Mathf.Abs(e.x) > r.x * 1.7f || Mathf.Abs(e.y) > r.y * 1.7f) return;
            float lashWidth = style.Female ? 0.016f : 0.0125f;
            var lash = style.Lash;

            switch (face)
            {
                case Face.Blink:
                {
                    float curve = -r.y * 0.35f + 1.5f * e.x * e.x / r.x;
                    float line = Mathf.Max(Mathf.Abs(e.y - curve) - lashWidth * 0.6f * (0.7f + 0.5f * Mathf.Clamp01(e.x / r.x + 0.5f)), Mathf.Abs(e.x) - r.x * 1.05f);
                    Over(ref c, lash, Cover(line, px));
                    for (int i = 0; i < 3; i++)
                    {
                        float x0 = r.x * (0.55f + i * 0.2f);
                        float y0 = -r.y * 0.35f + 1.5f * x0 * x0 / r.x;
                        Over(ref c, lash, Cover(Segment(e, new Vector2(x0, y0), new Vector2(x0 + 0.018f, y0 - 0.024f)) - 0.0045f, px));
                    }
                    return;
                }
                case Face.Happy:
                {
                    float arc = Mathf.Abs((e - new Vector2(0f, -r.y * 0.75f)).magnitude - r.x * 0.98f) - lashWidth * 0.62f;
                    arc = Mathf.Max(arc, -(e.y + r.y * 0.12f));
                    Over(ref c, lash, Cover(arc, px));
                    return;
                }
                case Face.Pain:
                {
                    float a = Segment(e, new Vector2(r.x * 0.8f, r.y * 0.5f), new Vector2(-r.x * 0.6f, 0f));
                    float b = Segment(e, new Vector2(-r.x * 0.6f, 0f), new Vector2(r.x * 0.8f, -r.y * 0.5f));
                    Over(ref c, lash, Cover(Mathf.Min(a, b) - lashWidth * 0.55f, px));
                    return;
                }
                case Face.Dizzy:
                {
                    float angle = Mathf.Atan2(e.y, e.x);
                    float radius = e.magnitude / r.x;
                    float spiral = Mathf.Abs(Mathf.Repeat(radius * 2.4f - angle / (2f * Mathf.PI), 1f) - 0.5f) * r.x / 2.4f - 0.006f;
                    spiral = Mathf.Max(spiral, e.magnitude - r.x * 0.92f);
                    Over(ref c, lash, Cover(spiral, px));
                    return;
                }
            }

            // ---- Open eye.
            var size = face == Face.Shock ? new Vector2(r.x * 1.04f, r.y * 1.1f) : r;
            // Anime eyes are flatter on top than below.
            float white = Ellipse(e, new Vector2(size.x, e.y > 0f ? size.y * 0.9f : size.y));
            float lid = size.y * 2f;
            if (face == Face.Sad) lid = size.y * 0.38f - e.x * 0.3f;
            else if (face == Face.Angry) lid = size.y * 0.42f + e.x * 0.5f;
            else if (style.Shape == EyeShape.Sleepy) lid = size.y * 0.5f;
            float open = Mathf.Max(white, e.y - lid);
            float top = Mathf.Min(lid, size.y * 0.9f);

            // White of the eye, shaded under the upper lid.
            var sclera = new Color(0.985f, 0.985f, 1f);
            var scleraShade = Geo.Mix(new Color(0.72f, 0.72f, 0.86f), style.Skin, 0.35f);
            float lidShade = Geo.Smooth(top - size.y * 0.75f, top - size.y * 0.15f, e.y);
            Over(ref c, Geo.Mix(sclera, scleraShade, lidShade), Cover(open, px));

            // Iris: tall, dark at the top under the lid, bright at the bottom.
            float scale = face == Face.Shock ? 0.5f : 1f;
            var irisR = new Vector2(size.x * 0.76f, size.y * 0.93f) * scale;
            var irisC = new Vector2(-size.x * 0.03f, face == Face.Shock ? 0f : -size.y * 0.05f);
            float iris = Ellipse(e - irisC, irisR);
            float inside = Mathf.Max(iris, open);
            float v = Mathf.Clamp01((e.y - irisC.y) / (irisR.y * 2f) + 0.5f);
            var deep = Geo.Tone(style.Eyes, 0.42f);
            var irisColour = Geo.Mix(style.EyesLow, style.Eyes, Geo.Smooth(0.05f, 0.5f, v));
            irisColour = Geo.Mix(irisColour, deep, Geo.Smooth(0.5f, 0.92f, v));
            // A darker rim keeps the iris crisp against the white.
            if (iris > -irisR.x * 0.13f) irisColour = Geo.Mix(irisColour, Geo.Tone(style.Eyes, 0.3f), 0.85f);
            Over(ref c, irisColour, Cover(inside, px));

            // Pupil, with a soft ring of the iris colour around it.
            var pupilR = new Vector2(irisR.x * 0.4f, irisR.y * 0.46f);
            var pupilC = irisC + new Vector2(0f, irisR.y * 0.06f);
            float pupil = Ellipse(e - pupilC, pupilR);
            Over(ref c, Geo.Tone(style.Eyes, 0.16f), Cover(Mathf.Max(pupil, open), px));

            // Bright crescent at the bottom of the iris.
            float crescent = Mathf.Max(Ellipse(e - irisC, irisR * 0.86f), -Ellipse(e - irisC - new Vector2(0f, irisR.y * 0.34f), new Vector2(irisR.x * 0.98f, irisR.y * 0.9f)));
            var bright = Geo.Mix(style.EyesLow, Color.white, 0.5f);
            Over(ref c, bright, Cover(Mathf.Max(crescent, open), px) * 0.85f);

            // Highlights fall on the same side of both eyes, as if lit from one window.
            var world = new Vector2(e.x * side, e.y);
            float h1 = Ellipse(Rotate(world - new Vector2(-size.x * 0.3f * scale, top - size.y * 0.52f), 0.5f), new Vector2(size.x * 0.25f, size.y * 0.15f) * Mathf.Max(scale, 0.75f));
            float h2 = (world - new Vector2(size.x * 0.3f * scale, irisC.y - irisR.y * 0.52f)).magnitude - size.x * 0.085f;
            Over(ref c, Color.white, Cover(Mathf.Max(Mathf.Min(h1, h2), open), px));

            // The bold upper lash, thicker towards the outer corner, with a flick beyond it.
            float grow = Mathf.Clamp01(e.x / size.x * 0.5f + 0.5f);
            float thick = lashWidth * (0.6f + 0.75f * grow);
            float upper = Mathf.Abs(open + thick * 0.35f) - thick;
            upper = Mathf.Max(upper, -(e.y - (top - size.y * 0.9f)));
            Over(ref c, lash, Cover(upper, px));
            if (face != Face.Shock && top > size.y * 0.45f)
            {
                var corner = new Vector2(size.x * 0.9f, size.y * 0.32f);
                float flick = Wedge(e, corner, corner + new Vector2(size.x * 0.42f, size.y * (style.Female ? 0.36f : 0.2f)), style.Female ? 0.016f : 0.011f);
                Over(ref c, lash, Cover(flick, px));
                if (style.Female)
                {
                    var second = new Vector2(size.x * 0.98f, size.y * 0.08f);
                    Over(ref c, lash, Cover(Wedge(e, second, second + new Vector2(size.x * 0.3f, size.y * 0.1f), 0.009f), px));
                }
            }
            // Lid crease: a fine line above the lash.
            float crease = Mathf.Abs(Ellipse(e - new Vector2(0f, size.y * 0.16f), new Vector2(size.x * 1.0f, size.y * 0.92f))) - 0.0032f;
            crease = Mathf.Max(crease, Mathf.Max(-(e.y - size.y * 0.75f), Mathf.Abs(e.x) - size.x * 0.62f));
            if (top > size.y * 0.6f) Over(ref c, Geo.Mix(lash, style.Skin, 0.45f), Cover(crease, px));
            // Lower lash: a light line along the outer part.
            float lower = Mathf.Max(Mathf.Abs(white) - 0.0042f, Mathf.Max(e.y + size.y * 0.3f, -e.x - size.x * 0.05f));
            Over(ref c, Geo.Mix(lash, style.Skin, 0.35f), Cover(lower, px));
        }

        static void Brow(FaceStyle style, Face face, Vector2 b, ref Color c, float px)
        {
            if (Mathf.Abs(b.x) > 0.14f || Mathf.Abs(b.y) > 0.09f) return;
            float tilt = face == Face.Sad || face == Face.Pain ? -0.42f : face == Face.Angry ? 0.55f : style.Shape == EyeShape.Sharp ? 0.12f : style.Shape == EyeShape.Gentle ? -0.1f : 0f;
            float lift = face == Face.Shock ? 0.03f : face == Face.Happy ? 0.018f : 0f;
            float curve = lift + tilt * b.x - 1.5f * b.x * b.x;
            float t = Mathf.Clamp01((b.x + 0.085f) / 0.17f);
            float thick = (style.Female ? 0.0065f : 0.0105f) * Mathf.Lerp(1.2f, 0.35f, t);
            if ((style.Marks & FaceMark.Mustache) != 0) thick *= 1.7f;
            float d = Mathf.Max(Mathf.Abs(b.y - curve) - thick, Mathf.Abs(b.x) - 0.085f);
            Over(ref c, style.Brows, Cover(d, px));
        }

        // ---------------------------------------------------------------- Nose, mouth, cheeks

        static void Nose(FaceStyle style, Vector2 q, ref Color c, float px)
        {
            var n = q - At(0f, -27.5f);
            if (Mathf.Abs(n.x) > 0.05f || Mathf.Abs(n.y) > 0.05f) return;
            var shade = Geo.Mix(SkinShade(style.Skin), Geo.Hex("B5616B"), 0.35f);
            float tick = Segment(n, new Vector2(0.006f, 0.014f), new Vector2(0.012f, -0.008f)) - 0.0045f;
            Over(ref c, shade, Cover(tick, px) * 0.9f);
            float glint = (n - new Vector2(-0.006f, 0.004f)).magnitude - 0.006f;
            Over(ref c, Color.white, Cover(glint, px) * 0.55f);
        }

        static void Mouth(FaceStyle style, Face face, Vector2 m, ref Color c, float px)
        {
            if (Mathf.Abs(m.x) > 0.11f || Mathf.Abs(m.y) > 0.1f) return;
            var line = Geo.Tone(style.Mouth, 0.6f);
            var inner = Geo.Tone(style.Mouth, 0.5f);
            switch (face)
            {
                case Face.Happy:
                {
                    float open = Mathf.Max(Ellipse(m - new Vector2(0f, 0.016f), new Vector2(0.062f, 0.058f)), m.y - 0.014f);
                    Over(ref c, inner, Cover(open, px));
                    float tongue = Mathf.Max((m - new Vector2(0f, -0.05f)).magnitude - 0.034f, open);
                    Over(ref c, Geo.Mix(style.Mouth, Color.white, 0.3f), Cover(tongue, px));
                    Over(ref c, Color.white, Cover(Mathf.Max(m.y - 0.014f, Mathf.Max(-(m.y - 0.004f), open)), px));
                    Over(ref c, line, Cover(Mathf.Abs(open) - 0.004f, px));
                    return;
                }
                case Face.Shock:
                    Over(ref c, inner, Cover(Ellipse(m - new Vector2(0f, -0.006f), new Vector2(0.024f, 0.034f)), px));
                    return;
                case Face.Angry:
                {
                    float shout = Mathf.Max(Ellipse(m - new Vector2(0f, -0.004f), new Vector2(0.046f, 0.034f)), m.y - 0.012f - Mathf.Abs(m.x) * 0.2f);
                    Over(ref c, inner, Cover(shout, px));
                    Over(ref c, Color.white, Cover(Mathf.Max(shout, -(m.y - 0.002f)), px));
                    return;
                }
                case Face.Pain:
                {
                    float wave = Mathf.Max(Mathf.Abs(m.y - 0.012f * Mathf.Sin(m.x * 95f)) - 0.0048f, Mathf.Abs(m.x) - 0.055f);
                    Over(ref c, line, Cover(wave, px));
                    return;
                }
                case Face.Dizzy:
                {
                    float o = Mathf.Abs(Ellipse(m, new Vector2(0.03f, 0.022f))) - 0.0045f;
                    Over(ref c, line, Cover(o, px));
                    return;
                }
                case Face.Sad:
                {
                    float frown = Mathf.Max(Mathf.Abs(m.y - (0.008f - 3.2f * m.x * m.x)) - 0.0046f, Mathf.Abs(m.x) - 0.034f);
                    Over(ref c, line, Cover(frown, px));
                    return;
                }
                default:
                {
                    // A small smile: a fine line that lifts at the corners, with a soft lip below.
                    float width = style.Female ? 0.036f : 0.042f;
                    float smile = Mathf.Max(Mathf.Abs(m.y - (-0.004f + 4.2f * m.x * m.x)) - Mathf.Lerp(0.0048f, 0.0026f, Mathf.Abs(m.x) / width), Mathf.Abs(m.x) - width);
                    Over(ref c, line, Cover(smile, px));
                    float lip = Ellipse(m - new Vector2(0f, -0.022f), new Vector2(0.02f, 0.006f));
                    Over(ref c, Geo.Mix(style.Skin, style.Mouth, style.Female ? 0.55f : 0.25f), Mathf.Clamp01(-lip / 0.006f) * 0.7f);
                    return;
                }
            }
        }

        static void Blush(FaceStyle style, Vector2 q, ref Color c, Face face, float px)
        {
            var p = new Vector2(Mathf.Abs(q.x), q.y) - At(31f, -23f);
            if (Mathf.Abs(p.x) > 0.14f || Mathf.Abs(p.y) > 0.09f) return;
            float d = Ellipse(p, new Vector2(0.085f, 0.04f));
            float strength = face == Face.Happy ? 0.55f : face == Face.Pain || face == Face.Dizzy ? 0.12f : style.Female || style.Shape == EyeShape.Big ? 0.34f : 0.18f;
            Over(ref c, new Color(1f, 0.52f, 0.56f), Mathf.Clamp01(-d / 0.035f) * strength);
            if (face != Face.Happy) return;
            for (int i = -1; i <= 1; i++)
            {
                float hatch = Segment(p, new Vector2(i * 0.03f - 0.008f, -0.013f), new Vector2(i * 0.03f + 0.008f, 0.013f)) - 0.0034f;
                Over(ref c, new Color(0.95f, 0.42f, 0.48f), Cover(hatch, px) * 0.75f);
            }
        }

        static void Marks(FaceStyle style, Vector2 q, ref Color c, float px, Face face, Vector2 eye, Vector2 eyeSize)
        {
            if (style.Marks == FaceMark.None) return;
            if ((style.Marks & FaceMark.Stubble) != 0)
            {
                float jaw = Ellipse(q - At(0f, -47f), new Vector2(0.21f, 0.115f));
                Over(ref c, Geo.Mix(style.Skin, style.Brows, 0.3f), Mathf.Clamp01(-jaw / 0.07f) * 0.22f);
            }
            if ((style.Marks & FaceMark.Mustache) != 0)
            {
                var m = new Vector2(Mathf.Abs(q.x) - 0.05f, q.y - At(0f, -35f).y);
                float stache = Ellipse(Rotate(m, -0.3f), new Vector2(0.058f, 0.02f));
                Over(ref c, style.MarkColor, Cover(stache, px));
                Over(ref c, Geo.Tone(style.MarkColor, 0.8f), Cover(Mathf.Abs(stache) - 0.003f, px));
            }
            if ((style.Marks & FaceMark.Freckles) != 0)
            {
                var f = new Vector2(Mathf.Abs(q.x), q.y) - At(26f, -20f);
                for (int i = 0; i < 4; i++)
                {
                    float dot = (f - new Vector2(-0.035f + i * 0.026f, (i % 2) * 0.016f - 0.006f)).magnitude - 0.0052f;
                    Over(ref c, Geo.Tone(style.Skin, 0.72f), Cover(dot, px));
                }
            }
            if ((style.Marks & FaceMark.Wrinkles) != 0)
            {
                var w = new Vector2(Mathf.Abs(q.x) - (eye.x + eyeSize.x * 1.25f), q.y - eye.y);
                float line = Segment(w, new Vector2(0f, 0.012f), new Vector2(0.034f, 0.03f)) - 0.003f;
                float line2 = Segment(w, new Vector2(0f, -0.012f), new Vector2(0.034f, -0.026f)) - 0.003f;
                var fold = new Vector2(Mathf.Abs(q.x), q.y) - At(13f, -30f);
                float line3 = Segment(fold, Vector2.zero, new Vector2(0.03f, -0.07f)) - 0.003f;
                Over(ref c, Geo.Tone(style.Skin, 0.74f), Cover(Mathf.Min(line, Mathf.Min(line2, line3)), px));
            }
            if ((style.Marks & FaceMark.Mole) != 0)
            {
                float mole = (q - (new Vector2(eye.x + 0.03f, eye.y - eyeSize.y - 0.035f))).magnitude - 0.0065f;
                Over(ref c, Geo.Tone(style.Brows, 0.8f), Cover(mole, px));
            }
            if ((style.Marks & FaceMark.Eyeshadow) != 0)
            {
                var s = new Vector2(Mathf.Abs(q.x) - eye.x, q.y - eye.y);
                float lidArea = Ellipse(s - new Vector2(eyeSize.x * 0.25f, eyeSize.y * 0.75f), new Vector2(eyeSize.x * 1.1f, eyeSize.y * 0.6f));
                Over(ref c, style.MarkColor, Mathf.Clamp01(-lidArea / 0.03f) * 0.45f);
            }
        }

        // ---------------------------------------------------------------- Shapes

        static float Cover(float d, float px) => Mathf.Clamp01(0.5f - d / px);

        static void Over(ref Color c, Color colour, float alpha)
        {
            if (alpha <= 0f) return;
            c = new Color(c.r + (colour.r - c.r) * alpha, c.g + (colour.g - c.g) * alpha, c.b + (colour.b - c.b) * alpha, 1f);
        }

        static float Ellipse(Vector2 p, Vector2 r)
        {
            float k = Mathf.Sqrt(p.x * p.x / (r.x * r.x) + p.y * p.y / (r.y * r.y));
            return (k - 1f) * Mathf.Min(r.x, r.y);
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        /// <summary>A line that is "width" thick at a and tapers to a point at b.</summary>
        static float Wedge(Vector2 p, Vector2 a, Vector2 b, float width)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - width * (1f - h);
        }

        static Vector2 Rotate(Vector2 p, float angle)
        {
            float s = Mathf.Sin(angle), co = Mathf.Cos(angle);
            return new Vector2(p.x * co - p.y * s, p.x * s + p.y * co);
        }
    }
}
