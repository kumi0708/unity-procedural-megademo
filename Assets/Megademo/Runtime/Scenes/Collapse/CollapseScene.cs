using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Megademo
{
    public sealed class CollapseScene : DemoScene
    {
        public override int Chapter => 4; City city; Material debris, sky, dust, rain; Mesh chip; IndirectBatch chips; Fx fSky, fT, fL, fDust; Light core; HDAdditionalLightData coreD; public Monolith Tower => city?.monolith;
        static readonly string[] cams = { "cinematic", "wide", "ground", "top", "free1", "free2", "free3" }; public override IReadOnlyList<string> CameraNames => cams; public override float FreeSpeed => 18; public override float FreeRange => 1500; public override Vector3 ClampFree(Vector3 p) { p.y = Mathf.Clamp(p.y, 1.5f, 700); return p; }
        public const float Break = 116.25f; // a bar line
        // Slow motion lives in this time map, not in the solver: tau = simulated seconds.
        static readonly Track tau = Track.Scalar(Break, 0, 117, .42f, 119, 1.35f, 122, 2.95f, 125, 4.75f, 128, 6.6f, 131, 8.1f, 135, 9.4f, 140, 10.8f);
        public static float Tau(double t) => t < Break ? -1 : tau.F(t); public static float Lift(double t) => M.Smooth(129.5f, 140.5f, t);
        static readonly Track cp = new Track(110, 9, 2.0f, 432, 113, 16, 2.1f, 438, 115.8f, 24, 3.2f, 436, 117.5f, 40, 9, 422, 120, 55, 13, 414, 123, 56, 7.5f, 420, 126, 47, 2.4f, 432, 129, 34, 1.7f, 441, 132, 27, 3.5f, 446, 136, 21, 19, 446, 140, 15, 58, 452);
        static readonly Track ca = new Track(110, 0, 34, 480, 113, 0, 27, 480, 115.8f, 0, 22, 480, 117.5f, 0, 25, 480, 120, 0, 22, 480, 123, 0, 12, 478, 126, 2, 5, 474, 129, 2, 5, 474, 132, 0, 12, 478, 136, 0, 46, 480, 140, -4, 150, 482);
        protected override IEnumerator Build()
        {
            city = City.Acquire(ctx); yield return null; var b = city.monolith.Bake(); while (b.MoveNext()) yield return b.Current; debris = Mat("Megademo/Debris"); sky = Mat("Hidden/Megademo/CitySky"); dust = Mat("Hidden/Megademo/Dust"); rain = Mat("Megademo/Rain"); fSky = new Fx { material = sky, pass = 0 }; fT = new Fx { material = sky, pass = 1 }; fL = new Fx { material = sky, pass = 2 }; fDust = new Fx { material = dust, pass = 0, composite = 1, scale = ctx.quality.fxScale * .62f };
            var g = new GeometryData(); var c = ConvexCell.Frustum(new[] { new Vector2(-.5f, -.4f), new Vector2(-.35f, .45f), new Vector2(.5f, .3f), new Vector2(.35f, -.5f) }, -.4f, new[] { new Vector2(-.25f, -.3f), new Vector2(-.3f, .2f), new Vector2(.2f, .35f), new Vector2(.3f, -.15f) }, .45f); foreach (var f in c.faces) { var n = ConvexCell.Normal(f.loop); int o = g.pos.Count; foreach (var p in f.loop) g.Add(p, n, default); for (int i = 1; i + 1 < f.loop.Count; i++) g.Tri(o, o + i, o + i + 1); } chip = Own(g.ToMesh("Chip")); chips = new IndirectBatch(chip, debris, ctx.quality.debris) { bounds = new Bounds(new Vector3(0, 50, 480), Vector3.one * 300), shadows = ShadowCastingMode.Off };
            var go = new GameObject("Core"); go.transform.SetParent(ctx.root, false); core = go.AddComponent<Light>(); core.type = LightType.Point; core.range = 130; core.color = new Color(1, .72f, .44f); coreD = go.AddComponent<HDAdditionalLightData>(); core.lightUnit = LightUnit.Candela; core.shadows = LightShadows.Soft; coreD.EnableShadows(true); coreD.SetShadowResolutionOverride(true); coreD.SetShadowResolution(ctx.quality.level >= QualityLevel.High ? 1024 : 512); core.enabled = false; coreD.affectsVolumetric = false;
        }
        static float Power(float t) { float k = 1 - M.Smooth(111.2f, 116.2f, t); float fl = Mathf.PerlinNoise(t * 7.3f, 2.1f); return Mathf.Clamp01(k * (t < 111 ? 1 : Mathf.Lerp(1, fl > .42f ? 1 : .35f, M.Smooth(111, 112.5f, t)))) * 1f + .035f; }
        public override void Evaluate(double td)
        {
            float t = (float)td; ref var l = ref ctx.look; float ta = Tau(td), tp = Tau(ctx.previousTime), li = Lift(td), lp = Lift(ctx.previousTime); if (ctx.debug.generationMode) { float g = ctx.debug.generation; ta = tp = g < .75f ? -1 : (g - .75f) * 4 * 6; li = lp = Mathf.Max(0, ctx.debug.B); } float crack = Mathf.Clamp01(M.Smooth(110.3f, Break, t) + ctx.debug.A), power = Power(t); Shader.SetGlobalFloat("_RainAmount", 1 - M.Smooth(113, 116, t));
            city.Draw(ctx, t, 1, 1, power, t < Break + 1, false); // the streets are empty before the tower breaks
            float charge = 1 + 1.2f * crack; city.monolith.Draw(ta, tp, charge, crack, li, lp); foreach (var m in new[] { debris, dust }) { m.SetFloat("_Tau", ta); m.SetFloat("_Lift", li); m.SetVector("_MonoBase", Monolith.Base); } debris.SetFloat("_TauP", tp); debris.SetFloat("_LiftP", lp); if (ta >= 0) chips.Draw();
            float ci = t < Break ? .35f * crack * (.8f + .2f * Mathf.Sin(t * 10.05f)) : 2.6f * Mathf.Exp(-(t - Break) * .9f) + .95f * (1 - .5f * M.Smooth(120, 127, t)) + .55f * M.Smooth(130, 138, t); var cp3 = new Vector3(0, Mathf.Lerp(22, 7, M.Smooth(117, 122, t)), CityPlan.PlazaZ); cp3.y = Mathf.Lerp(cp3.y, 95, M.Smooth(130, 140, t)); core.enabled = ci > .01f && ta >= 0; core.transform.position = cp3; core.intensity = 5200 * ci; dust.SetFloat("_CoreI", ta >= 0 ? ci : 0); dust.SetVector("_CoreP", cp3); dust.SetFloat("_Shock", t < Break ? 0 : (t - Break) / 2.6f);
            CivilizationScene.Night(ref l, sky, power, .20f + .8f * power, .0042f); ctx.fx.world.Add(fSky); ctx.fx.world.Add(fT); ctx.fx.world.Add(fL); ctx.fx.world.Add(fDust); float rn = 1 - M.Smooth(113, 116, t); if (rn > .01f) { rain.SetVector("_RainTint", new Vector3(.75f, .74f, .78f)); Gpu.DrawSprites(rain, ctx.quality.rain, new Bounds(ctx.pose.position, Vector3.one * 60)); }
            stats = new SceneStats { particles = ta >= 0 ? chips.Count : ctx.quality.rain, instances = city.monolith.Count + (ta >= 0 ? chips.Count : 0), triangles = city.Triangles + (ta >= 0 ? chips.Triangles : 0) }; l.sunLux = 2.4f; l.exposure = .95f; l.bloom = .32f; float hit = M.Pulse(t, Break + .05f, .16f); l.chromatic = .35f * Mathf.Exp(-Mathf.Max(0, t - Break) * 1.8f) * (t >= Break ? 1 : 0); l.flash = M.C(.85f, .95f, 1); l.flashAmount = Mathf.Max(hit * .85f, (1 - M.Smooth(110, 110.9f, t)) * .8f); float o = M.Smooth(138.4f, 140, t); if (o > 0) { l.flash = M.C(.75f, .88f, 1); l.flashAmount = o; }
        }
        public override void Enter() { base.Enter(); }
        public override void Exit() { base.Exit(); city?.Hide(); if (core) core.enabled = false; }
        public override CameraPose GetCamera(string n, double t)
        {
            switch (n) { case "wide": return new CameraPose(new Vector3(-72, 26, 392), new Vector3(0, 24, 480), 55); case "ground": return new CameraPose(new Vector3(-19, 1.4f, 447), new Vector3(0, 9, 480), 64); case "top": return new CameraPose(new Vector3(18, 104, 438), new Vector3(0, 10, 482), 55); case "free1": return new CameraPose(new Vector3(-38, 6, 520), new Vector3(0, 14, 478), 60); case "free2": return new CameraPose(new Vector3(52, 34, 512), new Vector3(0, 12, 480), 55); case "free3": return new CameraPose(new Vector3(5, 2.2f, 428), new Vector3(0, 20, 480), 66); }
            // physical camera shake: decaying noise after the break and the main impact
            float s = t > Break ? .55f * Mathf.Exp(-(float)(t - Break) * 1.3f) : .05f * M.Smooth(111, Break, t); if (t > 121.5) s += .28f * Mathf.Exp(-(float)(t - 121.5) * .8f); var j = new Vector3(Mathf.PerlinNoise((float)t * 9, 1) - .5f, Mathf.PerlinNoise((float)t * 9, 5) - .5f, Mathf.PerlinNoise((float)t * 9, 9) - .5f) * s * 2; return new CameraPose(cp.At(t) + j * .4f, ca.At(t) + j * 2, Mathf.Lerp(66, 56, M.Smooth(110, 118, t)), 4 * Mathf.Sin((float)(t - 110) * .28f));
        }
        public override void Dispose() { chips?.Dispose(); if (core) Object.Destroy(core.gameObject); city?.Dispose(); city = null; base.Dispose(); }
    }
}
