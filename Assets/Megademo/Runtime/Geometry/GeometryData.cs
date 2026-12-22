using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Megademo
{
    /// Engine-neutral intermediate mesh. Triangles are clockwise when seen from outside (Unity convention).
    public sealed class GeometryData
    {
        public readonly List<Vector3> pos = new List<Vector3>(), nrm = new List<Vector3>();
        public readonly List<Vector4> uv0 = new List<Vector4>(), uv1 = new List<Vector4>();
        public readonly List<Color> col = new List<Color>();
        public readonly List<int> idx = new List<int>();
        public int VertexCount => pos.Count; public int TriangleCount => idx.Count / 3;

        public int Add(Vector3 p, Vector3 n, Vector4 a, Vector4 b = default, Color c = default) { pos.Add(p); nrm.Add(n); uv0.Add(a); uv1.Add(b); col.Add(c); return pos.Count - 1; }
        public void Tri(int a, int b, int c) { idx.Add(a); idx.Add(b); idx.Add(c); }
        /// a,b,c,d clockwise seen from outside.
        public void QuadIdx(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 uvA, Vector4 uvB, Vector4 uvC, Vector4 uvD, Vector4 u1 = default, Color color = default)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            QuadIdx(Add(a, n, uvA, u1, color), Add(b, n, uvB, u1, color), Add(c, n, uvC, u1, color), Add(d, n, uvD, u1, color));
        }
        public void Box(Vector3 c, Vector3 size, Quaternion q, Vector4 u1 = default, Color color = default, bool bottom = true)
        {
            Vector3 h = size * 0.5f; Vector3 P(float x, float y, float z) => c + q * new Vector3(x * h.x, y * h.y, z * h.z);
            void F(Vector3 a, Vector3 b, Vector3 d, Vector3 e, float w, float t) => Quad(a, b, d, e, new Vector4(0, 0), new Vector4(0, t), new Vector4(w, t), new Vector4(w, 0), u1, color);
            F(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), size.x, size.y); F(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), size.x, size.y);
            F(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), size.z, size.y); F(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), size.z, size.y);
            F(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), size.x, size.z); if (bottom) F(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), size.x, size.z);
        }

        /// Parametric surface S(u,v) on an nu x nv grid. Returns first vertex index.
        public int Surface(int nu, int nv, Func<int, float> mapU, Func<int, float> mapV, Func<float, float, Vector3> f, Func<float, float, Vector4> uv, Func<float, float, Vector4> u1 = null, Color color = default)
        {
            int o = pos.Count;
            for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++) { float u = mapU(i), v = mapV(j); Add(f(u, v), Vector3.up, uv(u, v), u1 != null ? u1(u, v) : default, color); }
            for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) { int a = o + i * (nv + 1) + j, b = a + nv + 1; TriIfValid(a, b, a + 1); TriIfValid(b, b + 1, a + 1); }
            return o;
        }
        void TriIfValid(int a, int b, int c) { if (Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]).sqrMagnitude > 1e-16f) Tri(a, b, c); }

        /// Loft closed rings (each ring: same number of points). uv0=(ring01, around01, along metres, around metres)
        public int Loft(IList<Vector3[]> rings, bool capStart, bool capEnd, Vector4 u1 = default, Color color = default)
        {
            int n = rings[0].Length, o = pos.Count; float along = 0;
            for (int i = 0; i < rings.Count; i++)
            {
                if (i > 0) along += Vector3.Distance(Centroid(rings[i]), Centroid(rings[i - 1]));
                float per = 0; for (int j = 0; j <= n; j++) { if (j > 0) per += Vector3.Distance(rings[i][j % n], rings[i][j - 1]); Add(rings[i][j % n], Vector3.up, new Vector4((float)i / (rings.Count - 1), (float)j / n, along, per), u1, color); }
            }
            for (int i = 0; i + 1 < rings.Count; i++) for (int j = 0; j < n; j++) { int a = o + i * (n + 1) + j, b = a + n + 1; TriIfValid(a, b, a + 1); TriIfValid(b, b + 1, a + 1); }
            void Cap(Vector3[] r, bool flip) { var c = Centroid(r); int ci = Add(c, Vector3.up, Vector4.zero, u1, color); int s = pos.Count; foreach (var p in r) Add(p, Vector3.up, Vector4.zero, u1, color); for (int j = 0; j < n; j++) { int a = s + j, b = s + (j + 1) % n; if ((pos[a] - pos[b]).sqrMagnitude < 1e-14f || Vector3.Cross(pos[a] - c, pos[b] - c).sqrMagnitude < 1e-16f) continue; if (flip) Tri(ci, b, a); else Tri(ci, a, b); } }
            if (capStart) Cap(rings[0], false); if (capEnd) Cap(rings[rings.Count - 1], true);
            return o;
        }
        public static Vector3 Centroid(Vector3[] r) { var c = Vector3.zero; foreach (var p in r) c += p; return c / r.Length; }

        /// Signed volume of triangles from index `first`; positive = outward under Unity's clockwise rule.
        public double SignedVolume(int first = 0) { double v = 0; for (int i = first; i < idx.Count; i += 3) v += Vector3.Dot(pos[idx[i]], Vector3.Cross(pos[idx[i + 1]], pos[idx[i + 2]])); return v / 6; }
        public void OrientOutward(int firstIndex) { if (SignedVolume(firstIndex) < 0) FlipFrom(firstIndex); }
        public void FlipFrom(int firstIndex) { for (int i = firstIndex; i < idx.Count; i += 3) (idx[i + 1], idx[i + 2]) = (idx[i + 2], idx[i + 1]); }

        /// Area weighted smooth normals; vertices sharing a position (seams, poles) are welded. creaseDeg<180 splits hard edges by not blending.
        public void SmoothNormals(int firstVertex = 0, int firstIndex = 0, float weld = 1e-4f)
        {
            var map = new Dictionary<Vector3Int, int>(); var rep = new int[pos.Count - firstVertex]; var acc = new Vector3[pos.Count - firstVertex];
            for (int i = firstVertex; i < pos.Count; i++) { var k = Vector3Int.RoundToInt(pos[i] / weld); if (!map.TryGetValue(k, out int r)) map[k] = r = i - firstVertex; rep[i - firstVertex] = r; }
            for (int i = firstIndex; i < idx.Count; i += 3) { int a = idx[i], b = idx[i + 1], c = idx[i + 2]; var n = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]); acc[rep[a - firstVertex]] += n; acc[rep[b - firstVertex]] += n; acc[rep[c - firstVertex]] += n; }
            for (int i = firstVertex; i < pos.Count; i++) { var n = acc[rep[i - firstVertex]]; double m = System.Math.Sqrt((double)n.x * n.x + (double)n.y * n.y + (double)n.z * n.z); /* Vector3.normalized returns zero below 1e-5 */ nrm[i] = m > 1e-14 ? new Vector3((float)(n.x / m), (float)(n.y / m), (float)(n.z / m)) : Vector3.up; }
        }
        public void Append(GeometryData g, Matrix4x4 m) { int o = pos.Count; for (int i = 0; i < g.pos.Count; i++) Add(m.MultiplyPoint3x4(g.pos[i]), m.MultiplyVector(g.nrm[i]).normalized, g.uv0[i], g.uv1[i], g.col[i]); foreach (int i in g.idx) idx.Add(i + o); }

        public sealed class Report { public int vertices, triangles, nonFinite, badIndex, degenerate, badNormal, invertedNormal, openEdges; public bool Ok => nonFinite == 0 && badIndex == 0 && degenerate == 0 && badNormal == 0; public override string ToString() => $"v={vertices} t={triangles} nonFinite={nonFinite} badIndex={badIndex} degenerate={degenerate} badNormal={badNormal} inverted={invertedNormal} openEdges={openEdges}"; }
        public Report Validate(bool topology = true)
        {
            var r = new Report { vertices = pos.Count, triangles = idx.Count / 3 };
            bool Fin(Vector3 v) => !(float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z));
            for (int i = 0; i < pos.Count; i++) { if (!Fin(pos[i]) || !Fin(uv0[i])) r.nonFinite++; if (!Fin(nrm[i]) || Mathf.Abs(nrm[i].magnitude - 1) > 0.01f) r.badNormal++; }
            var edges = new Dictionary<(Vector3Int, Vector3Int), int>();
            for (int i = 0; i < idx.Count; i += 3)
            {
                int a = idx[i], b = idx[i + 1], c = idx[i + 2]; if (a < 0 || b < 0 || c < 0 || a >= pos.Count || b >= pos.Count || c >= pos.Count) { r.badIndex++; continue; }
                var n = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]); if (n.sqrMagnitude < 1e-18f) { r.degenerate++; continue; }
                if (Vector3.Dot(n, nrm[a] + nrm[b] + nrm[c]) < 0) r.invertedNormal++;
                if (topology) { Vector3Int K(int k) => Vector3Int.RoundToInt(pos[k] * 10000); void E(int x, int y) { var p = K(x); var q = K(y); if (p == q) return; bool sw = p.x != q.x ? p.x > q.x : p.y != q.y ? p.y > q.y : p.z > q.z; var key = sw ? (q, p) : (p, q); edges.TryGetValue(key, out int v); edges[key] = v + (sw ? -1 : 1); } E(a, b); E(b, c); E(c, a); }
            }
            foreach (var e in edges.Values) if (e != 0) r.openEdges++;
            return r;
        }
        /// HDRP attributes are float2, so a float4 stream occupies two channels: n and n + 2.
        static void Split(Mesh m, int ch, List<Vector4> d) { var a = new Vector2[d.Count]; var b = new Vector2[d.Count]; for (int i = 0; i < a.Length; i++) { a[i] = new Vector2(d[i].x, d[i].y); b[i] = new Vector2(d[i].z, d[i].w); } m.SetUVs(ch, a); m.SetUVs(ch + 2, b); }
        public Mesh ToMesh(string name, bool keepReadable = false)
        {
            var m = new Mesh { name = name, indexFormat = pos.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16, hideFlags = HideFlags.HideAndDontSave };
            m.SetVertices(pos); m.SetNormals(nrm); Split(m, 0, uv0); Split(m, 1, uv1); m.SetColors(col);
            var tan = new List<Vector4>(pos.Count); foreach (var n in nrm) { var t = Vector3.Cross(Mathf.Abs(n.y) < 0.99f ? Vector3.up : Vector3.right, n).normalized; tan.Add(new Vector4(t.x, t.y, t.z, 1)); }
            m.SetTangents(tan); m.SetTriangles(idx, 0); m.RecalculateBounds(); m.UploadMeshData(!keepReadable); return m;
        }
    }

    public static class Curves
    {
        /// Monotone cubic (Fritsch-Carlson): never overshoots, so radii stay positive.
        public static float Pchip(float[] x, float[] y, float t)
        {
            int n = x.Length; if (t <= x[0]) return y[0]; if (t >= x[n - 1]) return y[n - 1];
            int i = 0; while (t > x[i + 1]) i++;
            float D(int k) { if (k <= 0 || k >= n - 1) { int a = k <= 0 ? 0 : n - 2; return (y[a + 1] - y[a]) / (x[a + 1] - x[a]); } float h0 = x[k] - x[k - 1], h1 = x[k + 1] - x[k], d0 = (y[k] - y[k - 1]) / h0, d1 = (y[k + 1] - y[k]) / h1; if (d0 * d1 <= 0) return 0; float w0 = 2 * h1 + h0, w1 = h1 + 2 * h0; return (w0 + w1) / (w0 / d0 + w1 / d1); }
            float h = x[i + 1] - x[i], u = (t - x[i]) / h, u2 = u * u, u3 = u2 * u;
            return y[i] * (2 * u3 - 3 * u2 + 1) + D(i) * h * (u3 - 2 * u2 + u) + y[i + 1] * (3 * u2 - 2 * u3) + D(i + 1) * h * (u3 - u2);
        }
    }

    public struct SurfaceSample { public Vector3 position; public float part; public Vector3 normal; public float seed; public Vector4 uv; }
    public static class SurfaceSampler
    {
        /// Area-proportional sampling through the cumulative triangle area table.
        public static SurfaceSample[] Sample(GeometryData g, int count, ref Unity.Mathematics.Random rng, Func<Vector3, float, bool> reject = null)
        {
            var cum = new double[g.TriangleCount]; double total = 0;
            for (int i = 0; i < cum.Length; i++) { int k = i * 3; total += Vector3.Cross(g.pos[g.idx[k + 1]] - g.pos[g.idx[k]], g.pos[g.idx[k + 2]] - g.pos[g.idx[k]]).magnitude; cum[i] = total; }
            var r = new SurfaceSample[count]; int guard = count * 4;
            for (int i = 0; i < count; i++)
            {
                int t = Array.BinarySearch(cum, rng.NextDouble() * total); if (t < 0) t = ~t; t = Mathf.Min(t, cum.Length - 1);
                float a = rng.NextFloat(), b = rng.NextFloat(); if (a + b > 1) { a = 1 - a; b = 1 - b; }
                int i0 = g.idx[t * 3], i1 = g.idx[t * 3 + 1], i2 = g.idx[t * 3 + 2]; float c = 1 - a - b;
                var s = new SurfaceSample { position = g.pos[i0] * c + g.pos[i1] * a + g.pos[i2] * b, normal = (g.nrm[i0] * c + g.nrm[i1] * a + g.nrm[i2] * b).normalized, part = g.uv1[i0].x, seed = rng.NextFloat(), uv = g.uv0[i0] * c + g.uv0[i1] * a + g.uv0[i2] * b };
                if (reject != null && guard-- > 0 && reject(s.position, s.part)) { i--; continue; }
                r[i] = s;
            }
            return r;
        }
    }
}
