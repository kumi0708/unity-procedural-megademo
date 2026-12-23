using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Megademo
{
    /// Owns the volume profile, the sun and exposure. Applies the chapter's Look every frame.
    public sealed class LookController : System.IDisposable
    {
        readonly VolumeProfile profile; readonly GameObject go; readonly Light sun; readonly HDAdditionalLightData sunData;
        readonly VisualEnvironment env; readonly GradientSky sky; readonly Exposure exposure; readonly Bloom bloom; readonly ColorAdjustments color; readonly Tonemapping tone;
        readonly Vignette vignette; readonly Fog fog; readonly HDShadowSettings shadow; readonly ScreenSpaceAmbientOcclusion ao; readonly ScreenSpaceReflection ssr;
        readonly DepthOfField dof; readonly MotionBlur mb; readonly ChromaticAberration ca; readonly FilmGrain grain; readonly WhiteBalance wb; readonly IndirectLightingController indirect;
        RenderTexture cookie; float cookieSize = -1;

        public LookController(Transform root, Quality q)
        {
            go = new GameObject("Look"); go.transform.SetParent(root, false);
            var v = go.AddComponent<Volume>(); v.isGlobal = true; v.priority = 100;
            profile = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = profile;
            env = profile.Add<VisualEnvironment>(true); env.skyType.value = (int)SkyType.Gradient; env.skyAmbientMode.value = SkyAmbientMode.Dynamic;
            sky = profile.Add<GradientSky>(true); sky.gradientDiffusion.value = 1f; sky.updateMode.value = EnvironmentUpdateMode.OnChanged; sky.skyIntensityMode.value = SkyIntensityMode.Exposure; sky.exposure.value = 0;
            exposure = profile.Add<Exposure>(true); exposure.mode.value = ExposureMode.Fixed; exposure.fixedExposure.value = Mathf.Log(1f / 1.2f, 2f); exposure.compensation.value = 0;
            bloom = profile.Add<Bloom>(true); bloom.quality.value = (int)ScalableSettingLevelParameter.Level.Medium; bloom.dirtIntensity.value = 0;
            color = profile.Add<ColorAdjustments>(true);
            tone = profile.Add<Tonemapping>(true); tone.mode.value = TonemappingMode.ACES;
            vignette = profile.Add<Vignette>(true); vignette.smoothness.value = 0.6f; vignette.color.value = Color.black;
            fog = profile.Add<Fog>(true);
            shadow = profile.Add<HDShadowSettings>(true); shadow.cascadeShadowSplitCount.value = q.level >= QualityLevel.High ? 4 : 2;
            shadow.cascadeShadowSplit0.value = 0.07f; shadow.cascadeShadowSplit1.value = 0.2f; shadow.cascadeShadowSplit2.value = 0.45f;
            ao = profile.Add<ScreenSpaceAmbientOcclusion>(false); ao.intensity.overrideState = true; ao.radius.Override(1.5f); ao.quality.Override((int)(q.level >= QualityLevel.Ultra ? ScalableSettingLevelParameter.Level.High : ScalableSettingLevelParameter.Level.Medium));
            ssr = profile.Add<ScreenSpaceReflection>(true); ssr.enabled.overrideState = true; ssr.minSmoothness = .55f; ssr.smoothnessFadeStart = .72f; ssr.reflectSky.value = true; ssr.usedAlgorithm.value = q.level >= QualityLevel.High ? ScreenSpaceReflectionAlgorithm.PBRAccumulation : ScreenSpaceReflectionAlgorithm.Approximation; ssr.depthBufferThickness.value = .02f; ssr.enabledTransparent.value = false; ssr.quality.Override((int)(q.level >= QualityLevel.High ? ScalableSettingLevelParameter.Level.Medium : ScalableSettingLevelParameter.Level.Low));
            dof = profile.Add<DepthOfField>(false); dof.focusMode.overrideState = true; dof.focusMode.value = DepthOfFieldMode.Off; dof.quality.Override((int)ScalableSettingLevelParameter.Level.Low);
            mb = profile.Add<MotionBlur>(false); mb.intensity.overrideState = true; mb.intensity.value = 0; mb.quality.Override((int)ScalableSettingLevelParameter.Level.Low);
            ca = profile.Add<ChromaticAberration>(false); ca.intensity.overrideState = true; ca.quality.Override((int)ScalableSettingLevelParameter.Level.Low);
            grain = profile.Add<FilmGrain>(false); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.overrideState = true; grain.response.Override(0.8f);
            wb = profile.Add<WhiteBalance>(false); wb.temperature.overrideState = true;
            var contact = profile.Add<ContactShadows>(true); contact.enable.value = q.level >= QualityLevel.Medium; contact.length.value = .12f; contact.maxDistance.value = 60; contact.fadeDistance.value = 20; contact.opacity.value = .85f; contact.quality.Override((int)ScalableSettingLevelParameter.Level.Medium);
            indirect = profile.Add<IndirectLightingController>(false); indirect.indirectDiffuseLightingMultiplier.overrideState = true;

            var sg = new GameObject("Sun"); sg.transform.SetParent(root, false);
            sun = sg.AddComponent<Light>(); sun.type = LightType.Directional; sunData = sg.AddComponent<HDAdditionalLightData>();
            sun.lightUnit = LightUnit.Lux; sunData.EnableShadows(true); sunData.SetShadowResolutionOverride(true); sunData.SetShadowResolution(q.shadowResolution);
            sunData.angularDiameter = 0.6f; sunData.interactsWithSky = false; sunData.useContactShadow.useOverride = true; sunData.useContactShadow.@override = q.level >= QualityLevel.Medium; sunData.affectsVolumetric = true;
        }

        static void Set<T>(VolumeParameter<T> p, T v) { p.overrideState = true; p.value = v; }

        public void Apply(in Look l, bool free, Camera cam)
        {
            Set(sky.top, l.skyTop); Set(sky.middle, l.skyMid); Set(sky.bottom, l.skyBottom);
            Set(indirect.indirectDiffuseLightingMultiplier, l.ambient);
            sun.enabled = l.sunLux > 0;
            sun.intensity = l.sunLux; sun.color = l.sunColor; sun.transform.rotation = Quaternion.LookRotation(-l.sunDir.normalized, Mathf.Abs(l.sunDir.normalized.y) > 0.99f ? Vector3.forward : Vector3.up);
            var want = l.sunShadows ? LightShadows.Soft : LightShadows.None; if (sun.shadows != want) sun.shadows = want;
            if (cookie != l.sunCookie || cookieSize != l.sunCookieSize) { cookie = l.sunCookie; cookieSize = l.sunCookieSize; if (cookie) sunData.SetCookie(cookie, Vector2.one * cookieSize); else sun.cookie = null; } // HDRP 17.6 SetCookie(null, size) throws
            Set(shadow.maxShadowDistance, l.shadowDistance);
            Set(fog.enabled, l.fog); Set(fog.meanFreePath, Mathf.Max(1, l.fogDistance)); Set(fog.baseHeight, l.fogBase); Set(fog.maximumHeight, l.fogTop); Set(fog.maxFogDistance, l.fogMax);
            Set(fog.colorMode, FogColorMode.ConstantColor); Set(fog.color, l.fogColor); Set(fog.enableVolumetricFog, l.volumetric); Set(fog.anisotropy, l.fogAnisotropy); Set(fog.albedo, Color.white); Set(fog.depthExtent, 128f);
            Set(color.postExposure, l.exposure); Set(color.contrast, l.contrast); Set(color.saturation, l.saturation); Set(color.colorFilter, l.filter);
            Set(bloom.intensity, l.bloom); Set(bloom.threshold, l.bloomThreshold); Set(bloom.scatter, l.bloomScatter); Set(bloom.tint, l.bloomTint);
            vignette.intensity.value = l.vignette; ca.intensity.value = l.chromatic; grain.intensity.value = l.grain; wb.temperature.value = l.temperature;
            ao.intensity.value = l.ssao ? l.ssaoIntensity : 0; ssr.enabled.value = l.ssr;
            bool useDof = !free && l.dofRange > 0;
            dof.focusMode.value = useDof ? DepthOfFieldMode.Manual : DepthOfFieldMode.Off;
            if (useDof) { Set(dof.nearFocusStart, 0f); Set(dof.nearFocusEnd, Mathf.Max(0.01f, l.dofFocus - l.dofRange)); Set(dof.farFocusStart, l.dofFocus + l.dofRange); Set(dof.farFocusEnd, l.dofFocus + l.dofRange * 5); }
            mb.intensity.value = free ? 0 : l.motionBlur;
            cam.nearClipPlane = l.near; cam.farClipPlane = l.far;
        }
        public void Dispose() { if (go) Object.Destroy(go); if (sun) Object.Destroy(sun.gameObject); Object.Destroy(profile); }
    }
}
