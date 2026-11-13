using UnityEngine;

namespace SeatSeven
{
    /// <summary>Clean toy faces: dot eyes, a tiny mouth and soft cheeks. No detailed anime makeup.</summary>
    public static class ChibiFacePainter
    {
        static readonly float[] Sides = { -1f, 1f };
        public static Color32[] Pixels(FaceStyle style, Face face)
        {
            const int size = 256;
            var pixels = new Color32[size * size];
            var ink = Geo.Hex("38303D");
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    Color color = style.Skin;
                    foreach (float side in Sides)
                    {
                        var e = p - new Vector2(0.5f + side * 0.17f, 0.53f);
                        float eye;
                        if (face == Face.Blink || face == Face.Happy)
                        {
                            float curve = face == Face.Happy ? 0.028f * (1f - e.x * e.x / 0.0012f) : 0f;
                            eye = Mathf.Max(Mathf.Abs(e.y - curve) - 0.007f, Mathf.Abs(e.x) - 0.035f);
                        }
                        else if (face == Face.Pain)
                        {
                            float diagonal = Mathf.Min(Mathf.Abs(e.y - e.x * 0.85f), Mathf.Abs(e.y + e.x * 0.85f));
                            eye = Mathf.Max(diagonal - 0.006f, e.magnitude - 0.04f);
                        }
                        else
                        {
                            float height = face == Face.Shock ? 0.052f : 0.038f;
                            eye = (new Vector2(e.x / 0.024f, e.y / height).magnitude - 1f) * 0.024f;
                        }
                        Paint(ref color, ink, eye);
                        var cheek = p - new Vector2(0.5f + side * 0.235f, 0.43f);
                        float blush = Mathf.Clamp01(1f - cheek.sqrMagnitude / 0.0028f) * 0.30f;
                        color = Color.Lerp(color, Geo.Hex("EE9C98"), blush);
                        if (face == Face.Angry || face == Face.Sad)
                        {
                            var b = e - Vector2.up * 0.082f;
                            float slope = face == Face.Angry ? side * 0.45f : side * -0.35f;
                            Paint(ref color, ink, Mathf.Max(Mathf.Abs(b.y - b.x * slope) - 0.006f, Mathf.Abs(b.x) - 0.04f));
                        }
                    }
                    var mouth = p - new Vector2(0.5f, 0.345f);
                    if (face == Face.Shock || face == Face.Dizzy)
                        Paint(ref color, ink, (new Vector2(mouth.x / 0.025f, mouth.y / 0.03f).magnitude - 1f) * 0.025f);
                    else
                    {
                        float curve = (face == Face.Sad ? 1f : -1f) * 0.015f * (1f - mouth.x * mouth.x / 0.0012f);
                        Paint(ref color, ink, Mathf.Max(Mathf.Abs(mouth.y - curve) - 0.005f, Mathf.Abs(mouth.x) - 0.03f));
                    }
                    pixels[y * size + x] = color;
                }
            return pixels;
        }

        static void Paint(ref Color color, Color ink, float distance) => color = Color.Lerp(color, ink, Mathf.Clamp01(0.5f - distance * 256f));
    }
}
