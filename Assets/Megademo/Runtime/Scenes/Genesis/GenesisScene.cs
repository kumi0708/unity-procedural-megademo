using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Megademo
{
    public sealed class GenesisScene : DemoScene
    {
        public override int Chapter => 1; public const float LandStart = 27.6f, Dive = 47.0f; TerrainField field; TerrainRenderer terrain; Forest forest; Undergrowth floor; Material ground, tree, sky, snow; PlanetFx planet; UnderwaterFx water; Fx seaDepth, clouds, fogT, fogA, sea, rays; readonly Plane[] planes = new Plane[6]; int genStage = -1;
        static readonly string[] cams = { "cinematic", "aerial", "forest", "coast", "free1", "free2", "free3" }; public override IReadOnlyList<string> CameraNames => cams; public override float FreeSpeed => 60; public override float FreeRange => 6000; public override Vector3 ClampFree(Vector3 p) { if (ctx.clock.Time < LandStart) { float r = p.magnitude; return r < 100.8f ? p * (100.8f / Mathf.Max(r, .01f)) : Vector3.ClampMagnitude(p, 700); } p.x = Mathf.Clamp(p.x, -2000, 2000); p.z = Mathf.Clamp(p.z, -2000, 2600); p.y = Mathf.Max(p.y, field.Height(p.x, p.z) + 1.7f); return p; }
        static readonly Vector3 Sun = new Vector3(.62f, .205f, .76f).normalized;
        public TerrainField Field => field; public Forest Trees => forest;
        Track pos, aim;
        protected override IEnumerator Build()
        {
            ground = Mat("Megademo/Terrain"); tree = Mat("Megademo/Tree"); sky = Mat("Hidden/Megademo/GenesisSky"); snow = Mat("Megademo/MarineSnow"); planet = new PlanetFx(ctx.assets); water = new UnderwaterFx(ctx); field = new TerrainField(); field.Generate(); yield return null; terrain = new TerrainRenderer(field, ground); yield return null; forest = new Forest(field, tree, Mat("Megademo/TreeCaster"), Mat("Hidden/Megademo/ImpostorBake"), ctx.quality.trees); floor = new Undergrowth(field, Mat("Megademo/Undergrowth"), ctx.quality.level); sky.SetTexture("_HeightTex", field.heightTex); yield return null;
            seaDepth = new Fx { material = sky, pass = 4 }; clouds = new Fx { material = sky, pass = 0, composite = 1, scale = ctx.quality.fxScale }; fogT = new Fx { material = sky, pass = 2 }; fogA = new Fx { material = sky, pass = 3 }; sea = new Fx { material = sky, pass = 5 }; rays = new Fx { material = sky, pass = 6, composite = 7, scale = .5f };
            // Flight path: hug the valley floor with a minimum clearance, sampled from the generated terrain.
            var k = new List<float>(); var a = new List<float>(); void P(float t, float x, float z, float clear, float ax, float az, float ah) { float h = 0; for (int i = -3; i <= 3; i++) for (int j = -3; j <= 3; j++) h = Mathf.Max(h, field.Height(x + i * 9, z + j * 9)); k.AddRange(new[] { t, x, Mathf.Max(h, 0) + clear, z }); a.AddRange(new[] { t, ax, ah, az }); }
            float V(float z) => TerrainField.ValleyX(z); void Q(float t, float z, float clear, float ahead, float drop) { float h = field.Height(V(z + ahead), z + ahead); P(t, V(z), z, clear, V(z + ahead), z + ahead, Mathf.Max(h, 0) + clear * .55f + drop); }
            Q(27.2f, -1960, 420, 900, 20); Q(29.5f, -1560, 190, 700, 50); Q(31.5f, -1150, 62, 420, 34); Q(33.2f, -820, 30, 260, 22); Q(35, -480, 22, 230, 16); Q(36.8f, -120, 26, 260, 14); Q(38.6f, 260, 34, 330, 10); Q(40.4f, 640, 30, 420, 6); P(42.2f, 40, 1050, 24, 330, 2100, 24); P(44.2f, 190, 1420, 13, 1180, 2700, 34); P(45.8f, 330, 1640, 6.5f, 1300, 2900, 40); P(46.6f, 385, 1720, 4.2f, 1100, 2700, 0); P(47.05f, 412, 1758, .2f, 900, 2500, -190); P(47.8f, 440, 1790, -5.5f, 700, 2300, -160); P(50, 478, 1838, -9.5f, 640, 2150, -40);
            pos = new Track(k.ToArray()); aim = new Track(a.ToArray());
        }
        public override void Evaluate(double td)
        {
            float t = (float)td; ref var l = ref ctx.look; stats = default; bool space = t < LandStart && !ctx.debug.generationMode && ctx.pose.position.magnitude < 900 && t < LandStart; l.grain = .12f;
            if (space && landOnly == false) { planet.Apply(ctx, t); l.near = .05f; l.far = 2000; l.bloom = .24f; l.exposure = .1f; l.saturation = 8; l.vignette = .34f; l.flash = M.C(.86f, .90f, .98f); l.flashAmount = M.Smooth(26.4f, 27.5f, t); return; }
            if (ctx.debug.generationMode) { int s = ctx.debug.generation < .25f ? 0 : 9; if (s != genStage) { genStage = s; field.Generate(s); terrain.BuildBounds(); } } else if (genStage == 0) { genStage = -1; field.Generate(); terrain.BuildBounds(); }
            var cam = ctx.pose; bool under = cam.position.y < 0; l.sunDir = Sun; ctx.camera.transform.SetPositionAndRotation(cam.position, cam.Rotation); ctx.camera.fieldOfView = cam.fov; ctx.camera.nearClipPlane = l.near = .3f; ctx.camera.farClipPlane = l.far = 12000; GeometryUtility.CalculateFrustumPlanes(ctx.camera, planes);
            float warm = Mathf.Lerp(.62f, 1f, M.Smooth(37, 44, t)); Shader.SetGlobalVector("_SkySun", Sun); Shader.SetGlobalFloat("_SkyWarm", warm); Shader.SetGlobalFloat("_CloudCover", .66f + .32f * ctx.debug.B); ground.SetVector("_LodCam", cam.position); ground.SetFloat("_TerrainStage", ctx.debug.generationMode ? ctx.debug.generation : 1); tree.SetVector("_TreeSun", Sun); sky.SetFloat("_FoamAmount", 1); sky.SetFloat("_FogBoost", Mathf.Lerp(1.15f, .75f, M.Smooth(37, 44, t)));
            if (!under)
            {
                terrain.Draw(cam.position, planes, 500); float grow = ctx.debug.generationMode ? M.Smooth(.75f, 1, ctx.debug.generation) : 1; forest.Draw(cam.position, planes, grow); if (grow > .99f) floor.Draw(cam.position, Sun); ctx.fx.early.Add(seaDepth); ctx.fx.world.Add(fogT); ctx.fx.world.Add(fogA); ctx.fx.world.Add(clouds); ctx.fx.world.Add(sea); ctx.fx.world.Add(rays);
                l.sunColor = Color.Lerp(M.C(1, .86f, .68f), M.C(1, .66f, .40f), warm); l.sunLux = 8.5f; l.sunShadows = true; l.shadowDistance = 700; l.skyTop = M.C(.20f, .33f, .62f); l.skyMid = M.C(.42f, .40f, .46f); l.skyBottom = M.C(.10f, .085f, .07f); l.ambient = 2.5f; l.ssao = true; l.ssaoIntensity = 1.1f; float shade = 1 - M.Smooth(5, 26, cam.position.y - Mathf.Max(0, field.Height(cam.position.x, cam.position.z))); shade *= M.Smooth(1500, 1100, cam.position.z); l.exposure = .40f + .62f * shade; l.contrast = 6; l.saturation = 9; l.bloom = .20f; l.vignette = .28f;
                l.flash = M.C(.86f, .90f, .98f); l.flashAmount = 1 - M.Smooth(LandStart, 29.0f, t); float sp = M.Smooth(46.86f, 47.0f, t); if (sp > 0) { l.flash = M.C(.55f, .86f, .90f); l.flashAmount = sp * .95f; } stats = new SceneStats { instances = forest.Visible + terrain.Patches, triangles = forest.Triangles + terrain.Triangles + floor.Triangles };
            }
            else
            {
                var s = LifeScene.Sun; water.Apply(ctx, t, s, 0, 1, 1.0f, Vector4.zero, Vector4.zero); terrain.Draw(cam.position, planes, 60); snow.SetFloat("_SnowAmount", 1.3f); snow.SetFloat("_Bubbles", Mathf.Lerp(.95f, .22f, M.Smooth(47, 49.5f, t))); snow.SetFloat("_Rise", 0); Gpu.DrawSprites(snow, 9000, new Bounds(cam.position, Vector3.one * 60)); stats.particles = 9000; l.near = .08f; l.far = 900; l.sunDir = s; l.sunColor = M.C(.62f, .97f, 1); l.sunLux = 5; l.sunCookie = water.Caustics; l.sunCookieSize = UnderwaterFx.CausticMetres; l.skyTop = M.C(.16f, .52f, .62f); l.skyMid = M.C(.012f, .085f, .15f); l.skyBottom = M.C(.004f, .022f, .05f); l.exposure = .35f; l.bloom = .22f; l.vignette = .32f;
                l.flash = M.C(.55f, .86f, .90f); l.flashAmount = (1 - M.Smooth(47.0f, 47.9f, t)) * .95f; float o = M.Smooth(48.8f, 50, t); if (o > 0) { l.flash = M.C(.02f, .20f, .27f); l.flashAmount = o * .9f; }
            }
        }
        bool landOnly = false;
        public override CameraPose GetCamera(string n, double t)
        {
            float G(float x, float z, float h) => Mathf.Max(field.Height(x, z), 0) + h;
            switch (n) { case "aerial": return new CameraPose(new Vector3(900, 1050, -2000), new Vector3(0, 100, -300), 50); case "forest": { float z = -330, x = TerrainField.ValleyX(z) - 25; return new CameraPose(new Vector3(x, G(x, z, 2.2f), z), new Vector3(x + 30, G(x + 30, z + 70, 7), z + 70), 60); } case "coast": return new CameraPose(new Vector3(-260, G(-260, 1050, 70), 1250), new Vector3(300, 0, 760), 55); case "free1": return new CameraPose(new Vector3(-900, G(-900, -900, 120), -900), new Vector3(200, 150, -200), 60); case "free2": return new CameraPose(new Vector3(300, 160, 1700), new Vector3(-200, 90, 400), 55); case "free3": return new CameraPose(new Vector3(TerrainField.ValleyX(-1500), G(TerrainField.ValleyX(-1500), -1500, 60), -1500), new Vector3(TerrainField.ValleyX(-900), 200, -900), 62); }
            if (t < LandStart) return PlanetFx.Camera(t); return new CameraPose(pos.At(t), aim.At(t), Mathf.Lerp(58, 62, M.Smooth(40, 46, t)), 5f * Mathf.Sin((float)(t - 27) * .55f) * (1 - M.Smooth(44, 47, t)));
        }
        public override void Dispose() { terrain?.Dispose(); forest?.Dispose(); floor?.Dispose(); field?.Dispose(); planet?.Dispose(); water?.Dispose(); base.Dispose(); }
    }
}
