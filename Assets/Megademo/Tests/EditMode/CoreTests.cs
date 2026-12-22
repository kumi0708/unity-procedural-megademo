using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Megademo.Tests
{
    public class ClockTests
    {
        [Test] public void LoopsExactlyAt180() { var c = new DemoClock(); c.Seek(179.9); c.Tick(.2); Assert.AreEqual(.1, c.Time, 1e-3); Assert.AreEqual(1, c.LoopCount); }
        [Test] public void NoLoopStopsAtEnd() { var c = new DemoClock { Loop = false }; c.Seek(179.9); c.Tick(1); Assert.AreEqual(180, c.Time); Assert.IsTrue(c.Ended && c.Paused); }
        [Test] public void PauseHolds() { var c = new DemoClock(); c.Seek(10); c.Paused = true; c.Tick(5); c.Nudge(1); Assert.AreEqual(10, c.Time); }
        [Test] public void SpeedScales() { var c = new DemoClock(); c.SetSpeed(.25f); c.Tick(4); Assert.AreEqual(1, c.Time, 1e-6); c.SetSpeed(2); c.Tick(4); Assert.AreEqual(9, c.Time, 1e-6); }
        [Test] public void SeekClampsAndCounts() { var c = new DemoClock(); int v = c.SeekVersion; c.Seek(999); Assert.Less(c.Time, 180); c.Seek(-5); Assert.AreEqual(0, c.Time); c.Seek(double.NaN); Assert.AreEqual(0, c.Time); Assert.AreEqual(v + 3, c.SeekVersion); }
        [Test] public void NoDriftOverThirtyMinutes() { var c = new DemoClock(); double sum = 0; for (int i = 0; i < 108000; i++) { c.Tick(1 / 60.0); sum += 1 / 60.0; } Assert.AreEqual(10, c.LoopCount, 1); double d = Math.Abs(sum % 180 - c.Time); Assert.Less(Math.Min(d, 180 - d), 1e-6); }
        [TestCase(0, 0)] [TestCase(19.999, 0)] [TestCase(20, 1)] [TestCase(50, 2)] [TestCase(80, 3)] [TestCase(110, 4)] [TestCase(140, 5)] [TestCase(170, 6)] [TestCase(179.99, 6)] public void ChapterBoundaries(double t, int ch) => Assert.AreEqual(ch, Chapters.At(t));
        [Test] public void ChapterStartsAreOnBeats() { Assert.AreEqual(180, Chapters.Bars * 4 * 60 / Chapters.Bpm, 1e-9); foreach (var s in Chapters.Starts) Assert.AreEqual(0, Math.Abs(s / (60 / Chapters.Bpm) - Math.Round(s / (60 / Chapters.Bpm))), 1e-9, "chapter start off the beat: " + s); }
    }
    public class SeedAndCliTests
    {
        [Test] public void SeedsAreStableAndDistinct() { Assert.AreEqual(Seeds.Derive(2, "fish", 5), Seeds.Derive(2, "fish", 5)); var set = new System.Collections.Generic.HashSet<uint>(); for (int c = 0; c < 7; c++) for (int i = 0; i < 500; i++) { set.Add(Seeds.Derive(c, "a", i)); set.Add(Seeds.Derive(c, "b", i)); } Assert.AreEqual(7000, set.Count); }
        [Test] public void ParsesSpecArguments() { var c = CommandLine.Parse("x --demo-scene Life --demo-time 64.0 --demo-camera underside --demo-quality High --demo-paused --demo-capture Reports/a.png --demo-duration 180 --demo-warmup 30 --demo-auto-exit".Split(' ')); Assert.IsEmpty(c.errors); Assert.AreEqual("Life", c.scene); Assert.AreEqual(64, c.time); Assert.IsTrue(c.paused && c.autoExit); }
        [TestCase("--demo-time abc")] [TestCase("--demo-time 999")] [TestCase("--demo-scene Nope")] [TestCase("--demo-quality Mega")] [TestCase("--demo-bogus")] [TestCase("--demo-capture ../../outside.png")] [TestCase("--demo-capture-plan missing.json")] public void RejectsBadArguments(string a) => Assert.IsNotEmpty(CommandLine.Parse(a.Split(' ')).errors);
        [Test] public void QualityMatchesSpec() { var h = Quality.Get(QualityLevel.High); Assert.AreEqual((1000000, 90000, 7000, 1200, 300, 20000, 128), (h.stars, h.whaleParticles, h.fish, h.buildings, h.bodies, h.debris, h.sdfSteps)); }
        [Test] public void BenchmarkStatistics() { var r = BenchmarkRunner.Aggregate("x", Enumerable.Range(1, 100).Select(i => (double)i).ToArray()); Assert.AreEqual(50, r.p50); Assert.AreEqual(95, r.p95); Assert.AreEqual(99, r.p99); Assert.AreEqual(10, r.low1Fps, 1e-9); }
    }
    public class GeometryTests
    {
        static GeometryData whale; static GeometryData Whale => whale ??= WhaleGeometry.Build(160, 96);
        [Test] public void WhaleMeshIsValid() { var r = Whale.Validate(); Debug.Log("[Mesh] whale " + r); Assert.IsTrue(r.Ok, r.ToString()); Assert.Less(r.invertedNormal, r.triangles * .002f, r.ToString()); Assert.Greater(Whale.SignedVolume(), 0); }
        [Test] public void WhaleIsReproducible() { var b = WhaleGeometry.Build(160, 96); CollectionAssert.AreEqual(Whale.pos, b.pos); CollectionAssert.AreEqual(Whale.idx, b.idx); }
        [Test] public void WhaleProportions() { float x0 = Whale.pos.Min(p => p.x), x1 = Whale.pos.Max(p => p.x); Assert.AreEqual(WhaleGeometry.L, x1 - x0, 1.6f); float span = Whale.pos.Max(p => p.z) - Whale.pos.Min(p => p.z); Assert.That(span, Is.InRange(6f, 13f)); }
        [Test] public void FishMeshIsValid() { var r = LifeScene.FishMesh().Validate(false); Assert.IsTrue(r.Ok, r.ToString()); }
        [Test] public void PchipIsMonotoneAndExact() { float[] x = { 0, .2f, .5f, 1 }, y = { 0, .5f, .6f, 1 }; for (int i = 0; i < 4; i++) Assert.AreEqual(y[i], Curves.Pchip(x, y, x[i]), 1e-6f); float p = -1; for (int i = 0; i <= 500; i++) { float v = Curves.Pchip(x, y, i / 500f); Assert.GreaterOrEqual(v, p - 1e-6f); p = v; } }
        [Test] public void SamplingIsAreaProportional()
        {
            var g = new GeometryData(); void Q(float x, float w) { var u = Vector4.zero; g.Quad(new Vector3(x, 0, 0), new Vector3(x, 0, 1), new Vector3(x + w, 0, 1), new Vector3(x + w, 0, 0), u, u, u, u); } Q(0, 1); Q(10, 3);
            var rng = Seeds.Rng(2, "test"); var s = SurfaceSampler.Sample(g, 40000, ref rng); Assert.AreEqual(.75, s.Count(p => p.position.x >= 9) / 40000.0, .01);
        }
        [Test] public void WhaleDotsLieOnSurfaceAndRepeat() { var a = Seeds.Rng(2, "whale-dots"); var b = Seeds.Rng(2, "whale-dots"); var s = SurfaceSampler.Sample(Whale, 5000, ref a, WhaleGeometry.InsideBody); var q = SurfaceSampler.Sample(Whale, 5000, ref b, WhaleGeometry.InsideBody); Assert.AreEqual(s[4999].position, q[4999].position); foreach (var d in s) { Assert.AreEqual(1, d.normal.magnitude, .02f); Assert.IsFalse(float.IsNaN(d.position.x + d.position.y + d.position.z)); } Assert.Less(s.Count(d => WhaleGeometry.InsideBody(d.position, d.part)), 5); }
    }
    public class ProjectTests
    {
        [Test] public void HdrpIsActive() { Assert.IsInstanceOf<HDRenderPipelineAsset>(GraphicsSettings.defaultRenderPipeline); Assert.IsFalse(File.ReadAllText("Packages/packages-lock.json").Contains("render-pipelines.universal")); Assert.AreEqual(ColorSpace.Linear, PlayerSettings.colorSpace); }
        [Test] public void GeneratedAssetsValidate() => Assert.DoesNotThrow(Editor.Validation.ValidateGeneratedAssets);
        [Test] public void ShaderGenerationIsIdempotent() { Editor.Generation.GenerateShaders(); var d = Editor.Setup.Root + "/Shaders/Generated"; var t = Directory.GetFiles(d, "*.shader").ToDictionary(f => f, File.GetLastWriteTimeUtc); Editor.Generation.GenerateShaders(); foreach (var k in t) Assert.AreEqual(k.Value, File.GetLastWriteTimeUtc(k.Key), k.Key); }
        [Test] public void NoExternalArtAssets()
        {
            string[] banned = { ".fbx", ".obj", ".blend", ".gltf", ".glb", ".png", ".jpg", ".jpeg", ".tga", ".exr", ".hdr", ".psd", ".tif", ".mp3", ".ogg", ".flac", ".aif", ".abc", ".ttf", ".otf", ".anim", ".vdb", ".usd", ".usdz" };
            // Two kinds of picture are produced by this project itself and are proven to be so below; everything else is an error.
            const string thumbs = "Assets/StreamingAssets/Thumbs"; var made = File.ReadAllLines(thumbs + "/index.txt").Where(l => l.Length > 0).Select(l => l.Split(' ')).ToDictionary(l => $"{thumbs}/{l[0]}", l => l[1]);
            using (var sha = System.Security.Cryptography.SHA256.Create()) foreach (var m in made) Assert.AreEqual(m.Value, System.BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(m.Key))).Replace("-", ""), m.Key + " is not the file written by Scripts/thumbs.ps1");
            var icon = new Texture2D(2, 2); icon.LoadImage(File.ReadAllBytes(Editor.AppIcon.PathName)); for (int k = 0; k < 64; k++) { int x = 60 + k % 8 * 50, y = 60 + k / 8 * 50; var want = Editor.AppIcon.Pixel((x + .5f) / 512 * 2 - 1, (y + .5f) / 512 * 2 - 1); var got = icon.GetPixel(x, y); Assert.Less(Mathf.Abs(want.r - got.r) + Mathf.Abs(want.g - got.g) + Mathf.Abs(want.b - got.b), .12f, "icon differs from its formula"); }
            var hits = Directory.GetFiles("Assets", "*", SearchOption.AllDirectories).Where(f => banned.Contains(Path.GetExtension(f).ToLowerInvariant())).Select(f => f.Replace('\\', '/')).Where(f => f != Editor.AppIcon.PathName && !made.ContainsKey(f)).ToArray(); Assert.IsEmpty(hits, string.Join("\n", hits));
            var wav = Directory.GetFiles("Assets", "*.wav", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).ToArray(); CollectionAssert.AreEquivalent(new[] { "Assets/Megademo/Generated/Audio/score.wav" }, wav, "the only audio file is the synthesised score");
        }
    }
    public class ScoreTests
    {
        [Test] public void WavMatchesTheTimeline()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Megademo/Generated/Audio/score.wav"); Assert.NotNull(clip); Assert.AreEqual(48000, clip.frequency); Assert.AreEqual(2, clip.channels); Assert.AreEqual(180 * 48000, clip.samples);
            var b = File.ReadAllBytes("Assets/Megademo/Generated/Audio/score.wav"); int n = (b.Length - 44) / 2; Assert.AreEqual(180 * 48000 * 2, n); int peak = 0; double sum = 0; var sec = new double[180]; for (int i = 0; i < n; i++) { int v = BitConverter.ToInt16(b, 44 + i * 2); peak = Math.Max(peak, Math.Abs(v)); double f = v / 32768.0; sum += f * f; sec[i / 96000] += f * f; }
            Assert.That(peak, Is.InRange(8000, 32600), "peak"); Assert.That(Math.Sqrt(sum / n), Is.InRange(.02, .35), "rms"); for (int s = 2; s < 178; s++) Assert.Greater(Math.Sqrt(sec[s] / 96000), .0004, "silent second " + s);
        }
        [Test] public void BeatsAreSampleAccurate() { Assert.AreEqual(30000, ScoreSynth.Beat * ScoreSynth.Rate, 1e-6); Assert.AreEqual(180, ScoreSynth.Bar * Chapters.Bars, 1e-9); }
    }
}
