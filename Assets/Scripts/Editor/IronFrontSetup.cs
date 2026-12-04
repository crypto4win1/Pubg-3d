#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IronFront.Editor
{
    /// <summary>
    /// One-click project setup (menu: IRON FRONT).
    ///  - Setup Project: URP pipeline asset, Android IL2CPP/ARM64, quality tiers.
    ///  - Build All Scenes: regenerates Bootstrap / MainMenu / Game as tiny
    ///    scenes with a single bootstrap component (everything else is built
    ///    at runtime, so scenes never go stale).
    ///  - Toggle Touch Mode: mobile HUD simulation for Editor play.
    /// All logic lives behind UnityEditor so player builds are unaffected.
    /// </summary>
    public static class IronFrontSetup
    {
        const string SettingsFolder = "Assets/Settings";
        const string PipelinePath = "Assets/Settings/IronFrontURP.asset";
        const string RendererPath = "Assets/Settings/IronFrontRenderer.asset";

        [MenuItem("IRON FRONT/Setup Project (First Run)", priority = 1)]
        public static void SetupProject()
        {
            ConfigureUrp();
            ConfigurePlayer();
            if (ScenesExist()) ConfigureScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[IronFrontSetup] Project configured: URP, Android ARM64/IL2CPP, scenes.");

            // The serialized assets above only reach disk after a refresh.
            // In batch mode the build method re-applies runtime-only settings
            // (quality levels, graphics APIs) right before BuildPipeline runs.
            if (Application.isBatchMode) Debug.Log("[IronFrontSetup] Batch mode: runtime settings re-applied at build time.");
        }

        [MenuItem("IRON FRONT/Build All Scenes", priority = 2)]
        public static void BuildAllScenes()
        {
            Directory.CreateDirectory("Assets/Scenes");
            CreateScene("Bootstrap", "BootstrapRoot", typeof(Core.Bootstrap));
            CreateScene("MainMenu", "MainMenuRoot", typeof(Core.MainMenuBootstrap));
            CreateScene("Game", "GameRoot", typeof(Core.GameSceneBootstrap));
            ConfigureScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[IronFrontSetup] Scenes rebuilt: Bootstrap, MainMenu, Game.");
        }

        [MenuItem("IRON FRONT/Validate Project", priority = 3)]
        public static void Validate() => IronFrontValidator.RunValidation();

        [MenuItem("IRON FRONT/Toggle Touch Mode (Editor)", priority = 20)]
        public static void ToggleTouchMode()
        {
            Core.GameManager.TouchSimulation = !Core.GameManager.TouchSimulation;
            Debug.Log("[IronFrontSetup] Touch simulation -> " + Core.GameManager.TouchSimulation);
        }

        // ------------------------------------------------------------ scenes
        static bool ScenesExist() =>
            File.Exists("Assets/Scenes/Bootstrap.unity") &&
            File.Exists("Assets/Scenes/MainMenu.unity") &&
            File.Exists("Assets/Scenes/Game.unity");

        static void CreateScene(string name, string rootName, System.Type component)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject(rootName);
            go.AddComponent(component);
            string path = "Assets/Scenes/" + name + ".unity";
            EditorSceneManager.SaveScene(scene, path);
        }

        // -------------------------------------------------------------- URP
        static void ConfigureUrp()
        {
            Directory.CreateDirectory(SettingsFolder);
            // Unity tracks assets by GUID, not by filesystem path; without this
            // the first CreateAsset in a fresh project silently fails.
            if (!AssetDatabase.IsValidFolder(SettingsFolder))
                AssetDatabase.CreateFolder("Assets", "Settings");

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;

            // Mobile-friendly defaults: no HDR/MSAA, one shadow cascade.
            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 1;
            pipeline.shadowDistance = 45f;
            pipeline.shadowCascadeCount = 1;
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(pipeline);
        }

        // ----------------------------------------------------------- player
        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "IronFront";
            PlayerSettings.productName = "IRON FRONT 3D";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ironfront.br3d");

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;
            // PlayerSettings.Android.targetDevices was removed in Unity 6:
            // AndroidTargetDevices is deprecated (ChromeOS dropped) and never
            // had a PhonesAndTablets value. Nothing to set here - the manifest
            // only lists phone/tablet features by default.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.gpuSkinning = false; // no skinned meshes in this build
            PlayerSettings.stripEngineCode = true;

            // Release build defaults. Without these Unity ships a debug APK with
            // a dev keystore, which is fine for sideloading but slow on device.
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android,
                ManagedStrippingLevel.Low);
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.minifyRelease = true;
            PlayerSettings.Android.minifyDebug = false;
            PlayerSettings.Android.targetSdkVersion =
                AndroidSdkVersions.AndroidApiLevelAuto;
        }

        // ---------------------------------------------------------- scenes
        static void ConfigureScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Bootstrap.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Game.unity", true)
            };
        }
    }
}
#endif
