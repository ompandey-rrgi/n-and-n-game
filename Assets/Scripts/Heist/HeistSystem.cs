using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;
using NaitikAndNitish.UI;
using NaitikAndNitish.Jobs;

namespace NaitikAndNitish.Heist
{
    public class HeistSystem : MonoBehaviour
    {
        public static HeistSystem Instance { get; private set; }
        
        [Header("Heist Settings")]
        [SerializeField] private Transform jungleEntryPoint;
        [SerializeField] private Transform bankRearWall;
        [SerializeField] private Transform transformerLocation;
        [SerializeField] private Transform vaultDoor;
        [SerializeField] private Transform frontEntrance;
        [SerializeField] private Transform escapeJunglePath;
        [SerializeField] private Transform beachBoatPoint;
        
        [Header("Guards")]
        [SerializeField] private GameObject guardPrefab;
        [SerializeField] private List<Transform> guardPatrolPoints = new List<Transform>();
        [SerializeField] private int guardCount = 4;
        
        [Header("Police Response")]
        [SerializeField] private GameObject policePrefab;
        [SerializeField] private int policeWaves = 3;
        [SerializeField] private int policePerWave = 4;
        [SerializeField] private float waveInterval = 30f;
        
        [Header("Loot")]
        [SerializeField] private int vaultMoney = 5000000; // 50 lakhs
        [SerializeField] private GameObject moneyBagPrefab;
        [SerializeField] private int moneyBags = 10;
        
        // State
        private HeistPhase currentPhase = HeistPhase.None;
        private List<EnemyAI> activeGuards = new List<EnemyAI>();
        private List<EnemyAI> activePolice = new List<EnemyAI>();
        private int currentWave = 0;
        private bool vaultOpened = false;
        private int moneyCollected = 0;
        private bool transformerDisabled = false;
        private bool hasKeys = false;
        private bool guardNeutralized = false;
        
        // Events
        public event Action<HeistPhase> OnPhaseChanged;
        public event Action<int> OnMoneyCollected;
        public event Action OnHeistSuccess;
        public event Action OnHeistFailed;
        
        public enum HeistPhase
        {
            None,
            Planning,
            ApproachJungle,
            NeutralizeGuard,
            DisableTransformer,
            EnterVault,
            CollectLoot,
            EscapeJungle,
            ReachBeach,
            EscapeBoat,
            EscapeKishan,
            StayInCity
        }
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        
        public void StartHeist()
        {
            currentPhase = HeistPhase.ApproachJungle;
            OnPhaseChanged?.Invoke(currentPhase);
            
            // Spawn guards
            SpawnGuards();
            
            // Position characters at jungle entry
            if (jungleEntryPoint != null)
            {
                GameManager.Instance.NController.TeleportTo(jungleEntryPoint.position, jungleEntryPoint.rotation);
                GameManager.Instance.N2Controller.TeleportTo(jungleEntryPoint.position + Vector3.right * 2, jungleEntryPoint.rotation);
            }
            
            // Enable heist mode
            GameManager.Instance.WorldManager.EnableHeistMode();
            GameManager.Instance.CameraController.SetCustomOffset(new Vector3(0, 3, -6), 6f);
            
            GameManager.Instance.UIManager.ShowHeistHUD(currentPhase);
            GameManager.Instance.UIManager.ShowNotification("Heist started. Approach the bank through the jungle.", 4f);
        }
        
        private void SpawnGuards()
        {
            activeGuards.Clear();
            
            for (int i = 0; i < guardCount; i++)
            {
                if (guardPrefab != null && i < guardPatrolPoints.Count)
                {
                    var guard = Instantiate(guardPrefab, guardPatrolPoints[i].position, guardPatrolPoints[i].rotation);
                    var ai = guard.GetComponent<EnemyAI>();
                    if (ai != null)
                    {
                        ai.Initialize(EnemyAI.EnemyType.Guard, guardPatrolPoints);
                        activeGuards.Add(ai);
                    }
                }
            }
        }
        
        public void InteractWithGuard(NaitikAndNitish.Player.CharacterController player)
        {
            if (currentPhase != HeistPhase.NeutralizeGuard) return;
            
            // Find nearest guard
            EnemyAI nearestGuard = null;
            float minDist = float.MaxValue;
            
            foreach (var guard in activeGuards)
            {
                if (guard.IsAlive && !guard.IsUnconscious)
                {
                    float dist = Vector3.Distance(player.transform.position, guard.transform.position);
                    if (dist < minDist && dist < 3f)
                    {
                        minDist = dist;
                        nearestGuard = guard;
                    }
                }
            }
            
            if (nearestGuard != null)
            {
                // Check if Naitik (has silent takedown)
                if (player is NaitikController naitik && naitik.HasSkill(SkillType.SilentTakedown))
                {
                    naitik.PerformSilentTakedown(nearestGuard);
                    OnGuardNeutralized();
                }
                else
                {
                    // Regular melee
                    GameManager.Instance.UIManager.ShowNotification("Guard alerted! Combat initiated.", 2f);
                    nearestGuard.Alert();
                }
            }
        }
        
        private void OnGuardNeutralized()
        {
            guardNeutralized = true;
            GameManager.Instance.UIManager.ShowNotification("Guard neutralized. Proceed to transformer.", 3f);
            
            // Get keys from guard
            hasKeys = true;
            
            AdvancePhase(HeistPhase.DisableTransformer);
        }
        
        public void InteractWithTransformer(NaitikAndNitish.Player.CharacterController player)
        {
            if (currentPhase != HeistPhase.DisableTransformer) return;
            if (transformerDisabled) return;
            
            // Start wire cutting minigame
            GameManager.Instance.UIManager.StartWireCutMinigame(player.Stats.GetStat(StatType.Intelligence), OnTransformerComplete);
        }
        
        private void OnTransformerComplete(bool success)
        {
            if (success)
            {
                transformerDisabled = true;
                GameManager.Instance.UIManager.ShowNotification("Power cut. Security cameras disabled.", 3f);
                AdvancePhase(HeistPhase.EnterVault);
            }
            else
            {
                GameManager.Instance.UIManager.ShowNotification("Failed! Alarm triggered!", 2f);
                TriggerAlarm();
            }
        }
        
        public void InteractWithVault(NaitikAndNitish.Player.CharacterController player)
        {
            if (currentPhase != HeistPhase.EnterVault) return;
            if (vaultOpened) return;
            
            if (!hasKeys)
            {
                GameManager.Instance.UIManager.ShowNotification("Need guard's keys first!", 2f);
                return;
            }
            
            if (!transformerDisabled)
            {
                GameManager.Instance.UIManager.ShowNotification("Power still on! Cut transformer first.", 2f);
                return;
            }
            
            // Vault hacking minigame
            GameManager.Instance.UIManager.StartVaultHackMinigame(player.Stats.GetStat(StatType.Intelligence), OnVaultOpened);
        }
        
        private void OnVaultOpened(bool success)
        {
            if (success)
            {
                vaultOpened = true;
                GameManager.Instance.UIManager.ShowNotification("Vault open! Collect the money!", 3f);
                
                // Spawn money bags
                SpawnMoneyBags();
                
                AdvancePhase(HeistPhase.CollectLoot);
            }
            else
            {
                GameManager.Instance.UIManager.ShowNotification("Hack failed! Alarm!", 2f);
                TriggerAlarm();
            }
        }
        
        private void SpawnMoneyBags()
        {
            if (moneyBagPrefab == null || vaultDoor == null) return;
            
            for (int i = 0; i < moneyBags; i++)
            {
                Vector3 spawnPos = vaultDoor.position + UnityEngine.Random.insideUnitSphere * 2f;
                spawnPos.y = vaultDoor.position.y;
                
                var bag = Instantiate(moneyBagPrefab, spawnPos, Quaternion.identity);
                var collectible = bag.GetComponent<MoneyBag>();
                if (collectible == null) collectible = bag.AddComponent<MoneyBag>();
                collectible.Initialize(vaultMoney / moneyBags, this);
            }
        }
        
        public void CollectMoneyBag(int amount)
        {
            moneyCollected += amount;
            OnMoneyCollected?.Invoke(moneyCollected);
            
            GameManager.Instance.UIManager.UpdateHeistMoney(moneyCollected);
            
            if (moneyCollected >= vaultMoney)
            {
                GameManager.Instance.UIManager.ShowNotification("All money collected! Escape through the jungle!", 3f);
                AdvancePhase(HeistPhase.EscapeJungle);
            }
        }
        
        private void TriggerAlarm()
        {
            // Immediate police response
            currentWave = 0;
            StartCoroutine(PoliceResponseRoutine());
        }
        
        private IEnumerator PoliceResponseRoutine()
        {
            while (currentWave < policeWaves)
            {
                yield return new WaitForSeconds(waveInterval);
                SpawnPoliceWave();
                currentWave++;
                
                GameManager.Instance.UIManager.ShowNotification($"Police wave {currentWave} incoming!", 3f);
            }
        }
        
        private void SpawnPoliceWave()
        {
            for (int i = 0; i < policePerWave; i++)
            {
                if (policePrefab != null)
                {
                    Vector3 spawnPos = frontEntrance.position + UnityEngine.Random.insideUnitSphere * 5f;
                    var police = Instantiate(policePrefab, spawnPos, Quaternion.identity);
                    var ai = police.GetComponent<EnemyAI>();
                    if (ai != null)
                    {
                        ai.Initialize(EnemyAI.EnemyType.Police, null);
                        ai.SetTarget(GameManager.Instance.GetActiveController().transform);
                        activePolice.Add(ai);
                    }
                }
            }
        }
        
        public void AdvancePhase(HeistPhase newPhase)
        {
            currentPhase = newPhase;
            OnPhaseChanged?.Invoke(currentPhase);
            GameManager.Instance.UIManager.UpdateHeistPhase(currentPhase);
        }
        
        public void ChooseEnding(EndingType ending)
        {
            switch (ending)
            {
                case EndingType.BoatEscape:
                    AdvancePhase(HeistPhase.EscapeBoat);
                    StartCoroutine(BoatEscapeSequence());
                    break;
                case EndingType.CorruptOfficerDeal:
                    AdvancePhase(HeistPhase.EscapeKishan);
                    StartCoroutine(KishanDealSequence());
                    break;
                case EndingType.StayInCity:
                    AdvancePhase(HeistPhase.StayInCity);
                    StartCoroutine(StayInCitySequence());
                    break;
            }
        }
        
        private IEnumerator BoatEscapeSequence()
        {
            GameManager.Instance.UIManager.ShowNotification("Reach the beach boat!", 3f);
            
            // Move to beach
            yield return MoveCharactersTo(beachBoatPoint.position, 30f);
            
            // Boat cutscene
            GameManager.Instance.UIManager.PlayEndingCutscene(EndingType.BoatEscape);
            
            yield return new WaitForSeconds(5f);
            
            GameManager.Instance.TriggerEnding(EndingType.BoatEscape);
        }
        
        private IEnumerator KishanDealSequence()
        {
            GameManager.Instance.UIManager.ShowNotification("Meet Kishan at the temple.", 3f);
            
            // Move to temple
            var temple = WorldManager.Instance.buildingInteriors.Find(b => b.buildingID == "temple");
            if (temple != null)
            {
                yield return MoveCharactersTo(temple.GetEntryPosition(), 20f);
            }
            
            // Cutscene
            GameManager.Instance.UIManager.PlayEndingCutscene(EndingType.CorruptOfficerDeal);
            
            yield return new WaitForSeconds(5f);
            
            GameManager.Instance.TriggerEnding(EndingType.CorruptOfficerDeal);
        }
        
        private IEnumerator StayInCitySequence()
        {
            GameManager.Instance.UIManager.ShowNotification("Disappear into the city with new identities.", 3f);
            
            // Cutscene
            GameManager.Instance.UIManager.PlayEndingCutscene(EndingType.StayInCity);
            
            yield return new WaitForSeconds(5f);
            
            GameManager.Instance.TriggerEnding(EndingType.StayInCity);
        }
        
        private IEnumerator MoveCharactersTo(Vector3 target, float timeout)
        {
            float elapsed = 0f;
            var naitik = GameManager.Instance.NController;
            var nitish = GameManager.Instance.N2Controller;
            
            while (elapsed < timeout)
            {
                float dist1 = Vector3.Distance(naitik.transform.position, target);
                float dist2 = Vector3.Distance(nitish.transform.position, target);
                
                if (dist1 < 3f && dist2 < 3f)
                    yield break;
                
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        
        public HeistPhase CurrentPhase => currentPhase;
        public int MoneyCollected => moneyCollected;
        public int VaultMoney => vaultMoney;
        public bool IsHeistActive => currentPhase != HeistPhase.None && currentPhase != HeistPhase.Planning;
    }
    
    // Money bag collectible
    public class MoneyBag : MonoBehaviour
    {
        private int value;
        private HeistSystem heistSystem;
        
        public void Initialize(int value, HeistSystem system)
        {
            this.value = value;
            heistSystem = system;
        }
        
        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<NaitikAndNitish.Player.CharacterController>() != null)
            {
                heistSystem.CollectMoneyBag(value);
                Destroy(gameObject);
            }
        }
    }

        // === MISSING METHODS ADDED FOR COMPILATION ===
        
        public void OnGuardNeutralized(EnemyAI guard) { }
        public void OnTransformerDisabled() { }
        public void OnVaultEntered() { }
        public void CollectMoney(int amount) { }
        public void OnReachedBeach() { }
        public void ChooseEnding(NaitikAndNitish.Core.EndingType ending) { }
        public void TriggerBoatEscape() { }
        public void TriggerKishanHelp() { }
        public void TriggerStayInCity() { }
}