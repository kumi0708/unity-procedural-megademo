using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Megademo.Editor
{
    /// The application icon is computed too: an eclipse ring with a diffraction star on a night gradient.
    public static class AppIcon
    {
        public const string PathName = "Assets/Megademo/Settings/Icon.png";
        public static Color Pixel(float x, float y) // -1..1
        {
            var q = new Vector2(Mathf.Max(Mathf.Abs(x) - .70f, 0), Mathf.Max(Mathf.Abs(y) - .70f, 0)); float a = Mathf.Clamp01((.26f - q.magnitude) / .02f); float r = Mathf.Sqrt(x * x + y * y), an = Mathf.Atan2(y, x);
            var c = Color.Lerp(new Color(.010f, .020f, .060f), new Color(.020f, .110f, .190f), Mathf.Clamp01(.5f - .55f * y + .2f * x)); float lit = Mathf.Pow(.5f + .5f * Mathf.Cos(an - .75f), 2.2f), d = r - .56f; float ring = Mathf.Exp(-d * d * 1700) * (.25f + 1.5f * lit), glow = Mathf.Exp(-Mathf.Abs(d) * (d > 0 ? 9 : 26)) * (.10f + .75f * lit);
            c += new Color(1, .80f, .52f) * ring + Color.Lerp(new Color(.15f, .55f, 1), new Color(1, .60f, .30f), lit) * glow; float sx = x - .41f, sy = y - .382f, sr = Mathf.Sqrt(sx * sx + sy * sy); c += new Color(1, .94f, .82f) * (Mathf.Exp(-sr * sr * 260) * 2 + Mathf.Exp(-Mathf.Abs(sy) * 90) * Mathf.Exp(-Mathf.Abs(sx) * 5.5f) + Mathf.Exp(-Mathf.Abs(sx) * 90) * Mathf.Exp(-Mathf.Abs(sy) * 5.5f)); if (r < .54f) c = Color.Lerp(c, new Color(.004f, .008f, .020f), Mathf.Clamp01((.54f - r) * 30) * .80f);
            return new Color(Mathf.Clamp01(1 - Mathf.Exp(-c.r * 1.5f)), Mathf.Clamp01(1 - Mathf.Exp(-c.g * 1.5f)), Mathf.Clamp01(1 - Mathf.Exp(-c.b * 1.5f)), a);
        }
        public static void Apply()
        {
            const int n = 512; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var px = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var s = Color.clear; for (int k = 0; k < 4; k++) s += Pixel((x + .25f + .5f * (k & 1)) / n * 2 - 1, (y + .25f + .5f * (k >> 1)) / n * 2 - 1) * .25f; px[y * n + x] = s; }
            t.SetPixels(px); File.WriteAllBytes(PathName, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(PathName);
            var imp = (TextureImporter)AssetImporter.GetAtPath(PathName); if (imp.textureType != TextureImporterType.GUI || imp.mipmapEnabled) { imp.textureType = TextureImporterType.GUI; imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport(); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(PathName); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any); AssetDatabase.SaveAssets();
        }
    }
}
