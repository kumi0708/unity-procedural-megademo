using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Megademo
{
    /// Life on the pavements: walkers with umbrellas and the lit trees along the main avenue.
    public sealed class StreetLife : IDisposable
    {
        public struct Walker { public Vector4 path, move, look; }
        const float R0 = 34, Far = 420; readonly Mesh body; readonly Mesh[] treeMesh = new Mesh[2]; readonly IndirectBatch walkers; readonly IndirectBatch[] trees = new IndirectBatch[2]; readonly GraphicsBuffer walkBuf, treeBuf, treeIdx; readonly Forest.Tree[] tree; readonly int[] idx; readonly Material mat, treeMat; public int People => walkers.Count; public int Triangles { get; private set; }
        public StreetLife(SceneContext c, CityPlan plan)
        {
            var w = Walkers(plan, c.quality.people); mat = c.assets.NewMaterial("Megademo/Walker"); body = Body().ToMesh("Walker"); walkBuf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, w.Length, 48); walkBuf.SetData(w); mat.SetBuffer("_Walkers", walkBuf); walkers = new IndirectBatch(body, mat, w.Length) { shadows = ShadowCastingMode.Off };
            tree = plan.streetTrees.ConvertAll(p => { var r = Seeds.Rng(3, "tree", (int)(p.x * 7 + p.z * 131)); return new Forest.Tree { p = p, scale = r.NextFloat(.46f, .60f), yaw = r.NextFloat(6.28f), seed = r.NextFloat(), species = 2, tint = r.NextFloat() * .9f }; }).ToArray(); idx = new int[tree.Length]; treeBuf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, tree.Length, 32); treeBuf.SetData(tree); treeIdx = new GraphicsBuffer(GraphicsBuffer.Target.Structured, tree.Length, 4);
            treeMat = c.assets.NewMaterial("Megademo/Tree"); treeMat.SetTexture("_LeafCards", FoliageCards.Acquire()); treeMat.SetBuffer("_Trees", treeBuf); treeMat.SetBuffer("_TreeIndex", treeIdx); treeMat.SetFloat("_TreeNight", 1); treeMat.SetVector("_ImpFade", new Vector4(1e8f, 2e8f)); treeMat.SetVector("_TreeSun", Vector3.down); for (int l = 0; l < 2; l++) { treeMesh[l] = TreeBuilder.Build(3, l).ToMesh("StreetTree" + l); trees[l] = new IndirectBatch(treeMesh[l], treeMat, 0) { motion = false, shadows = ShadowCastingMode.Off }; }
        }
        public void Draw(Vector3 cam, float wet, float power, bool crowd)
        {
            mat.SetFloat("_Power", power); mat.SetFloat("_Wet", wet); treeMat.SetFloat("_TreeNight", power); if (crowd) walkers.Draw(); int a = 0, b = tree.Length; for (int i = 0; i < tree.Length; i++) { float d = (tree[i].p - cam).sqrMagnitude; if (d < R0 * R0) idx[a++] = i; else if (d < Far * Far) idx[--b] = i; }
            treeIdx.SetData(idx); trees[0].props.SetInteger("_InstanceBase", 0); trees[0].SetCount(a); trees[1].props.SetInteger("_InstanceBase", b); trees[1].SetCount(tree.Length - b); foreach (var t in trees) t.Draw(); Triangles = (crowd ? walkers.Triangles : 0) + trees[0].Triangles + trees[1].Triangles;
        }
        /// Loops around the blocks next to the avenues, plus strollers and onlookers on the plaza.
        public static Walker[] Walkers(CityPlan p, int count)
        {
            var r = Seeds.Rng(3, "walkers"); var l = new List<Walker>(count); var blocks = new List<(Rect r, float w)>(); float sum = 0; const int N = CityPlan.N;
            for (int k = -N; k < N; k++) for (int i = -N; i < N; i++) { if (CityPlan.InPlaza(k, i)) continue; var a = p.ave[k + N]; var b = p.ave[k + 1 + N]; var c = p.str[i + N]; var d = p.str[i + 1 + N]; var q = Rect.MinMaxRect(a.at + a.half, c.at + c.half, b.at - b.half, d.at - d.half); float w = Mathf.Exp(-Mathf.Abs(q.center.x) / 70f) * Mathf.Exp(-Mathf.Abs(q.center.y - 60) / 420f); if (w < .004f) continue; blocks.Add((q, w)); sum += w; }
            Vector4 Look() => new Vector4(r.NextFloat(), r.NextFloat(), r.NextFloat(), r.NextFloat());
            int plaza = count / 5; while (l.Count < plaza) { bool still = r.NextFloat() < .55f; float rad = still ? r.NextFloat(29, 44) : r.NextFloat(30, 66); l.Add(new Walker { path = new Vector4(0, CityPlan.PlazaZ, rad, 0), move = new Vector4(r.NextFloat(6.283f) * rad, r.NextFloat(.85f, 1.45f) * (r.NextFloat() < .5f ? -1 : 1), still ? 2 : 1, r.NextFloat(.92f, 1.06f)), look = Look() }); }
            while (l.Count < count) { float x = r.NextFloat() * sum; int j = 0; while (j < blocks.Count - 1 && x > blocks[j].w) x -= blocks[j++].w; var q = blocks[j].r; float m = r.NextFloat(2.0f, 3.9f); l.Add(new Walker { path = new Vector4(q.xMin + m, q.yMin + m, q.xMax - m, q.yMax - m), move = new Vector4(r.NextFloat(400), r.NextFloat(1.0f, 1.65f) * (r.NextFloat() < .5f ? -1 : 1), 0, r.NextFloat(.92f, 1.07f)), look = Look() }); }
            return l.ToArray();
        }
        public static GeometryData Body()
        {
            var g = new GeometryData(); void Tube((Vector3 c, float x, float z)[] k, int n, float part, float side) { var rings = new List<Vector3[]>(); foreach (var (c, x, z) in k) { var p = new Vector3[n]; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; p[i] = c + new Vector3(Mathf.Cos(a) * x, 0, Mathf.Sin(a) * z); } rings.Add(p); } int s = g.idx.Count, v = g.pos.Count; g.Loft(rings, true, true, new Vector4(part, side, 0, 0)); if (g.SignedVolume(s) < 0) g.FlipFrom(s); g.SmoothNormals(v, s); }
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            Tube(new[] { (V(0, .74f, 0), .205f, .155f), (V(0, .90f, 0), .185f, .140f), (V(0, 1.04f, 0), .160f, .115f), (V(0, 1.24f, .005f), .190f, .128f), (V(0, 1.38f, 0), .200f, .115f), (V(0, 1.455f, -.005f), .120f, .085f), (V(0, 1.50f, 0), .062f, .062f) }, 12, 1, 0);
            Tube(new[] { (V(0, 1.47f, 0), .048f, .050f), (V(0, 1.53f, .01f), .050f, .056f), (V(0, 1.575f, .018f), .066f, .080f), (V(0, 1.64f, .012f), .076f, .096f), (V(0, 1.70f, .004f), .072f, .092f), (V(0, 1.745f, 0), .048f, .062f), (V(0, 1.765f, 0), .016f, .02f) }, 12, 3, 0);
            Tube(new[] { (V(0, 1.55f, -.040f), .066f, .050f), (V(0, 1.62f, -.026f), .084f, .078f), (V(0, 1.69f, -.012f), .084f, .094f), (V(0, 1.75f, -.006f), .064f, .076f), (V(0, 1.785f, -.004f), .022f, .026f) }, 12, 4, 0);
            foreach (int s in new[] { -1, 1 })
            {
                Tube(new[] { (V(s * .095f, .08f, -.01f), .042f, .046f), (V(s * .095f, .30f, -.012f), .056f, .062f), (V(s * .092f, .48f, .004f), .058f, .064f), (V(s * .090f, .70f, 0), .076f, .084f), (V(s * .085f, .92f, 0), .088f, .100f) }, 8, 2, s);
                Tube(new[] { (V(s * .097f, .0f, .045f), .042f, .125f), (V(s * .097f, .05f, .040f), .044f, .125f), (V(s * .097f, .11f, -.01f), .040f, .055f) }, 8, 8, s);
                Tube(new[] { (V(s * .222f, .78f, .015f), .026f, .036f), (V(s * .225f, .88f, .010f), .034f, .038f), (V(s * .235f, 1.12f, -.005f), .045f, .048f), (V(s * .215f, 1.32f, 0), .056f, .060f), (V(s * .180f, 1.42f, 0), .048f, .055f) }, 8, 7, s);
            }
            { var rings = new List<Vector3[]>(); foreach (var (rr, y) in new[] { (.62f, 1.86f), (.47f, 1.985f), (.26f, 2.075f), (.02f, 2.11f), (.02f, 2.10f), (.26f, 2.06f), (.47f, 1.97f), (.615f, 1.855f) }) { var p = new Vector3[16]; for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, z = rr * (i % 2 == 0 ? 1 : .955f); p[i] = new Vector3(Mathf.Sin(a) * z, y + (i % 2 == 0 ? -.015f * rr : 0), Mathf.Cos(a) * z); } rings.Add(p); } int s = g.idx.Count, v = g.pos.Count; g.Loft(rings, false, false, new Vector4(5, 0, 0, 0)); if (Vector3.Dot(Vector3.Cross(g.pos[g.idx[s + 1]] - g.pos[g.idx[s]], g.pos[g.idx[s + 2]] - g.pos[g.idx[s]]), Vector3.up) < 0) g.FlipFrom(s); g.SmoothNormals(v, s); }
            Tube(new[] { (V(0, 1.12f, 0), .009f, .009f), (V(0, 2.15f, 0), .007f, .007f) }, 5, 6, 0); return g;
        }
        public void Dispose() { walkers.Dispose(); foreach (var t in trees) t.Dispose(); walkBuf.Dispose(); treeBuf.Dispose(); treeIdx.Dispose(); FoliageCards.Release(); UnityEngine.Object.Destroy(body); foreach (var m in treeMesh) UnityEngine.Object.Destroy(m); UnityEngine.Object.Destroy(mat); UnityEngine.Object.Destroy(treeMat); }
    }
}
