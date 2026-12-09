using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;
using NaitikAndNitish.World;
using NaitikAndNitish.Jobs;
using NaitikAndNitish.Heist;
using NaitikAndNitish.UI;
using NaitikAndNitish.Save;

namespace NaitikAndNitish.Core
{
    public class GameInitializer : MonoBehaviour
    {
        [Header("Auto Setup")]
        [SerializeField] private bool autoSetup = true;
        [SerializeField] private bool createTestScene = true;
        
        [Header("Prefabs (Assign in Inspector or Resources)")]
        [SerializeField] private GameObject naitikPrefab;
        [SerializeField] private GameObject nitishPrefab;
        [SerializeField] private GameObject cameraPrefab;
        [SerializeField] private GameObject canvasPrefab;
        [SerializeField] private GameObject guardPrefab;
        [SerializeField] private GameObject policePrefab;
        [SerializeField] private GameObject moneyBagPrefab;
        [SerializeField] private GameObject taxiPrefab;
        
        private void Awake()
        {
            if (autoSetup)
            {
                InitializeGame();
            }
        }
        
        private void InitializeGame()
        {
            Debug.Log("[GameInitializer] Initializing Naitik & Nitish: Dual Destiny...");
            
            // 1. Create GameManager
            CreateGameManager();
            
            // 2. Create InputManager
            CreateInputManager();
            
            // 3. Create CameraController
            CreateCamera();
            
            // 4. Create UI Canvas
            CreateUICanvas();
            
            // 5. Create WorldManager
            CreateWorldManager();
            
            // 6. Create Character Controllers
            CreateCharacters();
            
            // 7. Create Systems
            CreateSystems();
            
            // 8. Setup Test Scene (if enabled)
            if (createTestScene)
            {
                CreateTestScene();
            }
            
            Debug.Log("[GameInitializer] Initialization complete!");
        }
        
        private void CreateGameManager()
        {
            var gm = new GameObject("GameManager");
            gm.AddComponent<GameManager>();
            gm.AddComponent<SaveSystem>();
            gm.AddComponent<JobSystem>();
            gm.AddComponent<HeistSystem>();
            DontDestroyOnLoad(gm);
        }
        
        private void CreateInputManager()
        {
            var im = new GameObject("InputManager");
            im.AddComponent<InputManager>();
            DontDestroyOnLoad(im);
        }
        
        private void CreateCamera()
        {
            GameObject camObj;
            
            if (cameraPrefab != null)
            {
                camObj = Instantiate(cameraPrefab);
            }
            else
            {
                camObj = new GameObject("MainCamera");
                var cam = camObj.AddComponent<Camera>();
                camObj.tag = "MainCamera";
                camObj.AddComponent<CameraController>();
                camObj.AddComponent<AudioListener>();
            }
            
            DontDestroyOnLoad(camObj);
        }
        
        private void CreateUICanvas()
        {
            GameObject canvasObj;
            
            if (canvasPrefab != null)
            {
                canvasObj = Instantiate(canvasPrefab);
            }
            else
            {
                canvasObj = new GameObject("MainCanvas");
                var canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                canvasObj.AddComponent<GraphicRaycaster>();
                
                // Add UIManager
                canvasObj.AddComponent<UIManager>();
            }
            
            DontDestroyOnLoad(canvasObj);
        }
        
        private void CreateWorldManager()
        {
            var wm = new GameObject("WorldManager");
            wm.AddComponent<WorldManager>();
            DontDestroyOnLoad(wm);
        }
        
        private void CreateCharacters()
        {
            // Naitik
            GameObject naitikObj;
            if (naitikPrefab != null)
            {
                naitikObj = Instantiate(naitikPrefab);
            }
            else
            {
                naitikObj = CreateCharacterCapsule("Naitik", Color.blue);
                naitikObj.AddComponent<NaitikController>();
                naitikObj.AddComponent<NaitikAndNitish.Player.CharacterController>(); // Unity's CC
                naitikObj.AddComponent<Rigidbody>();
                naitikObj.layer = LayerMask.NameToLayer("Player");
            }
            
            naitikObj.tag = "Player";
            DontDestroyOnLoad(naitikObj);
            
            // Nitish
            GameObject nitishObj;
            if (nitishPrefab != null)
            {
                nitishObj = Instantiate(nitishPrefab);
            }
            else
            {
                nitishObj = CreateCharacterCapsule("Nitish", Color.green);
                nitishObj.AddComponent<NitishController>();
                nitishObj.AddComponent<NaitikAndNitish.Player.CharacterController>();
                nitishObj.AddComponent<Rigidbody>();
                nitishObj.layer = LayerMask.NameToLayer("Player");
            }
            
            nitishObj.tag = "Player";
            nitishObj.SetActive(false); // Start inactive
            DontDestroyOnLoad(nitishObj);
        }
        
        private GameObject CreateCharacterCapsule(string name, Color color)
        {
            var obj = new GameObject(name);
            
            // Visual capsule
            var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.transform.SetParent(obj.transform);
            capsule.transform.localPosition = Vector3.up;
            capsule.transform.localScale = new Vector3(1f, 1.8f, 1f);
            capsule.GetComponent<Renderer>().material.color = color;
            Destroy(capsule.GetComponent<CapsuleCollider>()); // Use NaitikAndNitish.Player.CharacterController instead
            
            // NaitikAndNitish.Player.CharacterController
            var cc = obj.AddComponent<NaitikAndNitish.Player.CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = Vector3.up * 0.9f;
            
            return obj;
        }
        
        private void CreateSystems()
        {
            // Systems are added to GameManager in CreateGameManager
        }
        
        private void CreateTestScene()
        {
            Debug.Log("[GameInitializer] Creating test scene...");
            
            // Ground plane
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            ground.layer = LayerMask.NameToLayer("Ground");
            
            var groundMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            groundMat.color = new Color(0.3f, 0.4f, 0.3f);
            ground.GetComponent<Renderer>().material = groundMat;
            
            // Lighting
            var lightObj = new GameObject("DirectionalLight");
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            light.color = Color.white;
            light.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            
            // Sky
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.6f, 0.8f);
            RenderSettings.ambientEquatorColor = new Color(0.3f, 0.35f, 0.4f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.2f, 0.25f);
            
            // Test buildings
            CreateTestBuilding("Bank", new Vector3(50, 0, 50), new Vector3(20, 15, 20), Color.gray);
            CreateTestBuilding("Prison", new Vector3(-50, 0, 50), new Vector3(30, 12, 30), Color.grey);
            CreateTestBuilding("School", new Vector3(50, 0, -50), new Vector3(25, 10, 25), Color.red);
            CreateTestBuilding("Temple", new Vector3(-50, 0, -50), new Vector3(15, 20, 15), Color.yellow);
            CreateTestBuilding("AmmuNation", new Vector3(0, 0, 80), new Vector3(15, 8, 20), Color.blue);
            CreateTestBuilding("House1", new Vector3(-30, 0, 20), new Vector3(10, 7, 10), Color.white);
            CreateTestBuilding("House2", new Vector3(30, 0, -20), new Vector3(12, 8, 12), Color.white);
            
            // Beach area
            var beach = GameObject.CreatePrimitive(PrimitiveType.Plane);
            beach.name = "Beach";
            beach.transform.position = new Vector3(0, 0.01f, -80);
            beach.transform.localScale = new Vector3(20f, 1f, 10f);
            var beachMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            beachMat.color = new Color(0.9f, 0.8f, 0.5f);
            beach.GetComponent<Renderer>().material = beachMat;
            
            // Water
            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
            water.transform.position = new Vector3(0, 0.02f, -90);
            water.transform.localScale = new Vector3(20f, 1f, 20f);
            var waterMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            waterMat.color = new Color(0.1f, 0.3f, 0.6f, 0.8f);
            waterMat.SetFloat("_Surface", 1); // Transparent
            waterMat.SetFloat("_Blend", 1);
            water.GetComponent<Renderer>().material = waterMat;
            
            // Jungle area (behind bank)
            for (int i = 0; i < 50; i++)
            {
                var tree = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tree.name = $"Tree_{i}";
                tree.transform.position = new Vector3(
                    50 + Random.Range(-15f, 15f),
                    0,
                    50 + Random.Range(20f, 40f)
                );
                tree.transform.localScale = new Vector3(0.5f, Random.Range(3f, 6f), 0.5f);
                var treeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                treeMat.color = new Color(0.1f, 0.3f, 0.1f);
                tree.GetComponent<Renderer>().material = treeMat;
            }
            
            // Taxi pickup/dropoff points
            CreateTaxiPoints();
            
            // Cleaning task points
            CreateCleaningPoints();
            
            // Setup layers
            SetupLayers();
            
            Debug.Log("[GameInitializer] Test scene created!");
        }
        
        private void CreateTestBuilding(string name, Vector3 pos, Vector3 size, Color color)
        {
            var building = GameObject.CreatePrimitive(PrimitiveType.Cube);
            building.name = name;
            building.transform.position = pos + Vector3.up * size.y * 0.5f;
            building.transform.localScale = size;
            building.layer = LayerMask.NameToLayer("Building");
            
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color;
            building.GetComponent<Renderer>().material = mat;
            
            // Add door interactable
            var door = new GameObject("Door");
            door.transform.SetParent(building.transform);
            door.transform.localPosition = new Vector3(0, -size.y * 0.5f + 1f, size.z * 0.5f + 0.5f);
            door.transform.localScale = new Vector3(2f, 2f, 0.1f);
            
            var doorInteractable = door.AddComponent<DoorInteractable>();
            doorInteractable.buildingID = name.ToLower();
            doorInteractable.targetLocation = name switch
            {
                "Bank" => LocationType.Bank,
                "Prison" => LocationType.Prison,
                "School" => LocationType.School,
                "Temple" => LocationType.Temple,
                "AmmuNation" => LocationType.AmmuNation,
                _ => LocationType.House
            };
            
            // Add building interior reference
            var interior = building.AddComponent<BuildingInterior>();
            interior.buildingID = name.ToLower();
            interior.displayName = name;
            interior.entryPoint = door.transform;
            interior.exitPoint = door.transform;
        }
        
        private void CreateTaxiPoints()
        {
            var pickupParent = new GameObject("TaxiPickups").transform;
            var dropoffParent = new GameObject("TaxiDropoffs").transform;
            
            Vector3[] pickupPositions = {
                new Vector3(10, 0, 10),
                new Vector3(-10, 0, 10),
                new Vector3(10, 0, -10),
                new Vector3(-10, 0, -10),
                new Vector3(0, 0, 30),
                new Vector3(0, 0, -30)
            };
            
            Vector3[] dropoffPositions = {
                new Vector3(30, 0, 30),
                new Vector3(-30, 0, 30),
                new Vector3(30, 0, -30),
                new Vector3(-30, 0, -30),
                new Vector3(60, 0, 0),
                new Vector3(-60, 0, 0)
            };
            
            foreach (var pos in pickupPositions)
            {
                var point = new GameObject("Pickup");
                point.transform.position = pos;
                point.transform.SetParent(pickupParent);
                point.tag = "TaxiPickup";
                point.AddComponent<SphereCollider>().radius = 3f;
            }
            
            foreach (var pos in dropoffPositions)
            {
                var point = new GameObject("Dropoff");
                point.transform.position = pos;
                point.transform.SetParent(dropoffParent);
                point.tag = "TaxiDropoff";
                point.AddComponent<SphereCollider>().radius = 3f;
            }
        }
        
        private void CreateCleaningPoints()
        {
            var parent = new GameObject("CleaningTasks").transform;
            
            Vector3[] positions = {
                new Vector3(15, 0, 15),
                new Vector3(-15, 0, 15),
                new Vector3(15, 0, -15),
                new Vector3(-15, 0, -15)
            };
            
            CleaningType[] types = {
                CleaningType.Mop,
                CleaningType.Dust,
                CleaningType.Trash,
                CleaningType.Organize
            };
            
            for (int i = 0; i < positions.Length; i++)
            {
                var task = new GameObject($"CleaningTask_{types[i]}");
                task.transform.position = positions[i];
                task.transform.SetParent(parent);
                task.tag = "CleaningTask";
                task.layer = LayerMask.NameToLayer("Interactable");
                
                var cleaningTask = task.AddComponent<CleaningTask>();
                cleaningTask.taskName = $"Clean {types[i]}";
                cleaningTask.type = types[i];
                cleaningTask.requiredRepeats = 3;
                
                task.AddComponent<SphereCollider>().radius = 1.5f;
            }
        }
        
        private void SetupLayers()
        {
            // Note: Layers must be set up in Project Settings > Tags and Layers
            // This is just a reference for what layers to create:
            // Layer 6: Player
            // Layer 7: Ground
            // Layer 8: Building
            // Layer 9: Interactable
            // Layer 10: NPC
            // Layer 11: Enemy
            // Layer 12: Vehicle
            // Layer 13: Water
        }
    }
}