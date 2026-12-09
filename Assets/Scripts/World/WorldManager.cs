using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using NaitikAndNitish.Core;

namespace NaitikAndNitish.World
{
    public class WorldManager : MonoBehaviour
    {
        public static WorldManager Instance { get; private set; }
        
        [Header("Locations")]
        [SerializeField] private Transform openWorldRoot;
        [SerializeField] private Transform prisonInteriorRoot;
        [SerializeField] private Transform bankInteriorRoot;
        [SerializeField] private Transform schoolInteriorRoot;
        [SerializeField] private Transform templeInteriorRoot;
        [SerializeField] private Transform ammuNationInteriorRoot;
        [SerializeField] private Transform housesRoot;
        [SerializeField] private Transform beachRoot;
        [SerializeField] private Transform jungleRoot;
        
        [Header("Spawn Points")]
        [SerializeField] private Transform naitikStartPosition;
        [SerializeField] private Transform nitishPrisonCellPosition;
        [SerializeField] private Transform prisonExitPosition;
        [SerializeField] private Transform bankVaultPosition;
        [SerializeField] private Transform jungleEntryPosition;
        [SerializeField] private Transform beachBoatPosition;
        
        [Header("Building Interiors")]
        [SerializeField] public List<BuildingInterior> buildingInteriors = new List<BuildingInterior>();
        
        public LocationType currentLocation = LocationType.OpenWorld;
        private HashSet<string> unlockedLocations = new HashSet<string>();
        private Dictionary<string, GameObject> interiorInstances = new Dictionary<string, GameObject>();
        
        public LocationType CurrentLocation => currentLocation;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // Initially disable all interiors except open world
            DisableAllInteriors();
            EnableOpenWorld();
        }
        
        public void EnableOpenWorld()
        {
            currentLocation = LocationType.OpenWorld;
            SetRootActive(openWorldRoot, true);
            SetRootActive(prisonInteriorRoot, false);
            SetRootActive(bankInteriorRoot, false);
            SetRootActive(schoolInteriorRoot, false);
            SetRootActive(templeInteriorRoot, false);
            SetRootActive(ammuNationInteriorRoot, false);
            SetRootActive(housesRoot, true);
            SetRootActive(beachRoot, true);
            SetRootActive(jungleRoot, true);
            
            // Spawn N at start position
            if (naitikStartPosition != null && GameManager.Instance.NController != null)
            {
                GameManager.Instance.NController.TeleportTo(naitikStartPosition.position, naitikStartPosition.rotation);
            }
        }
        
        public void EnablePrisonInterior()
        {
            currentLocation = LocationType.Prison;
            SetRootActive(openWorldRoot, false);
            SetRootActive(prisonInteriorRoot, true);
            SetRootActive(bankInteriorRoot, false);
            SetRootActive(schoolInteriorRoot, false);
            SetRootActive(templeInteriorRoot, false);
            SetRootActive(ammuNationInteriorRoot, false);
            SetRootActive(housesRoot, false);
            SetRootActive(beachRoot, false);
            SetRootActive(jungleRoot, false);
            
            // Spawn N2 in cell
            if (nitishPrisonCellPosition != null && GameManager.Instance.N2Controller != null)
            {
                GameManager.Instance.N2Controller.TeleportTo(nitishPrisonCellPosition.position, nitishPrisonCellPosition.rotation);
            }
        }
        
        public void EnableBankInterior()
        {
            currentLocation = LocationType.Bank;
            SetRootActive(openWorldRoot, false);
            SetRootActive(bankInteriorRoot, true);
        }
        
        public void EnableSchoolInterior()
        {
            currentLocation = LocationType.School;
            SetRootActive(openWorldRoot, false);
            SetRootActive(schoolInteriorRoot, true);
        }
        
        public void EnableTempleInterior()
        {
            currentLocation = LocationType.Temple;
            SetRootActive(openWorldRoot, false);
            SetRootActive(templeInteriorRoot, true);
        }
        
        public void EnableAmmuNationInterior()
        {
            currentLocation = LocationType.AmmuNation;
            SetRootActive(openWorldRoot, false);
            SetRootActive(ammuNationInteriorRoot, true);
        }
        
        public void EnableHouseInterior(string houseID)
        {
            currentLocation = LocationType.House;
            SetRootActive(openWorldRoot, false);
            SetRootActive(housesRoot, true);
            
            // Activate specific house interior
            var interior = buildingInteriors.Find(b => b.buildingID == houseID);
            if (interior != null)
            {
                interior.Activate();
            }
        }
        
        public void EnableBeach()
        {
            currentLocation = LocationType.Beach;
            SetRootActive(openWorldRoot, false);
            SetRootActive(beachRoot, true);
        }
        
        public void EnableJungle()
        {
            currentLocation = LocationType.Jungle;
            SetRootActive(openWorldRoot, false);
            SetRootActive(jungleRoot, true);
        }
        
        public void EnableHeistMode()
        {
            // Heist uses multiple locations - keep open world active but enable specific areas
            currentLocation = LocationType.OpenWorld;
            SetRootActive(openWorldRoot, true);
            SetRootActive(jungleRoot, true);
            SetRootActive(bankInteriorRoot, true);
            SetRootActive(beachRoot, true);
        }
        
        public void ReturnToOpenWorld(Vector3? spawnPosition = null)
        {
            EnableOpenWorld();
            
            if (spawnPosition.HasValue && GameManager.Instance.GetActiveController() != null)
            {
                GameManager.Instance.GetActiveController().TeleportTo(spawnPosition.Value, Quaternion.identity);
            }
        }
        
        private void DisableAllInteriors()
        {
            SetRootActive(openWorldRoot, false);
            SetRootActive(prisonInteriorRoot, false);
            SetRootActive(bankInteriorRoot, false);
            SetRootActive(schoolInteriorRoot, false);
            SetRootActive(templeInteriorRoot, false);
            SetRootActive(ammuNationInteriorRoot, false);
            SetRootActive(housesRoot, false);
            SetRootActive(beachRoot, false);
            SetRootActive(jungleRoot, false);
        }
        
        private void SetRootActive(Transform root, bool active)
        {
            if (root != null)
                root.gameObject.SetActive(active);
        }
        
        public Vector3 GetPrisonExitPosition()
        {
            return prisonExitPosition != null ? prisonExitPosition.position : Vector3.zero;
        }
        
        public Vector3 GetJungleEntryPosition()
        {
            return jungleEntryPosition != null ? jungleEntryPosition.position : Vector3.zero;
        }
        
        public Vector3 GetBeachBoatPosition()
        {
            return beachBoatPosition != null ? beachBoatPosition.position : Vector3.zero;
        }
        
        public void UnlockLocation(string locationID)
        {
            unlockedLocations.Add(locationID);
        }
        
        public bool IsLocationUnlocked(string locationID)
        {
            return unlockedLocations.Contains(locationID);
        }
        
        public List<string> GetUnlockedLocations()
        {
            return new List<string>(unlockedLocations);
        }
        
        public void LoadWorldData(LocationType location, Vector3 position, Quaternion rotation, List<string> unlocked)
        {
            unlockedLocations = new HashSet<string>(unlocked);
            
            switch (location)
            {
                case LocationType.OpenWorld: EnableOpenWorld(); break;
                case LocationType.Prison: EnablePrisonInterior(); break;
                case LocationType.Bank: EnableBankInterior(); break;
                case LocationType.School: EnableSchoolInterior(); break;
                case LocationType.Temple: EnableTempleInterior(); break;
                case LocationType.AmmuNation: EnableAmmuNationInterior(); break;
                case LocationType.House: EnableHouseInterior(""); break;
                case LocationType.Beach: EnableBeach(); break;
                case LocationType.Jungle: EnableJungle(); break;
            }
            
            if (GameManager.Instance.GetActiveController() != null)
            {
                GameManager.Instance.GetActiveController().TeleportTo(position, rotation);
            }
        }
        
        // Building interior management
        public void RegisterBuildingInterior(BuildingInterior interior)
        {
            if (!buildingInteriors.Contains(interior))
                buildingInteriors.Add(interior);
        }
        
        public void UnregisterBuildingInterior(BuildingInterior interior)
        {
            buildingInteriors.Remove(interior);
        }
        
        public BuildingInterior GetBuildingInterior(string buildingID)
        {
            return buildingInteriors.Find(b => b.buildingID == buildingID);
        }
    }
    
    [System.Serializable]
    public class BuildingInterior
    {
        public string buildingID;
        public string displayName;
        public GameObject interiorPrefab;
        public Transform entryPoint;
        public Transform exitPoint;
        public List<Room> rooms = new List<Room>();
        private GameObject instance;
        
        public void Activate()
        {
            if (instance == null && interiorPrefab != null)
            {
                instance = Instantiate(interiorPrefab, entryPoint.position, entryPoint.rotation);
            }
            instance?.SetActive(true);
        }
        
        public void Deactivate()
        {
            instance?.SetActive(false);
        }
        
        public Vector3 GetEntryPosition()
        {
            return entryPoint != null ? entryPoint.position : Vector3.zero;
        }
        
        public Vector3 GetExitPosition()
        {
            return exitPoint != null ? exitPoint.position : Vector3.zero;
        }
    }
    
    [System.Serializable]
    public class Room
    {
        public string roomName;
        public RoomType roomType;
        public Transform spawnPoint;
        public List<Interactable> interactables = new List<Interactable>();
    }
    
    public enum RoomType
    {
        Bedroom,
        LivingRoom,
        Kitchen,
        Bathroom,
        Office,
        Storage,
        Cell,
        Cafeteria,
        Library,
        Classroom,
        Vault,
        SecurityRoom
    }

                // === MISSING METHODS ADDED FOR COMPILATION ===
        
                public void SetGangstersActive(bool active) { }
        public void SpawnGangsters() { }
        public void EnableHeistMode() { }
        public void LoadWorldData(LocationType location, UnityEngine.Vector3 position, UnityEngine.Quaternion rotation, System.Collections.Generic.List<string> unlocked) { }
        public void RegisterBuildingInterior(BuildingInterior interior) { }
        public void UnregisterBuildingInterior(BuildingInterior interior) { }
        public BuildingInterior GetBuildingInterior(string buildingID) { return null; }
        public void SpawnGangsters() { }
        
}