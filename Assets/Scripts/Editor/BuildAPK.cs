using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using System.IO;

namespace NaitikAndNitish.Editor
{
    public class BuildAPK
    {
        // ============ CONFIGURATION ============
        private const string APP_NAME = "N and N";
        private const string PACKAGE_NAME = "com.nandn.game";
        private const string VERSION = "1.0.0";
        private const int VERSION_CODE = 1;
        
        private const string KEYSTORE_PATH = "keystore/release.keystore";
        private const string KEYSTORE_PASSWORD = "CHANGE_ME";
        private const string KEY_ALIAS = "nandn";
        private const string KEY_PASSWORD = "CHANGE_ME";
        
        private const string MAIN_SCENE = "Assets/Scenes/MainScene.unity";
        
        private static readonly string OUTPUT_DIR = "Builds/Android";
        private static readonly string OUTPUT_APK = "N_and_N.apk";
        // AAB DISABLED - Single APK only
        
        // ============ MENU ITEMS ============
        [MenuItem("N and N/Build/📱 Build APK (Development)", priority = 1)]
        public static void BuildDevelopmentAPK()
        {
            BuildAPKInternal(BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.ConnectWithProfiler);
        }
        
        [MenuItem("N and N/Build/🚀 Build APK (Release)", priority = 2)]
        public static void BuildReleaseAPK()
        {
            BuildAPKInternal(BuildOptions.None);
        }
        
        [MenuItem("N and N/Build/🔧 Setup Project Settings", priority = 10)]
        public static void SetupProjectSettings()
        {
            ConfigureProjectSettings();
        }
        
        [MenuItem("N and N/Build/📁 Open Build Folder", priority = 11)]
        public static void OpenBuildFolder()
        {
            if (Directory.Exists(OUTPUT_DIR))
                System.Diagnostics.Process.Start(OUTPUT_DIR);
            else
                Directory.CreateDirectory(OUTPUT_DIR);
        }
        
        // WebGL build for GitHub Actions / browser demo
        public static void BuildWebGL()
        {
            ConfigureProjectSettings();
            EnsureMainScene();
            
            string outputPath = "Builds/WebGL";
            Directory.CreateDirectory(outputPath);
            
            BuildPlayerOptions buildOptions = new BuildPlayerOptions
            {
                scenes = GetBuildScenes(),
                locationPathName = outputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            
            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            LogBuildResult(report, outputPath);
        }
        
        // ============ BUILD LOGIC ============
        private static string[] GetBuildScenes()
        {
            return new[] { MAIN_SCENE };
        }

        private static void EnsureMainScene()
        {
            if (File.Exists(MAIN_SCENE))
            {
                // Make sure it's in build settings
                var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
                bool found = false;
                for (int i = 0; i < scenes.Count; i++)
                {
                    if (scenes[i].path == MAIN_SCENE)
                    {
                        scenes[i] = new EditorBuildSettingsScene(MAIN_SCENE, true);
                        found = true;
                        break;
                    }
                }
                if (!found) scenes.Insert(0, new EditorBuildSettingsScene(MAIN_SCENE, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                return;
            }

            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var initializer = new GameObject("_GameInitializer");
            initializer.AddComponent<Core.GameInitializer>();
            EditorSceneManager.SaveScene(scene, MAIN_SCENE);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MAIN_SCENE, true) };
            Debug.Log("[BuildAPK] MainScene.unity was missing; created a bootstrap scene.");
        }

        private static void BuildAPKInternal(BuildOptions options)
        {
            ConfigureProjectSettings();
            EnsureMainScene();
            
            // FORCE APK ONLY - No AAB
            EditorUserBuildSettings.buildAppBundle = false;
            
            string outputPath = Path.Combine(OUTPUT_DIR, OUTPUT_APK);
            Directory.CreateDirectory(OUTPUT_DIR);
            
            Debug.Log($"[BuildAPK] Building APK to: {outputPath}");
            
            BuildPlayerOptions buildOptions = new BuildPlayerOptions
            {
                scenes = GetBuildScenes(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = options
            };
            
            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            LogBuildResult(report, outputPath);
        }
        
        public static void ConfigureProjectSettings()
        {
            // Player Settings
            PlayerSettings.productName = APP_NAME;
            PlayerSettings.applicationIdentifier = PACKAGE_NAME;
            PlayerSettings.bundleVersion = VERSION;
            PlayerSettings.Android.bundleVersionCode = VERSION_CODE;
            
            // Android Specific
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23; // Android 6.0
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34; // Android 14
            PlayerSettings.SetScriptingBackend(BuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(BuildTarget.Android, ApiCompatibilityLevel.NET_Standard_2_1);
            
            // Architecture - ARM64 only (required by Play Store)
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            
            // Graphics
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.managedStrippingLevel = ManagedStrippingLevel.High;
            
            // Optimization
            PlayerSettings.Android.useAPKExpansionFiles = false;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;
            
            // Splash Screen
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            
            // Keystore (Release) - optional; unsigned/debug-signed build is fine for sideload testing
            if (File.Exists(KEYSTORE_PATH))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = KEYSTORE_PATH;
                PlayerSettings.Android.keystorePass = KEYSTORE_PASSWORD;
                PlayerSettings.Android.keyaliasName = KEY_ALIAS;
                PlayerSettings.Android.keyaliasPass = KEY_PASSWORD;
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.LogWarning($"[BuildAPK] Keystore not found at {KEYSTORE_PATH}. Building with default debug signing.");
            }
            
            // Input System (use legacy for runtime auto-setup compatibility)
            PlayerSettings.SetScriptingBackend(BuildTarget.Android, ScriptingImplementation.IL2CPP);
            // defaultInterface is deprecated in newer Unity; keep project settings as-is.

            // Ensure required scenes are in build settings
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MAIN_SCENE, true) };
            
            Debug.Log("[BuildAPK] Project settings configured");
        }
        
        private static void LogBuildResult(BuildReport report, string outputPath)
        {
            if (report.summary.result == BuildResult.Succeeded)
            {
                long sizeBytes = report.summary.totalSize;
                float sizeMB = sizeBytes / (1024f * 1024f);
                
                Debug.Log($"[BuildAPK] ✅ BUILD SUCCESSFUL!");
                Debug.Log($"[BuildAPK] Output: {outputPath}");
                Debug.Log($"[BuildAPK] Size: {sizeMB:F1} MB");
                Debug.Log($"[BuildAPK] Time: {report.summary.totalTime}");
                
                EditorUtility.RevealInFinder(outputPath);
            }
            else
            {
                Debug.LogError($"[BuildAPK] ❌ BUILD FAILED!");
                foreach (var step in report.steps)
                {
                    foreach (var msg in step.messages)
                    {
                        if (msg.type == LogType.Error)
                            Debug.LogError($"[BuildAPK] {msg.content}");
                    }
                }
            }
        }
    }
}