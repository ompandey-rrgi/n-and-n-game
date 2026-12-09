using System;
using System.Collections.Generic;
using UnityEngine;
using NaitikAndNitish.Core;
using NaitikAndNitish.Save;
using NaitikAndNitish.Player;
using NaitikAndNitish.World;
using NaitikAndNitish.Jobs;
using NaitikAndNitish.Heist;
using NaitikAndNitish.UI;

namespace NaitikAndNitish.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        
        [Header("Game State")]
        [SerializeField] private GameState currentState = GameState.MainMenu;
        [SerializeField] private CharacterType activeCharacter = CharacterType.Naitik;
        
        [Header("Time")]
        [SerializeField] private WorldTime worldTime = new WorldTime();
        [SerializeField] private float realSecondsPerGameHour = 60f; // 1 min real = 1 hour game
        
        [Header("Economy")]
        [SerializeField] private int fineTarget = 50000;
        [SerializeField] private int fineFund = 0;
        [SerializeField] private int nCash = 500;
        [SerializeField] private int n2Cash = 0;
        [SerializeField] private int bankBalance = 0;
        
        [Header("Progression")]
        [SerializeField] private int currentDay = 1;
        [SerializeField] private bool finePaid = false;
        [SerializeField] private bool nitishReleased = false;
        [SerializeField] private bool heistPrepared = false;
        [SerializeField] private EndingType chosenEnding = EndingType.None;
        
        [Header("References")]
        [SerializeField] private NaitikAndNitish.Player.CharacterController naitikController;
        [SerializeField] private NaitikAndNitish.Player.CharacterController nitishController;
        [SerializeField] private CameraController cameraController;
        
        // Systems
        private JobSystem jobSystem;
        private HeistSystem heistSystem;
        private WorldManager worldManager;
        private UIManager uiManager;
        private SaveSystem saveSystem;
        
        // Events
        public event Action<GameState> OnGameStateChanged;
        public event Action<CharacterType> OnCharacterSwitched;
        public event Action<WorldTime> OnTimeChanged;
        public event Action<int> OnFineFundChanged;
        public event Action<int, int> OnCashChanged; // (naitik, nitish)
        public event Action<int> OnBankBalanceChanged;
        public event Action OnFinePaid;
        public event Action OnNitishReleased;
        public event Action<EndingType> OnEndingReached;
        
        // Properties
        public GameState CurrentState => currentState;
        public CharacterType ActiveCharacter => activeCharacter;
        public WorldTime WorldTime => worldTime;
        public int FineFund => fineFund;
        public int NCash => nCash;
        public int N2Cash => n2Cash;
        public int BankBalance => bankBalance;
        public int FineTarget => fineTarget;
        public bool FinePaid => finePaid;
        public bool NitishReleased => nitishReleased;
        public bool HeistPrepared => heistPrepared;
        public EndingType ChosenEnding => chosenEnding;
        public NaitikAndNitish.Player.CharacterController NController => naitikController;
        public NaitikAndNitish.Player.CharacterController N2Controller => nitishController;
        public JobSystem JobSystem => jobSystem;
        public HeistSystem HeistSystem => heistSystem;
        public WorldManager WorldManager => worldManager;
        public UIManager UIManager => uiManager;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            InitializeSystems();
        }
        
        private void InitializeSystems()
        {
            saveSystem = GetComponent<SaveSystem>() ?? gameObject.AddComponent<SaveSystem>();
            jobSystem = GetComponent<JobSystem>() ?? gameObject.AddComponent<JobSystem>();
            heistSystem = GetComponent<HeistSystem>() ?? gameObject.AddComponent<HeistSystem>();
            worldManager = GetComponent<WorldManager>() ?? gameObject.AddComponent<WorldManager>();
            uiManager = GetComponent<UIManager>() ?? gameObject.AddComponent<UIManager>();
            
            // Initialize character controllers if not assigned
            if (naitikController == null)
                naitikController = FindFirstObjectByType<NaitikController>();
            if (nitishController == null)
                nitishController = FindFirstObjectByType<NitishController>();
            if (cameraController == null)
                cameraController = FindFirstObjectByType<CameraController>();
        }
        
        private void Start()
        {
            // Start at main menu
            SetGameState(GameState.MainMenu);
            
            // Subscribe to time updates
            InvokeRepeating(nameof(UpdateGameTime), 0f, realSecondsPerGameHour / 60f); // Update every game minute
        }
        
        private void UpdateGameTime()
        {
            if (currentState == GameState.MainMenu || currentState == GameState.Paused || currentState == GameState.Loading)
                return;
            
            worldTime.minute++;
            if (worldTime.minute >= 60)
            {
                worldTime.minute = 0;
                worldTime.hour++;
                if (worldTime.hour >= 24)
                {
                    worldTime.hour = 0;
                    worldTime.day++;
                    currentDay++;
                    OnNewDay();
                }
            }
            
            OnTimeChanged?.Invoke(worldTime);
            CheckTimeEvents();
        }
        
        private void CheckTimeEvents()
        {
            // Job availability checks
            if (worldTime.hour == 6 && worldTime.minute == 0)
            {
                // Morning - jobs become available
                jobSystem.RefreshAvailableJobs();
            }
            
            if (worldTime.hour == 22 && worldTime.minute == 0)
            {
                // Night - most jobs end
                jobSystem.EndDayJobs();
            }
            
            // Heist day check
            if (worldTime.IsHeistDay && finePaid && nitishReleased && !heistPrepared)
            {
                uiManager.ShowHeistPreparationPrompt();
            }
        }
        
        private void OnNewDay()
        {
            Debug.Log($"[GameManager] New day: {worldTime.GetDayName()} (Day {currentDay})");
            
            // Reset daily job limits
            jobSystem.ResetDailyJobCounts();
            
            // Auto-save at day start
            saveSystem.AutoSave(CreateSaveData());
        }
        
        public void SetGameState(GameState newState)
        {
            if (currentState == newState) return;
            
            GameState previousState = currentState;
            currentState = newState;
            
            Debug.Log($"[GameManager] State changed: {previousState} -> {newState}");
            OnGameStateChanged?.Invoke(newState);
            
            // State-specific logic
            switch (newState)
            {
                case GameState.FreeRoam:
                    EnableFreeRoam();
                    break;
                case GameState.Job:
                    // JobSystem handles this
                    break;
                case GameState.Prison:
                    EnablePrisonMode();
                    break;
                case GameState.HeistPlanning:
                    EnableHeistPlanning();
                    break;
                case GameState.HeistActive:
                    EnableHeistActive();
                    break;
                case GameState.Ending:
                    // Handled by ending sequence
                    break;
            }
        }
        
        public void SwitchCharacter()
        {
            if (currentState == GameState.Prison || currentState == GameState.HeistActive)
            {
                // Can't switch during prison (Nitish only) or heist (both active)
                if (currentState == GameState.HeistActive) return; // Both controlled via switching in heist
            }
            
            CharacterType newCharacter = activeCharacter == CharacterType.Naitik ? CharacterType.Nitish : CharacterType.Naitik;
            
            // Can't switch to Nitish if not released and not in prison
            if (newCharacter == CharacterType.Nitish && !nitishReleased && currentState != GameState.Prison)
            {
                uiManager.ShowNotification("Nitish is still in prison. Visit the prison to switch.");
                return;
            }
            
            PerformCharacterSwitch(newCharacter);
        }
        
        private void PerformCharacterSwitch(CharacterType newCharacter)
        {
            // Save current character state
            NaitikAndNitish.Player.CharacterController currentController = GetActiveController();
            if (currentController != null)
            {
                currentController.SaveState();
                currentController.gameObject.SetActive(false);
            }
            
            // Activate new character
            activeCharacter = newCharacter;
            NaitikAndNitish.Player.CharacterController newController = GetActiveController();
            if (newController != null)
            {
                newController.gameObject.SetActive(true);
                newController.LoadState();
                
                // Move camera
                if (cameraController != null)
                    cameraController.SetTarget(newController.transform);
            }
            
            // Update UI
            uiManager.UpdateCharacterUI(newCharacter);
            
            OnCharacterSwitched?.Invoke(newCharacter);
            Debug.Log($"[GameManager] Switched to {newCharacter}");
        }
        
        public NaitikAndNitish.Player.CharacterController GetActiveController()
        {
            return activeCharacter == CharacterType.Naitik ? naitikController : nitishController;
        }
        
        public CharacterStats GetActiveStats()
        {
            return activeCharacter == CharacterType.Naitik ? naitikController.Stats : nitishController.Stats;
        }
        
        public CharacterSkills GetActiveSkills()
        {
            return activeCharacter == CharacterType.Naitik ? naitikController.Skills : nitishController.Skills;
        }
        
        public List<InventoryItem> GetActiveInventory()
        {
            return activeCharacter == CharacterType.Naitik ? naitikController.Inventory : nitishController.Inventory;
        }
        
        // Economy methods
        public void AddFineFund(int amount)
        {
            fineFund = Mathf.Min(fineFund + amount, fineTarget);
            OnFineFundChanged?.Invoke(fineFund);
            
            if (fineFund >= fineTarget && !finePaid)
            {
                PayFine();
            }
        }
        
        public void AddCash(CharacterType character, int amount)
        {
            if (character == CharacterType.Naitik)
            {
                nCash += amount;
            }
            else
            {
                n2Cash += amount;
            }
            OnCashChanged?.Invoke(nCash, n2Cash);
        }
        
        public bool SpendCash(CharacterType character, int amount)
        {
            if (character == CharacterType.Naitik)
            {
                if (nCash >= amount)
                {
                    nCash -= amount;
                    OnCashChanged?.Invoke(nCash, n2Cash);
                    return true;
                }
            }
            else
            {
                if (n2Cash >= amount)
                {
                    n2Cash -= amount;
                    OnCashChanged?.Invoke(nCash, n2Cash);
                    return true;
                }
            }
            return false;
        }
        
        public void DepositToBank(int amount, CharacterType fromCharacter)
        {
            if (SpendCash(fromCharacter, amount))
            {
                bankBalance += amount;
                OnBankBalanceChanged?.Invoke(bankBalance);
            }
        }
        
        public void WithdrawFromBank(int amount, CharacterType toCharacter)
        {
            if (bankBalance >= amount)
            {
                bankBalance -= amount;
                AddCash(toCharacter, amount);
                OnBankBalanceChanged?.Invoke(bankBalance);
            }
        }
        
        private void PayFine()
        {
            finePaid = true;
            fineFund = fineTarget;
            OnFineFundChanged?.Invoke(fineFund);
            OnFinePaid?.Invoke();
            
            uiManager.ShowNotification("Fine paid! Nitish will be released soon.", 5f);
            
            // Trigger release sequence after a short delay
            Invoke(nameof(ReleaseNitish), 2f);
        }
        
        private void ReleaseNitish()
        {
            nitishReleased = true;
            OnNitishReleased?.Invoke();
            
            // Move Nitish to prison exit / city
            nitishController.TeleportToPrisonExit();
            
            uiManager.ShowNotification("Nitish has been released! Meet him at the prison gates.", 5f);
        }
        
        public void PrepareHeist()
        {
            heistPrepared = true;
            SetGameState(GameState.HeistPlanning);
        }
        
        public void StartHeist()
        {
            SetGameState(GameState.HeistActive);
            heistSystem.StartHeist();
        }
        
        public void TriggerEnding(EndingType ending)
        {
            chosenEnding = ending;
            SetGameState(GameState.Ending);
            OnEndingReached?.Invoke(ending);
        }
        
        // Free roam / prison mode
        private void EnableFreeRoam()
        {
            worldManager.EnableOpenWorld();
            if (activeCharacter == CharacterType.Naitik)
            {
                naitikController.gameObject.SetActive(true);
                nitishController.gameObject.SetActive(false);
            }
        }
        
        private void EnablePrisonMode()
        {
            worldManager.EnablePrisonInterior();
            naitikController.gameObject.SetActive(false);
            nitishController.gameObject.SetActive(true);
            activeCharacter = CharacterType.Nitish;
        }
        
        private void EnableHeistPlanning()
        {
            uiManager.OpenHeistPlanner();
        }
        
        private void EnableHeistActive()
        {
            // Both characters active during heist
            naitikController.gameObject.SetActive(true);
            nitishController.gameObject.SetActive(true);
            worldManager.EnableHeistMode();
        }
        
        // Save/Load
        public SaveData CreateSaveData()
        {
            SaveData data = new SaveData
            {
                currentState = currentState,
                activeCharacter = activeCharacter,
                worldTime = worldTime,
                currentLocation = worldManager.CurrentLocation,
                playerPosition = GetActiveController()?.transform.position ?? Vector3.zero,
                playerRotation = GetActiveController()?.transform.rotation ?? Quaternion.identity,
                fineFund = fineFund,
                naitikCash = nCash,
                nitishCash = n2Cash,
                bankBalance = bankBalance,
                naitikStats = naitikController?.Stats,
                nitishStats = nitishController?.Stats,
                naitikSkills = naitikController?.Skills,
                nitishSkills = nitishController?.Skills,
                naitikInventory = naitikController?.Inventory,
                nitishInventory = nitishController?.Inventory,
                naitikEquipped = naitikController?.EquippedItems,
                nitishEquipped = nitishController?.EquippedItems,
                currentDay = currentDay,
                finePaid = finePaid,
                nitishReleased = nitishReleased,
                heistPrepared = heistPrepared,
                chosenEnding = chosenEnding,
                jobReputation = jobSystem.GetReputationData(),
                flags = GetFlagsData(),
                unlockedLocations = worldManager.GetUnlockedLocations(),
                completedJobs = jobSystem.GetCompletedJobs()
            };
            return data;
        }
        
        public void LoadSaveData(SaveData data)
        {
            currentState = data.currentState;
            activeCharacter = data.activeCharacter;
            worldTime = data.worldTime;
            currentDay = data.currentDay;
            fineFund = data.fineFund;
            nCash = data.naitikCash;
            n2Cash = data.nitishCash;
            bankBalance = data.bankBalance;
            finePaid = data.finePaid;
            nitishReleased = data.nitishReleased;
            heistPrepared = data.heistPrepared;
            chosenEnding = data.chosenEnding;
            
            // Restore character data
            if (naitikController != null && data.naitikStats != null)
            {
                naitikController.LoadData(data.naitikStats, data.naitikSkills, data.naitikInventory, data.naitikEquipped);
            }
            if (nitishController != null && data.nitishStats != null)
            {
                nitishController.LoadData(data.nitishStats, data.nitishSkills, data.nitishInventory, data.nitishEquipped);
            }
            
            // Restore world
            worldManager.LoadWorldData(data.currentLocation, data.playerPosition.ToVector3(), data.playerRotation.ToQuaternion(), data.unlockedLocations);
            
            // Restore systems
            jobSystem.LoadData(data.jobReputation, data.completedJobs);
            
            // Restore flags
            LoadFlagsData(data.flags);
            
            // Set state
            SetGameState(currentState);
            
            OnFineFundChanged?.Invoke(fineFund);
            OnCashChanged?.Invoke(nCash, n2Cash);
            OnBankBalanceChanged?.Invoke(bankBalance);
            OnTimeChanged?.Invoke(worldTime);
        }
        
        private Dictionary<string, bool> GetFlagsData()
        {
            // Return any persistent flags
            return new Dictionary<string, bool>();
        }
        
        private void LoadFlagsData(Dictionary<string, bool> flags)
        {
            // Load persistent flags
        }
        
        // Cheat / Debug
        public void CheatAddMoney(int amount) => AddFineFund(amount);
        public void CheatSetTime(int hour, int minute) { worldTime.hour = hour; worldTime.minute = minute; OnTimeChanged?.Invoke(worldTime); }
        public void CheatUnlockAll() { finePaid = true; nitishReleased = true; heistPrepared = true; }
    }

        // === MISSING METHODS ADDED FOR COMPILATION ===
        
        public CameraController CameraController => null;
        
        public void SetFlag(string key, bool value) { }
        public bool GetFlag(string key, bool defaultValue = false) { return defaultValue; }
        
        public void TriggerBoatEscape() { }
        public void TriggerKishanHelp() { }
        
        public event Action OnTimeChanged;
        public void AdvanceTime(int minutes) { }
        
        public SaveSystem SaveSystem => null;
}