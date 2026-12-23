using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Megademo
{
    public sealed class CivilizationScene : DemoScene
    {
        public override int Chapter => 3; City city; Material glow, lights, rain, sky, halo; Fx fSky, fT, fL; public City CityData => city;
        static readonly string[] cams = { "cinematic", "aerial", "street", "plaza", "viaduct", "free1", "free2", "free3" }; public override IReadOnlyList<string> CameraNames => cams; public override float FreeSpeed => 30; public override float FreeRange => 1500; public override Vector3 ClampFree(Vector3 p) { p.y = Mathf.Clamp(p.y, 1.5f, 700); return p; }
        static readonly Track cp = new Track(80, -330, 470, -1010, 83, -250, 370, -860, 85.5f, -130, 235, -680, 87.8f, -34, 92, -535, 89.6f, -5, 24, -430, 91.5f, 2.6f, 7.2f, -330, 94, 2.4f, 2.6f, -205, 96.5f, -2.2f, 2.3f, -85, 99, -1, 6.5f, 45, 101.5f, 3, 8.2f, 165, 104, 4, 5.0f, 280, 106.5f, 3, 2.2f, 372, 110, 0, 1.5f, 418);
        static readonly Track ca = new Track(80, 30, 60, 150, 83, 60, 40, 60, 85.5f, 30, 20, -60, 87.8f, 2, 10, -260, 89.6f, 0, 8, -280, 91.5f, -1, 5.6f, -200, 94, -2, 6, -60, 96.5f, 1, 8, 60, 99, 3, 14, 200, 101.5f, 0, 24, 380, 104, 0, 32, 480, 106.5f, 0, 36, 480, 110, 0, 48, 480);
        static readonly Track cr = Track.Scalar(80, -9, 84, -5, 88, 5, 91, -4, 95, 3, 99, -2, 103, 0, 110, 0);
        protected override IEnumerator Build()
        {
            city = City.Acquire(ctx); yield return null; glow = Mat("Megademo/CarGlow"); lights = Mat("Megademo/CityLights"); rain = Mat("Megademo/Rain"); sky = Mat("Hidden/Megademo/CitySky"); city.BindCars(glow); halo = Mat("Megademo/LampGlow"); halo.SetBuffer("_Lamps", city.lampBuf); lights.SetBuffer("_Pts", city.windowBuf); fSky = new Fx { material = sky, pass = 0 }; fT = new Fx { material = sky, pass = 1 }; fL = new Fx { material = sky, pass = 2 };
        }
        public static void Night(ref Look l, Material sky, float power, float glowAmt, float fog)
        {
            sky.SetFloat("_SkyGlow", glowAmt); sky.SetFloat("_CityFog", fog); sky.SetFloat("_FogH", 62); sky.SetVector("_GlowCol", new Vector3(.215f, .178f, .196f)); Shader.SetGlobalVector("_CityAnchor", new Vector3(0, 0, CityPlan.PlazaZ));
            l.skyTop = M.C(.006f, .010f, .024f); l.skyMid = M.C(.030f, .026f, .030f) * (.3f + .7f * power); l.skyBottom = M.C(.034f, .023f, .016f) * (.15f + .85f * power); l.ambient = 1; l.sunDir = new Vector3(-.5f, .62f, .6f); l.sunColor = M.C(.55f, .70f, 1); l.sunLux = .16f; l.ssao = true; l.ssaoIntensity = 1.3f; l.ssr = true; l.near = .12f; l.far = 5000; l.exposure = .95f; l.contrast = 10; l.saturation = 10; l.vignette = .34f; l.grain = .16f; l.bloom = .34f;
        }
        public override void Evaluate(double td)
        {
            float t = (float)td; ref var l = ref ctx.look; float gen = ctx.debug.generationMode ? ctx.debug.generation : 1, on = M.Smooth(80.6f, 87.5f, t); if (ctx.debug.generationMode) on = M.Smooth(.6f, .8f, gen); float rn = Mathf.Clamp01(M.Smooth(96.5f, 101, t) + ctx.debug.A), wet = Mathf.Clamp01(.45f + .55f * M.Smooth(88, 100, t) + .5f * ctx.debug.A), bright = 1 + .9f * ctx.debug.B; Shader.SetGlobalFloat("_RainAmount", rn);
            city.Draw(ctx, t, on, wet, bright, gen > .75f); city.monolith.DrawIntact(t, M.Smooth(100, 109.5f, t)); if (gen > .75f) { glow.SetFloat("_Power", 1); Gpu.DrawSprites(glow, city.Cars * 4, new Bounds(Vector3.zero, Vector3.one * 2400)); }
            float fall = (t - 80) / 8.2f; stats = new SceneStats { instances = city.People + city.Cars + city.plan.buildings.Count, triangles = city.Triangles + 900 * city.Cars }; if (fall < 1.02f && !ctx.debug.generationMode) { lights.SetFloat("_Fall", fall); Gpu.DrawSprites(lights, city.WindowPoints, new Bounds(Vector3.zero, Vector3.one * 3000)); stats.particles += city.WindowPoints; }
            if (gen > .75f) { halo.SetFloat("_Power", bright); halo.SetFloat("_Haze", .55f + .45f * rn); Gpu.DrawSprites(halo, city.plan.lamps.Count, new Bounds(Vector3.zero, Vector3.one * 3000)); }
            if (rn > .01f) { rain.SetVector("_RainTint", new Vector3(.75f, .74f, .78f)); Gpu.DrawSprites(rain, ctx.quality.rain, new Bounds(ctx.pose.position, Vector3.one * 60)); stats.particles += ctx.quality.rain; }
            Night(ref l, sky, on, .15f + .85f * on, Mathf.Lerp(.0011f, .0042f, M.Smooth(86, 101, t))); ctx.fx.world.Add(fSky); ctx.fx.world.Add(fT); ctx.fx.world.Add(fL);
            l.flash = M.C(.004f, .008f, .018f); l.flashAmount = (1 - M.Smooth(80, 81.4f, t)) * .85f; float o = M.Smooth(109.3f, 110, t); if (o > 0) { l.flash = M.C(.8f, .92f, 1); l.flashAmount = o * o * .8f; }
        }
        public override void Exit() { base.Exit(); city?.Hide(); }
        public override CameraPose GetCamera(string n, double t)
        {
            switch (n) { case "aerial": return new CameraPose(new Vector3(-620, 420, -700), new Vector3(60, 20, 160), 50); case "street": return new CameraPose(new Vector3(16.5f, 1.8f, -240), new Vector3(-2, 7, -120), 62); case "plaza": return new CameraPose(new Vector3(-46, 2.2f, 408), new Vector3(0, 30, 480), 62); case "viaduct": { var v = city.plan.viaduct; var p = v[96]; return new CameraPose(p + Vector3.up * 5, v[112] + Vector3.up * 2, 62); } case "free1": return new CameraPose(new Vector3(-14, 34, -330), new Vector3(10, 4, -190), 60); case "free2": return new CameraPose(new Vector3(210, 130, 120), new Vector3(0, 30, 460), 52); case "free3": return new CameraPose(new Vector3(8, 1.6f, 100), new Vector3(-4, 12, 260), 60); }
            float h = .06f * Mathf.Sin((float)t * 5.1f) * M.Window(90, 91, 98, 100, t); return new CameraPose(cp.At(t) + Vector3.up * h, ca.At(t), Mathf.Lerp(50, 64, M.Smooth(86, 91, t)), cr.F(t));
        }
        public override void Dispose() { city?.Dispose(); city = null; base.Dispose(); }
    }
}
