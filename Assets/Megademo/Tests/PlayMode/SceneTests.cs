using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Megademo.Tests
{
    public class SceneTests
    {
        Bootstrap boot; GameObject go;
        static MegademoAssets Lib() { var a = Resources.FindObjectsOfTypeAll<MegademoAssets>().FirstOrDefault();
#if UNITY_EDITOR
            if (!a) a = UnityEditor.AssetDatabase.LoadAssetAtPath<MegademoAssets>("Assets/Megademo/Settings/MegademoAssets.asset");
#endif
            return a; }
        IEnumerator Open(params string[] args)
        {
            Bootstrap.ArgsOverride = args.Concat(new[] { "--demo-mute" }).ToArray(); Bootstrap.Finished = false; go = new GameObject("Megademo"); go.SetActive(false); boot = go.AddComponent<Bootstrap>(); boot.assets = Lib(); go.SetActive(true);
            double end = Time.realtimeSinceStartupAsDouble + 240; while (!boot.Running && boot.LoadError == null && !Bootstrap.Finished) { if (Time.realtimeSinceStartupAsDouble > end) Assert.Fail("load timeout"); yield return null; } Assert.IsNull(boot.LoadError); Assert.IsTrue(boot.Running); while (boot.Director.Active == null) yield return null; // the first frame selects the chapter
        }
        [UnityTearDown] public IEnumerator Close() { if (go) UnityEngine.Object.Destroy(go); boot = null; Bootstrap.ArgsOverride = null; yield return null; yield return null; }

        [UnityTest, Timeout(400000)] public IEnumerator ChapterLoadsEvaluatesSeeksDisposes([Values(0, 1, 2, 3, 4, 5, 6)] int ch)
        {
            yield return Open("--demo-scene", Chapters.Names[ch], "--demo-single", "--demo-quality", "Low", "--demo-paused"); double a = Chapters.Starts[ch], d = Chapters.Starts[ch + 1] - a;
            foreach (double u in new[] { .02, .3, .6, .95, .1 }) { boot.Clock.Seek(a + d * u); yield return null; yield return null; Assert.AreEqual(ch, boot.Director.ActiveChapter); var p = boot.Context.camera.transform.position; Assert.IsFalse(float.IsNaN(p.x + p.y + p.z)); }
            foreach (var n in boot.Director.Active.CameraNames) { var p = boot.Director.Active.GetCamera(n, a + d * .5); Assert.IsFalse(float.IsNaN(p.position.x + p.target.x + p.fov), n); Assert.Greater(p.fov, 5, n); }
            var s = (DemoScene)boot.Director.Scene(ch); boot.Director.Unload(ch); Assert.AreEqual(0, s.LiveBuffers); s.Dispose(); Assert.AreEqual(0, boot.ErrorCount);
        }
        [UnityTest, Timeout(300000)] public IEnumerator RepeatedLoadDoesNotGrowBuffers()
        {
            int Count() => Resources.FindObjectsOfTypeAll<Mesh>().Length + Resources.FindObjectsOfTypeAll<Material>().Length + Resources.FindObjectsOfTypeAll<RenderTexture>().Length; int first = 0;
            for (int i = 0; i < 4; i++) { yield return Open("--demo-scene", "Life", "--demo-single", "--demo-quality", "Low", "--demo-paused"); yield return Close(); yield return Resources.UnloadUnusedAssets(); if (i == 1) first = Count(); } Assert.LessOrEqual(Count(), first + 8);
        }
        [UnityTest, Timeout(300000)] public IEnumerator FreeCameraMovesWhilePausedAndReturns()
        {
            yield return Open("--demo-scene", "Life", "--demo-single", "--demo-quality", "Low", "--demo-time", "64", "--demo-paused"); yield return null; var cam = boot.Context.camera.transform; var p0 = cam.position; double t0 = boot.Clock.Time;
            var c = boot.Director.cameras; c.SetFree(true, c.Current); c.Move(Vector3.forward, true, .2f, 200); c.Look(new Vector2(100, 20)); yield return null; yield return null; Assert.Greater((cam.position - p0).magnitude, 1); Assert.AreEqual(t0, boot.Clock.Time); c.SetFree(false, default); yield return null; yield return null; Assert.Less((cam.position - p0).magnitude, 1e-3f);
            boot.Hud.Menu(true); Assert.IsTrue(boot.Clock.Paused); boot.Hud.Menu(false); Assert.IsTrue(boot.Clock.Paused, "menu keeps the previous pause state");
        }
        [UnityTest, Timeout(300000)] public IEnumerator GpuSwimMatchesCpuReference()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("needs a GPU"); yield return Open("--demo-scene", "Life", "--demo-single", "--demo-quality", "Low", "--demo-time", "64", "--demo-paused");
            var s = (LifeScene)boot.Director.Active; var dots = s.DotSamples.Where((_, i) => i % 23 == 0).ToArray(); var cs = Lib().GetCompute("SwimProbe"); using (var a = new GraphicsBuffer(GraphicsBuffer.Target.Structured, dots.Length, 48)) using (var o = new GraphicsBuffer(GraphicsBuffer.Target.Structured, dots.Length, 16))
            {
                a.SetData(dots); var r = new Vector4[dots.Length]; Assert.IsTrue(dots.Any(d => d.part == WhaleGeometry.Fluke) && dots.Any(d => d.part == WhaleGeometry.FlipperL)); foreach (float t in new[] { 50f, 61.3f, 64f, 78.9f }) { cs.SetBuffer(0, "_In", a); cs.SetBuffer(0, "_Out", o); cs.SetInt("_Count", dots.Length); cs.SetFloat("_ProbeT", t); cs.SetFloat("_ProbeBend", .7f); cs.Dispatch(0, (dots.Length + 63) / 64, 1, 1); o.GetData(r); float worst = 0; for (int i = 0; i < dots.Length; i++) worst = Mathf.Max(worst, ((Vector3)r[i] - WhaleSwim.Deform(dots[i].position, dots[i].part, t, .7f)).magnitude); Assert.Less(worst, .004f, "metres at t=" + t); }
            }
        }
        [UnityTest, Timeout(300000)] public IEnumerator FishAreFiniteAvoidTheWhaleAndRepeatAfterSeek()
        {
            yield return Open("--demo-scene", "Life", "--demo-single", "--demo-quality", "High", "--demo-time", "66", "--demo-paused"); yield return null; yield return null; var s = (LifeScene)boot.Director.Active; Assert.AreEqual(7000, s.FishCount); Assert.AreEqual(90000, s.DotSamples.Length); var a = new Vector4[7000 * 3]; s.FishBuffer.GetData(a);
            var m = LifeScene.WhaleMatrix(66, out _); Vector3 p0 = m.MultiplyPoint3x4(new Vector3(-.6f, 0, 0)), p1 = m.MultiplyPoint3x4(new Vector3(-9, 0, 0)); int inside = 0; for (int i = 0; i < 7000; i++) { Vector3 p = a[i * 3]; Assert.IsFalse(float.IsNaN(p.x + p.y + p.z) || p.magnitude > 200); var ab = p1 - p0; float u = Mathf.Clamp01(Vector3.Dot(p - p0, ab) / ab.sqrMagnitude); if ((p - p0 - ab * u).magnitude < 1.2f) inside++; } Assert.Less(inside, 20, "fish inside the whale");
            boot.Clock.Seek(74); yield return null; yield return null; boot.Clock.Seek(66); yield return null; yield return null; var b = new Vector4[7000 * 3]; s.FishBuffer.GetData(b); for (int i = 0; i < 7000; i++) Assert.Less(((Vector3)(a[i * 3] - b[i * 3])).magnitude, 1e-3f);
        }
        [UnityTest, Timeout(300000)] public IEnumerator RenderedFrameIsNotEmpty()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("needs a GPU"); yield return Open("--demo-scene", "Life", "--demo-single", "--demo-quality", "Medium", "--demo-time", "64", "--demo-paused"); var rt = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); boot.Context.camera.targetTexture = rt; for (int i = 0; i < 20; i++) yield return null;
            var t = new Texture2D(640, 360, TextureFormat.RGB24, false); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); RenderTexture.active = null; var meta = new ShotMeta(); CaptureController.Analyse(t, meta); boot.Context.camera.targetTexture = null; UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(t); Assert.IsTrue(meta.ok, meta.problem); Assert.Greater(meta.mean, .02f);
        }
        [UnityTest, Timeout(300000)] public IEnumerator AllViewsAndGenerationModeRun()
        {
            yield return Open("--demo-scene", "Life", "--demo-single", "--demo-quality", "Low", "--demo-time", "64", "--demo-paused"); boot.Hud.Visible = true; boot.Hud.SetGeneration(true); for (int v = 0; v < DemoHud.ViewNames.Length; v++) { boot.Context.debug.view = v; boot.Context.debug.generation = v / 6f; yield return null; yield return null; } boot.Hud.SetGeneration(false); Assert.AreEqual(1, boot.Context.debug.generation); Assert.AreEqual(0, boot.ErrorCount);
        }
    }
}
