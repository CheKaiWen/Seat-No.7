using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    /// <summary>Where the next shapes are placed: every vertex is scaled, turned, then moved.</summary>
    public sealed class Xf
    {
        public Vector3 P;
        public Quaternion Q = Quaternion.identity;
        public float S = 1f;

        public Vector3 Point(Vector3 v) => P + Q * (v * S);
        public Vector3 Dir(Vector3 n) => Q * n;

        public void Set(Vector3 position, Quaternion turn, float scale = 1f)
        {
            P = position;
            Q = turn;
            S = scale;
        }

        public void Reset() => Set(Vector3.zero, Quaternion.identity);
    }

    /// <summary>
    /// Builds meshes from simple shapes: boxes, cylinders, lathes, ellipsoids, lofts, sheets and
    /// hair strands. Curved shapes share their vertices so normals come out smooth, which keeps the
    /// inverted-hull outline from cracking. Everything here is plain maths, so the same builders
    /// run inside Unity and in the offline preview tool.
    /// </summary>
    public sealed class MeshKit
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> tris = new List<int>();

        /// <summary>Placement applied to everything added. Often shared by all kits of one model.</summary>
        public Xf Xf = new Xf();

        public bool IsEmpty => verts.Count == 0;
        public IReadOnlyList<Vector3> Vertices => verts;
        public IReadOnlyList<Vector3> Normals => normals;
        public IReadOnlyList<Vector2> UVs => uvs;
        public IReadOnlyList<int> Triangles => tris;

        public int AddVertex(Vector3 position, Vector3 normal, Vector2 uv)
        {
            verts.Add(Xf.Point(position));
            normals.Add(Xf.Dir(normal));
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
                normals[v] = normals[v].sqrMagnitude > 1e-14f ? normals[v].normalized : Vector3.up;
        }

        // ---------------------------------------------------------------- Hard-edged shapes

        /// <summary>A box with flat faces.</summary>
        public void Box(Vector3 centre, Vector3 size, Quaternion turn)
        {
            var h = size * 0.5f;
            Vector3 X = turn * Vector3.right, Y = turn * Vector3.up, Z = turn * Vector3.forward;
            Face(centre + X * h.x, Y * h.y, Z * h.z);
            Face(centre - X * h.x, Z * h.z, Y * h.y);
            Face(centre + Y * h.y, Z * h.z, X * h.x);
            Face(centre - Y * h.y, X * h.x, Z * h.z);
            Face(centre + Z * h.z, X * h.x, Y * h.y);
            Face(centre - Z * h.z, Y * h.y, X * h.x);
        }

        public void Box(Vector3 centre, Vector3 size) => Box(centre, size, Quaternion.identity);

        /// <summary>A box given by two opposite corners.</summary>
        public void Block(Vector3 min, Vector3 max) => Box((min + max) * 0.5f, max - min, Quaternion.identity);

        /// <summary>A flat rectangle: centre, half-extents u and v. It faces along cross(u, v).</summary>
        public void Face(Vector3 centre, Vector3 u, Vector3 v)
        {
            var n = Vector3.Cross(u, v).normalized;
            int a = AddVertex(centre - u - v, n, new Vector2(0f, 0f));
            int b = AddVertex(centre + u - v, n, new Vector2(1f, 0f));
            int c = AddVertex(centre + u + v, n, new Vector2(1f, 1f));
            int d = AddVertex(centre - u + v, n, new Vector2(0f, 1f));
            AddTriangle(a, b, c);
            AddTriangle(a, c, d);
        }

        /// <summary>A rectangle visible from both sides.</summary>
        public void Card(Vector3 centre, Vector3 u, Vector3 v)
        {
            Face(centre, u, v);
            Face(centre, v, u);
        }

        /// <summary>A cylinder or cone frustum with smooth sides and flat ends.</summary>
        public void Cylinder(Vector3 a, Vector3 b, float ra, float rb, int sides = 16, bool caps = true)
        {
            var axis = (b - a).normalized;
            Basis(axis, out var right, out var up);
            var centres = new List<Vector3> { a, b };
            var rights = new List<Vector3> { right, right };
            var ups = new List<Vector3> { up, up };
            var radii = new List<Vector2> { new Vector2(ra, ra), new Vector2(rb, rb) };
            Loft(centres, rights, ups, radii, sides, false, false);
            if (!caps) return;
            if (ra > 1e-5f) Disc(a, -axis, right, up, ra, sides);
            if (rb > 1e-5f) Disc(b, axis, right, up, rb, sides);
        }

        public void Cylinder(Vector3 a, Vector3 b, float radius, int sides = 16) => Cylinder(a, b, radius, radius, sides);

        void Disc(Vector3 centre, Vector3 normal, Vector3 right, Vector3 up, float radius, int sides)
        {
            int c = AddVertex(centre, normal, new Vector2(0.5f, 0.5f));
            int first = verts.Count;
            for (int j = 0; j < sides; j++)
            {
                float t = 2f * Mathf.PI * j / sides;
                AddVertex(centre + right * (Mathf.Cos(t) * radius) + up * (Mathf.Sin(t) * radius), normal, Vector2.zero);
            }
            bool flip = Vector3.Dot(Vector3.Cross(right, up), normal) < 0f;
            for (int j = 0; j < sides; j++)
            {
                int p = first + j, q = first + (j + 1) % sides;
                if (flip) AddTriangle(c, q, p);
                else AddTriangle(c, p, q);
            }
        }

        /// <summary>
        /// A surface of revolution about an axis. The profile lists (radius, height along the axis)
        /// from one end to the other. Repeat a point to get a hard edge there.
        /// </summary>
        public void Lathe(Vector3 origin, Vector3 axis, IList<Vector2> profile, int sides = 20, bool capStart = true, bool capEnd = true)
        {
            axis = axis.normalized;
            Basis(axis, out var right, out var up);
            int start = 0;
            for (int i = 1; i <= profile.Count; i++)
            {
                bool hard = i == profile.Count || (profile[i] - profile[i - 1]).sqrMagnitude < 1e-10f;
                if (!hard) continue;
                if (i - start >= 2)
                {
                    var centres = new List<Vector3>();
                    var rights = new List<Vector3>();
                    var ups = new List<Vector3>();
                    var radii = new List<Vector2>();
                    for (int k = start; k < i; k++)
                    {
                        centres.Add(origin + axis * profile[k].y);
                        rights.Add(right);
                        ups.Add(up);
                        radii.Add(new Vector2(profile[k].x, profile[k].x));
                    }
                    Loft(centres, rights, ups, radii, sides, false, false);
                }
                start = i;
            }
            var first = profile[0];
            var last = profile[profile.Count - 1];
            float direction = Mathf.Sign(last.y - first.y);
            if (direction == 0f) direction = 1f;
            if (capStart && first.x > 1e-5f) Disc(origin + axis * first.y, -axis * direction, right, up, first.x, sides);
            if (capEnd && last.x > 1e-5f) Disc(origin + axis * last.y, axis * direction, right, up, last.x, sides);
        }

        // ---------------------------------------------------------------- Smooth shapes

        /// <summary>An ellipsoid. keep(direction) can drop triangles, to leave an opening.</summary>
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

        public void Ellipsoid(Vector3 centre, Vector3 radii) => Ellipsoid(centre, radii, Quaternion.identity);

        public void Ball(Vector3 centre, float radius, int lon = 14, int lat = 10) =>
            Ellipsoid(centre, Vector3.one * radius, Quaternion.identity, lon, lat);

        /// <summary>
        /// Rings swept along a path. Ring i sits at centres[i], spans right[i]*radii[i].x and up[i]*radii[i].y.
        /// Closed ends get a pole vertex. ripple(ring, angle) can scale the radius, for pleats and folds.
        /// </summary>
        public void Loft(IList<Vector3> centres, IList<Vector3> right, IList<Vector3> up, IList<Vector2> radii, int sides,
            bool closeStart = true, bool closeEnd = true, Func<int, float, float> ripple = null, bool inside = false)
        {
            if (inside)
            {
                // The same tube seen from within: mirror each ring so the winding turns over.
                var mirrored = new List<Vector3>();
                foreach (var r in right) mirrored.Add(-r);
                Loft(centres, mirrored, up, radii, sides, false, false, ripple == null ? null : (Func<int, float, float>)((i, a) => ripple(i, Mathf.PI - a)));
                return;
            }
            int v0 = verts.Count, t0 = tris.Count;
            int rings = centres.Count;
            int first = verts.Count;
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < sides; j++)
                {
                    float a = 2f * Mathf.PI * j / sides;
                    float k = ripple != null ? ripple(i, a) : 1f;
                    var p = centres[i] + right[i] * (Mathf.Cos(a) * radii[i].x * k) + up[i] * (Mathf.Sin(a) * radii[i].y * k);
                    AddVertex(p, Vector3.up, new Vector2((float)j / sides, (float)i / Mathf.Max(1, rings - 1)));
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
        public static void Basis(Vector3 axis, out Vector3 right, out Vector3 up, Vector3? hint = null)
        {
            var reference = hint ?? (Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up);
            right = Vector3.Cross(reference, axis).normalized;
            if (right.sqrMagnitude < 1e-6f) right = Vector3.Cross(Vector3.right, axis).normalized;
            up = Vector3.Cross(axis, right).normalized;
        }

        /// <summary>
        /// Rings swept along a path with frames taken from the path itself. Each ring's x radius lies
        /// along cross(hint, tangent), so hint chooses how the ellipses are turned.
        /// </summary>
        public void Sweep(IList<Vector3> centres, IList<Vector2> radii, int sides, Vector3 hint, bool closeStart = true, bool closeEnd = true,
            Func<int, float, float> ripple = null, bool inside = false)
        {
            var rights = new List<Vector3>();
            var ups = new List<Vector3>();
            for (int i = 0; i < centres.Count; i++)
            {
                var ahead = centres[Mathf.Min(i + 1, centres.Count - 1)] - centres[Mathf.Max(i - 1, 0)];
                var tangent = ahead.normalized;
                var right = Vector3.Cross(hint, tangent).normalized;
                if (right.sqrMagnitude < 1e-6f) Basis(tangent, out right, out _);
                rights.Add(right);
                ups.Add(Vector3.Cross(tangent, right).normalized);
            }
            Loft(centres, rights, ups, radii, sides, closeStart, closeEnd, ripple, inside);
        }

        /// <summary>A capsule that tapers from radius ra at a to rb at b, with rounded ends.</summary>
        public void Limb(Vector3 a, Vector3 b, float ra, float rb, int sides = 12, float flatten = 1f, Vector3? flatAxis = null)
        {
            var axis = (b - a).normalized;
            // With a hint, "up" (the flattened direction) is the part of the hint square to the axis.
            Basis(axis, out var right, out var up, flatAxis);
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

        /// <summary>
        /// A lock of hair or a leaf of cloth: a flattened tube along a cubic curve. "outward" is the
        /// way the flat face points. Width follows a profile: rootWidth at the start, full by 20% of
        /// the way along, then tapering to tipWidth with the given power (higher keeps it wide longer).
        /// </summary>
        public void Strand(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float width, float thickness, Vector3 outward,
            int segments = 10, int sides = 8, float tipWidth = 0.04f, float rootWidth = 0.75f, float taper = 1.4f)
        {
            var centres = new List<Vector3>();
            var rights = new List<Vector3>();
            var ups = new List<Vector3>();
            var radii = new List<Vector2>();
            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                var c = Geo.Bezier(p0, p1, p2, p3, t);
                var tangent = (Geo.Bezier(p0, p1, p2, p3, Mathf.Min(1f, t + 0.02f)) - Geo.Bezier(p0, p1, p2, p3, Mathf.Max(0f, t - 0.02f))).normalized;
                var outDir = (outward - tangent * Vector3.Dot(outward, tangent)).normalized;
                if (outDir.sqrMagnitude < 1e-6f) Basis(tangent, out outDir, out _);
                // right = up x tangent keeps the winding facing outward (see Loft).
                var side = Vector3.Cross(outDir, tangent).normalized;
                float shape = Mathf.Lerp(1f, tipWidth, Mathf.Pow(t, taper)) * Mathf.Lerp(rootWidth, 1f, Mathf.Clamp01(t * 5f));
                centres.Add(c);
                rights.Add(side);
                ups.Add(outDir);
                radii.Add(new Vector2(width * shape, thickness * Mathf.Lerp(1f, 0.35f, t) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(t * 5f))));
            }
            Loft(centres, rights, ups, radii, sides);
        }

        /// <summary>A short rounded cylinder (hat crowns, buttons, discs) along an axis.</summary>
        public void Puck(Vector3 centre, Vector3 axis, float radius, float height, int sides = 18, float roundness = 0.25f)
        {
            axis = axis.normalized;
            Basis(axis, out var right, out var up);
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

        /// <summary>
        /// A smooth surface from a function of (u, v), each from 0 to 1. It faces along
        /// cross(dP/du, dP/dv). wrapU joins u = 1 back to u = 0. twoSided adds the back faces.
        /// </summary>
        public void Sheet(int nu, int nv, Func<float, float, Vector3> f, bool wrapU = false, bool twoSided = false)
        {
            for (int side = 0; side < (twoSided ? 2 : 1); side++)
            {
                int v0 = verts.Count, t0 = tris.Count;
                int cols = wrapU ? nu : nu + 1;
                for (int j = 0; j <= nv; j++)
                    for (int i = 0; i < cols; i++)
                        AddVertex(f((float)i / nu, (float)j / nv), Vector3.up, new Vector2((float)i / nu, (float)j / nv));
                int At(int i, int j) => v0 + j * cols + (wrapU ? i % nu : i);
                for (int j = 0; j < nv; j++)
                    for (int i = 0; i < nu; i++)
                    {
                        int a = At(i, j), b = At(i + 1, j), c = At(i, j + 1), d = At(i + 1, j + 1);
                        if (side == 0)
                        {
                            AddTriangle(a, b, c);
                            AddTriangle(b, d, c);
                        }
                        else
                        {
                            AddTriangle(a, c, b);
                            AddTriangle(b, c, d);
                        }
                    }
                Smooth(v0, t0);
            }
        }

        /// <summary>A ring (torus) of tube radius r around an axis.</summary>
        public void Torus(Vector3 centre, Vector3 axis, float radius, float r, int segments = 24, int sides = 10, float squash = 1f)
        {
            axis = axis.normalized;
            Basis(axis, out var right, out var up);
            Sheet(segments, sides, (u, v) =>
            {
                float a = u * 2f * Mathf.PI, b = v * 2f * Mathf.PI;
                var radial = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                return centre + radial * (radius + r * Mathf.Cos(b)) + axis * (r * squash * Mathf.Sin(b));
            }, true);
        }
    }
}
