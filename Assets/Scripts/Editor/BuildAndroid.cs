#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronFront.Editor
{
    /// <summary>
    /// Android build entry point.
    ///
    /// Local Editor:  IRON FRONT → Build Android APK        → Build/IRONFRONT3D.apk
    /// GitHub Actions (game-ci):  -executeMethod IronFront.Editor.BuildAndroid.Build
    ///   game-ci passes  -customBuildPath &lt;repo&gt;/build/Android/IRONFRONT3D.apk
    ///   so the artifact lands where the workflow uploads it from.
    ///
    /// IMPORTANT for CI: game-ci validates the Unity log and fails the job
    /// unless it contains "Build succeeded!" or a "# Build results #" block
    /// with "Errors: 0". A custom build method gets neither for free (the
    /// built-in script prints them), so they are printed here verbatim.
    /// The process must also exit by itself, hence manualExit in the workflow.
    /// </summary>
    public static class BuildAndroid
    {
        const string DefaultLocalPath = "Build/IRONFRONT3D.apk";
        const string ApkFileName = "IRONFRONT3D.apk";

        [MenuItem("IRON FRONT/Build Android APK", priority = 40)]
        public static void Build()
        {
            try
            {
                RunBuild();
            }
            catch (Exception e)
            {
                // Without this the Unity process would hang forever in batch
                // mode (manualExit suppresses -quit) and burn the CI timeout.
                Debug.LogError("[BuildAndroid] EXCEPTION: " + e);
                Console.WriteLine("Build failed!");
                Console.Out.Flush();
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        static void RunBuild()
        {
            // Order matters: SetupProject() resets Android settings to the
            // project defaults, so the values game-ci passes on the command
            // line must be applied AFTER it or they get overwritten.
            ApplyRuntimeSettings();
            ApplyCommandLineOptions();

            if (!IronFrontValidator.RunValidation())
            {
                Debug.LogError("[BuildAndroid] Validation failed — aborting.");
                Console.WriteLine("Build failed!");
                Console.Out.Flush();
                if (Application.isBatchMode) EditorApplication.Exit(2);
                return;
            }

            string outputPath = ResolveOutputPath();
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? "Build");

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes
                    .Where(s => s.enabled)
                    .Select(s => s.path)
                    .ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log("[BuildAndroid] Building " + options.scenes.Length +
                      " scenes → " + outputPath);

            // Build-speed settings for a 2-core CI runner. Applied here (not in
            // SetupProject) so both local and CI builds get them, and so the
            // values cannot be overwritten by an earlier settings pass.
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android,
                UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android,
                Il2CppCompilerConfiguration.Release);
            Debug.Log("[BuildAndroid] IL2CPP: OptimizeSize + Release configuration.");

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            // game-ci parses this exact shape (see UnityBuildValidation).
            Console.WriteLine("");
            Console.WriteLine("###########################");
            Console.WriteLine("#      Build results      #");
            Console.WriteLine("###########################");
            Console.WriteLine("");
            Console.WriteLine("Duration: " + summary.totalTime);
            Console.WriteLine("Warnings: " + summary.totalWarnings);
            Console.WriteLine("Errors: " + summary.totalErrors);
            Console.WriteLine("Size: " + summary.totalSize + " bytes");
            Console.WriteLine("");

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[BuildAndroid] OK → " + outputPath +
                          " (" + (summary.totalSize / (1024f * 1024f)).ToString("F1") + " MB)");
                Console.WriteLine("Build succeeded!");
                Console.Out.Flush();
                if (Application.isBatchMode) EditorApplication.Exit(0);
                else EditorUtility.RevealInFinder(outputPath);
            }
            else
            {
                Debug.LogError("[BuildAndroid] BUILD FAILED: " + summary.result);
                Console.WriteLine("Build failed!");
                Console.Out.Flush();
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Reads the arguments game-ci passes to the Unity process. Without
        /// this, -customBuildPath (where CI expects the APK) and the Android
        /// SDK/version flags would be silently ignored by a custom buildMethod.
        /// </summary>
        static void ApplyCommandLineOptions()
        {
            string[] args = Environment.GetCommandLineArgs();

            string version = ArgValue(args, "-buildVersion");
            if (!string.IsNullOrEmpty(version))
            {
                PlayerSettings.bundleVersion = version;
                Debug.Log("[BuildAndroid] bundleVersion = " + version);
            }

            string versionCode = ArgValue(args, "-androidVersionCode");
            if (int.TryParse(versionCode, out int code) && code > 0)
            {
                PlayerSettings.Android.bundleVersionCode = code;
                Debug.Log("[BuildAndroid] versionCode = " + code);
            }

            string targetSdk = ArgValue(args, "-androidTargetSdkVersion");
            if (int.TryParse(targetSdk, out int sdk) && sdk > 0)
            {
                // game-ci passes a plain number ("34"); the enum member is
                // AndroidApiLevelXX. Unknown/newer values fall back to Auto.
                string name = "AndroidApiLevel" + sdk;
                if (Enum.IsDefined(typeof(AndroidSdkVersions), name))
                {
                    var parsed = (AndroidSdkVersions)Enum.Parse(typeof(AndroidSdkVersions), name);
                    PlayerSettings.Android.targetSdkVersion = parsed;
                    Debug.Log("[BuildAndroid] targetSdkVersion = " + parsed);
                }
                else
                {
                    Debug.LogWarning("[BuildAndroid] Unknown targetSdkVersion " + sdk + " — keeping project default.");
                }
            }

            string exportType = ArgValue(args, "-androidExportType");
            if (!string.IsNullOrEmpty(exportType))
            {
                bool bundle = exportType == "androidAppBundle";
                // Property lookup instead of a hard reference: the API moved
                // between Unity versions, and a missing member must not break
                // compilation of the whole project.
                var prop = typeof(EditorUserBuildSettings).GetProperty(
                    "buildAppBundle",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (prop != null) prop.SetValue(null, bundle);
                else Debug.LogWarning("[BuildAndroid] buildAppBundle property unavailable; using current setting.");
                Debug.Log("[BuildAndroid] exportType = " + exportType);
            }
        }

        static string ArgValue(string[] args, string name)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        static string ResolveOutputPath()
        {
            // CI: honour -customBuildPath so the APK lands in build/Android/.
            string custom = ArgValue(Environment.GetCommandLineArgs(), "-customBuildPath");
            if (!string.IsNullOrEmpty(custom))
            {
                custom = custom.Trim();
                // game-ci hands over the full file path; make sure it is an
                // .apk and has a directory.
                string dir = Path.GetDirectoryName(custom);
                if (!string.IsNullOrEmpty(dir)) return Path.Combine(dir, ApkFileName);
                return custom;
            }
            return DefaultLocalPath;
        }

        /// <summary>
        /// Runtime-only settings serialized assets do not cover. Public so a
        /// CI step could call it separately with -executeMethod if needed.
        /// </summary>
        public static void ApplyRuntimeSettings()
        {
            IronFrontSetup.SetupProject();

            for (int i = 0; i < QualitySettings.count; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.vSyncCount = 0;
                QualitySettings.antiAliasing = 0;
                QualitySettings.shadowCascades = 1;
            }
            QualitySettings.SetQualityLevel(Mathf.Min(1, QualitySettings.count - 1), false);

            // ONE graphics API only. Every additional API multiplies shader
            // compilation work: two APIs means every shader variant is built
            // twice. OpenGLES3 is the safe, universally supported choice on
            // Android and is what this game was tuned against.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.OpenGLES3
            });

            // Optimize Mesh Data re-walks every mesh and every shader during
            // the build. It is a documented cause of runaway build times
            // (community reports: 1.5 hours -> 7 minutes with it switched off)
            // and buys this project nothing.
            PlayerSettings.stripUnusedMeshComponents = false;

            AssetDatabase.SaveAssets();
        }

        public static void BuildAllScenes() => IronFrontSetup.BuildAllScenes();
    }
}
#endif
