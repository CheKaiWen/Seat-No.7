using UnityEngine;

namespace SeatSeven
{
    /// <summary>
    /// Small maths helpers written in plain C#, so the model builders can also run outside Unity
    /// (the offline preview tool). Unity's own Quaternion.Euler and colour parsing call into the
    /// engine and are not available there.
    /// </summary>
    public static class Geo
    {
        public static Color Hex(string hex)
        {
            int start = hex.StartsWith("#") ? 1 : 0;
            int Byte(int i) => System.Convert.ToInt32(hex.Substring(start + i * 2, 2), 16);
            float a = hex.Length - start >= 8 ? Byte(3) / 255f : 1f;
            return new Color(Byte(0) / 255f, Byte(1) / 255f, Byte(2) / 255f, a);
        }

        /// <summary>Same as Quaternion.Euler: turn about z, then x, then y, in degrees.</summary>
        public static Quaternion Euler(float x, float y, float z)
        {
            float rx = x * Mathf.Deg2Rad * 0.5f, ry = y * Mathf.Deg2Rad * 0.5f, rz = z * Mathf.Deg2Rad * 0.5f;
            var qx = new Quaternion(Mathf.Sin(rx), 0f, 0f, Mathf.Cos(rx));
            var qy = new Quaternion(0f, Mathf.Sin(ry), 0f, Mathf.Cos(ry));
            var qz = new Quaternion(0f, 0f, Mathf.Sin(rz), Mathf.Cos(rz));
            return qy * qx * qz;
        }

        /// <summary>Same as Quaternion.LookRotation: z along forward, y as close to up as it can be.</summary>
        public static Quaternion Look(Vector3 forward, Vector3 up)
        {
            var f = forward.normalized;
            var r = Vector3.Cross(up, f);
            if (r.sqrMagnitude < 1e-8f) r = Vector3.Cross(Mathf.Abs(f.y) > 0.9f ? Vector3.forward : Vector3.up, f);
            r = r.normalized;
            var u = Vector3.Cross(f, r);
            return FromBasis(r, u, f);
        }

        public static Quaternion Look(Vector3 forward) => Look(forward, Vector3.up);

        /// <summary>The rotation that maps x, y and z onto three perpendicular unit vectors.</summary>
        public static Quaternion FromBasis(Vector3 r, Vector3 u, Vector3 f)
        {
            float trace = r.x + u.y + f.z;
            if (trace > 0f)
            {
                float s = Mathf.Sqrt(trace + 1f) * 2f;
                return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, 0.25f * s);
            }
            if (r.x > u.y && r.x > f.z)
            {
                float s = Mathf.Sqrt(1f + r.x - u.y - f.z) * 2f;
                return new Quaternion(0.25f * s, (u.x + r.y) / s, (f.x + r.z) / s, (u.z - f.y) / s);
            }
            if (u.y > f.z)
            {
                float s = Mathf.Sqrt(1f + u.y - r.x - f.z) * 2f;
                return new Quaternion((u.x + r.y) / s, 0.25f * s, (f.y + u.z) / s, (f.x - r.z) / s);
            }
            else
            {
                float s = Mathf.Sqrt(1f + f.z - r.x - u.y) * 2f;
                return new Quaternion((f.x + r.z) / s, (f.y + u.z) / s, 0.25f * s, (r.y - u.x) / s);
            }
        }

        /// <summary>A unit vector from a compass heading (0 is +z, 90 is +x) and an elevation, in degrees.</summary>
        public static Vector3 Dir(float yaw, float pitch)
        {
            float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(y) * Mathf.Cos(p), Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p));
        }

        /// <summary>The colour made darker (v below 1) or lighter, keeping alpha.</summary>
        public static Color Tone(Color c, float v) => new Color(Mathf.Clamp01(c.r * v), Mathf.Clamp01(c.g * v), Mathf.Clamp01(c.b * v), c.a);

        public static Color Mix(Color a, Color b, float t) => new Color(
            a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>A bell curve: 1 at centre, falling to almost nothing at about two widths away.</summary>
        public static float Bell(float x, float centre, float width)
        {
            float k = (x - centre) / width;
            return Mathf.Exp(-k * k);
        }

        public static Vector3 Bezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }
    }
}
