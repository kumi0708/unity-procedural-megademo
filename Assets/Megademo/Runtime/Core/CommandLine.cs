using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Megademo
{
    /// Project specific --demo-* arguments. Unknown or malformed --demo-* options are reported as errors.
    public sealed class CommandLine
    {
        public string scene, camera = "cinematic", quality = "High", capture, capturePlan, benchmark;
        public double time = double.NaN, duration = 180, warmup = 30;
        public int width, height; public float scale = float.NaN;
        public bool paused, autoExit, noLoop, hud, mute, smoke, single, qualityGiven, any; public string uiPlan;
        public readonly List<string> errors = new List<string>();

        public static CommandLine Parse(string[] a)
        {
            var c = new CommandLine();
            for (int i = 0; i < a.Length; i++)
            {
                if (!a[i].StartsWith("--demo-", StringComparison.Ordinal)) continue;
                string k = a[i]; c.any = true;
                string Next() { if (i + 1 >= a.Length || a[i + 1].StartsWith("--")) { c.errors.Add(k + " needs a value"); return null; } return a[++i]; }
                double Num() { var s = Next(); if (s != null && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && !double.IsNaN(d) && d >= 0) return d; c.errors.Add(k + " needs a non-negative number"); return 0; }
                switch (k)
                {
                    case "--demo-scene": c.scene = Next(); if (c.scene != null && Chapters.Parse(c.scene) < 0) c.errors.Add("unknown scene " + c.scene); break;
                    case "--demo-time": c.time = Num(); if (c.time > DemoClock.Duration) c.errors.Add("time out of range"); break;
                    case "--demo-camera": c.camera = Next(); break;
                    case "--demo-quality": c.qualityGiven = true; c.quality = Next(); if (!Quality.TryParse(c.quality, out _)) c.errors.Add("unknown quality " + c.quality); break;
                    case "--demo-capture": c.capture = Out(c, Next()); break;
                    case "--demo-capture-plan": c.capturePlan = Next(); if (c.capturePlan != null && !File.Exists(c.capturePlan)) c.errors.Add("plan not found " + c.capturePlan); break;
                    case "--demo-benchmark": c.benchmark = Out(c, Next()); break;
                    case "--demo-duration": c.duration = Num(); break;
                    case "--demo-warmup": c.warmup = Num(); break;
                    case "--demo-scale": c.scale = (float)Num(); if (c.scale < .5f || c.scale > 1) c.errors.Add("scale must be between 0.5 and 1"); break;
                    case "--demo-paused": c.paused = true; break;
                    case "--demo-auto-exit": c.autoExit = true; break;
                    case "--demo-no-loop": c.noLoop = true; break;
                    case "--demo-hud": c.hud = true; break;
                    case "--demo-mute": c.mute = true; break;
                    case "--demo-ui-shots": c.uiPlan = Out(c, Next()); break;
                    case "--demo-smoke": c.smoke = true; break;
                    case "--demo-single": c.single = true; break;
                    default: c.errors.Add("unknown option " + k); break;
                }
            }
            return c;
        }

        /// Output is only allowed below the current directory.
        public static string Out(CommandLine c, string path)
        {
            if (path == null) return null;
            string full = Path.GetFullPath(path), root = Path.GetFullPath(Directory.GetCurrentDirectory()).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) c?.errors.Add("output path must be inside " + root);
            return full;
        }
    }
}
