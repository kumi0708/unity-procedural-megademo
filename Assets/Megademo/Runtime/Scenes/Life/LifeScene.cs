using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Megademo
{
    /// Caustics + light shafts + absorption. Used by Life and by the dive at the end of Genesis.
    public sealed class UnderwaterFx : System.IDisposable
    {
        readonly RenderTexture caustics; readonly ComputeShader cs; readonly Material mat; readonly Fx shafts, trans;
        public RenderTexture Caustics => caustics; public const float CausticMetres = 11f;
        public UnderwaterFx(SceneContext c)
        {
            cs = c.assets.GetCompute("Caustics"); mat = c.assets.NewMaterial("Hidden/Megademo/Underwater");
            caustics = new RenderTexture(512, 512, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { enableRandomWrite = true, useMipMap = true, autoGenerateMips = false, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, name = "Caustics" }; caustics.Create();
            shafts = new Fx { material = mat, pass = 0, composite = 2, scale = c.quality.fxScale }; trans = new Fx { material = mat, pass = 1 };
        }
        public void Apply(SceneContext c, float t, Vector3 sun, float surface, float light, float shaftGain, Vector4 bodyA, Vector4 bodyB, float amount = 1)
        {
            cs.SetFloat("_T", t * 1.15f); cs.SetInt("_Size", 512); cs.SetTexture(0, "_Out", caustics); cs.Dispatch(0, 64, 64, 1); caustics.GenerateMips();
            Shader.SetGlobalTexture("_Caustics", caustics); Shader.SetGlobalFloat("_CausticScale", 1f / CausticMetres); Shader.SetGlobalVector("_WaterSun", sun.normalized); Shader.SetGlobalFloat("_WaterSurf", surface); Shader.SetGlobalFloat("_WaterLight", light);
            mat.SetVector("_Body0", bodyA); mat.SetVector("_Body1", bodyB); mat.SetFloat("_ShaftGain", shaftGain); mat.SetFloat("_FxAmount", amount);
            c.fx.world.Add(trans); c.fx.world.Add(shafts);
        }
        public void Dispose() { caustics.Release(); Object.Destroy(caustics); Object.Destroy(mat); }
    }

    public sealed class LifeScene : DemoScene
    {
        public override int Chapter => 2;
        public const float Surface = 26f;
        public static readonly Vector3 Sun = new Vector3(.16f, 1f, .34f).normalized;
        static readonly string[] cams = { "cinematic", "front", "side", "back", "underside", "close", "far", "eye", "flipper", "free1", "free2", "free3" };
        public override IReadOnlyList<string> CameraNames => cams; public override Vector3 ClampFree(Vector3 p) { p.y = Mathf.Clamp(p.y, -45, Surface - .6f); return p; } public override float FreeRange => 90;

        Mesh[] whaleLods; Mesh fishMesh; Material whale, whaleGen, dots, snow, fish; UnderwaterFx water; IndirectBatch shoal; GraphicsBuffer fishBuf, dotBuf; ComputeShader fishCs;
        public GeometryData WhaleData { get; private set; } public SurfaceSample[] DotSamples { get; private set; } public GraphicsBuffer FishBuffer => fishBuf;
        public int FishCount { get; private set; }

        // time, x, y, z : position of the whale's centre
        static readonly Track path = new Track(49, -86, -15, 52, 53, -66, -12, 45, 57, -45, -8, 36, 61, -25.5f, -3.6f, 25.5f, 64, -13, -.6f, 18.2f, 67, -2, 2.2f, 13.6f, 70, 8, 5.2f, 12.8f, 74, 20, 9.5f, 15, 78, 30, 15.5f, 20, 82, 38, 25, 26);
        static readonly Track camPos = new Track(49, 8, 3, -8, 53, 5, .5f, 3.5f, 57, -11, -2.6f, 11, 60, -13, -5.2f, 15.5f, 63, -7.0f, -5.0f, 10.5f, 66, -1.5f, -9.8f, 9.2f, 69, 5, -10.2f, 11.0f, 72, 12.5f, -3.5f, 9.5f, 75, 19, 3.6f, 4.2f, 78, 25, 8.5f, 5.5f, 82, 29, 12.5f, 8);
        static readonly Track camAim = new Track(49, 2, 6, 18, 53, -1, 4.0f, 18, 57, -34, -5.5f, 28, 60, -28, -4.0f, 26, 63, -13, -.6f, 18, 66, -4.6f, 2.6f, 14.2f, 69, 3.5f, 4.4f, 13, 72, 13.5f, 7.0f, 13.6f, 75, 22, 10.6f, 15.5f, 78, 29, 15.5f, 19, 82, 33, 25, 23);
        static readonly Track camRoll = Track.Scalar(49, 5, 54, -3, 60, 3, 66, -5, 70, 6, 75, -4, 80, 2);
        static readonly Vector3 shoalCentre = new Vector3(1, 4.5f, 17);

        protected override IEnumerator Build()
        {
            var q = ctx.quality; whale = Mat("Megademo/Whale"); whaleGen = Mat("Megademo/WhaleGen"); dots = Mat("Megademo/WhaleDots"); snow = Mat("Megademo/MarineSnow"); fish = Mat("Megademo/Fish"); water = new UnderwaterFx(ctx);
            int[,] lod = { { 160, 96 }, { 220, 128 }, { 300, 192 }, { 400, 256 } }; int lv = (int)q.level;
            WhaleData = WhaleGeometry.Build(lod[lv, 0], lod[lv, 1]); yield return null;
            whaleLods = new[] { Own(WhaleData.ToMesh("Whale")), Own(WhaleGeometry.Build(110, 56).ToMesh("WhaleShadow")) }; yield return null;
            var rng = Seeds.Rng(2, "whale-dots"); DotSamples = SurfaceSampler.Sample(WhaleData, q.whaleParticles, ref rng, WhaleGeometry.InsideBody); dotBuf = Buffer(DotSamples); dots.SetBuffer("_Dots", dotBuf); yield return null;
            fishMesh = Own(FishMesh().ToMesh("Fish")); FishCount = q.fish; fishBuf = Own(new GraphicsBuffer(GraphicsBuffer.Target.Structured, FishCount, 48)); fishCs = ctx.assets.GetCompute("Fish"); fish.SetBuffer("_FishBuf", fishBuf);
            shoal = new IndirectBatch(fishMesh, fish, FishCount) { bounds = new Bounds(shoalCentre, Vector3.one * 90) };
        }

        /// Swept fusiform body, forked tail, dorsal / anal / pectoral fins.
        public static GeometryData FishMesh()
        {
            var g = new GeometryData(); const int X = 11, N = 8; var rings = new List<Vector3[]>();
            for (int i = 0; i <= X; i++)
            {
                float x = (float)i / X, r = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(x, .70f) * .955f + .045f), .85f); if (i == X) r = .10f; if (i == 0) r = .03f; var ring = new Vector3[N];
                for (int j = 0; j < N; j++) { float a = j * Mathf.PI * 2 / N; ring[j] = new Vector3(.5f - x, Mathf.Sin(a) * r * .155f + .012f * Mathf.Sin(x * 3), Mathf.Cos(a) * r * .066f); }
                rings.Add(ring);
            }
            g.Loft(rings, true, true); g.OrientOutward(0); g.SmoothNormals(); 
            void Tri(Vector3 a, Vector3 b, Vector3 c) { var n = Vector3.Cross(b - a, c - a).normalized; if (n.sqrMagnitude < .5f) n = Vector3.forward; g.Tri(g.Add(a, n, default), g.Add(b, n, default), g.Add(c, n, default)); }
            Tri(new Vector3(-.46f, .012f, 0), new Vector3(-.72f, .165f, 0), new Vector3(-.60f, .02f, 0)); Tri(new Vector3(-.46f, .008f, 0), new Vector3(-.60f, .0f, 0), new Vector3(-.72f, -.15f, 0));
            Tri(new Vector3(.10f, .15f, 0), new Vector3(-.12f, .245f, 0), new Vector3(-.20f, .115f, 0)); Tri(new Vector3(-.12f, -.12f, 0), new Vector3(-.28f, -.18f, 0), new Vector3(-.30f, -.075f, 0));
            foreach (int s in new[] { -1, 1 }) Tri(new Vector3(.20f, -.03f, s * .055f), new Vector3(.02f, -.10f, s * .15f), new Vector3(.05f, -.04f, s * .06f));
            return g;
        }

        public static Matrix4x4 WhaleMatrix(double t, out float bend)
        {
            var p = path.At(t); var f = path.At(t + .15) - path.At(t - .15); var f2 = path.At(t + 1.2) - path.At(t + .9); var f0 = path.At(t - .9) - path.At(t - 1.2);
            float yaw = Mathf.Atan2(-f.z, f.x) * Mathf.Rad2Deg, pitch = Mathf.Atan2(f.y, new Vector2(f.x, f.z).magnitude) * Mathf.Rad2Deg;
            float turn = Mathf.DeltaAngle(Mathf.Atan2(-f0.z, f0.x) * Mathf.Rad2Deg, Mathf.Atan2(-f2.z, f2.x) * Mathf.Rad2Deg); bend = Mathf.Clamp(turn * .045f, -1.6f, 1.6f);
            float roll = 9f * Mathf.Sin((float)t * .42f) - 10f * M.Window(62, 66, 70, 74, t) - turn * .5f;
            return Matrix4x4.TRS(p, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, pitch * .85f) * Quaternion.Euler(roll, 0, 0), Vector3.one) * Matrix4x4.Translate(new Vector3(6, 0, 0));
        }
        static Vector4 P(Matrix4x4 m, float x) { var v = m.MultiplyPoint3x4(new Vector3(x, 0, 0)); return new Vector4(v.x, v.y, v.z, 1); }

        public override void Evaluate(double td)
        {
            float t = (float)td; var m = WhaleMatrix(td, out float bend); var mp = WhaleMatrix(ctx.previousTime, out float bendP);
            bend += ctx.debug.B * 3; bendP += ctx.debug.B * 3; Shader.SetGlobalMatrix("_WhaleM", m); Shader.SetGlobalMatrix("_WhaleMP", mp); Shader.SetGlobalFloat("_WhaleBend", bend); Shader.SetGlobalFloat("_WhaleBendP", bendP);
            int gen = ctx.debug.generationMode ? Mathf.Min(6, (int)(ctx.debug.generation * 7)) : 9; Shader.SetGlobalFloat("_WhaleRest", gen < 5 ? 1 : 0); // curves, rings, triangles, fins, material, swim, particles
            float glow = gen < 9 ? (gen == 6 ? 1 : 0) : M.Smooth(72.5f, 75.5f, t), rise = gen < 9 ? 0 : M.Smooth(74.5f, 80.5f, t); Shader.SetGlobalFloat("_WhaleGlow", glow); Shader.SetGlobalFloat("_Rise", rise);
            float light = Mathf.Lerp(1f, .34f, M.Smooth(73, 79.5f, t)); light *= Mathf.Lerp(.75f, 1, M.Smooth(50, 57, t));
            var a = P(m, -.6f); var b = P(m, -12.5f);
            water.Apply(ctx, t, Sun, Surface, light, 1.0f, a, b);
            fishCs.SetTexture(0, "_Noise", Shader.GetGlobalTexture("_Noise2D")); fishCs.SetBuffer(0, "_Out", fishBuf); fishCs.SetInt("_Count", FishCount); fishCs.SetFloat("_T", t); fishCs.SetFloat("_TP", (float)ctx.previousTime);
            fishCs.SetVector("_WA", a); fishCs.SetVector("_WB", b); fishCs.SetVector("_WAP", P(mp, -.6f)); fishCs.SetVector("_WBP", P(mp, -12.5f)); fishCs.SetVector("_Centre", shoalCentre); fishCs.Dispatch(0, (FishCount + 63) / 64, 1, 1);

            var wb = new Bounds(m.MultiplyPoint3x4(new Vector3(-7, 0, 0)), Vector3.one * 24);
            Gpu.DrawMesh(whaleLods[0], gen < 4 ? whaleGen : whale, Matrix4x4.identity, wb, ShadowCastingMode.Off, true);
            if (gen >= 4) Gpu.DrawMesh(whaleLods[1], whale, Matrix4x4.identity, wb, ShadowCastingMode.ShadowsOnly);
            shoal.Draw();
            snow.SetFloat("_SnowAmount", 1f); snow.SetFloat("_Bubbles", .10f); Gpu.DrawSprites(snow, 9000, new Bounds(ctx.pose.position, Vector3.one * 60));
            if (glow > .001f) Gpu.DrawSprites(dots, DotSamples.Length, new Bounds(wb.center, Vector3.one * 60));
            stats = new SceneStats { particles = DotSamples.Length * (glow > .001f ? 1 : 0) + 9000, instances = FishCount, triangles = WhaleData.TriangleCount + shoal.Triangles };

            ref var l = ref ctx.look;
            l.sunDir = Sun; l.sunColor = M.C(.62f, .97f, 1f); l.sunLux = 5.2f * light; l.sunShadows = true; l.shadowDistance = 45; l.sunCookie = water.Caustics; l.sunCookieSize = UnderwaterFx.CausticMetres;
            l.skyTop = M.C(.16f, .52f, .62f) * light; l.skyMid = M.C(.012f, .085f, .15f) * light; l.skyBottom = M.C(.004f, .022f, .05f) * light; l.ambient = .8f;
            l.exposure = .35f; l.contrast = 8; l.saturation = 6; l.bloom = .22f + .16f * glow; l.vignette = .32f; l.ssao = true; l.ssaoIntensity = .7f; l.near = .08f; l.far = 400; l.grain = .12f;
            float fin = 1 - M.Smooth(50, 51.6f, t); l.flash = M.C(.02f, .20f, .27f); l.flashAmount = fin * .9f; float fo = M.Smooth(78.6f, 80, t); if (fo > 0) { l.flash = M.C(.004f, .008f, .018f); l.flashAmount = fo * .85f; }
        }

        public override CameraPose GetCamera(string name, double t)
        {
            var m = WhaleMatrix(t, out _); Vector3 W(float x, float y, float z) => m.MultiplyPoint3x4(new Vector3(x, y, z));
            switch (name)
            {
                case "front": return new CameraPose(W(9, .6f, 4.0f), W(-3, 0, 0), 48);
                case "side": return new CameraPose(W(-7, .8f, 15.5f), W(-7, 0, 0), 52);
                case "back": return new CameraPose(W(-23, 3.2f, 5), W(-8, .4f, 0), 48);
                case "underside": return new CameraPose(W(-1, -10.5f, 4.5f), W(-6, 0, 0), 58);
                case "close": return new CameraPose(W(1.6f, -.3f, 4.4f), W(-2.6f, -.15f, .6f), 46);
                case "eye": return new CameraPose(W(-1.9f, .1f, 3.1f), W(-2.9f, .1f, 1.0f), 34);
                case "flipper": return new CameraPose(W(-1, -4.4f, 7.5f), W(-5, -1.4f, 3), 50);
                case "far": return new CameraPose(W(12, 3, 34), W(-6, 0, 0), 45);
                case "free1": return new CameraPose(shoalCentre + new Vector3(-14, -8, -16), shoalCentre, 62);
                case "free2": return new CameraPose(shoalCentre + new Vector3(20, 6, 14), shoalCentre, 60);
                case "free3": return new CameraPose(shoalCentre + new Vector3(0, -16, 2), shoalCentre + Vector3.up * 8, 70);
            }
            float bob = Mathf.Sin((float)t * .8f) * .12f;
            return new CameraPose(camPos.At(t) + new Vector3(0, bob, 0), camAim.At(t), 56, camRoll.F(t));
        }
        public override void Dispose() { shoal?.Dispose(); water?.Dispose(); base.Dispose(); }
    }
}
