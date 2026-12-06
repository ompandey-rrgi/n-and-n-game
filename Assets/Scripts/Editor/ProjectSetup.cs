using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Linq;

namespace NaitikAndNitish.Editor
{
    public class ProjectSetup
    {
        [MenuItem("N and N/Setup/🎮 Create Main Scene", priority = 1)]
        public static void CreateMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            
            // Create GameInitializer
            var initializer = new GameObject("_GameInitializer");
            initializer.AddComponent<Core.GameInitializer>();
            
            // Lighting
            SetupLighting();
            
            // Save scene
            string scenePath = "Assets/Scenes/MainScene.unity";
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, scenePath);
            
            // Add to build settings
            AddSceneToBuild(scenePath);
            
            Debug.Log($"[ProjectSetup] Main scene created at {scenePath}");
        }
        
        [MenuItem("N and N/Setup/🌞 Setup Lighting", priority = 2)]
        public static void SetupLighting()
        {
            // Directional Light
            var lightObj = new GameObject("Directional Light");
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            light.color = new Color(1f, 0.95f, 0.85f);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.8f;
            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            
            // Skybox / Ambient
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.6f, 0.8f);
            RenderSettings.ambientEquatorColor = new Color(0.3f, 0.35f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.2f, 0.25f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.reflectionIntensity = 0.5f;
            
            // Fog for distance
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.6f, 0.7f, 0.85f);
            RenderSettings.fogDensity = 0.001f;
            
            Debug.Log("[ProjectSetup] Lighting configured");
        }
        
        [MenuItem("N and N/Setup/📱 Setup Mobile Input", priority = 3)]
        public static void SetupMobileInput()
        {
            // Create Input Actions asset if using Input System
            string inputActionsPath = "Assets/InputSystem/PlayerInputActions.inputactions";
            
            if (!System.IO.File.Exists(inputActionsPath))
            {
                System.IO.Directory.CreateDirectory("Assets/InputSystem");
                
                var inputActions = @"{
  ""name"": ""PlayerInputActions"",
  ""maps"": [
    {
      ""name"": ""Player"",
      ""id"": ""player"",
      ""actions"": [
        { ""name"": ""Move"", ""type"": ""Value"", ""binding"": ""/gamepad/leftStick"" },
        { ""name"": ""Move"", ""type"": ""Value"", ""binding"": ""<Touchscreen>/primaryTouch/position"" },
        { ""name"": ""Look"", ""type"": ""Value"", ""binding"": ""/gamepad/rightStick"" },
        { ""name"": ""Look"", ""type"": ""Value"", ""binding"": ""<Touchscreen>/primaryTouch/delta"" },
        { ""name"": ""Run"", ""type"": ""Button"", ""binding"": ""/gamepad/leftTrigger"" },
        { ""name"": ""Run"", ""type"": ""Button"", ""binding"": ""<Keyboard>/leftShift"" },
        { ""name"": ""Crouch"", ""type"": ""Button"", ""binding"": ""/gamepad/rightTrigger"" },
        { ""name"": ""Crouch"", ""type"": ""Button"", ""binding"": ""<Keyboard>/leftCtrl"" },
        { ""name"": ""Jump"", ""type"": ""Button"", ""binding"": ""/gamepad/buttonSouth"" },
        { ""name"": ""Jump"", ""type"": ""Button"", ""binding"": ""<Keyboard>/space"" },
        { ""name"": ""Interact"", ""type"": ""Button"", ""binding"": ""/gamepad/buttonWest"" },
        { ""name"": ""Interact"", ""type"": ""Button"", ""binding"": ""<Keyboard>/e"" },
        { ""name"": ""Attack"", ""type"": ""Button"", ""binding"": ""/gamepad/buttonEast"" },
        { ""name"": ""Attack"", ""type"": ""Button"", ""binding"": ""<Mouse>/leftButton"" },
        { ""name"": ""SwitchCharacter"", ""type"": ""Button"", ""binding"": ""/gamepad/buttonNorth"" },
        { ""name"": ""SwitchCharacter"", ""type"": ""Button"", ""binding"": ""<Keyboard>/tab"" },
        { ""name"": ""Pause"", ""type"": ""Button"", ""binding"": ""/gamepad/start"" },
        { ""name"": ""Pause"", ""type"": ""Button"", ""binding"": ""<Keyboard>/escape"" }
      ]
    }
  ],
  ""controlSchemes"": [
    { ""name"": ""Touch"", ""bindingGroup"": ""Touch"" },
    { ""name"": ""Gamepad"", ""bindingGroup"": ""Gamepad"" },
    { ""name"": ""Keyboard&Mouse"", ""bindingGroup"": ""KeyboardMouse"" }
  ]
}";
                
                System.IO.File.WriteAllText(inputActionsPath, inputActions);
                AssetDatabase.Refresh();
            }
            
            Debug.Log("[ProjectSetup] Input Actions created at " + inputActionsPath);
        }
        
        [MenuItem("N and N/Setup/🎨 Create URP Asset", priority = 4)]
        public static void CreateURPAsset()
        {
            string urpPath = "Assets/Settings/URPAsset.asset";
            System.IO.Directory.CreateDirectory("Assets/Settings");
            
            var urpAsset = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            urpAsset.renderPipelineShaderVariantCollection = null;
            
            // Quality settings for mobile
            urpAsset.supportsCameraDepthTexture = true;
            urpAsset.supportsCameraOpaqueTexture = false;
            urpAsset.supportsTerrainHoles = false;
            urpAsset.supportsHDR = false;
            urpAsset.msaaSampleCount = 0; // Disable MSAA for performance
            urpAsset.renderScale = 1f;
            urpAsset.maxVisibleAdditionalLights = 4;
            urpAsset.maxAdditionalLightsCount = 4;
            urpAsset.mainLightRenderingMode = LightRenderingMode.PerPixel;
            urpAsset.additionalLightsRenderingMode = LightRenderingMode.PerVertex;
            urpAsset.shadowDistance = 50f;
            urpAsset.shadowCascadeCount = 1;
            urpAsset.softShadowsSupported = true;
            urpAsset.supportsSoftShadows = true;
            urpAsset.supportsScreenSpaceShadows = false;
            
            AssetDatabase.CreateAsset(urpAsset, urpPath);
            AssetDatabase.SaveAssets();
            
            // Assign to Graphics Settings
            GraphicsSettings.defaultRenderPipeline = urpAsset;
            
            Debug.Log($"[ProjectSetup] URP Asset created at {urpPath}");
        }
        
        [MenuItem("N and N/Setup/📋 Setup Tags & Layers", priority = 5)]
        public static void SetupTagsAndLayers()
        {
            // Tags
            string[] tags = { "Player", "NPC", "Enemy", "Vehicle", "Interactable", "TaxiPickup", "TaxiDropoff", "CleaningTask", "Building", "Ground", "Water" };
            foreach (var tag in tags)
            {
                if (!UnityEditorInternal.InternalEditorUtility.tags.Contains(tag))
                {
                    UnityEditorInternal.InternalEditorUtility.AddTag(tag);
                }
            }
            
            // Layers (must be done manually in Project Settings, but we can show the list)
            string[] layers = { 
                "Player",      // 6
                "Ground",      // 7
                "Building",    // 8
                "Interactable",// 9
                "NPC",         // 10
                "Enemy",       // 11
                "Vehicle",     // 12
                "Water",       // 13
                "UI",          // 14
                "IgnoreRaycast"// 15
            };
            
            Debug.Log("[ProjectSetup] Required Tags & Layers:");
            Debug.Log("TAGS: " + string.Join(", ", tags));
            Debug.Log("LAYERS (set manually in Project Settings > Tags and Layers):");
            for (int i = 0; i < layers.Length; i++)
            {
                Debug.Log($"  Layer {6 + i}: {layers[i]}");
            }
        }
        
        [MenuItem("N and N/Setup/⚙️ Full Project Setup", priority = 0)]
        public static void FullSetup()
        {
            CreateURPAsset();
            SetupMobileInput();
            SetupTagsAndLayers();
            SetupLighting();
            CreateMainScene();
            
            // Configure Player Settings
            BuildAPK.ConfigureProjectSettings();
            
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            
            Debug.Log("[ProjectSetup] ✅ FULL PROJECT SETUP COMPLETE!");
            Debug.Log("Next steps:");
            Debug.Log("1. Set Layers 6-15 in Project Settings > Tags and Layers");
            Debug.Log("2. Assign URP Asset in Project Settings > Graphics");
            Debug.Log("3. Assign Input Actions in Project Settings > Input System");
            Debug.Log("4. Build via: N and N > Build > Build APK");
        }
        
        private static void AddSceneToBuild(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Exists(s => s.path == scenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}