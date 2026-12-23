using UnityEngine;
using UnityEngine.InputSystem;

namespace Megademo
{
    /// Keyboard, mouse and gamepad. While a menu is open only navigation keys are handled, so the camera never reacts to UI use.
    public static class DemoInput
    {
        public static bool Looking { get; private set; }
        public static void ToggleFree(Bootstrap b) { var h = b.Hud; if (h.Interactive) { if (h.Spot != null) h.PlayFilm(b.Clock.Time); else h.ExploreHere(); return; } var d = b.Director; d.cameras.SetFree(!d.cameras.Free, d.cameras.Current); d.cameras.speed = d.Active.FreeSpeed; }
        static void Look(bool on) { if (Looking == on) return; Looking = on; Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !on; }
        public static void Update(Bootstrap b)
        {
            var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current; var h = b.Hud; var c = b.Clock; var cam = b.Director.cameras;
            if (k != null && k.escapeKey.wasPressedThisFrame || g != null && g.startButton.wasPressedThisFrame) h.Back(); else if (h.MenuOpen && g != null && g.buttonEast.wasPressedThisFrame) h.Back();
            if (h.MenuOpen) { Look(false); if (k != null && (k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame) || g != null && (g.dpad.up.wasPressedThisFrame || g.dpad.down.wasPressedThisFrame || g.leftStick.ReadValue().magnitude > .5f)) h.UsedKeys(); cam.Stop(); return; }
            Vector3 move = default; bool fast = false;
            if (k != null)
            {
                if (k.spaceKey.wasPressedThisFrame) c.Paused = !c.Paused; if (k.hKey.wasPressedThisFrame) { h.Visible = !h.Visible; if (h.Interactive && !h.Visible) h.Toast(UiKit.L("H でもう一度表示", "Press H to show the interface again"), 1.6f); } if (k.pKey.wasPressedThisFrame) h.Photo(); if (k.mKey.wasPressedThisFrame) h.Mute(); if (k.tKey.wasPressedThisFrame) h.Tech = !h.Tech; if (k.iKey.wasPressedThisFrame) h.Open(UiScreen.Info); if (k.rKey.wasPressedThisFrame) ToggleFree(b); if (k.gKey.wasPressedThisFrame) h.SetGeneration(!b.Context.debug.generationMode);
                if (k.f11Key.wasPressedThisFrame && h.Interactive) { var s = b.Settings; s.fullscreen = !s.fullscreen; if (s.fullscreen) s.width = s.height = 0; else { s.width = 1600; s.height = 900; } s.Save(); s.ApplyDisplay(); }
                if (k.tabKey.wasPressedThisFrame) { h.Tech = true; b.Context.debug.view = (b.Context.debug.view + 1) % DemoHud.ViewNames.Length; }
                if (h.Spot == null) { if (k.fKey.wasPressedThisFrame) c.CycleSpeed(); if (k.lKey.wasPressedThisFrame) c.Loop = !c.Loop; if (k.leftArrowKey.wasPressedThisFrame) c.Step(-5); if (k.rightArrowKey.wasPressedThisFrame) c.Step(5); for (int i = 0; i < 7; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) c.Seek(Chapters.Starts[i]); }
                else { if (k.homeKey.wasPressedThisFrame) h.ResetView(); for (int i = 0; i < 9; i++) if (k[Key.Digit1 + i].wasPressedThisFrame && i < ExploreSpot.All.Length) { h.Explore(ExploreSpot.All[i]); break; } }
                float A(Key p, Key n) => (k[p].isPressed ? 1 : 0) - (k[n].isPressed ? 1 : 0); move = new Vector3(A(Key.D, Key.A), A(Key.E, Key.Q), A(Key.W, Key.S)); fast = k.leftShiftKey.isPressed;
                if (h.Spot != null) move += new Vector3(A(Key.RightArrow, Key.LeftArrow), 0, A(Key.UpArrow, Key.DownArrow));
            }
            if (g != null) { if (g.buttonSouth.wasPressedThisFrame) c.Paused = !c.Paused; if (g.buttonNorth.wasPressedThisFrame) ToggleFree(b); if (g.buttonWest.wasPressedThisFrame) h.Visible = !h.Visible; if (g.rightStickButton.wasPressedThisFrame) h.ResetView(); if (g.leftShoulder.wasPressedThisFrame) cam.ScaleSpeed(-1); if (g.rightShoulder.wasPressedThisFrame) cam.ScaleSpeed(1); var l = g.leftStick.ReadValue(); move += new Vector3(l.x, g.rightTrigger.ReadValue() - g.leftTrigger.ReadValue(), l.y); fast |= g.leftStickButton.isPressed; }
            if (!cam.Free) { Look(false); return; } float dt = Mathf.Min(Time.unscaledDeltaTime, .1f), sens = b.Settings.sensitivity, inv = b.Settings.invertY ? -1 : 1;
            if (m != null)
            {
                bool over = h.PointerOver; if ((m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame) && !over) Look(true); if (!m.leftButton.isPressed && !m.rightButton.isPressed) Look(false); if (Looking) { var d = m.delta.ReadValue() * sens; cam.Look(new Vector2(d.x, d.y * inv)); } float w = m.scroll.ReadValue().y; if (Mathf.Abs(w) > .01f && !over) cam.ScaleSpeed(Mathf.Sign(w));
            }
            if (g != null) { var r = g.rightStick.ReadValue(); cam.Look(new Vector2(r.x, r.y * inv) * (r.magnitude * 1100 * sens * dt)); }
            cam.Move(Vector3.ClampMagnitude(move, 1), fast, dt, b.Director.Active);
        }
    }
}
