using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Megademo
{
    /// The light of every chapter returns: galaxy, land, whale, city, tower fragments, fractal - then one point.
    public sealed class ReturnScene : DemoScene
    {
        public override int Chapter => 6; Material mat, back; Fx fx; int count; public const int Motifs = 6; public Vector4[] Points { get; private set; }
        static readonly string[] cams = { "cinematic", "free1", "free2", "free3" }; public override IReadOnlyList<string> CameraNames => cams; public override float FreeSpeed => 8; public override float FreeRange => 80;
        // start of each morph; motif i holds until key[i], then becomes i+1
        static readonly float[] key = { 171.0f, 172.25f, 174.35f, 175.45f, 176.2f }; const float Dur = .95f;
        static readonly Color[,] col = { { M.C(1, .66f, .36f), M.C(.42f, .64f, 1) }, { M.C(.30f, .72f, .40f), M.C(1, .74f, .44f) }, { M.C(.10f, .62f, 1), M.C(.45f, .92f, 1) }, { M.C(1, .66f, .32f), M.C(.65f, .82f, 1) }, { M.C(1, .60f, .30f), M.C(.40f, .74f, 1) }, { M.C(.30f, .64f, 1), M.C(1, .52f, .24f) } };
        protected override IEnumerator Build()
        {
            mat = Mat("Megademo/Motif"); back = Mat("Hidden/Megademo/Return"); fx = new Fx { material = back }; count = Mathf.Min(260000, ctx.quality.stars / 4); var p = Points = new Vector4[count * Motifs]; var r = Seeds.Rng(6, "motifs"); float G() => Mathf.Sqrt(-2 * Mathf.Log(Mathf.Max(1e-5f, r.NextFloat()))) * Mathf.Cos(6.2831853f * r.NextFloat());
            for (int i = 0; i < count; i++) { float rr = r.NextFloat() < .2f ? Mathf.Abs(G()) * 1.1f : 1 + 7.5f * Mathf.Pow(r.NextFloat(), .75f), a = -Mathf.Log(Mathf.Max(rr, .4f) / .7f) * 2.35f + (r.NextFloat() < .5f ? 0 : Mathf.PI) + G() * .30f; p[i] = new Vector4(Mathf.Cos(a) * rr, G() * .16f * Mathf.Exp(-rr * .1f), Mathf.Sin(a) * rr, 0); } yield return null;
            for (int i = 0; i < count; i++) { float x = r.NextFloat(-9, 9), z = r.NextFloat(-6, 6); if (i % 3 != 0) z = Mathf.Round(z / .42f) * .42f; float h = 0, am = 1.9f, f = .24f; for (int o = 0; o < 6; o++) { h += (1 - Mathf.Abs(Mathf.PerlinNoise(x * f + 31.7f * o, z * f + 11.3f) * 2 - 1)) * am; am *= .47f; f *= 2.07f; } h = (h - 2.35f) * 1.35f * Mathf.Clamp01(1.3f - new Vector2(x / 9, z / 6).magnitude); p[count + i] = new Vector4(x, h - .4f, z, 0); } yield return null;
            var w = WhaleGeometry.Build(200, 110); var ws = SurfaceSampler.Sample(w, count, ref r, WhaleGeometry.InsideBody); for (int i = 0; i < count; i++) p[count * 2 + i] = new Vector4(ws[i].position.x * .62f, ws[i].position.y * .62f, ws[i].position.z * .62f, ws[i].part); yield return null;
            var bl = new List<(Vector3 c, Vector3 s)>(); for (int x = -8; x <= 8; x++) for (int z = -6; z <= 6; z++) { if (x == 0) continue; float h = .5f + (5.2f * Mathf.Exp(-(x * x * .05f + z * z * .06f)) + .8f) * Mathf.Pow(r.NextFloat(), 1.4f); bl.Add((new Vector3(x * .98f, h / 2 - 2.2f, z * .98f), new Vector3(r.NextFloat(.45f, .74f), h, r.NextFloat(.45f, .74f)))); }
            var cum = new float[bl.Count]; float tot = 0; for (int i = 0; i < cum.Length; i++) { tot += bl[i].s.y * (bl[i].s.x + bl[i].s.z) + .2f; cum[i] = tot; } for (int i = 0; i < count; i++) { int k = System.Array.BinarySearch(cum, r.NextFloat() * tot); if (k < 0) k = ~k; var (c, s) = bl[Mathf.Min(k, bl.Count - 1)]; float u = r.NextFloat() - .5f, v = Mathf.Round((r.NextFloat() - .5f) * s.y / .11f) * .11f; int e = r.NextInt(4); if (r.NextFloat() < .22f) u = u < 0 ? -.5f : .5f; p[count * 3 + i] = e < 2 ? c + new Vector3((e * 2 - 1) * s.x / 2, v, u * s.z) : c + new Vector3(u * s.x, v, (e * 2 - 5) * s.z / 2); } yield return null;
            var mono = new Monolith(120); var ms = SurfaceSampler.Sample(mono.BuildMesh(), count, ref r); /* fragments drift slightly apart */ { var cells = mono.centres; var g = mono.BuildMesh(); var cumA = new double[g.TriangleCount]; double ta = 0; for (int i = 0; i < cumA.Length; i++) { ta += Vector3.Cross(g.pos[g.idx[i * 3 + 1]] - g.pos[g.idx[i * 3]], g.pos[g.idx[i * 3 + 2]] - g.pos[g.idx[i * 3]]).magnitude; cumA[i] = ta; } for (int i = 0; i < count; i++) { int k = System.Array.BinarySearch(cumA, r.NextDouble() * ta); if (k < 0) k = ~k; k = Mathf.Min(k, cumA.Length - 1); int a = g.idx[k * 3], b = g.idx[k * 3 + 1], c = g.idx[k * 3 + 2]; float x = r.NextFloat(), y = r.NextFloat(); if (x + y > 1) { x = 1 - x; y = 1 - y; } var ce = cells[(int)g.uv1[a].y]; var ex = new Vector3(ce.x * 1.5f, (ce.y - 33) * 1.12f, ce.z * 1.5f); var q = (ex + g.pos[a] * (1 - x - y) + g.pos[b] * x + g.pos[c] * y) * .15f; p[count * 4 + i] = new Vector4(-q.y, q.x, q.z, 0); } } mono.Dispose(); yield return null;
            { var q = Vector3.zero; Vector3[] d = new Vector3[20]; int n = 0; for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++) if ((x == 0 ? 1 : 0) + (y == 0 ? 1 : 0) + (z == 0 ? 1 : 0) < 2) d[n++] = new Vector3(x, y, z); for (int i = -40; i < count; i++) { q = (q + d[r.NextInt(20)] * 2) / 3; if (i >= 0) { var v = Quaternion.Euler(28, 40, 12) * q * 4.1f; p[count * 5 + i] = v; } } }
            mat.SetBuffer("_Pts", Buffer(p)); mat.SetInt("_N", count);
        }
        public override void Evaluate(double td)
        {
            float t = (float)td; ref var l = ref ctx.look; int a = 0; while (a < key.Length && t > key[a] + Dur) a++; float mix = a < key.Length ? Mathf.Clamp01((t - key[a]) / Dur) : 0; int b = Mathf.Min(a + 1, Motifs - 1); float gather = M.Smooth(176.9f, 178.7f, t); if (ctx.debug.generationMode) { float g = ctx.debug.generation; a = Mathf.Clamp(Mathf.RoundToInt(2 + 2 * ctx.debug.A), 0, Motifs - 2); b = a + 1; mix = Mathf.Clamp01(g * 3 - 1); gather = Mathf.Clamp01(g * 3 - 2); if (g > .995f) gather = 0; }
            mat.SetFloat("_A", a); mat.SetFloat("_B", b); mat.SetFloat("_Mix", mix); mat.SetFloat("_Gather", gather); mat.SetFloat("_Glow", (1 + .9f * ctx.debug.B) * M.Smooth(170, 170.8f, t) * (1 - .97f * M.Smooth(178.2f, 179.2f, t))); mat.SetColor("_ColA", col[a, 0]); mat.SetColor("_ColB", col[a, 1]); mat.SetColor("_ColC", col[b, 0]); mat.SetColor("_ColD", col[b, 1]); Gpu.DrawSprites(mat, count, new Bounds(Vector3.zero, Vector3.one * 60));
            back.SetFloat("_StarBg", .30f * M.Smooth(170, 172, t) * (1 - M.Smooth(177, 179, t))); back.SetFloat("_Core", M.Smooth(177.2f, 178.6f, t) * (1 - M.Smooth(179.3f, 179.98f, t)) + .5f * (1 - M.Smooth(170, 171, t))); back.SetFloat("_Ring", t > 178.6f ? Mathf.Clamp01((t - 178.6f) / 1.5f) : 0); ctx.fx.world.Add(fx);
            stats = new SceneStats { particles = count }; l.near = .05f; l.far = 500; l.exposure = .35f; l.bloom = .32f; l.vignette = .36f; l.grain = .15f; l.saturation = 8; l.flash = Color.black; l.flashAmount = Mathf.Max(1 - M.Smooth(170, 170.35f, t), M.Smooth(179.75f, 179.99f, t));
        }
        public override CameraPose GetCamera(string n, double t)
        {
            switch (n) { case "free1": return new CameraPose(new Vector3(9, 6, -12), Vector3.zero, 55); case "free2": return new CameraPose(new Vector3(-14, 2, 6), Vector3.zero, 55); case "free3": return new CameraPose(new Vector3(2, 13, 9), Vector3.zero, 55); }
            float x = (float)t - 170, a = -.62f + .115f * x, d = Mathf.Lerp(15.5f, 13.2f, M.Smooth(170, 178, t)), h = Mathf.Lerp(7.5f, .8f, M.Smooth(171, 177.5f, t)); return new CameraPose(new Vector3(Mathf.Sin(a) * d, h, -Mathf.Cos(a) * d), new Vector3(0, .15f - .35f * M.Smooth(175.5f, 177.5f, t), 0), 50, 3 * (1 - M.Smooth(172, 177, t)));
        }
    }
}
