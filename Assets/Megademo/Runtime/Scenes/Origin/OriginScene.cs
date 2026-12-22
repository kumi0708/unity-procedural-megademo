using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Megademo
{
    /// Planet drawing shared by the end of Origin and the start of Genesis so the approach is continuous.
    public sealed class PlanetFx : System.IDisposable
    {
        public const float Radius = 100; public static readonly Vector3 Sun = new Vector3(-.66f, .30f, -.42f).normalized; readonly Material mat; readonly Fx fx;
        // camera distance from the planet's centre; continuous through t = 20 s
        static readonly Track pos = new Track(16.8f, 250, 60, -330, 18.5f, 205, 44, -258, 20, 158, 32, -196, 23, 82, 24, -134, 26, 34, 24, -113, 27.6f, 8, 23, -100.4f, 28.5f, 3, 23, -98.6f);
        static readonly Track aim = new Track(16.8f, -30, 0, 20, 20, -16, 4, 0, 23, 0, 12, -40, 26, 6, 21, -82, 28.5f, 3, 30, -60);
        public PlanetFx(MegademoAssets a) { mat = a.NewMaterial("Hidden/Megademo/Planet"); fx = new Fx { material = mat }; }
        public static CameraPose Camera(double t) => new CameraPose(pos.At(t), aim.At(t), 44, Mathf.Lerp(-10, 0, M.Smooth(17, 26, t)));
        public void Apply(SceneContext c, float t) { mat.SetVector("_Planet", new Vector4(0, 0, 0, Radius)); mat.SetVector("_PlanetSun", Sun); mat.SetFloat("_PlanetSpin", 2.62f + t * .006f); mat.SetFloat("_PlanetCloud", 1); mat.SetFloat("_SpaceBg", 1); c.fx.world.Add(fx); }
        public void Dispose() => Object.Destroy(mat);
    }

    public sealed class OriginScene : DemoScene
    {
        public override int Chapter => 0; Material stars, back; PlanetFx planet; Fx galaxy, hole;
        static readonly string[] cams = { "cinematic", "top", "edge", "inside", "free1", "free2", "free3" }; public override IReadOnlyList<string> CameraNames => cams;
        public override float FreeSpeed => 10; public override float FreeRange => 120;
        static readonly Track gp = new Track(0, 0, .3f, -5.2f, 3, .6f, .9f, -6.4f, 5, 2, 2.6f, -9.5f, 7.5f, 10, 9, -23, 10, 19, 10.5f, -17, 11.5f, 14, 5.6f, -7, 12.6f, 2.5f, 1.0f, -1.2f);
        static readonly Track ga = new Track(0, 0, 0, 0, 6, 0, 0, 0, 8, -1.2f, -.4f, 0, 11, 0, 0, 0, 12.6f, 0, 0, 0);
        static readonly Track hp = new Track(12.2f, 30, 6.4f, -36, 14, 19, 4.2f, -29, 15.6f, 6, 2.5f, -23, 17.2f, -8, 1.5f, -14.5f);
        protected override IEnumerator Build()
        {
            stars = Mat("Megademo/GalaxyStars"); back = Mat("Hidden/Megademo/Origin"); planet = new PlanetFx(ctx.assets); galaxy = new Fx { material = back, pass = 0, composite = 1, scale = ctx.quality.fxScale }; hole = new Fx { material = back, pass = 2, composite = 3, scale = Mathf.Min(1, ctx.quality.fxScale * 1.4f) }; yield break;
        }
        public override void Evaluate(double td)
        {
            float t = (float)td; ref var l = ref ctx.look; l.near = .05f; l.far = 2000; l.vignette = .34f; l.grain = .15f; l.saturation = 8; stats = default;
            if (t < 12.5f)
            {
                float grow = M.Smooth(3.2f, 9.5f, t) * .999f, spark = M.Smooth(.3f, 1.6f, t) * (1 - .72f * M.Smooth(5, 9, t)); float fade = Mathf.Lerp(.55f, 1, M.Smooth(3, 7, t)) * M.Smooth(1.0f, 2.2f, t);
                foreach (var m in new[] { stars, back }) { m.SetFloat("_Grow", grow); m.SetFloat("_Fade", fade); m.SetFloat("_Tilt", -.16f); m.SetVector("_GalaxyC", Vector3.zero); } stars.SetFloat("_Burst", Mathf.Max(0, t - 1.0f) * .95f); if (ctx.debug.generationMode && ctx.debug.generation < .75f) { back.SetFloat("_Fade", 0); spark = 0; } back.SetFloat("_StarBg", M.Smooth(2.5f, 8, t) * .75f); back.SetFloat("_Spark", spark);
                ctx.fx.world.Add(galaxy); Gpu.DrawSprites(stars, ctx.quality.stars, new Bounds(Vector3.zero, Vector3.one * 90)); stats.particles = ctx.quality.stars; l.bloom = .30f; l.exposure = .25f; float f = M.Smooth(12.12f, 12.5f, t); l.flash = M.C(1.0f, .72f, .42f) * 1.2f; l.flashAmount = f; if (t < .5f) { l.flash = Color.black; l.flashAmount = 1 - M.Smooth(0, .5f, t); }
            }
            else if (t < 17.3f)
            {
                back.SetVector("_Hole", new Vector4(0, 0, 0, 1.35f)); back.SetVector("_HoleAxis", new Vector3(.20f, 1, .08f)); back.SetFloat("_HoleFade", 1); ctx.fx.world.Add(hole); l.bloom = .34f; l.exposure = .1f; l.contrast = 10; float f = 1 - M.Smooth(12.5f, 13.1f, t); l.flash = M.C(1.0f, .72f, .42f) * 1.2f; l.flashAmount = f; float o = M.Smooth(17.05f, 17.3f, t); if (o > 0) { l.flash = M.C(1, .8f, .6f); l.flashAmount = o; }
            }
            else { planet.Apply(ctx, t); l.bloom = .24f; l.exposure = .1f; l.flash = M.C(1, .8f, .6f); l.flashAmount = 1 - M.Smooth(17.3f, 17.9f, t); }
        }
        public override CameraPose GetCamera(string n, double t)
        {
            switch (n) { case "top": return new CameraPose(new Vector3(0, 34, -4), Vector3.zero, 50); case "edge": return new CameraPose(new Vector3(-26, 2.2f, 8), Vector3.zero, 50); case "inside": return new CameraPose(new Vector3(7, .8f, 3), new Vector3(0, .1f, -2), 65); case "free1": return new CameraPose(new Vector3(-9, 7, -20), Vector3.zero, 60); case "free2": return new CameraPose(new Vector3(24, -8, 14), Vector3.zero, 55); case "free3": return new CameraPose(new Vector3(2, 14, 26), Vector3.zero, 55); }
            if (t < 12.5) return new CameraPose(gp.At(t), ga.At(t), 52, Mathf.Lerp(-6, 14, M.Smooth(3, 11, t))); if (t < 17.3) return new CameraPose(hp.At(t), new Vector3(.4f, -.3f, 0), 42, Mathf.Lerp(-14, 9, M.Smooth(12.5f, 17, t))); return PlanetFx.Camera(t);
        }
        public override void Dispose() { planet?.Dispose(); base.Dispose(); }
    }
}
