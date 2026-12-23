using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Megademo.Editor
{
    /// Creates HDRP assets, project settings and the bootstrap scene. Idempotent.
    public static class Setup
    {
        public const string Root = "Assets/Megademo";
        public const string HdrpPath = Root + "/Settings/MegademoHDRP.asset";
        public const string ScenePath = Root + "/Scenes/Bootstrap.unity";
        public const string LibraryPath = Root + "/Settings/MegademoAssets.asset";

        public static void Configure()
        {
            var hdrp = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(HdrpPath);
            if (hdrp == null)
            {
                hdrp = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                AssetDatabase.CreateAsset(hdrp, HdrpPath);
            }
            ApplyHdrp(hdrp);
            GraphicsSettings.defaultRenderPipeline = hdrp;
            var names = QualitySettings.names;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = hdrp;
                QualitySettings.vSyncCount = 0;
            }
            QualitySettings.SetQualityLevel(current, false);

            PlayerSettings.companyName = "Procedural";
            PlayerSettings.productName = "BeyondTheEditor";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Direct3D11 });
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.enableFrameTimingStats = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").First());
            var input = ps.FindProperty("activeInputHandler");
            if (input != null) input.intValue = 1;
            ps.ApplyModifiedPropertiesWithoutUndo();

            CreateLibrary();
            CreateScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] Configure complete");
        }

        internal static void ApplyHdrp(HDRenderPipelineAsset asset)
        {
            var s = asset.currentPlatformRenderPipelineSettings;
            s.supportedLitShaderMode = RenderPipelineSettings.SupportedLitShaderMode.DeferredOnly;
            s.colorBufferFormat = RenderPipelineSettings.ColorBufferFormat.R16G16B16A16;
            s.supportSSR = true;
            s.supportSSRTransparent = false;
            s.supportSSAO = true;
            s.supportSSGI = false;
            s.supportSubsurfaceScattering = false;
            s.supportVolumetrics = true;
            s.supportVolumetricClouds = false;
            s.supportWater = false;
            s.supportLightLayers = false;
            s.supportDecals = false;
            s.supportDistortion = false;
            s.supportTransparentBackface = false;
            s.supportTransparentDepthPrepass = false;
            s.supportTransparentDepthPostpass = false;
            s.supportCustomPass = true;
            s.supportMotionVectors = true;
            s.supportRayTracing = false;
            // scenes are drawn below the output resolution and reconstructed by STP, HDRP's own temporal upscaler
            var d = s.dynamicResolutionSettings; d.enabled = true; d.dynResType = UnityEngine.Rendering.DynamicResolutionType.Software; d.advancedUpscalerNames = new System.Collections.Generic.List<string> { "STP" }; d.STPInjectionPoint = UnityEngine.Rendering.DynamicResolutionHandler.UpsamplerScheduleType.BeforePost; d.useMipBias = true; d.minPercentage = 50; d.maxPercentage = 100; d.forceResolution = true; d.forcedPercentage = 75; s.dynamicResolutionSettings = d;
            s.supportShadowMask = false;
            s.supportDitheringCrossFade = false;
            s.supportTerrainHole = false;
            s.hdShadowInitParams.supportScreenSpaceShadows = false;
            s.lightLoopSettings.cookieAtlasSize = CookieAtlasResolution.CookieResolution1024;
            asset.currentPlatformRenderPipelineSettings = s;
            EditorUtility.SetDirty(asset);
        }

        public static void CreateLibrary()
        {
            var lib = AssetDatabase.LoadAssetAtPath<MegademoAssets>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<MegademoAssets>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            string[] In(string filter, params string[] dirs) => AssetDatabase.FindAssets(filter, dirs).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p, System.StringComparer.Ordinal).ToArray();
            lib.shaders = In("t:Shader", Root).Select(AssetDatabase.LoadAssetAtPath<Shader>).Where(x => x).ToArray();
            lib.computes = In("t:ComputeShader", Root).Select(AssetDatabase.LoadAssetAtPath<ComputeShader>).Where(x => x).ToArray();
            lib.music = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Generated/Audio/score.wav");
            lib.panelTheme = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.ThemeStyleSheet>(Root + "/Settings/Megademo.tss");
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssetIfDirty(lib);
        }

        static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Megademo");
            var boot = go.AddComponent<Bootstrap>();
            boot.assets = AssetDatabase.LoadAssetAtPath<MegademoAssets>(LibraryPath);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
