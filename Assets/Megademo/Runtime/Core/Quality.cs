using System;
using UnityEngine;

namespace Megademo
{
    public enum QualityLevel { Low, Medium, High, Ultra }

    public sealed class Quality
    {
        public QualityLevel level;
        public int stars, whaleParticles, fish, buildings, bodies, debris, sdfSteps, shadowResolution, cars, people, ships, trails, trees, rain;
        public float renderScale; // internal resolution; the rest is reconstructed by STP
        public float fxScale; // resolution scale for ray-marched effects

        /// STP needs a fixed scale; anything else makes HDRP fall back to plain stretching.
        public static void ApplyScale(float scale)
        {
            if (!(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.HighDefinition.HDRenderPipelineAsset a)) return; var s = a.currentPlatformRenderPipelineSettings; var d = s.dynamicResolutionSettings; bool on = scale < .999f; float p = scale * 100;
            if (d.enabled == on && d.forceResolution && Mathf.Approximately(d.forcedPercentage, p)) return; d.enabled = on; d.forceResolution = true; d.forcedPercentage = p; s.dynamicResolutionSettings = d; a.currentPlatformRenderPipelineSettings = s;
        }
        public static Quality Get(QualityLevel l)
        {
            int i = (int)l; int P(int a, int b, int c, int d) => i == 0 ? a : i == 1 ? b : i == 2 ? c : d;
            return new Quality
            {
                level = l,
                stars = P(100000, 400000, 1000000, 2000000),
                whaleParticles = P(12000, 45000, 90000, 180000),
                fish = P(1000, 3500, 7000, 20000),
                buildings = P(300, 700, 1200, 2000),
                bodies = P(60, 150, 300, 600),
                debris = P(2000, 8000, 20000, 40000),
                sdfSteps = P(48, 80, 128, 192),
                shadowResolution = P(1024, 1024, 2048, 4096),
                cars = P(150, 350, 600, 1000),
                ships = P(16, 32, 64, 96),
                people = P(250, 700, 1500, 2400),
                trails = P(250, 500, 1000, 1500),
                trees = P(16000, 40000, 80000, 120000),
                rain = P(8000, 16000, 32000, 64000),
                renderScale = i == 0 ? .6f : i == 1 ? .67f : i == 2 ? .75f : .85f,
                fxScale = i == 0 ? 0.4f : i == 3 ? 0.75f : 0.5f
            };
        }
        public static bool TryParse(string s, out QualityLevel q) => Enum.TryParse(s, true, out q) && Enum.IsDefined(typeof(QualityLevel), q);
    }
}
