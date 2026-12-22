using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace Megademo
{
    /// Recursive trees. uv0=(u,v,shape,seed) uv1=(part 0 bark/1 foliage, wind weight, crown ao, height)
    public static class TreeBuilder
    {
        public static readonly string[] Species = { "spruce", "pine", "oak", "birch", "acacia", "snag" };
        public static GeometryData Build(int species, int lod)
        {
            var g = new GeometryData(); var r = Seeds.Rng(1, Species[species]);
            switch (species) { case 0: Conifer(g, ref r, lod, 17, .23f, 3.3f, 1.0f, .10f); break; case 1: Conifer(g, ref r, lod, 21, .30f, 3.9f, .75f, .42f); break; case 2: Broad(g, ref r, lod, 11.5f, .42f, 1.05f, 0); break; case 3: Broad(g, ref r, lod, 13, .20f, .62f, 1); break; case 4: Broad(g, ref r, lod, 9.5f, .30f, 1.5f, 2); break; default: Broad(g, ref r, lod, 9, .28f, .8f, 3); break; }
            return g;
        }
        static void Tube(GeometryData g, List<Vector3> p, List<float> rad, int sides, float windA, float windB, float top)
        {
            var rings = new List<Vector3[]>(); var up = Vector3.right; for (int i = 0; i < p.Count; i++) { var d = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized; var a = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized; var b = Vector3.Cross(d, a); var ring = new Vector3[sides]; for (int k = 0; k < sides; k++) { float t = k * Mathf.PI * 2 / sides; ring[k] = p[i] + (a * Mathf.Cos(t) + b * Mathf.Sin(t)) * rad[i]; } rings.Add(ring); }
            int v0 = g.pos.Count, i0 = g.idx.Count; g.Loft(rings, false, false); if (Outward(g, i0, p) < 0) g.FlipFrom(i0); g.SmoothNormals(v0, i0); for (int i = v0; i < g.pos.Count; i++) { float u = g.uv0[i].x; g.uv1[i] = new Vector4(0, Mathf.Lerp(windA, windB, u), 1, g.pos[i].y / top); }
        }
        static float Outward(GeometryData g, int i0, List<Vector3> axis) { float s = 0; for (int i = i0; i < Mathf.Min(g.idx.Count, i0 + 60); i += 3) { var a = g.pos[g.idx[i]]; var b = g.pos[g.idx[i + 1]]; var c = g.pos[g.idx[i + 2]]; var m = (a + b + c) / 3; var n = Vector3.Cross(b - a, c - a); float best = 1e9f; Vector3 q = axis[0]; for (int k = 0; k + 1 < axis.Count; k++) { var d = axis[k + 1] - axis[k]; float t = Mathf.Clamp01(Vector3.Dot(m - axis[k], d) / Mathf.Max(1e-6f, d.sqrMagnitude)); var z = axis[k] + d * t; if ((z - m).sqrMagnitude < best) { best = (z - m).sqrMagnitude; q = z; } } s += Vector3.Dot(n, m - q); } return s; }
        // Closed low-polygon crown pieces used only as shadow casters (no cut-outs, so depth is rejected early).
        static void Skirt(GeometryData g, float y0, float y1, float w, int n, float phase) { int o = g.pos.Count; var u = new Vector4(1, .3f, 1, .5f); g.Add(new Vector3(0, y1, 0), Vector3.up, Vector4.zero, u); for (int i = 0; i < n * 2; i++) { float a = phase + i * Mathf.PI / n, s = w * (i % 2 == 0 ? 1 : .62f); g.Add(new Vector3(Mathf.Cos(a) * s, y0 - (i % 2 == 0 ? .25f : 0), Mathf.Sin(a) * s), Vector3.up, Vector4.zero, u); } for (int i = 0; i < n * 2; i++) { g.idx.Add(o); g.idx.Add(o + 1 + (i + 1) % (n * 2)); g.idx.Add(o + 1 + i); } }
        static void Blob(GeometryData g, Vector3 c, float s, float H) { int o = g.pos.Count; var u = new Vector4(1, .6f, 1, .7f); foreach (var d in new[] { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.down }) g.Add(c + d * s, d, Vector4.zero, u); foreach (var i in new[] { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4, 5, 1, 2, 5, 2, 3, 5, 3, 4, 5, 4, 1 }) g.idx.Add(o + i); }
        static void Conifer(GeometryData g, ref Random r, int lod, float H, float rad, float reach, float droop, float bare)
        {
            if (lod == 3) { const int n = 6; for (int k = 0; k < 6; k++) { float a = k / 6f, b0 = Mathf.Lerp(bare + .04f, 1, a), b1 = Mathf.Lerp(bare + .04f, 1, Mathf.Min(1, a + .30f)); float w = reach * .92f * Mathf.Pow(1 - a, .8f); Skirt(g, H * b0, H * b1, w, n, k * .5f); } Tube(g, new List<Vector3> { Vector3.zero, new Vector3(0, H * .5f, 0) }, new List<float> { rad * 1.2f, rad * .6f }, 3, 0, .2f, H); return; }
            if (lod == 2) { for (int k = 0; k < 3; k++) { float a = k * Mathf.PI / 3; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var n = Vector3.Cross(Vector3.up, d); float b = H * bare * .7f; int o = g.pos.Count; Vector4 u1(float y) => new Vector4(1, y * .5f, .7f, y); g.Add(new Vector3(0, b, 0) - d * reach, Vector3.up, new Vector4(-1, 0, 3, k), u1(.1f)); g.Add(new Vector3(0, H, 0) - d * reach, Vector3.up, new Vector4(-1, 1, 3, k), u1(1)); g.Add(new Vector3(0, H, 0) + d * reach, Vector3.up, new Vector4(1, 1, 3, k), u1(1)); g.Add(new Vector3(0, b, 0) + d * reach, Vector3.up, new Vector4(1, 0, 3, k), u1(.1f)); g.QuadIdx(o, o + 1, o + 2, o + 3); } return; }
            Tube(g, new List<Vector3> { Vector3.zero, new Vector3(.05f, H * .5f, 0), new Vector3(0, H * .97f, 0) }, new List<float> { rad * 1.25f, rad * .62f, .02f }, lod == 0 ? 7 : 4, 0, .5f, H);
            int whorls = lod == 0 ? 30 : 19, per = lod == 0 ? 7 : 6;
            for (int w = 0; w < whorls; w++)
            {
                float u = (float)w / (whorls - 1), y = H * Mathf.Lerp(bare, .985f, Mathf.Pow(u, .92f)); float len = reach * Mathf.Pow(1 - u, .78f) * r.NextFloat(.82f, 1.1f) + .22f; if (bare > .3f) len *= Mathf.Lerp(.7f, 1, M.Smooth(0, .3f, u));
                for (int k = 0; k < per; k++)
                {
                    float a = (k + w * .37f + r.NextFloat(-.18f, .18f)) * Mathf.PI * 2 / per; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float l = len * r.NextFloat(.8f, 1.12f), wd = l * (lod == 0 ? .50f : .66f), rise = Mathf.Lerp(-.30f * droop, .55f, u); var side = Vector3.Cross(Vector3.up, d); int seg = lod == 0 ? 3 : 1; int o = g.pos.Count; float sd = r.NextFloat();
                    for (int s = 0; s <= seg; s++) { float q = (float)s / seg; var c = new Vector3(0, y, 0) + d * (l * q) + Vector3.up * (l * (rise * q - .28f * droop * q * q)); float ww = wd * (.55f + .45f * Mathf.Sin(q * 2.4f)); var n = (d * .55f + Vector3.up * .85f).normalized; for (int e = -1; e <= 1; e++) g.Add(c + side * (ww * e) - Vector3.up * (Mathf.Abs(e) * ww * .42f), (n + side * (e * .6f)).normalized, new Vector4(e, q, 1, sd), new Vector4(1, .35f * u + .5f * q, Mathf.Lerp(.32f, 1, q) * Mathf.Lerp(.7f, 1, u), y / H)); }
                    for (int s = 0; s < seg; s++) for (int e = 0; e < 2; e++) { int i = o + s * 3 + e; g.QuadIdx(i, i + 3, i + 4, i + 1); }
                }
            }
        }
        static void Broad(GeometryData g, ref Random r, int lod, float H, float rad, float spread, int kind)
        {
            var tips = new List<(Vector3 p, float s)>(); var saved = g; int maxDepth = kind == 3 ? 4 : 4; var crown = new Vector3(0, H * (kind == 2 ? .82f : .66f), 0); var rr = r; var sink = lod < 2 ? g : new GeometryData();
            Branch(sink, ref rr, Vector3.zero, Vector3.up, H * (kind == 1 ? .42f : kind == 2 ? .46f : .34f), rad, 0, maxDepth, spread, kind, H, tips, lod);
            if (kind == 3) return;
            if (lod == 3) { foreach (var t in tips) if (r.NextFloat() < (kind == 1 ? .16f : .20f)) Blob(g, t.p, (kind == 1 ? .95f : 1.35f) * r.NextFloat(.8f, 1.25f), H); Tube(g, new List<Vector3> { Vector3.zero, new Vector3(0, H * .45f, 0) }, new List<float> { rad * 1.2f, rad * .8f }, 3, 0, .2f, H); return; }
            if (lod == 2) { var c = Vector3.zero; foreach (var t in tips) c += t.p; c /= tips.Count; float ex = 0, ey = 0; foreach (var t in tips) { ex = Mathf.Max(ex, new Vector2(t.p.x - c.x, t.p.z - c.z).magnitude); ey = Mathf.Max(ey, Mathf.Abs(t.p.y - c.y)); } ex += .8f; ey += .8f; for (int k = 0; k < 3; k++) { float a = k * Mathf.PI / 3; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * ex; int o = g.pos.Count; void V(float x, float y) => g.Add(c + d * x + Vector3.up * (ey * y), new Vector3(d.x * x, ey * (y + .6f), d.z * x).normalized, new Vector4(x, y, 4, k), new Vector4(1, .5f, .65f + .3f * y, .5f + .5f * y)); V(-1, -1); V(-1, 1); V(1, 1); V(1, -1); g.QuadIdx(o, o + 1, o + 2, o + 3); } var ln = new List<Vector3> { Vector3.zero, c }; Tube(g, ln, new List<float> { rad, rad * .5f }, 3, 0, .2f, H); return; }
            int cards = lod == 0 ? 5 : 2; float size = (lod == 0 ? 1.0f : 1.75f) * (kind == 1 ? .8f : 1.05f);
            foreach (var t in tips) for (int k = 0; k < cards; k++)
                {
                    var n = (Vector3)math.normalize(r.NextFloat3Direction() + (float3)(Vector3.up * .5f)); var a = Vector3.Cross(n, (Vector3)r.NextFloat3Direction()).normalized; var b = Vector3.Cross(n, a); var c = t.p + (Vector3)r.NextFloat3Direction() * (size * .55f); float s = size * r.NextFloat(.7f, 1.2f); if (kind == 1) c.y -= .25f; var cn = (c - crown + Vector3.up * 1.2f).normalized; float ao = Mathf.Clamp01(.35f + .22f * (c - crown).magnitude + .25f * cn.y); int o = g.pos.Count; float sd = r.NextFloat(); void V(float x, float y) => g.Add(c + (a * x + b * y) * s, (cn * .8f + n * Mathf.Sign(Vector3.Dot(n, cn)) * .35f).normalized, new Vector4(x, y, 2, sd), new Vector4(1, .6f + .3f * y, ao, c.y / H)); V(-1, -1); V(-1, 1); V(1, 1); V(1, -1); g.QuadIdx(o, o + 1, o + 2, o + 3);
                }
        }
        static void Branch(GeometryData g, ref Random r, Vector3 p, Vector3 dir, float len, float rad, int depth, int max, float spread, int kind, float H, List<(Vector3, float)> tips, int lod)
        {
            int seg = depth == 0 ? 4 : 2; var pts = new List<Vector3> { p }; var rs = new List<float> { rad * (depth == 0 ? 1.5f : 1) }; var d = dir; float end = rad * (depth == max ? .25f : .66f);
            for (int i = 1; i <= seg; i++) { d = (d + (Vector3)r.NextFloat3Direction() * (depth == 0 ? .09f : .20f) + Vector3.up * (kind == 2 && depth > 1 ? -.02f : .07f)).normalized; p += d * (len / seg); pts.Add(p); rs.Add(Mathf.Lerp(rad, end, (float)i / seg)); }
            if (lod < 2 && !(lod == 1 && depth > 2)) Tube(g, pts, rs, depth == 0 ? (lod == 0 ? 8 : 5) : depth < 3 ? 5 : 3, depth * .16f, depth * .16f + .15f, H);
            if (depth >= max) { tips.Add((p, 1)); return; } if (depth >= max - 1 && kind != 3) tips.Add((Vector3.Lerp(pts[0], p, .6f), .8f));
            int kids = depth == 0 ? (kind == 2 ? 4 : 5) : r.NextInt(2, 4); float phase = r.NextFloat(6.28f); for (int k = 0; k < kids; k++) { float a = phase + k * Mathf.PI * 2 / kids + r.NextFloat(-.3f, .3f), s = spread * (depth == 0 ? .62f : .72f) * r.NextFloat(.75f, 1.2f); var x = Vector3.Cross(d, Mathf.Abs(d.y) < .95f ? Vector3.up : Vector3.right).normalized; var y = Vector3.Cross(d, x); var nd = (d + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * s).normalized; int at = depth == 0 ? Mathf.Clamp(seg - k % 3, 2, seg) : seg; Branch(g, ref r, pts[at], nd, len * r.NextFloat(.62f, .82f) * (depth == 0 && kind == 1 ? .8f : 1), end * .78f, depth + 1, max, spread, kind, H, tips, lod); }
            if (kind == 1 && depth == 0) Branch(g, ref r, p, Vector3.up, len * .8f, end, 1, max, spread, kind, H, tips, lod); // continuing leader
        }
    }

    /// Leaf clusters baked once into a distance field. Each mip is re-levelled so that the crown keeps its density in the distance.
    public static class LeafCards
    {
        public const int Size = 256, Variants = 8, Leaves = 24;
        public static Texture2DArray Build()
        {
            var t = new Texture2DArray(Size, Size, Variants, TextureFormat.R8, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave }; var all = new byte[Variants][][];
            System.Threading.Tasks.Parallel.For(0, Variants, v => all[v] = Mips(v)); for (int v = 0; v < Variants; v++) for (int m = 0; m < all[v].Length; m++) t.SetPixelData(all[v][m], m, v); t.Apply(false, true); return t;
        }
        static byte[][] Mips(int v)
        {
            var r = new Random((uint)(v * 7919 + 17)); var c = new float2[Leaves]; var ax = new float2[Leaves]; var wd = new float[Leaves]; for (int k = 0; k < Leaves; k++) { c[k] = (r.NextFloat2() * 2 - 1) * .82f; float a = r.NextFloat(6.283f); ax[k] = new float2(math.cos(a), math.sin(a)); wd[k] = .050f + .022f * r.NextFloat(); }
            var f = new float[Size * Size]; for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) { var q = (new float2(x, y) + .5f) / Size * 2 - 1; float best = -1; for (int k = 0; k < Leaves; k++) { var d = q - c[k]; float dx = math.dot(d, ax[k]), dy = d.y * ax[k].x - d.x * ax[k].y; if (math.abs(dx) > .34f || math.abs(dy) > .2f) continue; const float l = .165f; best = math.max(best, 1 - dx * dx / (l * l) - math.abs(dy) / wd[k] * (1 + .4f * dx / l)); } f[y * Size + x] = best; }
            int inside = 0; foreach (var z in f) if (z > 0) inside++; float cover = (float)inside / f.Length; var res = new List<byte[]>(); int n = Size;
            while (true)
            {
                var s = (float[])f.Clone(); Array.Sort(s); float level = n == Size ? 0 : s[Mathf.Clamp((int)(s.Length * (1 - cover)), 0, s.Length - 1)]; var b = new byte[n * n]; for (int i = 0; i < b.Length; i++) b[i] = (byte)Mathf.Clamp(Mathf.RoundToInt(((f[i] - level) * .5f + .5f) * 255), 0, 255); res.Add(b); if (n == 1) break;
                int h = n / 2; var g = new float[h * h]; for (int y = 0; y < h; y++) for (int x = 0; x < h; x++) g[y * h + x] = .25f * (f[y * 2 * n + x * 2] + f[y * 2 * n + x * 2 + 1] + f[(y * 2 + 1) * n + x * 2] + f[(y * 2 + 1) * n + x * 2 + 1]); f = g; n = h;
            }
            return res.ToArray();
        }
    }

    /// CPU LOD selection into one index buffer; every species x LOD pair is a single indirect draw.
    public sealed class Forest : IDisposable
    {
        public struct Tree { public Vector3 p; public float scale; public float yaw, seed, species, tint; }
        readonly Tree[] trees; readonly int[] kind; readonly GraphicsBuffer data, index; readonly int[] idx; readonly IndirectBatch[,] batches, casters; readonly Mesh[,] meshes; readonly Mesh[] proxies; readonly int[][] lists; readonly int[] counts; readonly Texture2DArray leaves; public int Visible, Triangles; public int Total => trees.Length;
        public Forest(TerrainField f, Material mat, Material solid, int target)
        {
            var list = new List<Tree>(target); var r = Seeds.Rng(1, "forest"); int guard = target * 14;
            while (list.Count < target && guard-- > 0)
            {
                float z = Mathf.Lerp(-2000, 900, Mathf.Pow(r.NextFloat(), .85f)); float x = TerrainField.ValleyX(z) + (float)(r.NextFloat(-1, 1)) * Mathf.Lerp(130, 1100, r.NextFloat() * r.NextFloat()) ; if (Mathf.Abs(x) > 2000) continue; float h = f.Height(x, z); if (h < 6 || h > 390) continue; var n = f.Normal(x, z); if (n.y < .74f + .10f * r.NextFloat()) continue;
                float cl = noise.snoise(new float2(x, z) * .007f) * .6f + noise.snoise(new float2(x, z) * .023f + 5) * .4f; if (cl < -.28f + .5f * r.NextFloat() - .15f) continue; float cold = Mathf.InverseLerp(40, 230, h) + .35f * noise.snoise(new float2(x, z) * .004f + 31); float q = r.NextFloat(); int s = q < .025f ? 5 : cold > .55f ? (q < .62f ? 0 : 1) : cold > .25f ? (q < .35f ? 0 : q < .55f ? 1 : q < .8f ? 3 : 2) : h < 20 && q < .5f ? 4 : (q < .55f ? 2 : q < .85f ? 3 : 1);
                list.Add(new Tree { p = new Vector3(x, h - .25f, z), scale = r.NextFloat(.62f, 1.28f) * Mathf.Lerp(1, .55f, Mathf.InverseLerp(230, 390, h)), yaw = r.NextFloat(6.283f), seed = r.NextFloat(), species = s, tint = r.NextFloat() });
            }
            trees = list.ToArray(); kind = Array.ConvertAll(trees, t => (int)t.species); idx = new int[Mathf.Max(1, trees.Length)]; data = new GraphicsBuffer(GraphicsBuffer.Target.Structured, idx.Length, 32); data.SetData(trees); index = new GraphicsBuffer(GraphicsBuffer.Target.Structured, idx.Length, 4);
            int S = TreeBuilder.Species.Length; batches = new IndirectBatch[S, 3]; meshes = new Mesh[S, 3]; lists = new int[S * 3][]; counts = new int[S * 3]; for (int i = 0; i < lists.Length; i++) lists[i] = new int[trees.Length];
            leaves = LeafCards.Build(); mat.SetTexture("_LeafCards", leaves); mat.SetBuffer("_Trees", data); mat.SetBuffer("_TreeIndex", index); for (int s = 0; s < S; s++) for (int l = 0; l < 3; l++) { meshes[s, l] = TreeBuilder.Build(s, l).ToMesh(TreeBuilder.Species[s] + l); batches[s, l] = new IndirectBatch(meshes[s, l], mat, 0) { motion = false, shadows = UnityEngine.Rendering.ShadowCastingMode.Off }; }
            // Near trees cast the middle mesh with its leaf cut-outs; the rest cast closed low-polygon crowns, which cost a tenth in a low sun.
            casters = new IndirectBatch[S, 2]; proxies = new Mesh[S]; for (int s = 0; s < S; s++) proxies[s] = TreeBuilder.Build(s, 3).ToMesh(TreeBuilder.Species[s] + "Caster"); solid.SetBuffer("_Trees", data); solid.SetBuffer("_TreeIndex", index); for (int s = 0; s < S; s++) for (int l = 0; l < 2; l++) casters[s, l] = new IndirectBatch(l == 0 ? meshes[s, 1] : proxies[s], l == 0 ? mat : solid, 0) { motion = false, shadows = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly };
        }
        public void Draw(Vector3 cam, Plane[] pl, float gen)
        {
            Array.Clear(counts, 0, counts.Length); int n = (int)(trees.Length * gen); Visible = Triangles = 0;
            for (int i = 0; i < n; i++) { var p = trees[i].p; float dx = p.x - cam.x, dy = p.y - cam.y, dz = p.z - cam.z, d2 = dx * dx + dy * dy + dz * dz; bool near = d2 < 80 * 80; if (!near) { bool vis = true; for (int k = 0; k < 6; k++) { var q = pl[k]; if (q.normal.x * p.x + q.normal.y * (p.y + 8) + q.normal.z * p.z + q.distance < -(d2 < 400 * 400 ? 60 : 20)) { vis = false; break; } } if (!vis) continue; } int l = d2 < 62 * 62 ? 0 : d2 < 270 * 270 ? 1 : 2; int b = kind[i] * 3 + l; lists[b][counts[b]++] = i; }
            int o = 0; for (int s = 0; s < counts.Length; s++) { if (s % 3 < 2) { var c = casters[s / 3, s % 3]; c.props.SetInteger("_InstanceBase", o); c.SetCount(s % 3 == 0 ? counts[s] : counts[s]); } if (counts[s] == 0) { batches[s / 3, s % 3].SetCount(0); continue; } Array.Copy(lists[s], 0, idx, o, counts[s]); var ba = batches[s / 3, s % 3]; ba.props.SetInteger("_InstanceBase", o); ba.SetCount(counts[s]); o += counts[s]; Triangles += ba.Triangles; } if (o > 0) index.SetData(idx, 0, 0, o); Visible = o; foreach (var b in batches) b.Draw(); foreach (var b in casters) b.Draw();
        }
        public void Dispose() { UnityEngine.Object.Destroy(leaves); data.Dispose(); index.Dispose(); foreach (var b in batches) b.Dispose(); foreach (var b in casters) b.Dispose(); foreach (var m in meshes) UnityEngine.Object.Destroy(m); foreach (var m in proxies) UnityEngine.Object.Destroy(m); }
    }
}
