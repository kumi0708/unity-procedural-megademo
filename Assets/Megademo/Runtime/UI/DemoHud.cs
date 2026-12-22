using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Megademo
{
    /// UI Toolkit HUD built entirely in C#. Text is refreshed at 5 Hz to stay out of the frame budget.
    public sealed class DemoHud : IDisposable
    {
        readonly Bootstrap boot; readonly GameObject go; readonly PanelSettings panel; readonly VisualElement root, loading, bar, fill, side, bottom, menu, gen, title; readonly Label loadLabel, stat, timeLabel, chapter, help, genLabel, titleText, titleSub;
        readonly Slider genSlider, seedSlider, swimSlider; readonly VisualElement marks; bool visible; float nextText; bool dragging; public bool MenuOpen { get; private set; }
        static readonly Color Ink = new Color(.93f, .96f, 1f), Dim = new Color(.93f, .96f, 1f, .62f), Glass = new Color(.02f, .035f, .06f, .72f), Accent = new Color(.45f, .85f, 1f);

        public bool Visible { get => visible; set { visible = value; side.style.display = bottom.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; } }
        public DemoHud(Bootstrap b)
        {
            boot = b; go = new GameObject("HUD"); go.transform.SetParent(b.transform, false); panel = ScriptableObject.CreateInstance<PanelSettings>(); panel.themeStyleSheet = b.assets.panelTheme; panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1920, 1080); panel.match = 1; panel.sortingOrder = 10;
            var doc = go.AddComponent<UIDocument>(); doc.panelSettings = panel; root = doc.rootVisualElement; root.style.flexGrow = 1; root.pickingMode = PickingMode.Ignore;
            // loading
            loading = Box(root, new Color(.004f, .006f, .012f, 1)); loading.style.position = Position.Absolute; loading.style.left = loading.style.top = loading.style.right = loading.style.bottom = 0; loading.style.justifyContent = Justify.Center; loading.style.alignItems = Align.Center;
            Text(loading, "BEYOND THE EDITOR", 44, Ink).style.letterSpacing = 14; loadLabel = Text(loading, "", 18, Dim); loadLabel.style.marginTop = 18; bar = Box(loading, new Color(1, 1, 1, .12f)); bar.style.width = 420; bar.style.height = 2; bar.style.marginTop = 22; fill = Box(bar, Accent); fill.style.height = 2; fill.style.width = 0;
            // technical panel
            side = Box(root, Glass); side.style.position = Position.Absolute; side.style.left = 24; side.style.top = 24; Pad(side, 14, 16); stat = Text(side, "", 17, Ink); stat.style.whiteSpace = WhiteSpace.Pre;
            // timeline
            bottom = Box(root, Glass); bottom.style.position = Position.Absolute; bottom.style.left = 24; bottom.style.right = 24; bottom.style.bottom = 20; Pad(bottom, 10, 16);
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.justifyContent = Justify.SpaceBetween; bottom.Add(row); chapter = Text(row, "", 20, Ink); timeLabel = Text(row, "", 20, Ink);
            marks = Box(bottom, new Color(1, 1, 1, .10f)); marks.style.height = 22; marks.style.marginTop = 8; marks.style.marginBottom = 8;
            for (int i = 0; i < 7; i++) { var m = Box(marks, new Color(1, 1, 1, .5f)); m.pickingMode = PickingMode.Ignore; m.style.position = Position.Absolute; m.style.left = Length.Percent((float)(Chapters.Starts[i] / 1.8)); m.style.width = 1; m.style.top = 0; m.style.bottom = 0; var n = Text(marks, (i + 1) + " " + Chapters.Names[i], 14, Dim); n.pickingMode = PickingMode.Ignore; n.style.position = Position.Absolute; n.style.left = Length.Percent((float)(Chapters.Starts[i] / 1.8)); n.style.marginLeft = 5; n.style.top = 1; }
            head = Box(marks, Accent); head.pickingMode = PickingMode.Ignore; head.style.position = Position.Absolute; head.style.width = 3; head.style.top = -3; head.style.bottom = -3;
            marks.RegisterCallback<PointerDownEvent>(e => { dragging = true; marks.CapturePointer(e.pointerId); Scrub(e.localPosition.x); }); marks.RegisterCallback<PointerMoveEvent>(e => { if (dragging) Scrub(e.localPosition.x); }); marks.RegisterCallback<PointerUpEvent>(e => { dragging = false; marks.ReleasePointer(e.pointerId); });
            help = Text(bottom, "SPACE play/pause   LEFT/RIGHT 5 s   1-7 chapter   F speed   R director/free camera   WASD QE + drag   TAB technical/debug   G generation   L loop   H hide   ESC menu", 14, Dim);
            // generation panel
            gen = Box(root, Glass); gen.style.position = Position.Absolute; gen.style.right = 24; gen.style.top = 24; gen.style.width = 430; Pad(gen, 14, 16); Text(gen, "GENERATION", 20, Accent); genLabel = Text(gen, "", 16, Ink); genLabel.style.whiteSpace = WhiteSpace.Normal; genSlider = Slide(gen, "Step", 0, 1, 1, v => boot.Context.debug.generation = v);
            seedSlider = Slide(gen, "Preview parameter A", 0, 1, .5f, v => { boot.Context.debug.paramA = v; }); swimSlider = Slide(gen, "Preview parameter B", 0, 1, .5f, v => { boot.Context.debug.paramB = v; }); Btn(gen, "Reset to original seed and settings", ResetGeneration); gen.style.display = DisplayStyle.None;
            // menu
            menu = Box(root, new Color(.004f, .008f, .016f, .86f)); menu.style.position = Position.Absolute; menu.style.left = menu.style.right = menu.style.top = menu.style.bottom = 0; menu.style.justifyContent = Justify.Center; menu.style.alignItems = Align.Center; Text(menu, "BEYOND THE EDITOR", 40, Ink).style.marginBottom = 26;
            Btn(menu, "Resume", () => Menu(false)); Btn(menu, "Replay from the first light", () => { boot.Clock.Seek(0); boot.Clock.Paused = false; Menu(false); }); loopBtn = Btn(menu, "", () => { boot.Clock.Loop = !boot.Clock.Loop; LoopText(); }); Btn(menu, "Cinematic / Free camera", () => { DemoInput.ToggleFree(boot); Menu(false); }); Btn(menu, "Show / hide HUD", () => { Visible = !Visible; Menu(false); }); Btn(menu, "Quit", () => Bootstrap.Quit(0)); menu.style.display = DisplayStyle.None; LoopText();
            // end title
            title = new VisualElement { pickingMode = PickingMode.Ignore }; title.style.position = Position.Absolute; title.style.left = title.style.right = 0; title.style.top = Length.Percent(60); title.style.alignItems = Align.Center; root.Add(title); titleText = Text(title, "BEYOND THE EDITOR", 46, Ink); titleText.style.letterSpacing = 18; titleSub = Text(title, "one light, generated by code", 20, Dim); titleSub.style.letterSpacing = 6; titleSub.style.marginTop = 10; title.style.opacity = 0;
            Visible = false;
        }
        readonly VisualElement head; readonly Button loopBtn;
        void LoopText() => loopBtn.text = "Loop: " + (boot.Clock.Loop ? "on" : "off");
        static VisualElement Box(VisualElement p, Color c) { var e = new VisualElement(); e.style.backgroundColor = c; p.Add(e); return e; }
        static void Pad(VisualElement e, float v, float h) { e.style.paddingTop = e.style.paddingBottom = v; e.style.paddingLeft = e.style.paddingRight = h; e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = 4; }
        static Label Text(VisualElement p, string s, int size, Color c) { var l = new Label(s); l.style.fontSize = size; l.style.color = c; l.style.marginLeft = l.style.marginRight = 0; p.Add(l); return l; }
        static Button Btn(VisualElement p, string s, Action a) { var b = new Button(a) { text = s, focusable = false }; b.style.fontSize = 19; b.style.color = Ink; b.style.backgroundColor = new Color(1, 1, 1, .07f); b.style.width = 380; b.style.height = 42; b.style.marginTop = 6; b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = 0; p.Add(b); return b; }
        static Slider Slide(VisualElement p, string s, float a, float b, float v, Action<float> f) { var l = Text(p, s, 15, Dim); l.style.marginTop = 10; var e = new Slider(a, b) { value = v, focusable = false }; e.style.height = 24; e.RegisterValueChangedCallback(x => f(x.newValue)); p.Add(e); return e; }
        void Scrub(float x) => boot.Clock.Seek(Mathf.Clamp01(x / Mathf.Max(1, marks.resolvedStyle.width)) * DemoClock.Duration);
        public void ResetGeneration() { genSlider.value = 1; seedSlider.value = .5f; swimSlider.value = .5f; }
        public void Menu(bool on) { MenuOpen = on; menu.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (on) wasPaused = boot.Clock.Paused; boot.Clock.Paused = on || wasPaused; LoopText(); }
        bool wasPaused;
        public void SetGeneration(bool on) { boot.Context.debug.generationMode = on; gen.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (!on) ResetGeneration(); }
        public bool PointerOver { get { if (dragging || MenuOpen) return true; var m = Mouse.current; if (m == null || root.panel == null) return false; var s = m.position.ReadValue(); var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(s.x, Screen.height - s.y)); return root.panel.Pick(p) != null; } }
        public void UpdateLoading() { if (boot.Director == null) return; loadLabel.text = "generating " + boot.Director.LoadingLabel; fill.style.width = Length.Percent(boot.Director.LoadingProgress * 100); }
        public void LoadingDone() => loading.style.display = DisplayStyle.None;

        public void Update()
        {
            double t = boot.Clock.Time; float o = M.Window(176.2f, 177.4f, 179.2f, 179.9f, t); if (Mathf.Abs(title.style.opacity.value - o) > .002f) title.style.opacity = o;
            if (!visible) return;
            head.style.left = Length.Percent((float)(t / DemoClock.Duration * 100));
            if (Time.unscaledTime < nextText) return; nextText = Time.unscaledTime + .2f;
            int c = boot.Director.ActiveChapter; if (c < 0) return; var s = boot.Director.Active.Stats; var p = boot.Perf; var d = boot.Context.debug;
            chapter.text = $"{c + 1}  {Chapters.Names[c]}     {(boot.Director.cameras.Free ? "FREE CAMERA" : "CINEMATIC")}{(boot.Clock.Paused ? "     PAUSED" : "")}{(c == 4 ? "     physics: baked PhysX track (reversible)" : "")}";
            timeLabel.text = $"{(int)t / 60:0}:{t % 60:00.0} / 3:00   x{boot.Clock.Speed:0.##}   bar {(int)(t / 2.5) + 1}/72{(boot.Clock.Loop ? "   LOOP" : "")}";
            stat.text = $"{p.Fps,6:F1} fps   frame {p.FrameMs,6:F2} ms\nCPU  {p.Cpu}\nGPU  {p.Gpu}\nparticles {s.particles,10:N0}\ninstances {s.instances,10:N0}\nscene tris {s.triangles,9:N0}\ndraws {p.Draws}   tris {p.Tris}\nmemory {p.MemoryMb:F0} MB   GC/frame {p.GcBytes} B\nquality {boot.Context.quality.level}   {Screen.width}x{Screen.height}\naudio drift {boot.Audio.LastDrift * 1000,5:F1} ms\nview {ViewNames[Mathf.Clamp(d.view, 0, ViewNames.Length - 1)]}";
            if (d.generationMode) genLabel.text = Steps(c, d.generation);
        }
        public static readonly string[] ViewNames = { "final", "normals", "uv", "part / LOD", "depth", "wireframe", "bounds" };
        static readonly string[][] GenSteps = { new[] { "seed points", "galaxy density", "spiral arms", "emission" }, new[] { "base noise", "ridges and erosion", "height and slope", "vegetation" }, new[] { "cross-section curves", "rings", "triangles", "fins", "material", "swimming", "surface particles" }, new[] { "road graph", "blocks", "building massing", "windows and traffic", "lighting" }, new[] { "source solid", "Voronoi cells", "fragments and colliders", "rigid-body solve" }, new[] { "hull section", "ship mesh", "SDF evaluation", "ray-marched result" }, new[] { "motif samples", "targets", "convergence" } };
        public static string Steps(int c, float g) { var s = GenSteps[c]; int k = Mathf.Min(s.Length - 1, (int)(g * s.Length)); return $"{Chapters.Names[c]}: step {k + 1}/{s.Length} - {s[k]}"; }
        public static int StepCount(int c) => GenSteps[c].Length;
        public void Dispose() { UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(panel); }
    }

    public static class DemoInput
    {
        static bool looking;
        public static void ToggleFree(Bootstrap b) { var d = b.Director; d.cameras.SetFree(!d.cameras.Free, d.cameras.Current); d.cameras.speed = d.Active.FreeSpeed; }
        public static void Update(Bootstrap b)
        {
            var k = Keyboard.current; var m = Mouse.current; var h = b.Hud; var c = b.Clock; if (k == null) return;
            if (k.escapeKey.wasPressedThisFrame) h.Menu(!h.MenuOpen); if (h.MenuOpen) return;
            if (k.spaceKey.wasPressedThisFrame) c.Paused = !c.Paused; if (k.fKey.wasPressedThisFrame) c.CycleSpeed(); if (k.hKey.wasPressedThisFrame) h.Visible = !h.Visible; if (k.lKey.wasPressedThisFrame) c.Loop = !c.Loop;
            if (k.leftArrowKey.wasPressedThisFrame) c.Step(-5); if (k.rightArrowKey.wasPressedThisFrame) c.Step(5); if (k.rKey.wasPressedThisFrame) ToggleFree(b); if (k.gKey.wasPressedThisFrame) h.SetGeneration(!b.Context.debug.generationMode);
            if (k.tabKey.wasPressedThisFrame) { h.Visible = true; b.Context.debug.view = (b.Context.debug.view + 1) % DemoHud.ViewNames.Length; }
            for (int i = 0; i < 7; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) c.Seek(Chapters.Starts[i]);
            var cam = b.Director.cameras; if (!cam.Free || m == null) { looking = false; return; }
            if (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame) looking = !h.PointerOver; if (!m.leftButton.isPressed && !m.rightButton.isPressed) looking = false;
            if (looking) cam.Look(m.delta.ReadValue()); float A(Key p, Key n) => (k[p].isPressed ? 1 : 0) - (k[n].isPressed ? 1 : 0);
            cam.Move(new Vector3(A(Key.D, Key.A), A(Key.E, Key.Q), A(Key.W, Key.S)), k.leftShiftKey.isPressed, Mathf.Min(Time.unscaledDeltaTime, .1f), b.Director.Active.FreeRange);
        }
    }
}
