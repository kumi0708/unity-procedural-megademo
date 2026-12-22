using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Megademo
{
    /// Small UI Toolkit vocabulary shared by every screen: colours, text, buttons, vector icons. No image or font files are used.
    public static class UiKit
    {
        public static readonly Color Ink = new Color(.94f, .97f, 1f), Dim = new Color(.94f, .97f, 1f, .66f), Glass = new Color(.018f, .030f, .050f, .78f), Line = new Color(1, 1, 1, .13f), Accent = new Color(.48f, .87f, 1f), Hover = new Color(.48f, .87f, 1f, .20f), Idle = new Color(.10f, .16f, .21f, .62f), Clear = new Color(0, 0, 0, 0), Night = new Color(0, .006f, .014f), Lit = new Color(.62f, .92f, 1f);
        public static bool Ja = true; public static string L(string ja, string en) => Ja ? ja : en;

        /// Japanese capable font from the operating system (nothing is bundled). Falls back to the theme font.
        public static void ApplyFont(VisualElement root)
        {
            foreach (var f in new[] { "Yu Gothic UI", "Meiryo UI", "Meiryo", "Segoe UI" }) { FontAsset a = null; try { a = FontAsset.CreateFontAsset(f, "Regular"); } catch (Exception) { } if (a) { a.hideFlags = HideFlags.HideAndDontSave; root.style.unityFontDefinition = FontDefinition.FromSDFFont(a); return; } }
        }
        public static VisualElement Box(VisualElement p, Color c) { var e = new VisualElement(); e.style.backgroundColor = c; p?.Add(e); return e; }
        public static VisualElement Row(VisualElement p, Justify j = Justify.FlexStart) { var e = new VisualElement(); e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; e.style.justifyContent = j; p?.Add(e); return e; }
        public static VisualElement Fill(VisualElement e) { e.style.position = Position.Absolute; e.style.left = e.style.right = e.style.top = e.style.bottom = 0; return e; }
        public static void Round(VisualElement e, float r) { e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r; }
        public static void Border(VisualElement e, Color c, float w) { e.style.borderTopWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = e.style.borderRightWidth = w; e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = c; }
        public static void Pad(VisualElement e, float v, float h) { e.style.paddingTop = e.style.paddingBottom = v; e.style.paddingLeft = e.style.paddingRight = h; }
        public static void Margin(VisualElement e, float t, float r, float b, float l) { e.style.marginTop = t; e.style.marginRight = r; e.style.marginBottom = b; e.style.marginLeft = l; }
        public static void Ease(VisualElement e, params string[] props) { var n = new List<StylePropertyName>(); foreach (var p in props) n.Add(new StylePropertyName(p)); e.style.transitionProperty = n; e.style.transitionDuration = new List<TimeValue> { new TimeValue(160, TimeUnit.Millisecond) }; }
        public static Label Text(VisualElement p, string s, int size, Color c, bool bold = false) { var l = new Label(s) { pickingMode = PickingMode.Ignore }; l.style.fontSize = size; l.style.color = c; Margin(l, 0, 0, 0, 0); Pad(l, 0, 0); if (bold) l.style.unityFontStyleAndWeight = FontStyle.Bold; p?.Add(l); return l; }

        /// Button with hover, press and keyboard-focus feedback.
        public static Button Btn(VisualElement p, string s, Action a, int size = 20, bool focus = true)
        {
            var b = new Button(a) { text = s, focusable = focus }; b.style.fontSize = size; b.style.color = Ink; b.style.backgroundColor = Idle; b.style.backgroundImage = StyleKeyword.None; b.style.unityTextAlign = TextAnchor.MiddleCenter; Border(b, Clear, 1); Round(b, 6); Margin(b, 0, 0, 0, 0); Pad(b, 0, 18); b.style.height = 48; Ease(b, "background-color", "border-color", "scale");
            void On() { b.style.backgroundColor = b.ClassListContains("on") ? Lit : Hover; Border(b, b.ClassListContains("on") ? Ink : Accent, 1); } void Off() { b.style.backgroundColor = b.ClassListContains("on") ? Accent : Idle; Border(b, Clear, 1); }
            b.RegisterCallback<PointerEnterEvent>(_ => On()); b.RegisterCallback<PointerLeaveEvent>(_ => Off()); b.RegisterCallback<FocusInEvent>(_ => On()); b.RegisterCallback<FocusOutEvent>(_ => Off());
            p?.Add(b); return b;
        }
        public static void Toggle(Button b, bool on) { b.EnableInClassList("on", on); b.style.backgroundColor = on ? Accent : Idle; b.style.color = on ? Night : Ink; b.style.unityFontStyleAndWeight = on ? FontStyle.Bold : FontStyle.Normal; if (b.childCount > 0 && b[0] is Icon i) i.Tint = on ? Night : Ink; }
        public static Button IconBtn(VisualElement p, string icon, string tip, Action a, float size = 44)
        {
            var b = Btn(p, "", a, 16, false); b.style.width = b.style.height = size; Pad(b, 0, 0); Round(b, size * .5f); b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center; b.style.marginRight = 6; b.tooltip = tip;
            var i = new Icon(icon) { pickingMode = PickingMode.Ignore }; i.style.width = i.style.height = size * .46f; b.Add(i); return b;
        }
        public static Slider Slide(VisualElement p, float a, float b, float v, Action<float> f, float width = 0)
        {
            var e = new Slider(a, b) { value = v, focusable = false }; e.style.height = 26; Margin(e, 0, 0, 0, 0); if (width > 0) e.style.width = width; else e.style.flexGrow = 1; e.RegisterValueChangedCallback(x => f(x.newValue));
            var tr = e.Q(className: "unity-base-slider__tracker"); if (tr != null) { tr.style.backgroundColor = new Color(1, 1, 1, .22f); Border(tr, Clear, 0); Round(tr, 2); } var kn = e.Q(className: "unity-base-slider__dragger"); if (kn != null) { kn.style.backgroundColor = Accent; Border(kn, Clear, 0); Round(kn, 6); }
            p?.Add(e); return e;
        }
        static readonly Dictionary<string, Texture2D> thumbs = new Dictionary<string, Texture2D>();
        /// Previews are frames rendered by this demo itself (Scripts/thumbs.ps1); without them a plain gradient tile is shown.
        public static Texture2D Thumb(string name)
        {
            if (thumbs.TryGetValue(name, out var t) && t) return t; var p = Path.Combine(Application.streamingAssetsPath, "Thumbs", name + ".jpg"); if (!File.Exists(p)) return null; t = new Texture2D(2, 2, TextureFormat.RGB24, true) { hideFlags = HideFlags.HideAndDontSave }; t.LoadImage(File.ReadAllBytes(p)); return thumbs[name] = t;
        }
    }

    /// Dark veil that fades out to the right, so text stays readable without a visible edge.
    public sealed class Veil : VisualElement
    {
        public Veil() { pickingMode = PickingMode.Ignore; generateVisualContent += c => { float w = contentRect.width, h = contentRect.height; if (w < 1) return; const int n = 12; var m = c.Allocate((n + 1) * 2, n * 6); for (int i = 0; i <= n; i++) { float u = (float)i / n, a = .66f * (1 - u * u * (3 - 2 * u)); var k = (Color32)new Color(.003f, .010f, .018f, a); m.SetNextVertex(new Vertex { position = new Vector3(u * w, 0, Vertex.nearZ), tint = k }); m.SetNextVertex(new Vertex { position = new Vector3(u * w, h, Vertex.nearZ), tint = k }); } for (int i = 0; i < n; i++) { int o = i * 2; foreach (var q in new[] { 0, 2, 3, 0, 3, 1 }) m.SetNextIndex((ushort)(o + q)); } }; }
    }

    /// Icons drawn with Painter2D.
    public sealed class Icon : VisualElement
    {
        string kind; public string Kind { get => kind; set { if (kind == value) return; kind = value; MarkDirtyRepaint(); } } Color tint = UiKit.Ink; public Color Tint { set { tint = value; MarkDirtyRepaint(); } } public Icon(string k) { kind = k; generateVisualContent += Draw; }
        void Draw(MeshGenerationContext c)
        {
            float w = contentRect.width, h = contentRect.height; if (w < 1) return; var p = c.painter2D; p.strokeColor = p.fillColor = tint; p.lineWidth = Mathf.Max(1.6f, w * .09f); p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; Vector2 V(float x, float y) => new Vector2(x * w, y * h);
            void Poly(bool fill, params float[] a) { p.BeginPath(); p.MoveTo(V(a[0], a[1])); for (int i = 2; i < a.Length; i += 2) p.LineTo(V(a[i], a[i + 1])); if (fill) { p.ClosePath(); p.Fill(); } else p.Stroke(); } void Arc(float x, float y, float r, float a, float b) { p.BeginPath(); p.Arc(V(x, y), r * w, a, b); p.Stroke(); }
            switch (kind)
            {
                case "play": Poly(true, .22f, .08f, .92f, .5f, .22f, .92f); break;
                case "pause": Poly(true, .18f, .1f, .40f, .1f, .40f, .9f, .18f, .9f); Poly(true, .60f, .1f, .82f, .1f, .82f, .9f, .60f, .9f); break;
                case "back": Poly(false, .55f, .15f, .2f, .5f, .55f, .85f); Poly(false, .9f, .15f, .55f, .5f, .9f, .85f); break;
                case "next": Poly(false, .45f, .15f, .8f, .5f, .45f, .85f); Poly(false, .1f, .15f, .45f, .5f, .1f, .85f); break;
                case "loop": Arc(.5f, .5f, .38f, -40, 250); Poly(true, .34f, .0f, .62f, .12f, .36f, .30f); break;
                case "free": Arc(.5f, .5f, .40f, 0, 360); Poly(true, .70f, .28f, .56f, .58f, .30f, .72f, .44f, .42f); break;
                case "photo": Poly(false, .06f, .28f, .30f, .28f, .38f, .14f, .62f, .14f, .70f, .28f, .94f, .28f, .94f, .86f, .06f, .86f, .06f, .28f); Arc(.5f, .56f, .17f, 0, 360); break;
                case "menu": Poly(false, .1f, .22f, .9f, .22f); Poly(false, .1f, .5f, .9f, .5f); Poly(false, .1f, .78f, .9f, .78f); break;
                case "sound": Poly(true, .08f, .36f, .26f, .36f, .50f, .14f, .50f, .86f, .26f, .64f, .08f, .64f); Arc(.52f, .5f, .22f, -50, 50); Arc(.52f, .5f, .40f, -50, 50); break;
                case "mute": Poly(true, .08f, .36f, .26f, .36f, .50f, .14f, .50f, .86f, .26f, .64f, .08f, .64f); Poly(false, .66f, .36f, .94f, .64f); Poly(false, .94f, .36f, .66f, .64f); break;
                case "gen": Poly(false, .5f, .06f, .92f, .30f, .92f, .72f, .5f, .95f, .08f, .72f, .08f, .30f, .5f, .06f); Poly(false, .08f, .30f, .5f, .52f, .92f, .30f); Poly(false, .5f, .52f, .5f, .95f); break;
                case "help": Arc(.5f, .34f, .24f, 180, 400); Poly(false, .66f, .52f, .5f, .62f, .5f, .70f); Arc(.5f, .90f, .02f, 0, 360); break;
            }
        }
    }
}
