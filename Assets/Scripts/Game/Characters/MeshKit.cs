using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>
    /// Builds smooth meshes for the characters: ellipsoids, lofts, tapered limbs and hair strands.
    /// Each shape shares its vertices so normals come out smooth, which keeps the inverted-hull
    /// outline from cracking at seams.
    /// </summary>
    public sealed class MeshKit
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();

        public bool IsEmpty => verts.Count == 0;

        public int AddVertex(Vector3 position, Vector3 normal, Vector2 uv)
        {
            verts.Add(position);
            normals.Add(normal);
            uvs.Add(uv);
            return verts.Count - 1;
        }

        public void AddTriangle(int a, int b, int c)
        {
            tris.Add(a);
            tris.Add(b);
            tris.Add(c);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Area-weighted smooth normals for the vertices and triangles added since the marks.</summary>
        void Smooth(int firstVertex, int firstIndex)
        {
            for (int v = firstVertex; v < verts.Count; v++) normals[v] = Vector3.zero;
            for (int i = firstIndex; i < tris.Count; i += 3)
            {
                int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                var n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
                normals[a] += n;
                normals[b] += n;
                normals[c] += n;
            }
            for (int v = firstVertex; v < verts.Count; v++)
                normals[v] = normals[v].sqrMagnitude > 1e-12f ? normals[v].normalized : Vector3.up;
        }

        // ---------------------------------------------------------------- Shapes

        /// <summary>An ellipsoid. keep(direction) can drop triangles, to leave a hole such as a face opening.</summary>
        public void Ellipsoid(Vector3 centre, Vector3 radii, Quaternion turn, int lon = 18, int lat = 12, Func<Vector3, bool> keep = null)
        {
            int v0 = verts.Count, t0 = tris.Count;
            int top = AddVertex(centre + turn * new Vector3(0f, radii.y, 0f), Vector3.up, Vector2.zero);
            var dirs = new List<Vector3> { Vector3.up };
            for (int i = 1; i < lat; i++)
            {
                float phi = Mathf.PI * i / lat;
                for (int j = 0; j < lon; j++)
                {
                    float theta = 2f * Mathf.PI * j / lon;
                    var d = new Vector3(Mathf.Sin(phi) * Mathf.Sin(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Cos(theta));
                    AddVertex(centre + turn * Vector3.Scale(d, radii), d, Vector2.zero);
                    dirs.Add(d);
                }
            }
            int bottom = AddVertex(centre + turn * new Vector3(0f, -radii.y, 0f), Vector3.down, Vector2.zero);
            dirs.Add(Vector3.down);

            int Ring(int i, int j) => top + 1 + (i - 1) * lon + (j % lon);
            void Tri(int a, int b, int c)
            {
                if (keep != null)
                {
                    var mid = (dirs[a - v0] + dirs[b - v0] + dirs[c - v0]) / 3f;
                    if (!keep(mid.normalized)) return;
                }
                AddTriangle(a, b, c);
            }

            for (int j = 0; j < lon; j++) Tri(top, Ring(1, j), Ring(1, j + 1));
            for (int i = 1; i < lat - 1; i++)
                for (int j = 0; j < lon; j++)
                {
                    int a = Ring(i, j), b = Ring(i, j + 1), c = Ring(i + 1, j), d = Ring(i + 1, j + 1);
                    Tri(a, c, b);
                    Tri(b, c, d);
                }
            for (int j = 0; j < lon; j++) Tri(bottom, Ring(lat - 1, j + 1), Ring(lat - 1, j));
            Smooth(v0, t0);
        }

        public void Ball(Vector3 centre, float radius, int lon = 14, int lat = 10) =>
            Ellipsoid(centre, Vector3.one * radius, Quaternion.identity, lon, lat);

        /// <summary>
        /// Rings swept along a path. Ring i sits at centres[i], spans right[i]*radii[i].x and up[i]*radii[i].y.
        /// Closed ends get a single pole vertex.
        /// </summary>
        public void Loft(IList<Vector3> centres, IList<Vector3> right, IList<Vector3> up, IList<Vector2> radii, int sides, bool closeStart = true, bool closeEnd = true)
        {
            int v0 = verts.Count, t0 = tris.Count;
            int rings = centres.Count;
            int first = verts.Count;
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < sides; j++)
                {
                    float a = 2f * Mathf.PI * j / sides;
                    var p = centres[i] + right[i] * (Mathf.Cos(a) * radii[i].x) + up[i] * (Mathf.Sin(a) * radii[i].y);
                    AddVertex(p, Vector3.up, Vector2.zero);
                }
            int R(int i, int j) => first + i * sides + (j % sides);
            for (int i = 0; i < rings - 1; i++)
                for (int j = 0; j < sides; j++)
                {
                    AddTriangle(R(i, j), R(i, j + 1), R(i + 1, j));
                    AddTriangle(R(i, j + 1), R(i + 1, j + 1), R(i + 1, j));
                }
            if (closeStart)
            {
                var axis = (centres[0] - centres[Mathf.Min(1, rings - 1)]).normalized;
                int pole = AddVertex(centres[0] + axis * Mathf.Min(radii[0].x, radii[0].y) * 0.15f, axis, Vector2.zero);
                for (int j = 0; j < sides; j++) AddTriangle(pole, R(0, j + 1), R(0, j));
            }
            if (closeEnd)
            {
                var axis = (centres[rings - 1] - centres[Mathf.Max(0, rings - 2)]).normalized;
                int pole = AddVertex(centres[rings - 1] + axis * Mathf.Min(radii[rings - 1].x, radii[rings - 1].y) * 0.15f, axis, Vector2.zero);
                for (int j = 0; j < sides; j++) AddTriangle(pole, R(rings - 1, j), R(rings - 1, j + 1));
            }
            Smooth(v0, t0);
        }

        /// <summary>Picks two directions perpendicular to an axis, stable for any axis.</summary>
        public static void Frame(Vector3 axis, out Vector3 right, out Vector3 up, Vector3? hint = null)
        {
            var reference = hint ?? (Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up);
            right = Vector3.Cross(reference, axis).normalized;
            if (right.sqrMagnitude < 1e-6f) right = Vector3.Cross(Vector3.right, axis).normalized;
            up = Vector3.Cross(axis, right).normalized;
        }

        /// <summary>A capsule that tapers from radius ra at a to rb at b, with rounded ends.</summary>
        public void Limb(Vector3 a, Vector3 b, float ra, float rb, int sides = 12, float flatten = 1f)
        {
            var axis = (b - a).normalized;
            Frame(axis, out var right, out var up);
            var centres = new List<Vector3>();
            var rights = new List<Vector3>();
            var ups = new List<Vector3>();
            var radii = new List<Vector2>();
            void Add(Vector3 c, float r)
            {
                centres.Add(c);
                rights.Add(right);
                ups.Add(up);
                radii.Add(new Vector2(r, r * flatten));
            }
            const int capRings = 4;
            for (int k = 0; k < capRings; k++)
            {
                float phi = -Mathf.PI / 2f + (Mathf.PI / 2f) * (k + 0.5f) / capRings;
                Add(a + axis * (ra * Mathf.Sin(phi)), ra * Mathf.Cos(phi));
            }
            for (int k = 1; k < 4; k++) Add(Vector3.Lerp(a, b, k / 4f), Mathf.Lerp(ra, rb, k / 4f));
            for (int k = 0; k < capRings; k++)
            {
                float phi = (Mathf.PI / 2f) * (k + 0.5f) / capRings;
                Add(b + axis * (rb * Mathf.Sin(phi)), rb * Mathf.Cos(phi));
            }
            Loft(centres, rights, ups, radii, sides);
        }

        static Vector3 Bezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }

        /// <summary>
        /// A lock of hair: a flattened tube along a cubic curve, wide at the root and pointed at the
        /// tip. "outward" is the direction the flat face should point (away from the head).
        /// </summary>
        public void Strand(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float width, float thickness, Vector3 outward,
            int segments = 10, int sides = 8, float tipWidth = 0.04f)
        {
            var centres = new List<Vector3>();
            var rights = new List<Vector3>();
            var ups = new List<Vector3>();
            var radii = new List<Vector2>();
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                var c = Bezier(p0, p1, p2, p3, t);
                var tangent = (Bezier(p0, p1, p2, p3, Mathf.Min(1f, t + 0.02f)) - Bezier(p0, p1, p2, p3, Mathf.Max(0f, t - 0.02f))).normalized;
                var outDir = (outward - tangent * Vector3.Dot(outward, tangent)).normalized;
                if (outDir.sqrMagnitude < 1e-6f) Frame(tangent, out outDir, out _);
                // right = up x tangent keeps the winding facing outward (see Loft).
                var side = Vector3.Cross(outDir, tangent).normalized;
                // Full width near the root, then a smooth taper to a point.
                float shape = Mathf.Lerp(1f, tipWidth, Mathf.Pow(t, 1.4f)) * Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(t * 6f));
                centres.Add(c);
                rights.Add(side);
                ups.Add(outDir);
                radii.Add(new Vector2(width * shape, thickness * Mathf.Lerp(1f, 0.35f, t)));
            }
            Loft(centres, rights, ups, radii, sides);
        }

        /// <summary>
        /// Rings swept along a path with frames taken from the path itself. Each ring's x radius lies
        /// along cross(hint, tangent), so hint chooses how the ellipses are turned.
        /// </summary>
        public void Sweep(IList<Vector3> centres, IList<Vector2> radii, int sides, Vector3 hint, bool closeStart = true, bool closeEnd = true)
        {
            var rights = new List<Vector3>();
            var ups = new List<Vector3>();
            for (int i = 0; i < centres.Count; i++)
            {
                var ahead = centres[Mathf.Min(i + 1, centres.Count - 1)] - centres[Mathf.Max(i - 1, 0)];
                var tangent = ahead.normalized;
                var right = Vector3.Cross(hint, tangent).normalized;
                if (right.sqrMagnitude < 1e-6f) Frame(tangent, out right, out _);
                rights.Add(right);
                ups.Add(Vector3.Cross(tangent, right).normalized);
            }
            Loft(centres, rights, ups, radii, sides, closeStart, closeEnd);
        }

        /// <summary>A short rounded cylinder (hat crowns, buttons, discs) along an axis.</summary>
        public void Puck(Vector3 centre, Vector3 axis, float radius, float height, int sides = 18, float roundness = 0.25f)
        {
            axis = axis.normalized;
            Frame(axis, out var right, out var up);
            var centres = new List<Vector3>();
            var rights = new List<Vector3>();
            var ups = new List<Vector3>();
            var radii = new List<Vector2>();
            float h = height / 2f;
            float bevel = Mathf.Min(radius, h) * roundness;
            void Add(float y, float r)
            {
                centres.Add(centre + axis * y);
                rights.Add(right);
                ups.Add(up);
                radii.Add(new Vector2(r, r));
            }
            Add(-h, radius - bevel);
            Add(-h + bevel * 0.4f, radius - bevel * 0.2f);
            Add(-h + bevel, radius);
            Add(h - bevel, radius);
            Add(h - bevel * 0.4f, radius - bevel * 0.2f);
            Add(h, radius - bevel);
            Loft(centres, rights, ups, radii, sides);
        }
    }
}
