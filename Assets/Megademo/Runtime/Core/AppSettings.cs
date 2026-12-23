using System;
using System.IO;
using UnityEngine;

namespace Megademo
{
    /// User preferences of the interactive application, stored as JSON next to Unity's own player data. Automated runs never read it.
    [Serializable]
    public sealed class AppSettings
    {
        public int quality = 2, width, height, fps; public bool fullscreen = true, vsync = true, invertY, captions = true, reduceFlashes, showFps = true;
        public float volume = .8f, sensitivity = 1, uiScale = 1; public string language = "";
        public static readonly int[] FpsCaps = { 0, 30, 60, 120 };
        static string PathName => Path.Combine(Application.persistentDataPath, "settings.json");
        public bool Japanese => language == "ja" || (language != "en" && Application.systemLanguage == SystemLanguage.Japanese);

        public static AppSettings Load()
        {
            var s = new AppSettings();
            try { if (File.Exists(PathName)) JsonUtility.FromJsonOverwrite(File.ReadAllText(PathName), s); } catch (Exception e) { Debug.LogWarning("[Settings] unreadable, using defaults: " + e.Message); s = new AppSettings(); }
            s.Clamp(); return s;
        }
        public void Clamp() { quality = Mathf.Clamp(quality, 0, 3); fps = Mathf.Clamp(fps, 0, FpsCaps.Length - 1); volume = Mathf.Clamp01(volume); sensitivity = Mathf.Clamp(sensitivity, .2f, 3); uiScale = Mathf.Clamp(uiScale, .8f, 1.4f); }
        public void Save() { try { Clamp(); File.WriteAllText(PathName, JsonUtility.ToJson(this, true)); } catch (Exception e) { Debug.LogWarning("[Settings] not saved: " + e.Message); } }
        public void ApplyDisplay()
        {
            QualitySettings.vSyncCount = vsync ? 1 : 0; Application.targetFrameRate = FpsCaps[fps] == 0 ? -1 : FpsCaps[fps];
            if (Application.isEditor) return; int w = width > 0 ? width : Screen.currentResolution.width, h = height > 0 ? height : Screen.currentResolution.height; var mode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (Screen.width != w || Screen.height != h || Screen.fullScreenMode != mode) Screen.SetResolution(w, h, mode);
        }
    }

    /// Places that can be explored with the free camera. Time swings back and forth inside [a, b], so every spot stays alive forever.
    public sealed class ExploreSpot
    {
        public string ja, en, noteJa, noteEn, camera; public int chapter; public float start, a, b, speed;
        ExploreSpot(string ja, string en, string noteJa, string noteEn, int chapter, string camera, float start, float a, float b, float speed) { this.ja = ja; this.en = en; this.noteJa = noteJa; this.noteEn = noteEn; this.chapter = chapter; this.camera = camera; this.start = start; this.a = a; this.b = b; this.speed = speed; }
        public static readonly ExploreSpot[] All =
        {
            new ExploreSpot("渦巻銀河", "Spiral galaxy", "100万の星のあいだを飛ぶ", "Fly between a million stars", 0, "free1", 10.5f, 8, 11.9f, .35f),
            new ExploreSpot("ブラックホール", "Black hole", "曲がる光と降着円盤", "Bent light and the accretion disk", 0, "cinematic", 14, 13.3f, 16.9f, .35f),
            new ExploreSpot("青い惑星", "Blue planet", "軌道上から雲と海を見下ろす", "Clouds and oceans from orbit", 1, "cinematic", 21.5f, 20, 24.5f, .35f),
            new ExploreSpot("渓谷と森", "Valley and forest", "侵食地形と6種の樹木", "Eroded terrain and six tree species", 1, "cinematic", 34, 30, 38.5f, .5f),
            new ExploreSpot("朝焼けの海岸", "Coast at dawn", "波と雲、水中にも潜れる", "Waves and clouds; you can dive too", 1, "coast", 42, 39, 46.4f, .6f),
            new ExploreSpot("クジラの海", "Whale", "ザトウクジラと7000匹の魚", "A humpback and 7000 fish", 2, "side", 64, 58, 76, 1),
            new ExploreSpot("雨の都市", "City in the rain", "1200棟と交差点を渡る車列", "1200 buildings and live traffic", 3, "cinematic", 95, 90, 106, 1),
            new ExploreSpot("崩れるモノリス", "Falling monolith", "崩壊と巻き戻しを好きな角度から", "Collapse and rewind from any angle", 4, "cinematic", 114, 111, 138, 1),
            new ExploreSpot("星間艦隊", "Star fleet", "星雲を進む64隻", "64 ships crossing a nebula", 5, "cinematic", 146, 141, 154, .6f),
            new ExploreSpot("フラクタル回廊", "Fractal corridor", "数式だけでできた空間", "A space made only of equations", 5, "cinematic", 165, 163, 168, .4f),
            new ExploreSpot("記憶の光", "Points of memory", "点群が形を変え続ける", "A point cloud that keeps changing", 6, "cinematic", 174, 170.6f, 176.5f, .5f),
        };
    }
}
