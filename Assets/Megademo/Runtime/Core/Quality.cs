using System;
using UnityEngine;

namespace Megademo
{
    public enum QualityLevel { Low, Medium, High, Ultra }

    public sealed class Quality
    {
        public QualityLevel level;
        public int stars, whaleParticles, fish, buildings, bodies, debris, sdfSteps, shadowResolution, cars, ships, trails, trees, rain;
        public float fxScale; // resolution scale for ray-marched effects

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
                trails = P(250, 500, 1000, 1500),
                trees = P(6000, 14000, 30000, 50000),
                rain = P(8000, 16000, 32000, 64000),
                fxScale = i == 0 ? 0.4f : i == 3 ? 0.75f : 0.5f
            };
        }
        public static bool TryParse(string s, out QualityLevel q) => Enum.TryParse(s, true, out q) && Enum.IsDefined(typeof(QualityLevel), q);
    }
}
