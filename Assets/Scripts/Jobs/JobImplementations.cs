using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;
using NaitikAndNitish.World;
using NaitikAndNitish.UI;

namespace NaitikAndNitish.Jobs
{
    // ============ TAXI DRIVER JOB ============
    public class TaxiJob : JobBase
    {
        private VehicleController taxiVehicle;
        private Transform currentDestination;
        private int passengersDelivered = 0;
        private int targetPassengers = 5;
        private List<Transform> pickupPoints = new List<Transform>();
        private List<Transform> dropoffPoints = new List<Transform>();
        private NavMeshAgent vehicleAgent;
        private bool isDriving = false;
        
        public override void StartJob()
        {
            // Spawn or get taxi vehicle
            taxiVehicle = VehicleController.SpawnTaxi(worker.transform.position);
            if (taxiVehicle == null) { CompleteJob(false); return; }
            
            // Enter vehicle
            taxiVehicle.EnterVehicle(worker);
            GameManager.Instance.CameraController.SetVehicleMode(true);
            
            // Setup waypoints
            SetupWaypoints();
            
            // Start first fare
            StartNextFare();
            
            GameManager.Instance.UIManager.ShowTaxiHUD(targetPassengers);
        }
        
        private void SetupWaypoints()
        {
            // Find all taxi points in scene
            var pickups = GameObject.FindGameObjectsWithTag("TaxiPickup");
            var dropoffs = GameObject.FindGameObjectsWithTag("TaxiDropoff");
            
            foreach (var p in pickups) pickupPoints.Add(p.transform);
            foreach (var d in dropoffs) dropoffPoints.Add(d.transform);
        }
        
        private void StartNextFare()
        {
            if (pickupPoints.Count == 0 || dropoffPoints.Count == 0) { CompleteJob(false); return; }
            
            // Pick random pickup
            currentDestination = pickupPoints[UnityEngine.Random.Range(0, pickupPoints.Count)];
            isDriving = true;
            
            // Set navigation
            if (taxiVehicle.TryGetComponent(out vehicleAgent))
            {
                vehicleAgent.SetDestination(currentDestination.position);
            }
            
            GameManager.Instance.UIManager.UpdateTaxiHUD("Pickup passenger", passengersDelivered, targetPassengers);
        }
        
        public override void UpdateJob()
        {
            if (!isDriving || taxiVehicle == null) return;
            
            float dist = Vector3.Distance(taxiVehicle.transform.position, currentDestination.position);
            
            if (dist < 5f)
            {
                // Reached destination
                if (currentDestination.CompareTag("TaxiPickup"))
                {
                    // Pick up passenger
                    currentDestination = dropoffPoints[UnityEngine.Random.Range(0, dropoffPoints.Count)];
                    if (vehicleAgent != null) vehicleAgent.SetDestination(currentDestination.position);
                    GameManager.Instance.UIManager.UpdateTaxiHUD("Drop off passenger", passengersDelivered, targetPassengers);
                }
                else
                {
                    // Dropped off
                    passengersDelivered++;
                    GameManager.Instance.UIManager.UpdateTaxiHUD("Passenger delivered!", passengersDelivered, targetPassengers);
                    
                    if (passengersDelivered >= targetPassengers)
                    {
                        CompleteJob(true, JobData.basePay * passengersDelivered);
                    }
                    else
                    {
                        StartCoroutine(Delayed(StartNextFare), 2f);
                    }
                }
            }
        }
        
        public override void Cleanup()
        {
            if (taxiVehicle != null)
            {
                taxiVehicle.ExitVehicle(worker);
                GameManager.Instance.CameraController.SetVehicleMode(false);
                Object.Destroy(taxiVehicle.gameObject);
            }
            GameManager.Instance.UIManager.HideTaxiHUD();
        }
    }
    
    // ============ CLEANING JOB ============
    public class CleaningJob : JobBase
    {
        private List<CleaningTask> tasks = new List<CleaningTask>();
        private int currentTaskIndex = 0;
        private int tasksCompleted = 0;
        private int targetTasks = 10;
        private Coroutine taskRoutine;
        
        public override void StartJob()
        {
            // Find cleaning tasks in current building
            var taskObjects = GameObject.FindGameObjectsWithTag("CleaningTask");
            foreach (var obj in taskObjects)
            {
                if (obj.TryGetComponent(out CleaningTask task))
                    tasks.Add(task);
            }
            
            if (tasks.Count == 0) { CompleteJob(false); return; }
            
            // Shuffle and limit
            for (int i = 0; i < tasks.Count; i++)
            {
                int r = UnityEngine.Random.Range(i, tasks.Count);
                (tasks[i], tasks[r]) = (tasks[r], tasks[i]);
            }
            
            tasksCompleted = 0;
            currentTaskIndex = 0;
            targetTasks = Mathf.Min(targetTasks, tasks.Count);
            
            StartNextTask();
            GameManager.Instance.UIManager.ShowCleaningHUD(targetTasks);
        }
        
        private void StartNextTask()
        {
            if (currentTaskIndex >= tasks.Count || tasksCompleted >= targetTasks)
            {
                CompleteJob(true, JobData.basePay * tasksCompleted);
                return;
            }
            
            var task = tasks[currentTaskIndex];
            task.StartTask(worker, OnTaskComplete);
            
            GameManager.Instance.UIManager.UpdateCleaningHUD(task.taskName, tasksCompleted, targetTasks);
        }
        
        private void OnTaskComplete(bool success)
        {
            if (success)
            {
                tasksCompleted++;
                worker.AddStat(StatType.Strength, 1);
            }
            
            currentTaskIndex++;
            StartNextTask();
        }
        
        public override void UpdateJob() { }
        
        public override void Cleanup()
        {
            GameManager.Instance.UIManager.HideCleaningHUD();
        }
    }
    
    [System.Serializable]
    public class CleaningTask : MonoBehaviour
    {
        public string taskName = "Clean Area";
        public CleaningType type;
        public float duration = 5f;
        public int requiredRepeats = 3;
        
        private NaitikAndNitish.Player.CharacterController assignedWorker;
        private System.Action<bool> onComplete;
        private int currentRepeats = 0;
        
        public void StartTask(NaitikAndNitish.Player.CharacterController worker, System.Action<bool> callback)
        {
            assignedWorker = worker;
            onComplete = callback;
            currentRepeats = 0;
            
            // Move to task location
            worker.TeleportTo(transform.position, transform.rotation);
            
            // Start minigame based on type
            switch (type)
            {
                case CleaningType.Mop:
                    GameManager.Instance.UIManager.StartMopMinigame(requiredRepeats, OnMinigameStep);
                    break;
                case CleaningType.Dust:
                    GameManager.Instance.UIManager.StartDustMinigame(requiredRepeats, OnMinigameStep);
                    break;
                case CleaningType.Trash:
                    GameManager.Instance.UIManager.StartTrashMinigame(requiredRepeats, OnMinigameStep);
                    break;
                case CleaningType.Organize:
                    GameManager.Instance.UIManager.StartOrganizeMinigame(requiredRepeats, OnMinigameStep);
                    break;
            }
        }
        
        private void OnMinigameStep(bool success)
        {
            if (success)
            {
                currentRepeats++;
                if (currentRepeats >= requiredRepeats)
                {
                    onComplete?.Invoke(true);
                }
            }
            else
            {
                onComplete?.Invoke(false);
            }
        }
    }
    
    public enum CleaningType { Mop, Dust, Trash, Organize }
    
    // ============ TEACHING JOB ============
    public class TeachingJob : JobBase
    {
        private List<Question> questions = new List<Question>();
        private int currentQuestion = 0;
        private int correctAnswers = 0;
        private int targetQuestions = 10;
        
        public override void StartJob()
        {
            // Load questions for subject
            LoadQuestions();
            
            if (questions.Count == 0) { CompleteJob(false); return; }
            
            correctAnswers = 0;
            currentQuestion = 0;
            targetQuestions = Mathf.Min(targetQuestions, questions.Count);
            
            AskNextQuestion();
            GameManager.Instance.UIManager.ShowTeachingHUD(targetQuestions);
        }
        
        private void LoadQuestions()
        {
            // In reality, load from JSON/ScriptableObject
            questions.Add(new Question("What is 2+2?", new[]{"3","4","5","6"}, 1));
            questions.Add(new Question("Capital of India?", new[]{"Mumbai","Delhi","Bangalore","Chennai"}, 1));
            questions.Add(new Question("H2O is?", new[]{"Salt","Water","Oxygen","Hydrogen"}, 1));
            questions.Add(new Question("Planets in solar system?", new[]{"7","8","9","10"}, 1));
            questions.Add(new Question("Author of Ramayana?", new[]{"Valmiki","Vyasa","Tulsidas","Kalidas"}, 0));
            // ... more questions
        }
        
        private void AskNextQuestion()
        {
            if (currentQuestion >= targetQuestions)
            {
                CompleteJob(true, JobData.basePay + correctAnswers * 100);
                return;
            }
            
            var q = questions[currentQuestion];
            GameManager.Instance.UIManager.ShowQuestion(q, (answerIndex) => OnAnswer(answerIndex));
        }
        
        private void OnAnswer(int answerIndex)
        {
            var q = questions[currentQuestion];
            bool correct = answerIndex == q.correctIndex;
            
            if (correct)
            {
                correctAnswers++;
                worker.AddStat(StatType.Intelligence, 1);
                GameManager.Instance.UIManager.ShowNotification("Correct!", 1f);
            }
            else
            {
                GameManager.Instance.UIManager.ShowNotification($"Wrong! Answer: {q.options[q.correctIndex]}", 2f);
            }
            
            currentQuestion++;
            StartCoroutine(Delayed(AskNextQuestion), 1f);
        }
        
        public override void UpdateJob() { }
        
        public override void Cleanup()
        {
            GameManager.Instance.UIManager.HideTeachingHUD();
        }
    }
    
    [System.Serializable]
    public class Question
    {
        public string text;
        public string[] options;
        public int correctIndex;
        
        public Question(string t, string[] o, int c) { text = t; options = o; correctIndex = c; }
    }
    
    // ============ STAFF JOB ============
    public class StaffJob : JobBase
    {
        private List<FilingTask> tasks = new List<FilingTask>();
        private int completed = 0;
        private int target = 20;
        
        public override void StartJob()
        {
            // Create filing tasks
            for (int i = 0; i < target; i++)
            {
                tasks.Add(new FilingTask { 
                    category = (FilingCategory)UnityEngine.Random.Range(0, 4),
                    fileName = $"Document_{i+1}"
                });
            }
            
            completed = 0;
            GameManager.Instance.UIManager.ShowStaffHUD(target);
            ShowNextFile();
        }
        
        private void ShowNextFile()
        {
            if (completed >= target)
            {
                CompleteJob(true, JobData.basePay);
                return;
            }
            
            var task = tasks[completed];
            GameManager.Instance.UIManager.ShowFilingTask(task, OnFileSorted);
        }
        
        private void OnFileSorted(bool correct)
        {
            if (correct)
            {
                completed++;
                worker.AddStat(StatType.Intelligence, 1);
            }
            
            GameManager.Instance.UIManager.UpdateStaffHUD(completed, target);
            ShowNextFile();
        }
        
        public override void UpdateJob() { }
        
        public override void Cleanup()
        {
            GameManager.Instance.UIManager.HideStaffHUD();
        }
    }
    
    [System.Serializable]
    public class FilingTask
    {
        public string fileName;
        public FilingCategory category;
    }
    
    public enum FilingCategory { StudentRecords, Finance, Administration, Correspondence }
    
    // ============ PICKPOCKET JOB ============
    public class PickpocketJob : JobBase
    {
        private int attempts = 0;
        private int successful = 0;
        private int targetAttempts = 10;
        private float cooldown = 0f;
        
        public override void StartJob()
        {
            attempts = 0;
            successful = 0;
            GameManager.Instance.UIManager.ShowPickpocketHUD(targetAttempts);
            
            // Find NPCs to pickpocket
            StartCoroutine(PickpocketRoutine());
        }
        
        private IEnumerator PickpocketRoutine()
        {
            while (attempts < targetAttempts)
            {
                // Find nearby NPC
                var npcs = Physics.OverlapSphere(worker.transform.position, 10f, LayerMask.GetMask("NPC"));
                if (npcs.Length > 0)
                {
                    var target = npcs[UnityEngine.Random.Range(0, npcs.Length)];
                    float dist = Vector3.Distance(worker.transform.position, target.transform.position);
                    
                    if (dist < 3f)
                    {
                        // Start pickpocket minigame
                        GameManager.Instance.UIManager.StartPickpocketMinigame(worker.Stats.GetStat(StatType.Stealth), OnPickpocketResult);
                        attempts++;
                        yield return new WaitUntil(() => cooldown <= 0);
                    }
                }
                
                yield return new WaitForSeconds(1f);
            }
            
            CompleteJob(true, successful * UnityEngine.Random.Range(200, 2000));
        }
        
        private void OnPickpocketResult(bool success, int stolen)
        {
            if (success)
            {
                successful++;
                worker.AddStat(StatType.Stealth, 2);
                GameManager.Instance.AddCash(CharacterType.Naitik, stolen);
                GameManager.Instance.UIManager.ShowNotification($"Stolen ₹{stolen}!", 2f);
            }
            else
            {
                // Chance to get caught
                if (UnityEngine.Random.value < 0.3f)
                {
                    GameManager.Instance.UIManager.ShowNotification("Caught! Running away...", 2f);
                    // Increase wanted level
                }
            }
            
            cooldown = 3f;
            GameManager.Instance.UIManager.UpdatePickpocketHUD(attempts, targetAttempts);
        }
        
        public override void UpdateJob()
        {
            if (cooldown > 0) cooldown -= Time.deltaTime;
        }
        
        public override void Cleanup()
        {
            GameManager.Instance.UIManager.HidePickpocketHUD();
        }
    }
    
    // ============ BURGLARY JOB ============
    public class BurglaryJob : JobBase
    {
        private BuildingInterior targetHouse;
        private bool inside = false;
        private int itemsStolen = 0;
        private int targetItems = 5;
        private float alarmTimer = 0f;
        private bool alarmTriggered = false;
        
        public override void StartJob()
        {
            // Select random house at night
            var houses = WorldManager.Instance.buildingInteriors;
            if (houses.Count == 0) { CompleteJob(false); return; }
            
            targetHouse = houses[UnityEngine.Random.Range(0, houses.Count)];
            
            // Teleport to house exterior
            worker.TeleportTo(targetHouse.GetEntryPosition(), Quaternion.identity);
            
            // Lockpick minigame
            GameManager.Instance.UIManager.StartLockpickMinigame(worker.Stats.GetStat(StatType.Stealth), OnLockpickResult);
            
            GameManager.Instance.UIManager.ShowBurglaryHUD(targetItems);
        }
        
        private void OnLockpickResult(bool success)
        {
            if (!success)
            {
                GameManager.Instance.UIManager.ShowNotification("Lockpick failed! Alarm triggered!", 2f);
                alarmTriggered = true;
                alarmTimer = 60f; // 1 minute to escape
            }
            
            inside = true;
            EnterHouse();
        }
        
        private void EnterHouse()
        {
            WorldManager.Instance.EnableHouseInterior(targetHouse.buildingID);
            
            // Spawn loot items
            SpawnLoot();
            
            GameManager.Instance.UIManager.ShowNotification("Inside. Find valuables quickly!", 3f);
        }
        
        private void SpawnLoot()
        {
            // Spawn loot objects in rooms
            foreach (var room in targetHouse.rooms)
            {
                int lootCount = UnityEngine.Random.Range(1, 3);
                for (int i = 0; i < lootCount; i++)
                {
                    // Instantiate loot prefab
                }
            }
        }
        
        public override void UpdateJob()
        {
            if (!inside) return;
            
            if (alarmTriggered)
            {
                alarmTimer -= Time.deltaTime;
                if (alarmTimer <= 0)
                {
                    CompleteJob(false); // Caught
                }
            }
        }
        
        public void OnLootCollected(int value)
        {
            itemsStolen++;
            GameManager.Instance.AddCash(CharacterType.Naitik, value);
            
            if (itemsStolen >= targetItems)
            {
                ExitHouse();
            }
        }
        
        private void ExitHouse()
        {
            inside = false;
            WorldManager.Instance.ReturnToOpenWorld(targetHouse.GetExitPosition());
            CompleteJob(true, itemsStolen * 1000);
        }
        
        public override void Cleanup()
        {
            GameManager.Instance.UIManager.HideBurglaryHUD();
        }
    }
    
    // ============ PRISON JOBS ============
    public class PrisonKitchenJob : JobBase
    {
        private int mealsCooked = 0;
        private int targetMeals = 20;
        
        public override void StartJob()
        {
            mealsCooked = 0;
            GameManager.Instance.UIManager.ShowPrisonKitchenHUD(targetMeals);
            
            // Start cooking rhythm game
            StartNextMeal();
        }
        
        private void StartNextMeal()
        {
            if (mealsCooked >= targetMeals)
            {
                CompleteJob(true, JobData.basePay);
                return;
            }
            
            GameManager.Instance.UIManager.StartCookingRhythmGame(worker.Stats.GetStat(StatType.Intelligence), OnMealComplete);
        }
        
        private void OnMealComplete(bool success, int quality)
        {
            if (success)
            {
                mealsCooked++;
                int bonus = quality * 10;
                worker.AddStat(StatType.Intelligence, 1);
                
                // Prison reputation
                if (worker is NitishController nitish)
                    nitish.AddPrisonReputation(1 + quality);
            }
            
            GameManager.Instance.UIManager.UpdatePrisonKitchenHUD(mealsCooked, targetMeals);
            StartNextMeal();
        }
        
        public override void UpdateJob() { }
        public override void Cleanup() { GameManager.Instance.UIManager.HidePrisonKitchenHUD(); }
    }
    
    public class PrisonTeachingJob : JobBase
    {
        private int studentsTaught = 0;
        private int targetStudents = 10;
        
        public override void StartJob()
        {
            studentsTaught = 0;
            GameManager.Instance.UIManager.ShowPrisonTeachingHUD(targetStudents);
            TeachNextStudent();
        }
        
        private void TeachNextStudent()
        {
            if (studentsTaught >= targetStudents)
            {
                CompleteJob(true, JobData.basePay);
                return;
            }
            
            GameManager.Instance.UIManager.StartTeachingMinigame(OnStudentTaught);
        }
        
        private void OnStudentTaught(bool success)
        {
            if (success)
            {
                studentsTaught++;
                worker.AddStat(StatType.Intelligence, 2);
                if (worker is NitishController nitish)
                    nitish.AddPrisonReputation(2);
            }
            
            GameManager.Instance.UIManager.UpdatePrisonTeachingHUD(studentsTaught, targetStudents);
            TeachNextStudent();
        }
        
        public override void UpdateJob() { }
        public override void Cleanup() { GameManager.Instance.UIManager.HidePrisonTeachingHUD(); }
    }
    
    public class PrisonLibraryJob : JobBase
    {
        private int booksSorted = 0;
        private int targetBooks = 30;
        
        public override void StartJob()
        {
            booksSorted = 0;
            GameManager.Instance.UIManager.ShowPrisonLibraryHUD(targetBooks);
            SortNextBook();
        }
        
        private void SortNextBook()
        {
            if (booksSorted >= targetBooks)
            {
                CompleteJob(true, JobData.basePay);
                return;
            }
            
            GameManager.Instance.UIManager.StartSortingMinigame(OnBookSorted);
        }
        
        private void OnBookSorted(bool success)
        {
            if (success)
            {
                booksSorted++;
                worker.AddStat(StatType.Intelligence, 1);
            }
            
            GameManager.Instance.UIManager.UpdatePrisonLibraryHUD(booksSorted, targetBooks);
            SortNextBook();
        }
        
        public override void UpdateJob() { }
        public override void Cleanup() { GameManager.Instance.UIManager.HidePrisonLibraryHUD(); }
    }
    
    public class PrisonLaundryJob : JobBase
    {
        private int loadsDone = 0;
        private int targetLoads = 15;
        
        public override void StartJob()
        {
            loadsDone = 0;
            GameManager.Instance.UIManager.ShowPrisonLaundryHUD(targetLoads);
            DoNextLoad();
        }
        
        private void DoNextLoad()
        {
            if (loadsDone >= targetLoads)
            {
                CompleteJob(true, JobData.basePay);
                return;
            }
            
            GameManager.Instance.UIManager.StartLaundryMinigame(OnLoadDone);
        }
        
        private void OnLoadDone(bool success)
        {
            if (success)
            {
                loadsDone++;
                worker.AddStat(StatType.Strength, 1);
            }
            
            GameManager.Instance.UIManager.UpdatePrisonLaundryHUD(loadsDone, targetLoads);
            DoNextLoad();
        }
        
        public override void UpdateJob() { }
        public override void Cleanup() { GameManager.Instance.UIManager.HidePrisonLaundryHUD(); }
    }
    
    public class PrisonSnitchJob : JobBase
    {
        private int infoTrades = 0;
        private int targetTrades = 5;
        
        public override void StartJob()
        {
            infoTrades = 0;
            GameManager.Instance.UIManager.ShowPrisonSnitchHUD(targetTrades);
            StartNextTrade();
        }
        
        private void StartNextTrade()
        {
            if (infoTrades >= targetTrades)
            {
                CompleteJob(true, JobData.basePay * infoTrades);
                return;
            }
            
            GameManager.Instance.UIManager.StartDialogueMinigame(OnTradeComplete);
        }
        
        private void OnTradeComplete(bool success, int reward)
        {
            if (success)
            {
                infoTrades++;
                worker.AddStat(StatType.Charisma, 2);
                if (worker is NitishController nitish)
                    nitish.AddPrisonReputation(3);
                GameManager.Instance.AddCash(CharacterType.Nitish, reward);
            }
            
            GameManager.Instance.UIManager.UpdatePrisonSnitchHUD(infoTrades, targetTrades);
            StartNextTrade();
        }
        
        public override void UpdateJob() { }
        public override void Cleanup() { GameManager.Instance.UIManager.HidePrisonSnitchHUD(); }
    }

        // === HELPER METHODS ===
        System.Collections.IEnumerator Delayed(System.Action action, float delay)
        {
            yield return new UnityEngine.WaitForSeconds(delay);
            action();
        }
        System.Collections.IEnumerator DelayedAction(System.Action action)
        {
            yield return new UnityEngine.WaitForSeconds(1f);
            action();
        }
}