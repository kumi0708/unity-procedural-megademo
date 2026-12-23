using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Megademo
{
    /// Opens every screen of the application inside the Player, clicks through it with synthetic mouse and keyboard events and saves back-buffer pictures.
    public sealed class UiShots
    {
        readonly Bootstrap b; public bool Passed { get; private set; } readonly List<string> log = new List<string>(); int fails, direct; string dir; int n;
        public UiShots(Bootstrap b) { this.b = b; }
        void Check(bool ok, string what) { log.Add((ok ? "PASS " : "FAIL ") + what); if (!ok) { fails++; Debug.LogWarning("[UI] FAIL " + what); } }
        static IEnumerator Wait(float s) { float e = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < e) yield return null; }
        IEnumerator Shot(string name) { yield return Wait(.7f); yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, $"{n++:00}_{name}.png"), t.EncodeToPNG()); Object.Destroy(t); }
        VisualElement Root => b.GetComponentInChildren<UIDocument>().rootVisualElement;
        static Vector2 Center(VisualElement e) { var r = e.worldBound; var root = e.panel.visualTree.worldBound; return new Vector2(r.center.x / root.width * Screen.width, (1 - r.center.y / root.height) * Screen.height); }
        Button Find(string text) => Root.Query<Button>().Where(x => (x.text == text || x.Q<Label>()?.text == text) && x.worldBound.width > 1).First();
        IEnumerator Mouse_(Vector2 p, bool down, Vector2 delta = default) { var m = Mouse.current; var s = new MouseState { position = p, delta = delta }; if (down) s = s.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left); InputSystem.QueueStateEvent(m, s); yield return null; yield return null; }
        IEnumerator Click(string text) { var e = Find(text); Check(e != null, "button exists: " + text); if (e == null) yield break; if (!Application.isFocused) { direct++; using (var ev = NavigationSubmitEvent.GetPooled()) { ev.target = e; e.SendEvent(ev); } yield return Wait(.35f); yield break; } var p = Center(e); yield return Mouse_(p, false); yield return Mouse_(p, true); yield return Mouse_(p, false); yield return Wait(.25f); }
        IEnumerator Key_(Key k, float hold = 0) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k)); yield return null; if (hold > 0) yield return Wait(hold); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return null; yield return null; }
        public IEnumerator Run(string output)
        {
            dir = output; Directory.CreateDirectory(dir); // Own devices: whatever the person at the computer does with the real mouse must not reach the test.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var d in new List<InputDevice>(InputSystem.devices)) if (d is Mouse || d is Keyboard) InputSystem.DisableDevice(d); InputSystem.AddDevice<Mouse>().MakeCurrent(); InputSystem.AddDevice<Keyboard>().MakeCurrent(); var h = b.Hud; h.Interactive = true; b.Audio.Mute = true; b.Settings.language = "ja"; string L(string s) => s;
            h.ShowTitle(); yield return Wait(.5f); yield return Shot("title"); Check(h.Screen_ == UiScreen.Title, "title is shown");
            yield return Click(L("設定")); Check(h.Screen_ == UiScreen.Settings, "settings opens by click"); yield return Shot("settings"); yield return Click("English"); yield return Wait(.3f); Check(Find("Back") != null, "language switches to English"); yield return Shot("settings_en"); yield return Click("日本語"); yield return Wait(.3f); yield return Click(L("戻る")); Check(h.Screen_ == UiScreen.Title, "back returns to the title");
            yield return Click(L("アプリ情報")); Check(h.Screen_ == UiScreen.Info, "information screen opens"); yield return Shot("info"); yield return Click(L("戻る")); yield return Click(L("操作ガイド")); yield return Shot("help"); yield return Key_(Key.Escape); Check(h.Screen_ == UiScreen.Title, "Esc returns to the title"); yield return Click(L("章を選ぶ")); yield return Shot("chapters"); yield return Click(L("戻る"));
            yield return Click(L("自由に探索する")); yield return Shot("places"); yield return Click(L("クジラの海")); yield return Wait(.5f); Check(h.Spot != null && b.Director.cameras.Free && !h.MenuOpen, "a place opens in the free camera"); yield return Shot("explore_whale");
            var cam = b.Context.camera.transform; var p0 = cam.position; yield return Key_(Key.W, .6f); yield return Wait(.2f); Check((cam.position - p0).magnitude > .5f, "W moves the free camera"); var r0 = cam.rotation; var c = new Vector2(Screen.width * .5f, Screen.height * .5f); yield return Mouse_(c, false); yield return Mouse_(c, true); for (int i = 0; i < 6; i++) yield return Mouse_(c, true, new Vector2(30, 5)); Check(Quaternion.Angle(r0, cam.rotation) > 3, "dragging turns the free camera"); yield return Mouse_(c, false);
            yield return Key_(Key.Space); double t0 = b.Clock.Time; yield return Wait(.4f); Check(b.Clock.Time == t0, "space freezes time"); p0 = cam.position; yield return Key_(Key.D, .4f); Check((cam.position - p0).magnitude > .2f, "camera moves while time is frozen"); yield return Shot("explore_frozen"); yield return Key_(Key.Space);
            foreach (var s in ExploreSpot.All) { int e0 = b.ErrorCount; h.Explore(s); yield return Wait(.6f); Check(b.Director.ActiveChapter == s.chapter && b.Director.cameras.Free, "place " + s.en); double lo = 1e9, hi = -1e9; for (int i = 0; i < 20; i++) { yield return null; lo = System.Math.Min(lo, b.Clock.Time); hi = System.Math.Max(hi, b.Clock.Time); } Check(lo >= s.a - .01 && hi <= s.b + .01, "time stays inside " + s.en); yield return Shot("place_" + s.en.Replace(" ", "_")); Check(b.ErrorCount == e0, s.en + " without errors"); }
            yield return Key_(Key.Escape); Check(h.Screen_ == UiScreen.Pause && b.Clock.Paused, "Esc opens the menu and pauses"); yield return Shot("pause"); yield return Click(L("続ける")); Check(!h.MenuOpen && !b.Clock.Paused, "resume"); h.PlayFilm(33); yield return Wait(.6f); Check(!b.Director.cameras.Free && h.Spot == null, "film mode"); yield return Shot("film"); h.Tech = true; h.SetGeneration(true); h.SetGenerationStep(.5f); yield return Shot("film_technical"); h.SetGeneration(false); h.Tech = false;
            h.ExploreHere(); yield return Wait(.3f); Check(b.Director.cameras.Free, "look around from the film"); yield return Key_(Key.R); Check(!b.Director.cameras.Free, "R returns to the film"); log.Add($"INFO clicks sent directly because the window had no focus: {direct}"); Passed = fails == 0; File.WriteAllLines(Path.Combine(dir, "ui.txt"), log); Debug.Log($"[UI] {log.Count - 1 - fails}/{log.Count - 1} passed, direct clicks {direct}");
        }
    }
}
