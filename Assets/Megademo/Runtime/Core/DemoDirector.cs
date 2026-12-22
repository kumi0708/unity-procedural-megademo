using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Megademo
{
    /// Chapter life cycle, evaluation order and global shader state.
    public sealed class DemoDirector : IDisposable
    {
        public readonly SceneContext ctx; public readonly CameraDirector cameras = new CameraDirector(); public readonly LookController lookController;
        readonly IDemoScene[] scenes = new IDemoScene[7]; readonly NoiseTextures noise; readonly Material flash; readonly Fx flashFx;
        public IDemoScene Active { get; private set; }
        public int ActiveChapter => Active?.Chapter ?? -1;
        public bool Ready { get; private set; }
        public string LoadingLabel { get; private set; } = ""; public float LoadingProgress { get; private set; }
        public readonly double[] loadMilliseconds = new double[7];
        int seekSeen; double lastTime = -1; bool disposed;
        static readonly int DT = Shader.PropertyToID("_DT"), DTP = Shader.PropertyToID("_DTP"), Dbg = Shader.PropertyToID("_MDDebug"), Gen = Shader.PropertyToID("_MDGen");

        public DemoDirector(SceneContext c)
        {
            ctx = c;
            noise = new NoiseTextures(c.assets);
            c.fx = new ScreenFx(c.root);
            lookController = new LookController(c.root, c.quality);
            flash = c.assets.NewMaterial("Hidden/Megademo/Flash"); flashFx = new Fx { material = flash };
        }

        public static IDemoScene Create(int chapter)
        {
            switch (chapter)
            {
                case 0: return new OriginScene();
                case 1: return new GenesisScene();
                case 2: return new LifeScene();
                case 3: return new CivilizationScene();
                case 4: return new CollapseScene();
                case 5: return new BeyondScene();
                case 6: return new ReturnScene();
                default: throw new ArgumentOutOfRangeException(nameof(chapter));
            }
        }

        /// only >= 0 loads a single chapter. Work is spread across frames so the loading screen stays alive.
        public IEnumerator Load(int only = -1)
        {
            Ready = false;
            for (int i = 0; i < 7; i++)
            {
                if (only >= 0 && i != only) continue;
                if (scenes[i] != null) continue;
                LoadingLabel = Chapters.Names[i]; LoadingProgress = only >= 0 ? 0.3f : i / 8f; yield return null;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var s = Create(i); var e = s.Initialize(ctx);
                while (!disposed && e.MoveNext()) yield return e.Current;
                if (disposed) { s.Dispose(); yield break; }
                scenes[i] = s; loadMilliseconds[i] = sw.Elapsed.TotalMilliseconds;
            }
            LoadingProgress = .92f; LoadingLabel = "warm"; Ready = true;
        }
        public IDemoScene Scene(int i) => scenes[i];
        public void Unload(int i) { if (scenes[i] == null) return; if (Active == scenes[i]) { Active.Exit(); Active = null; } scenes[i].Dispose(); scenes[i] = null; }

        public void Frame()
        {
            if (!Ready) return;
            double t = ctx.clock.Time; int ch = Chapters.At(t);
            if (scenes[ch] == null) for (int i = 0; i < 7; i++) if (scenes[i] != null) { ch = i; break; }
            bool cut = false;
            if (Active != scenes[ch]) { Active?.Exit(); Active = scenes[ch]; Active.Enter(); cut = true; if (cameras.Free) cameras.Rebase(Active.GetCamera("cinematic", t)); }
            if (seekSeen != ctx.clock.SeekVersion) { seekSeen = ctx.clock.SeekVersion; Active.Seek(t); cut = true; }
            double prev = cut || lastTime < 0 ? t : lastTime; lastTime = t;
            Shader.SetGlobalFloat(DT, (float)t); Shader.SetGlobalFloat(DTP, (float)prev);
            Shader.SetGlobalInteger(Dbg, ctx.debug.view); ScreenFx.Wireframe = ctx.debug.view == 5; Shader.SetGlobalFloat(Gen, ctx.debug.generationMode ? ctx.debug.generation : 1); Shader.SetGlobalFloat("_PrevA", ctx.debug.A); Shader.SetGlobalFloat("_PrevB", ctx.debug.B);

            ctx.previousTime = prev; ctx.evaluatedTime = t;
            ctx.look = Look.Default; ctx.fx.Clear();
            ctx.pose = cameras.Evaluate(Active, t);
            Active.Evaluate(t);
            var cam = ctx.camera; var p = ctx.pose;
            cam.transform.SetPositionAndRotation(p.position, p.Rotation); cam.fieldOfView = p.fov;
            lookController.Apply(ctx.look, cameras.Free, cam);
            if (ctx.look.flashAmount > 0.001f)
            {
                flash.SetColor("_Color", ctx.look.flash); flash.SetFloat("_Amount", Mathf.Clamp01(ctx.look.flashAmount) * (ctx.look.flash.maxColorComponent > .3f ? ctx.flashScale : 1)); ctx.fx.post.Add(flashFx);
            }
            if (cut) HDCamera.GetOrCreate(cam).Reset();
        }
        public void Dispose()
        {
            if (disposed) return; disposed = true;
            for (int i = 0; i < 7; i++) { scenes[i]?.Dispose(); scenes[i] = null; }
            ctx.fx.Dispose(); lookController.Dispose(); noise.Dispose(); UnityEngine.Object.Destroy(flash);
        }
    }
}
