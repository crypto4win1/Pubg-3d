#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronFront.Editor
{
    /// <summary>
    /// In-Editor project validation: scenes exist, URP is active, Android is
    /// ARM64 + IL2CPP, core scripts exist and compile. Run from
    /// IRON FRONT -> Validate Project. Mirrored by Tools/validate_project.py
    /// for CI without Unity.
    /// </summary>
    public static class IronFrontValidator
    {
        public static bool RunValidation()
        {
            bool ok = true;
            ok &= CheckScenes();
            ok &= CheckPipeline();
            ok &= CheckAndroid();
            ok &= CheckScripts();
            ok &= CheckSettings();
            Debug.Log(ok ? "[Validator] ALL CHECKS PASSED" : "[Validator] FAILURES FOUND — see above");
            return ok;
        }

        static bool CheckScenes()
        {
            string[] required = { "Bootstrap", "MainMenu", "Game" };
            bool ok = true;
            foreach (string s in required)
            {
                string path = "Assets/Scenes/" + s + ".unity";
                if (!File.Exists(path))
                {
                    Debug.LogError("[Validator] Missing scene: " + path + " (run IRON FRONT -> Build All Scenes)");
                    ok = false;
                }
            }
            var buildScenes = EditorBuildSettings.scenes;
            foreach (var scene in buildScenes)
                if (scene.enabled) Debug.Log("[Validator] Build scene: " + scene.path);
            return ok;
        }

        static bool CheckPipeline()
        {
            // The game is built on the Built-in Render Pipeline: every runtime
            // material comes from Mats.cs with built-in shaders. An assigned
            // URP asset would hide all of them (black world, working HUD).
            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null)
            {
                Debug.LogError("[Validator] A scriptable render pipeline is assigned (" +
                               pipeline.GetType().Name + "). This build targets the Built-in " +
                               "pipeline - clear GraphicsSettings.defaultRenderPipeline.");
                return false;
            }

            // Confirm the shaders the runtime resolves actually exist here.
            // IronFront/VertexLit is the project's own one-variant shader; the
            // others are cheap built-ins used for UI and sky.
            string[] required =
            {
                "IronFront/VertexLit", "Standard", "Skybox/Procedural",
                "Sprites/Default", "Unlit/Color"
            };
            bool ok = true;
            foreach (var name in required)
            {
                if (Shader.Find(name) == null)
                {
                    Debug.LogError("[Validator] Required shader missing: " + name);
                    ok = false;
                }
            }
            if (ok) Debug.Log("[Validator] Built-in pipeline active, required shaders present.");
            return ok;
        }

        static bool CheckAndroid()
        {
            bool arm64 = PlayerSettings.Android.targetArchitectures.HasFlag(AndroidArchitecture.ARM64);
            bool il2cpp = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP;
            bool landscape = PlayerSettings.defaultInterfaceOrientation == UIOrientation.LandscapeLeft;
            if (!arm64) Debug.LogError("[Validator] Android ARM64 not enabled.");
            if (!il2cpp) Debug.LogError("[Validator] Android scripting backend is not IL2CPP.");
            if (!landscape) Debug.LogWarning("[Validator] Default orientation is not landscape.");
            return arm64 && il2cpp;
        }

        static bool CheckScripts()
        {
            var guids = AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/Scripts" });
            bool ok = true;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".cs")) continue;
                if (AssetDatabase.LoadAssetAtPath<MonoScript>(path) == null)
                {
                    Debug.LogError("[Validator] Broken script: " + path);
                    ok = false;
                }
            }
            Debug.Log("[Validator] Checked " + guids.Length + " scripts.");
            return ok;
        }

        static bool CheckSettings()
        {
            if (!Directory.Exists("Assets/Settings")) Debug.LogWarning("[Validator] Assets/Settings missing.");
            if (PlayerSettings.productName != "IRON FRONT 3D")
                Debug.LogWarning("[Validator] Product name is '" + PlayerSettings.productName + "'. Run Setup Project.");
            return true;
        }
    }
}
#endif
