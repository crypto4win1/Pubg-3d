#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronFront.Editor
{
    /// <summary>
    /// One-click project setup (menu: IRON FRONT).
    ///  - Setup Project: Built-in render pipeline, Android IL2CPP/ARM64, quality tiers.
    ///  - Build All Scenes: regenerates Bootstrap / MainMenu / Game as tiny
    ///    scenes with a single bootstrap component (everything else is built
    ///    at runtime, so scenes never go stale).
    ///  - Toggle Touch Mode: mobile HUD simulation for Editor play.
    /// All logic lives behind UnityEditor so player builds are unaffected.
    /// </summary>
    public static class IronFrontSetup
    {
        [MenuItem("IRON FRONT/Setup Project (First Run)", priority = 1)]
        public static void SetupProject()
        {
            ConfigureRenderPipeline();
            ConfigurePlayer();
            if (ScenesExist()) ConfigureScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[IronFrontSetup] Project configured: Built-in pipeline, Android ARM64/IL2CPP, scenes.");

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
        static void ConfigureRenderPipeline()
        {
            // ---------------------------------------------------------------
            // IMPORTANT - do NOT assign the URP asset here.
            //
            // Every material in this game is created at runtime in Mats.cs with
            // built-in shaders ("Standard"), and there is no URP-specific code
            // in any runtime script. Under URP those materials are silently
            // skipped by the renderer, which produced a black 3D world with a
            // fully working HUD on device.
            //
            // The project therefore builds on the Built-in Render Pipeline. The
            // URP asset is still generated (harmless, and lets a future URP
            // port enable it deliberately) but it is explicitly NOT assigned.
            // ---------------------------------------------------------------
            GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;

            // Built-in pipeline mobile defaults.
            QualitySettings.shadows = ShadowQuality.HardOnly;
            QualitySettings.shadowDistance = 45f;
            QualitySettings.pixelLightCount = 2;
            QualitySettings.antiAliasing = 0;

            // NOTE - deliberately NO shader pinning here.
            //
            // Earlier revisions called EnsureShaderInBuild("Standard"), which
            // adds the shader to m_AlwaysIncludedShaders. Unity expands an
            // always-included shader into EVERY variant for EVERY target
            // graphics API, and "Standard" alone is documented at 10,000+
            // variants. On a 2-core CI runner that turned the Android build
            // into a 4-hour hang (workflow #26) and again a 2.5-hour cancel
            // (#30).
            //
            // Dropping a shader from the always-included list never hides it:
            // shaders used by renderers in the build are collected
            // automatically, and a raw "Shader.Find" lookup fails only for
            // shaders that nothing in the build references. That case is
            // handled at runtime instead (Mats falls back through Simple Lit /
            // Unlit / Sprites), so no build-time pinning is needed.

            Debug.Log("[IronFrontSetup] Render pipeline: Built-in (URP asset not assigned on purpose).");
        }

        /// <summary>
        /// Guarantees that the runtime lit shader survives shader stripping
        /// WITHOUT using m_AlwaysIncludedShaders.
        ///
        /// Why not Always-Included: that list expands every shader into every
        /// variant for every graphics API. "Standard" is documented at 10,000+
        /// variants, which is what hung two CI builds for hours.
        ///
        /// A material asset under a Resources/ folder is loaded by path at
        /// runtime and is therefore never stripped, and it pulls in only the
        /// variants that material actually uses. Unity writes the asset
        /// itself here, so there are no hand-written GUIDs to get wrong.
        /// </summary>
        static void EnsureKeepAliveMaterials()
        {
            const string folder = "Assets/Resources";
            const string path = folder + "/M_KeepAlive.mat";

            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets", "Resources");

            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
            {
                Debug.Log("[IronFrontSetup] Keep-alive material already present.");
                return;
            }

            // Reference the project's own one-variant shader, never "Standard":
            // a material keeps only the variants it needs, whereas a Standard
            // material drags in that shader's whole variant space.
            var shader = Shader.Find("IronFront/VertexLit");
            if (shader == null)
            {
                Debug.LogWarning("[IronFrontSetup] IronFront/VertexLit not found; skipping keep-alive material.");
                return;
            }

            var mat = new Material(shader) { name = "M_KeepAlive" };
            AssetDatabase.CreateAsset(mat, path);
            Debug.Log("[IronFrontSetup] Created " + path + " to keep IronFront/VertexLit in the build.");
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
