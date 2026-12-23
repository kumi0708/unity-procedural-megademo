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
            Tube(g, new List<Vector3> { Vector3.zero, new Vector3(.05f, H * .5f, 0), new Vector3(0, H * .97f, 0) }, new List<float> { rad * 1.25f, rad * .62f, .02f }, lod == 0 ? 7 : 4, 0, .5f, H);
            int whorls = lod == 0 ? 34 : 20, per = lod == 0 ? 6 : 6; bool pine = bare > .3f;
            for (int w = 0; w < whorls; w++)
            {
                float u = (float)w / (whorls - 1), y = H * Mathf.Lerp(bare, .985f, Mathf.Pow(u, .92f)); float len = reach * Mathf.Pow(1 - u, .80f) * r.NextFloat(.80f, 1.12f) + .24f; if (pine) len *= Mathf.Lerp(.7f, 1, M.Smooth(0, .3f, u));
                for (int k = 0; k < per; k++)
                {
                    float a = (k + w * .37f + r.NextFloat(-.38f, .38f)) * Mathf.PI * 2 / per, l = len * r.NextFloat(.58f, 1.16f), yy = y + r.NextFloat(-.5f, .5f) * H / whorls * 1.4f; if (r.NextFloat() < .07f) continue;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float rise = Mathf.Lerp(-.22f * droop, .62f, u * u) + r.NextFloat(-.10f, .10f), sag = Mathf.Lerp(.42f, .12f, u) * droop, lift = .20f * droop, roll = r.NextFloat(-.45f, .45f);
                    Vector3 C(float q) => new Vector3(0, yy, 0) + d * (l * q * (1 - .06f * q)) + Vector3.up * (l * (rise * q - sag * Mathf.Sin(q * 2.2f) * .5f + lift * q * q * q));
                    Frond(g, C, d, l, l * FoliageCards.FrondHalfWidth * (lod == 0 ? 1.0f : 1.22f), roll, lod == 0 ? 4 : 2, r.NextFloat(), u, H, 0, 1);
                    if (lod == 0 && l > .7f) for (int z = 0; z < 4; z++) { float q0 = .26f + z * .17f, sa = a + (z % 2 == 0 ? 1 : -1) * r.NextFloat(.55f, .95f), sl = l * (.50f - .07f * z) * r.NextFloat(.8f, 1.15f), dip = r.NextFloat(.15f, .55f); var o0 = C(q0); var sd = new Vector3(Mathf.Cos(sa), 0, Mathf.Sin(sa)); Vector3 S(float q) => o0 + sd * (sl * q) + Vector3.up * (sl * (rise * .5f * q - dip * q * q)); Frond(g, S, sd, sl, sl * .36f, r.NextFloat(-.7f, .7f), 1, r.NextFloat(), u, H, q0, q0 + .35f); }
                }
            }
        }
        /// Curved, folded card along a branch. Inner parts of the crown are darker.
        static void Frond(GeometryData g, Func<float, Vector3> c, Vector3 d, float l, float hw, float roll, int seg, float seed, float u, float H, float q0, float q1)
        {
            var side = Vector3.Cross(Vector3.up, d); side = (side * Mathf.Cos(roll) + Vector3.up * Mathf.Sin(roll)).normalized; int o = g.pos.Count;
            for (int s = 0; s <= seg; s++) { float q = (float)s / seg, k = Mathf.Lerp(q0, q1, q); var p = c(q); var n = (d * .60f + Vector3.up * .80f).normalized; for (int e = -1; e <= 1; e++) g.Add(p + side * (hw * e) - Vector3.up * (Mathf.Abs(e) * hw * .34f), (n + side * (e * .55f)).normalized, new Vector4(e, q, 1, seed), new Vector4(1, .35f * u + .5f * k, Mathf.Lerp(.22f, 1, Mathf.Min(1, k * 1.15f)) * Mathf.Lerp(.72f, 1, u), Mathf.Clamp01(p.y / H))); }
            for (int s = 0; s < seg; s++) for (int e = 0; e < 2; e++) { int i = o + s * 3 + e; g.QuadIdx(i, i + 3, i + 4, i + 1); }
        }
        static void Broad(GeometryData g, ref Random r, int lod, float H, float rad, float spread, int kind)
        {
            var tips = new List<(Vector3 p, float s)>(); var saved = g; int maxDepth = kind == 3 ? 4 : 4; var crown = new Vector3(0, H * (kind == 2 ? .82f : .66f), 0); var rr = r; var sink = lod < 2 ? g : new GeometryData();
            Branch(sink, ref rr, Vector3.zero, Vector3.up, H * (kind == 1 ? .42f : kind == 2 ? .46f : .34f), rad, 0, maxDepth, spread, kind, H, tips, lod);
            if (kind == 3) return;
            if (lod == 3) { foreach (var t in tips) if (r.NextFloat() < (kind == 1 ? .16f : .20f)) Blob(g, t.p, (kind == 1 ? .95f : 1.35f) * r.NextFloat(.8f, 1.25f), H); Tube(g, new List<Vector3> { Vector3.zero, new Vector3(0, H * .45f, 0) }, new List<float> { rad * 1.2f, rad * .8f }, 3, 0, .2f, H); return; }
            int cards = lod == 0 ? 5 : 2; float size = (lod == 0 ? 1.0f : 1.75f) * (kind == 1 ? .8f : 1.05f);
            foreach (var t in tips) for (int k = 0; k < cards; k++)
                {
                    var n = (Vector3)math.normalize(r.NextFloat3Direction() + (float3)(Vector3.up * .5f)); var a = Vector3.Cross(n, (Vector3)r.NextFloat3Direction()).normalized; var b = Vector3.Cross(n, a); var c = t.p + (Vector3)r.NextFloat3Direction() * (size * .55f); float s = size * r.NextFloat(.7f, 1.2f); if (kind == 1) c.y -= .25f; var cn = (c - crown + Vector3.up * 1.2f).normalized; float ao = Mathf.Clamp01(.35f + .22f * (c - crown).magnitude + .25f * cn.y); int o = g.pos.Count; float sd = r.NextFloat(); void V(float x, float y) => g.Add(c + (a * x + b * y) * s, (cn * .8f + n * Mathf.Sign(Vector3.Dot(n, cn)) * .35f).normalized, new Vector4(x, y, 2, sd), new Vector4(1, .6f + .3f * y, ao, c.y / H)); V(-1, -1); V(-1, 1); V(1, 1); V(1, -1); g.QuadIdx(o, o + 1, o + 2, o + 3);
                }
        }
        static void Branch(GeometryData g, ref Random r, Vector3 p, Vector3 dir, float len, float rad, int depth, int max, float spread, int kind, float H, List<(Vector3, float)> tips, int lod)
        {
            int seg = depth == 0 ? 7 : depth == 1 ? 5 : 3; var pts = new List<Vector3> { p }; var rs = new List<float> { rad * (depth == 0 ? 1.75f : 1.12f) }; var d = dir; float end = rad * (depth == max ? .25f : .66f);
            for (int i = 1; i <= seg; i++) { d = (d + (Vector3)r.NextFloat3Direction() * (depth == 0 ? .07f : .19f) + Vector3.up * (kind == 2 && depth > 1 ? -.02f : .07f)).normalized; p += d * (len / seg); pts.Add(p); rs.Add(Mathf.Lerp(rad, end, (float)i / seg) * (depth == 0 && i == 1 ? 1.12f : 1)); }
            if (lod < 2 && !(lod == 1 && depth > 2)) Tube(g, pts, rs, depth == 0 ? (lod == 0 ? 12 : 6) : depth == 1 ? (lod == 0 ? 8 : 4) : depth < 3 && lod == 0 ? 5 : 3, depth * .16f, depth * .16f + .15f, H);
            if (depth >= max) { tips.Add((p, 1)); return; } if (depth >= max - 1 && kind != 3) tips.Add((Vector3.Lerp(pts[0], p, .6f), .8f));
            int kids = depth == 0 ? (kind == 2 ? 4 : 5) : r.NextInt(2, 4); float phase = r.NextFloat(6.28f); for (int k = 0; k < kids; k++) { float a = phase + k * Mathf.PI * 2 / kids + r.NextFloat(-.3f, .3f), s = spread * (depth == 0 ? .62f : .72f) * r.NextFloat(.75f, 1.2f); var x = Vector3.Cross(d, Mathf.Abs(d.y) < .95f ? Vector3.up : Vector3.right).normalized; var y = Vector3.Cross(d, x); var nd = (d + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * s).normalized; int at = depth == 0 ? Mathf.Clamp(seg - k % 4, 2, seg) : seg; Branch(g, ref r, pts[at], nd, len * r.NextFloat(.62f, .82f) * (depth == 0 && kind == 1 ? .8f : 1), end * .78f, depth + 1, max, spread, kind, H, tips, lod); }
            if (kind == 1 && depth == 0) Branch(g, ref r, p, Vector3.up, len * .8f, end, 1, max, spread, kind, H, tips, lod); // continuing leader
        }
    }

    /// CPU LOD selection into one index buffer: full mesh, reduced mesh, then a card with pictures of the full mesh.
    public sealed class Forest : IDisposable
    {
        public struct Tree { public Vector3 p; public float scale; public float yaw, seed, species, tint; }
        const float R0 = 27, Fade0 = 62, R1 = 80, RShadow = 230, Cell = 128; const int Tile = 192, Az = 8, El = 3;
        readonly Tree[] trees; readonly int[] kind, cellFirst; readonly Vector4[] cellBounds; readonly GraphicsBuffer data, index; readonly int[] idx; readonly IndirectBatch[,] batches, casters; readonly IndirectBatch far; readonly Mesh[,] meshes; readonly Mesh[] proxies; readonly Mesh quad; readonly int[][] lists; readonly int[] counts; readonly Texture2DArray leaves; readonly RenderTexture impA, impB; public int Visible, Triangles; public int Total => trees.Length;
        public Forest(TerrainField f, Material mat, Material solid, Material bake, int target)
        {
            var list = new List<Tree>(target); var r = Seeds.Rng(1, "forest"); int guard = target * 14;
            while (list.Count < target && guard-- > 0)
            {
                float z = Mathf.Lerp(-2000, 900, Mathf.Pow(r.NextFloat(), .85f)); float x = TerrainField.ValleyX(z) + (float)(r.NextFloat(-1, 1)) * Mathf.Lerp(130, 1100, r.NextFloat() * r.NextFloat()); if (Mathf.Abs(x) > 2000) continue; float h = f.Height(x, z); if (h < 6 || h > 390) continue; var n = f.Normal(x, z); if (n.y < .74f + .10f * r.NextFloat()) continue;
                float cl = noise.snoise(new float2(x, z) * .007f) * .6f + noise.snoise(new float2(x, z) * .023f + 5) * .4f; if (cl < -.28f + .5f * r.NextFloat() - .15f) continue; float cold = Mathf.InverseLerp(40, 230, h) + .35f * noise.snoise(new float2(x, z) * .004f + 31); float q = r.NextFloat(); int s = q < .025f ? 5 : cold > .55f ? (q < .62f ? 0 : 1) : cold > .25f ? (q < .35f ? 0 : q < .55f ? 1 : q < .8f ? 3 : 2) : h < 20 && q < .5f ? 4 : (q < .55f ? 2 : q < .85f ? 3 : 1);
                bool young = s < 4 && r.NextFloat() < .22f; list.Add(new Tree { p = new Vector3(x, h - (young ? .08f : .25f), z), scale = (young ? r.NextFloat(.14f, .42f) : r.NextFloat(.62f, 1.28f)) * Mathf.Lerp(1, .55f, Mathf.InverseLerp(230, 390, h)), yaw = r.NextFloat(6.283f), seed = r.NextFloat(), species = s, tint = r.NextFloat() });
            }
            // sorted into square cells, which are rejected as a whole
            const int C = 32; int Key(in Tree t) => Mathf.Clamp((int)((t.p.x + 2048) / Cell), 0, C - 1) + C * Mathf.Clamp((int)((t.p.z + 2048) / Cell), 0, C - 1); list.Sort((a, b) => Key(a).CompareTo(Key(b))); trees = list.ToArray(); cellFirst = new int[C * C + 1]; cellBounds = new Vector4[C * C]; { int k = 0; for (int c = 0; c < C * C; c++) { cellFirst[c] = k; float lo = 1e9f, hi = -1e9f; while (k < trees.Length && Key(trees[k]) == c) { lo = Mathf.Min(lo, trees[k].p.y); hi = Mathf.Max(hi, trees[k].p.y); k++; } cellBounds[c] = new Vector4((c % C + .5f) * Cell - 2048, (lo + hi) * .5f + 10, (c / C + .5f) * Cell - 2048, new Vector3(Cell * .5f, (hi - lo) * .5f + 14, Cell * .5f).magnitude); } cellFirst[C * C] = k; }
            kind = Array.ConvertAll(trees, t => (int)t.species); int S = TreeBuilder.Species.Length, N = Mathf.Max(1, trees.Length); idx = new int[N * 3]; data = new GraphicsBuffer(GraphicsBuffer.Target.Structured, N, 32); data.SetData(trees); index = new GraphicsBuffer(GraphicsBuffer.Target.Structured, idx.Length, 4);
            batches = new IndirectBatch[S, 2]; meshes = new Mesh[S, 2]; lists = new int[S * 3 + 1][]; counts = new int[S * 3 + 1]; for (int i = 0; i < lists.Length; i++) lists[i] = new int[i == S * 3 ? N : Mathf.Min(N, 24000)];
            leaves = FoliageCards.Acquire(); foreach (var m in new[] { mat, solid, bake }) m.SetTexture("_LeafCards", leaves); foreach (var m in new[] { mat, solid }) { m.SetBuffer("_Trees", data); m.SetBuffer("_TreeIndex", index); }
            var ext = new Vector4[6]; impA = Atlas("ImpostorA"); impB = Atlas("ImpostorB"); for (int s = 0; s < S; s++) { for (int l = 0; l < 2; l++) { meshes[s, l] = TreeBuilder.Build(s, l).ToMesh(TreeBuilder.Species[s] + l); batches[s, l] = new IndirectBatch(meshes[s, l], mat, 0) { motion = false, shadows = UnityEngine.Rendering.ShadowCastingMode.Off }; } ext[s] = Photograph(meshes[s, 0], s, bake); } impA.GenerateMips(); impB.GenerateMips();
            mat.SetTexture("_ImpA", impA); mat.SetTexture("_ImpB", impB); mat.SetVectorArray("_ImpExt", ext); mat.SetVector("_ImpFade", new Vector4(Fade0, R1)); solid.SetVector("_ImpFade", new Vector4(1e8f, 2e8f));
            var g = new GeometryData(); for (int i = 0; i < 4; i++) { float x = i == 0 || i == 1 ? -1 : 1, y = i == 1 || i == 2 ? 1 : -1; g.Add(new Vector3(x, y, 0), Vector3.back, new Vector4(x, y, 5, 0), new Vector4(1, 0, 1, .5f)); } g.QuadIdx(0, 1, 2, 3); quad = g.ToMesh("TreeCard"); far = new IndirectBatch(quad, mat, 0) { motion = false, shadows = UnityEngine.Rendering.ShadowCastingMode.Off };
            // Near trees cast the middle mesh with its leaf cut-outs; the rest cast closed low-polygon crowns, which cost a tenth in a low sun.
            casters = new IndirectBatch[S, 2]; proxies = new Mesh[S]; for (int s = 0; s < S; s++) proxies[s] = TreeBuilder.Build(s, 3).ToMesh(TreeBuilder.Species[s] + "Caster"); for (int s = 0; s < S; s++) for (int l = 0; l < 2; l++) casters[s, l] = new IndirectBatch(l == 0 ? meshes[s, 1] : proxies[s], l == 0 ? mat : solid, 0) { motion = false, shadows = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly };
        }
        static RenderTexture Atlas(string n) { var t = new RenderTexture(Tile * Az, Tile * El * 6, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = n, useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; t.Create(); return t; }
        /// 24 orthographic pictures (8 directions, 3 elevations) at twice the size, averaged down into the atlas.
        Vector4 Photograph(Mesh m, int s, Material bake)
        {
            var b = m.bounds; float hw = new Vector2(Mathf.Max(-b.min.x, b.max.x), Mathf.Max(-b.min.z, b.max.z)).magnitude * .92f, hh = b.extents.y + hw * .25f; var e = new Vector4(hw * 1.05f, hh * 1.05f, b.center.y, hw + b.extents.y * 1.5f); int W = Tile * Az, H = Tile * El; float[] el = { 0, .4363f, .9599f };
            var a2 = RenderTexture.GetTemporary(W * 2, H * 2, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); var b2 = RenderTexture.GetTemporary(W * 2, H * 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); a2.filterMode = b2.filterMode = FilterMode.Bilinear; var cmd = new UnityEngine.Rendering.CommandBuffer { name = "TreePictures" };
            cmd.SetRenderTarget(new UnityEngine.Rendering.RenderTargetIdentifier[] { a2, b2 }, a2.depthBuffer); cmd.ClearRenderTarget(true, true, Color.clear); bake.SetVector("_BakeExt", e); bake.SetFloat("_BakeSpecies", s);
            for (int j = 0; j < El; j++) for (int k = 0; k < Az; k++) { float az = k * Mathf.PI * 2 / Az; var F = new Vector3(Mathf.Sin(az) * Mathf.Cos(el[j]), Mathf.Sin(el[j]), Mathf.Cos(az) * Mathf.Cos(el[j])); var R = Vector3.Cross(Vector3.up, F).normalized; var p = new MaterialPropertyBlock(); p.SetVector("_BakeF", F); p.SetVector("_BakeR", R); p.SetVector("_BakeU", Vector3.Cross(F, R)); cmd.SetViewport(new Rect(k * Tile * 2, j * Tile * 2, Tile * 2, Tile * 2)); cmd.DrawMesh(m, Matrix4x4.identity, bake, 0, 0, p); }
            Graphics.ExecuteCommandBuffer(cmd); cmd.Dispose(); var small = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); foreach (var (src, dst) in new[] { (a2, impA), (b2, impB) }) { Graphics.Blit(src, small); Graphics.CopyTexture(small, 0, 0, 0, 0, W, H, dst, 0, 0, 0, s * H); }
            RenderTexture.active = null; RenderTexture.ReleaseTemporary(a2); RenderTexture.ReleaseTemporary(b2); RenderTexture.ReleaseTemporary(small); return e;
        }
        public void Draw(Vector3 cam, Plane[] pl, float gen)
        {
            Array.Clear(counts, 0, counts.Length); int S = batches.GetLength(0), limit = (int)(1000 * gen); Visible = Triangles = 0; void Put(int l, int i) { var a = lists[l]; if (counts[l] < a.Length) a[counts[l]++] = i; }
            for (int c = 0; c + 1 < cellFirst.Length; c++)
            {
                int a = cellFirst[c], b = cellFirst[c + 1]; if (a == b) continue; var q = cellBounds[c]; float far2 = Mathf.Sqrt((q.x - cam.x) * (q.x - cam.x) + (q.y - cam.y) * (q.y - cam.y) + (q.z - cam.z) * (q.z - cam.z)); bool vis = true, whole = true; for (int k = 0; k < 6; k++) { float dp = pl[k].normal.x * q.x + pl[k].normal.y * q.y + pl[k].normal.z * q.z + pl[k].distance; if (dp < -q.w) { vis = false; break; } if (dp < q.w) whole = false; } if (!vis && far2 - q.w > 80 && far2 - q.w > RShadow * .5f) continue;
                for (int i = a; i < b; i++)
                {
                    if (gen < 1 && i * 7919L % 1000 >= limit) continue; var p = trees[i].p; float dx = p.x - cam.x, dy = p.y - cam.y, dz = p.z - cam.z, d2 = dx * dx + dy * dy + dz * dz; bool seen = whole; if (!whole) { seen = vis; if (vis) for (int k = 0; k < 6; k++) if (pl[k].normal.x * p.x + pl[k].normal.y * (p.y + 8) + pl[k].normal.z * p.z + pl[k].distance < -18) { seen = false; break; } }
                    int s = kind[i]; if (d2 < R0 * R0) { if (seen || d2 < 900) Put(s * 3, i); else Put(s * 3 + 2, i); } else { if (seen) { if (d2 < R1 * R1) Put(s * 3 + 1, i); if (d2 > Fade0 * Fade0) Put(S * 3, i); } if (d2 < RShadow * RShadow && (seen || d2 < 130 * 130)) Put(s * 3 + 2, i); }
                }
            }
            int o = 0; void Use(IndirectBatch b, int l, int first) { b.props.SetInteger("_InstanceBase", first); b.SetCount(counts[l]); } int Copy(int l) { int at = o; if (counts[l] > 0) Array.Copy(lists[l], 0, idx, o, counts[l]); o += counts[l]; return at; }
            for (int s = 0; s < S; s++) { int f = Copy(s * 3); Use(batches[s, 0], s * 3, f); Use(casters[s, 0], s * 3, f); f = Copy(s * 3 + 1); Use(batches[s, 1], s * 3 + 1, f); f = Copy(s * 3 + 2); Use(casters[s, 1], s * 3 + 2, f); Visible += counts[s * 3] + counts[s * 3 + 1]; Triangles += batches[s, 0].Triangles + batches[s, 1].Triangles; }
            { int f = Copy(S * 3); Use(far, S * 3, f); Visible += counts[S * 3]; Triangles += far.Triangles; } if (o > 0) index.SetData(idx, 0, 0, o); foreach (var b in batches) b.Draw(); foreach (var b in casters) b.Draw(); far.Draw();
        }
        public void Dispose() { FoliageCards.Release(); impA.Release(); impB.Release(); UnityEngine.Object.Destroy(impA); UnityEngine.Object.Destroy(impB); UnityEngine.Object.Destroy(quad); far.Dispose(); data.Dispose(); index.Dispose(); foreach (var b in batches) b.Dispose(); foreach (var b in casters) b.Dispose(); foreach (var m in meshes) UnityEngine.Object.Destroy(m); foreach (var m in proxies) UnityEngine.Object.Destroy(m); }
    }
}
