using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Megademo
{
    /// Forest floor around the viewer: tufts of grass and ferns, placed entirely in the vertex shader. Skipped from the air.
    public sealed class Undergrowth : IDisposable
    {
        readonly TerrainField field; readonly Mesh[] mesh = new Mesh[4]; readonly IndirectBatch[] batch = new IndirectBatch[4]; public int Triangles { get; private set; }
        public Undergrowth(TerrainField f, Material m, QualityLevel q)
        {
            field = f; m.SetTexture("_HeightTex", f.heightTex); m.SetTexture("_NormalTex", f.normalTex); mesh[0] = Tuft().ToMesh("GrassTuft"); mesh[1] = Fern().ToMesh("Fern"); mesh[2] = Rock().ToMesh("Rock"); mesh[3] = Flower().ToMesh("Flower"); int k = (int)q;
            for (int i = 0; i < 4; i++) { int n = i == 0 ? new[] { 80, 130, 210, 280 }[k] : i == 1 ? new[] { 20, 32, 52, 64 }[k] : i == 2 ? new[] { 12, 20, 30, 40 }[k] : new[] { 20, 36, 60, 80 }[k]; batch[i] = new IndirectBatch(mesh[i], m, n * n) { motion = false, shadows = i == 2 ? ShadowCastingMode.On : ShadowCastingMode.Off }; batch[i].props.SetInteger("_GrassN", n); batch[i].props.SetFloat("_GrassStep", i == 0 ? .40f : i == 1 ? 1.35f : i == 2 ? 3.4f : .9f); }
        }
        public void Draw(Vector3 cam, Vector3 sun) { Triangles = 0; if (cam.y - field.Height(cam.x, cam.z) > 45) return; foreach (var b in batch) { b.props.SetVector("_GrassCam", cam); b.props.SetVector("_TreeSun", sun); b.Draw(); Triangles += b.Triangles; } }
        static void Blade(GeometryData g, Vector3 root, Vector3 lean, float h, float w, int seg, float part, bool leaflets)
        {
            var side = Vector3.Cross(Vector3.up, lean).normalized; int o = g.pos.Count; for (int s = 0; s <= seg; s++) { float u = (float)s / seg; var c = root + Vector3.up * (h * (u - (leaflets ? .55f : .22f) * u * u)) + lean * (h * (leaflets ? 1.05f : .55f) * u * u + (leaflets ? h * .35f * u : 0)); float ww = leaflets ? w * Mathf.Sin(Mathf.Clamp01(u * 1.08f + .06f) * Mathf.PI * .94f) * (s % 2 == 0 ? 1 : .34f) : w * (1 - u * .96f); for (int e = -1; e <= 1; e += 2) g.Add(c + side * (ww * e) - (leaflets ? Vector3.up * (ww * .25f) : Vector3.zero), (Vector3.up * .5f + lean * -.4f + side * (e * .5f)).normalized, new Vector4(e, u, 0, 0), new Vector4(part, 0, 0, 0)); }
            for (int s = 0; s < seg; s++) { int i = o + s * 2; g.QuadIdx(i, i + 2, i + 3, i + 1); }
        }
        static GeometryData Tuft() { var g = new GeometryData(); var r = Seeds.Rng(1, "grass"); for (int i = 0; i < 9; i++) { float a = r.NextFloat(6.283f), d = r.NextFloat(.02f, .20f); var v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Blade(g, v * d, v * r.NextFloat(.5f, 1.2f), r.NextFloat(.26f, .60f), r.NextFloat(.009f, .017f), 3, 0, false); } return g; }
        static GeometryData Fern() { var g = new GeometryData(); var r = Seeds.Rng(1, "fern"); for (int i = 0; i < 8; i++) { float a = (i + r.NextFloat(.5f)) * Mathf.PI / 4; var v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Blade(g, v * .03f, v, r.NextFloat(.55f, .85f), r.NextFloat(.11f, .16f), 22, 1, true); } return g; }
        static GeometryData Rock()
        {
            var g = new GeometryData(); var o = new Unity.Mathematics.float3(3.1f, 7.7f, 1.9f); const float P = Mathf.PI; g.Surface(20, 11, i => i / 20f, j => j / 11f, (u, v) => { float a = u * 2 * P, e = (v - .5f) * P * .999f; var d = new Vector3(Mathf.Cos(e) * Mathf.Cos(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Sin(a)); var q = (Unity.Mathematics.float3)d; float cut = 0; for (int k = 0; k < 9; k++) { var c = Unity.Mathematics.math.normalize(Unity.Mathematics.noise.srdnoise(new Unity.Mathematics.float2(k * 3.7f, k * 1.3f)).yzx * new Unity.Mathematics.float3(1, .7f, 1) + new Unity.Mathematics.float3(Mathf.Sin(k * 2.4f), .4f * Mathf.Sin(k * 5.1f), Mathf.Cos(k * 2.4f)) * 1.2f); float m = Vector3.Dot(d, c); cut = Mathf.Max(cut, m / (.74f + .10f * Mathf.Sin(k * 1.9f))); } float r = 1 / Mathf.Max(.8f, cut) * (1 + .10f * Unity.Mathematics.noise.snoise(q * 1.7f + o)); return new Vector3(d.x * r, d.y * r * .72f, d.z * r * .86f); }, (u, v) => new Vector4(u, v, 0, 0), (u, v) => new Vector4(2, 0, 0, 0));
            g.OrientOutward(0); g.SmoothNormals(0, 0); return g;
        }
        static GeometryData Flower()
        {
            var g = new GeometryData(); var r = Seeds.Rng(1, "flower"); for (int i = 0; i < 6; i++)
            {
                float a = r.NextFloat(6.283f), h = r.NextFloat(.28f, .52f); var v = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var root = v * r.NextFloat(.03f, .22f); Blade(g, root, v * r.NextFloat(.3f, .8f), h, .006f, 2, 3, false); var top = root + Vector3.up * (h * .78f) + v * (h * .3f); float s = r.NextFloat(.022f, .036f), ph = r.NextFloat(6.28f);
                for (int k = 0; k < 6; k++) { float b = ph + k * Mathf.PI / 3; var d = new Vector3(Mathf.Cos(b), .28f, Mathf.Sin(b)); var w = new Vector3(-Mathf.Sin(b), 0, Mathf.Cos(b)); int o = g.pos.Count; var u1 = new Vector4(3, 1, 0, 0); g.Add(top, Vector3.up, new Vector4(0, .9f, 0, 0), u1); g.Add(top + (d * .6f + w * .42f) * s, Vector3.up, new Vector4(1, .95f, 0, 0), u1); g.Add(top + d * s, Vector3.up, new Vector4(1, 1, 0, 0), u1); g.Add(top + (d * .6f - w * .42f) * s, Vector3.up, new Vector4(1, .95f, 0, 0), u1); g.QuadIdx(o, o + 1, o + 2, o + 3); }
            }
            return g;
        }
        public void Dispose() { foreach (var b in batch) b.Dispose(); foreach (var m in mesh) UnityEngine.Object.Destroy(m); }
    }
}
