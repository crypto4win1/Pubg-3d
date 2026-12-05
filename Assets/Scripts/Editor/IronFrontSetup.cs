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

            // Pin the shaders the runtime materials resolve via Shader.Find so
            // shader stripping cannot remove them from the APK.
            EnsureShaderInBuild("Standard");
            EnsureShaderInBuild("Skybox/Procedural");
            EnsureShaderInBuild("Sprites/Default");
            EnsureShaderInBuild("Unlit/Color");
            EnsureShaderInBuild("Unlit/Transparent");

            // Faster IL2CPP builds. OptimizeSize generates less C++ (about a
            // third faster to compile) with negligible cost for this game;
            // Master/Release optimisation without it is what makes ARM64
            // builds crawl on a 2-core CI runner.
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android,
                UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);

            Debug.Log("[IronFrontSetup] Render pipeline: Built-in (URP asset not assigned on purpose).");
        }

        /// <summary>
        /// Shader stripping removes shaders no serialized material references.
        /// Every material in this game is created at runtime with Shader.Find,
        /// so these must be pinned or Shader.Find returns null on device.
        /// </summary>
        /// <summary>
        /// Pins a Built-in-pipeline shader into m_AlwaysIncludedShaders so
        /// shader stripping cannot remove it (all materials here are created
        /// at runtime with Shader.Find).
        ///
        /// NEVER pass a URP/SRP shader here. An always-included SRP shader is
        /// compiled for every one of its keywords on every target graphics
        /// API. Universal Render Pipeline/Lit alone expands to tens of
        /// thousands of variants - in a Built-in project where it is not even
        /// used this turned the Android build into a 4-hour hang.
        /// </summary>
        static void EnsureShaderInBuild(string shaderName)
        {
            // Hard guard: SRP shaders must never reach the always-included list.
            if (shaderName.StartsWith("Universal Render Pipeline") ||
                shaderName.StartsWith("HDRP") ||
                shaderName.StartsWith("Shader Graphs"))
            {
                Debug.LogWarning("[IronFrontSetup] Refusing to pin SRP shader: " + shaderName);
                return;
            }

            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning("[IronFrontSetup] Shader not found: " + shaderName);
                return;
            }
            try
            {
                var found = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
                if (found == null || found.Length == 0) return;
                var gs = found[0];
                if (gs == null) return;

                var so = new SerializedObject(gs);
                var list = so.FindProperty("m_AlwaysIncludedShaders");
                if (list == null) return;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;

                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                so.ApplyModifiedPropertiesWithoutUndo(); // no undo stack in batch mode
                Debug.Log("[IronFrontSetup] Always-include shader: " + shaderName);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[IronFrontSetup] Could not pin shader " + shaderName + ": " + e.Message);
            }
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
