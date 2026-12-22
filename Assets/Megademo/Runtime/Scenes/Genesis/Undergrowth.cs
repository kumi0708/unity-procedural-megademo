using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Megademo
{
    /// Forest floor around the viewer: tufts of grass and ferns, placed entirely in the vertex shader. Skipped from the air.
    public sealed class Undergrowth : IDisposable
    {
        readonly TerrainField field; readonly Mesh[] mesh = new Mesh[2]; readonly IndirectBatch[] batch = new IndirectBatch[2]; public int Triangles { get; private set; }
        public Undergrowth(TerrainField f, Material m, QualityLevel q)
        {
            field = f; m.SetTexture("_HeightTex", f.heightTex); m.SetTexture("_NormalTex", f.normalTex); mesh[0] = Tuft().ToMesh("GrassTuft"); mesh[1] = Fern().ToMesh("Fern"); int k = (int)q;
            for (int i = 0; i < 2; i++) { int n = i == 0 ? new[] { 70, 110, 170, 230 }[k] : new[] { 20, 32, 48, 60 }[k]; batch[i] = new IndirectBatch(mesh[i], m, n * n) { motion = false, shadows = ShadowCastingMode.Off }; batch[i].props.SetInteger("_GrassN", n); batch[i].props.SetFloat("_GrassStep", i == 0 ? .46f : 1.35f); }
        }
        public void Draw(Vector3 cam, Vector3 sun) { Triangles = 0; if (cam.y - field.Height(cam.x, cam.z) > 45) return; foreach (var b in batch) { b.props.SetVector("_GrassCam", cam); b.props.SetVector("_TreeSun", sun); b.Draw(); Triangles += b.Triangles; } }
        static void Blade(GeometryData g, Vector3 root, Vector3 lean, float h, float w, int seg, float part, bool leaflets)
        {
            var side = Vector3.Cross(Vector3.up, lean).normalized; int o = g.pos.Count; for (int s = 0; s <= seg; s++) { float u = (float)s / seg; var c = root + Vector3.up * (h * (u - (leaflets ? .55f : .22f) * u * u)) + lean * (h * (leaflets ? 1.05f : .55f) * u * u + (leaflets ? h * .35f * u : 0)); float ww = leaflets ? w * Mathf.Sin(Mathf.Clamp01(u * 1.08f + .06f) * Mathf.PI * .94f) * (s % 2 == 0 ? 1 : .34f) : w * (1 - u * .96f); for (int e = -1; e <= 1; e += 2) g.Add(c + side * (ww * e) - (leaflets ? Vector3.up * (ww * .25f) : Vector3.zero), (Vector3.up * .5f + lean * -.4f + side * (e * .5f)).normalized, new Vector4(e, u, 0, 0), new Vector4(part, 0, 0, 0)); }
            for (int s = 0; s < seg; s++) { int i = o + s * 2; g.QuadIdx(i, i + 2, i + 3, i + 1); }
        }
        static GeometryData Tuft() { var g = new GeometryData(); var r = Seeds.Rng(1, "grass"); for (int i = 0; i < 9; i++) { float a = r.NextFloat(6.283f), d = r.NextFloat(.02f, .20f); var v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Blade(g, v * d, v * r.NextFloat(.5f, 1.2f), r.NextFloat(.26f, .60f), r.NextFloat(.009f, .017f), 3, 0, false); } return g; }
        static GeometryData Fern() { var g = new GeometryData(); var r = Seeds.Rng(1, "fern"); for (int i = 0; i < 8; i++) { float a = (i + r.NextFloat(.5f)) * Mathf.PI / 4; var v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Blade(g, v * .03f, v, r.NextFloat(.55f, .85f), r.NextFloat(.11f, .16f), 22, 1, true); } return g; }
        public void Dispose() { foreach (var b in batch) b.Dispose(); foreach (var m in mesh) UnityEngine.Object.Destroy(m); }
    }
}
