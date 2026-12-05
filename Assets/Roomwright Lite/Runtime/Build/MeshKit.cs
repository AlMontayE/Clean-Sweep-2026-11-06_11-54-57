using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roomwright.Lite
{
    /// <summary>
    /// Collects boxes, quads and cylinders into one mesh with a submesh per <see cref="SurfaceStyle"/>. UVs are planar in
    /// metres divided by each surface's tile size, so textures keep the same scale everywhere and line up across pieces.
    /// </summary>
    internal sealed class MeshKit
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<SurfaceStyle> surfaces = new List<SurfaceStyle>();
        readonly List<List<int>> tris = new List<List<int>>();
        readonly Dictionary<SurfaceStyle, int> channel = new Dictionary<SurfaceStyle, int>();

        public int VertexCount => v.Count;
        public bool Empty => v.Count == 0;

        int Channel(SurfaceStyle s)
        {
            if (channel.TryGetValue(s, out int c)) return c;
            c = surfaces.Count;
            surfaces.Add(s);
            tris.Add(new List<int>());
            channel[s] = c;
            return c;
        }

        /// <summary>
        /// A box from min to max. The surfaces are given per face in the order +x, -x, +y, -y, +z, -z; a null entry leaves
        /// that face out.
        /// </summary>
        public void Box(Vector3 min, Vector3 max, SurfaceStyle px, SurfaceStyle nx, SurfaceStyle py, SurfaceStyle ny, SurfaceStyle pz, SurfaceStyle nz)
        {
            var c = (min + max) * 0.5f;
            var e = (max - min) * 0.5f;
            if (e.x <= 1e-5f || e.y <= 1e-5f || e.z <= 1e-5f) return;
            if (px != null) Face(c + Vector3.right * e.x, Vector3.right, Vector3.forward * e.z, Vector3.up * e.y, px);
            if (nx != null) Face(c - Vector3.right * e.x, Vector3.left, Vector3.back * e.z, Vector3.up * e.y, nx);
            if (py != null) Face(c + Vector3.up * e.y, Vector3.up, Vector3.right * e.x, Vector3.forward * e.z, py);
            if (ny != null) Face(c - Vector3.up * e.y, Vector3.down, Vector3.left * e.x, Vector3.forward * e.z, ny);
            if (pz != null) Face(c + Vector3.forward * e.z, Vector3.forward, Vector3.left * e.x, Vector3.up * e.y, pz);
            if (nz != null) Face(c - Vector3.forward * e.z, Vector3.back, Vector3.right * e.x, Vector3.up * e.y, nz);
        }

        /// <summary>A box with the same surface on every face.</summary>
        public void Box(Vector3 min, Vector3 max, SurfaceStyle all) => Box(min, max, all, all, all, all, all, all);

        /// <summary>A horizontal rectangle at height y facing up (or down).</summary>
        public void Horizontal(float x0, float z0, float x1, float z1, float y, bool up, SurfaceStyle s)
        {
            if (x1 - x0 < 1e-5f || z1 - z0 < 1e-5f) return;
            var c = new Vector3((x0 + x1) * 0.5f, y, (z0 + z1) * 0.5f);
            var ux = Vector3.right * (x1 - x0) * 0.5f;
            var wz = Vector3.forward * (z1 - z0) * 0.5f;
            if (up) Face(c, Vector3.up, ux, wz, s);
            else Face(c, Vector3.down, -ux, wz, s);
        }

        /// <summary>A quad from four corners (in order around the outline) facing <paramref name="normal"/>.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, SurfaceStyle s)
        {
            int ch = Channel(s);
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int k = 0; k < 4; k++) { n.Add(normal); uv.Add(UV(v[i + k], normal, s)); }
            var t = tris[ch];
            // Unity shows the side Cross(b - a, c - a) points to
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0f) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
            else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
        }

        /// <summary>A triangle facing <paramref name="normal"/>, with planar UVs like the boxes.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, SurfaceStyle s)
        {
            int ch = Channel(s);
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            for (int k = 0; k < 3; k++) { n.Add(normal); uv.Add(UV(v[i + k], normal, s)); }
            var t = tris[ch];
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0f) { t.Add(i); t.Add(i + 1); t.Add(i + 2); }
            else { t.Add(i); t.Add(i + 2); t.Add(i + 1); }
        }

        // a quad centred on c spanning +-u and +-w, facing normal
        void Face(Vector3 c, Vector3 normal, Vector3 u, Vector3 w, SurfaceStyle s)
        {
            int ch = Channel(s);
            int i = v.Count;
            var p0 = c - u - w; var p1 = c + u - w; var p2 = c + u + w; var p3 = c - u + w;
            v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
            for (int k = 0; k < 4; k++) n.Add(normal);
            uv.Add(UV(p0, normal, s)); uv.Add(UV(p1, normal, s)); uv.Add(UV(p2, normal, s)); uv.Add(UV(p3, normal, s));
            var t = tris[ch];
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p3 - p0), normal) > 0f) { t.Add(i); t.Add(i + 1); t.Add(i + 3); t.Add(i + 1); t.Add(i + 2); t.Add(i + 3); }
            else { t.Add(i); t.Add(i + 3); t.Add(i + 1); t.Add(i + 1); t.Add(i + 3); t.Add(i + 2); }
        }

        static Vector2 UV(Vector3 p, Vector3 normal, SurfaceStyle s)
        {
            float k = 1f / Mathf.Max(0.01f, s.tileMetres);
            if (Mathf.Abs(normal.y) > 0.5f) return new Vector2(p.x, p.z) * k;
            if (Mathf.Abs(normal.x) > Mathf.Abs(normal.z)) return new Vector2(normal.x > 0 ? -p.z : p.z, p.y) * k;
            return new Vector2(normal.z > 0 ? p.x : -p.x, p.y) * k;
        }

        /// <summary>A box with its 12 edges cut at 45 degrees (flat-shaded bevels catch the light like real furniture edges).</summary>
        public void Chamfer(Vector3 min, Vector3 max, float bevel, SurfaceStyle s)
        {
            var c = (min + max) * 0.5f;
            var e = (max - min) * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(e.x, Mathf.Min(e.y, e.z)) * 0.45f);
            if (b < 0.001f) { Box(min, max, s); return; }
            // P: a corner point on the face perpendicular to axis 'face', inset by b along the other two axes
            Vector3 P(int sx, int sy, int sz, int face) => c + new Vector3(sx * (e.x - (face == 0 ? 0 : b)), sy * (e.y - (face == 1 ? 0 : b)), sz * (e.z - (face == 2 ? 0 : b)));
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                Quad(P(sgn, -1, -1, 0), P(sgn, 1, -1, 0), P(sgn, 1, 1, 0), P(sgn, -1, 1, 0), new Vector3(sgn, 0, 0), s);
                Quad(P(-1, sgn, -1, 1), P(1, sgn, -1, 1), P(1, sgn, 1, 1), P(-1, sgn, 1, 1), new Vector3(0, sgn, 0), s);
                Quad(P(-1, -1, sgn, 2), P(1, -1, sgn, 2), P(1, 1, sgn, 2), P(-1, 1, sgn, 2), new Vector3(0, 0, sgn), s);
            }
            for (int a = -1; a <= 1; a += 2)
                for (int d = -1; d <= 1; d += 2)
                {
                    Quad(P(a, d, -1, 0), P(a, d, 1, 0), P(a, d, 1, 1), P(a, d, -1, 1), new Vector3(a, d, 0).normalized, s);
                    Quad(P(a, -1, d, 0), P(a, 1, d, 0), P(a, 1, d, 2), P(a, -1, d, 2), new Vector3(a, 0, d).normalized, s);
                    Quad(P(-1, a, d, 1), P(1, a, d, 1), P(1, a, d, 2), P(-1, a, d, 2), new Vector3(0, a, d).normalized, s);
                }
            for (int i = 0; i < 8; i++)
            {
                int sx = (i & 1) == 0 ? -1 : 1, sy = (i & 2) == 0 ? -1 : 1, sz = (i & 4) == 0 ? -1 : 1;
                Tri(P(sx, sy, sz, 0), P(sx, sy, sz, 1), P(sx, sy, sz, 2), new Vector3(sx, sy, sz).normalized, s);
            }
        }

        /// <summary>A smooth cylinder from a to b (caps optional).</summary>
        public void Cylinder(Vector3 a, Vector3 b, float radius, int segments, SurfaceStyle s, bool caps = true)
        {
            var axis = b - a;
            float len = axis.magnitude;
            if (len < 1e-5f || radius < 1e-5f) return;
            axis /= len;
            var u = Mathf.Abs(axis.y) < 0.95f ? Vector3.Cross(axis, Vector3.up).normalized : Vector3.right;
            var w = Vector3.Cross(axis, u);
            int ch = Channel(s);
            var t = tris[ch];
            int start = v.Count;
            float tile = Mathf.Max(0.01f, s.tileMetres);
            for (int i = 0; i <= segments; i++)
            {
                float ang = i * Mathf.PI * 2f / segments;
                var dir = u * Mathf.Cos(ang) + w * Mathf.Sin(ang);
                v.Add(a + dir * radius); n.Add(dir); uv.Add(new Vector2(i / (float)segments * 2f * Mathf.PI * radius, 0f) / tile);
                v.Add(b + dir * radius); n.Add(dir); uv.Add(new Vector2(i / (float)segments * 2f * Mathf.PI * radius, len) / tile);
            }
            for (int i = 0; i < segments; i++)
            {
                int p = start + i * 2;
                AddOriented(t, p, p + 2, p + 3, n[p]);
                AddOriented(t, p, p + 3, p + 1, n[p]);
            }
            if (!caps) return;
            for (int end = 0; end < 2; end++)
            {
                var centre = end == 0 ? a : b;
                var normal = end == 0 ? -axis : axis;
                int ci = v.Count;
                v.Add(centre); n.Add(normal); uv.Add(Vector2.zero);
                for (int i = 0; i <= segments; i++)
                {
                    float ang = i * Mathf.PI * 2f / segments;
                    var dir = u * Mathf.Cos(ang) + w * Mathf.Sin(ang);
                    v.Add(centre + dir * radius); n.Add(normal); uv.Add(new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius / tile);
                }
                for (int i = 0; i < segments; i++) AddOriented(t, ci, ci + 1 + i, ci + 2 + i, normal);
            }
        }

        void AddOriented(List<int> t, int a, int b, int c, Vector3 normal)
        {
            if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), normal) >= 0f) { t.Add(a); t.Add(b); t.Add(c); }
            else { t.Add(a); t.Add(c); t.Add(b); }
        }

        /// <summary>Copies another kit's geometry in, moved by <paramref name="offset"/> and turned by <paramref name="rotation"/>.</summary>
        public void Append(MeshKit other, Vector3 offset, Quaternion rotation)
        {
            for (int c = 0; c < other.surfaces.Count; c++)
            {
                int ch = Channel(other.surfaces[c]);
                var dst = tris[ch];
                var map = new Dictionary<int, int>();
                foreach (int idx in other.tris[c])
                {
                    if (!map.TryGetValue(idx, out int ni))
                    {
                        ni = v.Count;
                        map[idx] = ni;
                        v.Add(rotation * other.v[idx] + offset); n.Add(rotation * other.n[idx]); uv.Add(other.uv[idx]);
                    }
                    dst.Add(ni);
                }
            }
        }

        /// <summary>Builds the mesh and lists the surface of each submesh.</summary>
        public Mesh ToMesh(string name, out SurfaceStyle[] submeshSurfaces)
        {
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            var used = new List<SurfaceStyle>();
            int sub = 0;
            for (int c = 0; c < tris.Count; c++) if (tris[c].Count > 0) sub++;
            m.subMeshCount = sub;
            sub = 0;
            for (int c = 0; c < tris.Count; c++)
            {
                if (tris[c].Count == 0) continue;
                m.SetTriangles(tris[c], sub++, false);
                used.Add(surfaces[c]);
            }
            m.RecalculateBounds();
            m.RecalculateTangents();
            submeshSurfaces = used.ToArray();
            return m;
        }
    }
}
