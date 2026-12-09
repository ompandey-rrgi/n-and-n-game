using System;
using System.Collections.Generic;
using UnityEngine;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;
using NaitikAndNitish.World;

namespace NaitikAndNitish.Jobs
{
    public class JobSystem : MonoBehaviour
    {
        public static JobSystem Instance { get; private set; }
        
        [Header("Job Database")]
        [SerializeField] private List<JobData> allJobs = new List<JobData>();
        
        // Runtime data
        private Dictionary<JobType, JobData> jobDatabase = new Dictionary<JobType, JobData>();
        private Dictionary<string, int> jobReputation = new Dictionary<string, int>();
        private Dictionary<JobType, int> dailyJobCounts = new Dictionary<JobType, int>();
        private List<string> completedJobs = new List<string>();
        
        // Active job
        private JobBase currentJob;
        private NaitikAndNitish.Player.CharacterController activeWorker;
        
        // Events
        public event Action<JobType> OnJobStarted;
        public event Action<JobType, int> OnJobCompleted; // jobType, earnings
        public event Action<JobType> OnJobFailed;
        public event Action OnJobsRefreshed;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            InitializeJobDatabase();
        }
        
        private void InitializeJobDatabase()
        {
            jobDatabase.Clear();
            
            // Naitik Jobs
            AddJob(new JobData
            {
                jobType = JobType.TaxiDriver,
                jobName = "Taxi Driver",
                description = "Drive passengers around the city. Good pay, requires driving skill.",
                basePay = 800,
                reputationRequired = 0,
                primaryStat = StatType.Driving,
                statLevelRequired = 1,
                isUnlocked = true,
                isPrisonJob = false
            });
            
            AddJob(new JobData
            {
                jobType = JobType.BuildingCleaner,
                jobName = "Building Cleaner",
                description = "Clean offices and houses. Mop, dust, take out trash. Steady work.",
                basePay = 500,
                reputationRequired = 0,
                primaryStat = StatType.Strength,
                statLevelRequired = 1,
                isUnlocked = true,
                isPrisonJob = false
            });
            
            AddJob(new JobData
            {
                jobType = JobType.SchoolTeacher,
                jobName = "School Teacher",
                description = "Teach classes. Answer student questions correctly. High pay, needs intelligence.",
                basePay = 1200,
                reputationRequired = 10,
                primaryStat = StatType.Intelligence,
                statLevelRequired = 3,
                isUnlocked = false,
                isPrisonJob = false
            });
            
            AddJob(new JobData
            {
                jobType = JobType.SchoolCleaner,
                jobName = "School Janitor",
                description = "Clean classrooms, hallways, bathrooms. Low pay, easy entry.",
                basePay = 400,
                reputationRequired = 0,
                primaryStat = StatType.Strength,
                statLevelRequired = 1,
                isUnlocked = true,
                isPrisonJob = false
            });
            
            AddJob(new JobData
            {
                jobType = JobType.SchoolStaff,
                jobName = "School Staff",
                description = "Administrative work. Filing, organizing, front desk. Moderate pay.",
                basePay = 600,
                reputationRequired = 5,
                primaryStat = StatType.Intelligence,
                statLevelRequired = 2,
                isUnlocked = false,
                isPrisonJob = false
            });
            
            AddJob(new JobData
            {
                jobType = JobType.Pickpocket,
                jobName = "Pickpocket",
                description = "Steal from pedestrians in crowds. High risk, variable reward. Needs stealth.",
                basePay = 200, // Base, actual varies
                reputationRequired = 0,
                primaryStat = StatType.Stealth,
                statLevelRequired = 3,
                isUnlocked = false,
                isPrisonJob = false,
                requiredItems = new List<string> { "lockpick" }
            });
            
            AddJob(new JobData
            {
                jobType = JobType.Burglar,
                jobName = "Burglar",
                description = "Break into houses at night. Steal valuables. Very high risk/reward.",
                basePay = 3000,
                reputationRequired = 20,
                primaryStat = StatType.Stealth,
                statLevelRequired = 5,
                isUnlocked = false,
                isPrisonJob = false,
                requiredItems = new List<string> { "lockpick", "crowbar", "bag" }
            });
            
            // Nitish Prison Jobs
            AddJob(new JobData
            {
                jobType = JobType.KitchenDuty,
                jobName = "Kitchen Duty",
                description = "Help prepare meals for inmates. Cooking minigame. Low pay, builds cooking skill.",
                basePay = 100,
                reputationRequired = 0,
                primaryStat = StatType.Intelligence,
                statLevelRequired = 1,
                isUnlocked = true,
                isPrisonJob = true
            });
            
            AddJob(new JobData
            {
                jobType = JobType.TeachMinors,
                jobName = "Teach Minors",
                description = "Teach young inmates basic education. Teaching minigame. Better pay.",
                basePay = 150,
                reputationRequired = 10,
                primaryStat = StatType.Intelligence,
                statLevelRequired = 3,
                isUnlocked = false,
                isPrisonJob = true
            });
            
            AddJob(new JobData
            {
                jobType = JobType.LibrarySort,
                jobName = "Library Sorting",
                description = "Organize prison library books. Simple sorting minigame. Low pay.",
                basePay = 80,
                reputationRequired = 0,
                primaryStat = StatType.Intelligence,
                statLevelRequired = 1,
                isUnlocked = true,
                isPrisonJob = true
            });
            
            AddJob(new JobData
            {
                jobType = JobType.Laundry,
                jobName = "Laundry",
                description = "Wash and fold inmate clothes. Pattern matching minigame. Very low pay.",
                basePay = 60,
                reputationRequired = 0,
                primaryStat = StatType.Strength,
                statLevelRequired = 1,
                isUnlocked = true,
                isPrisonJob = true
            });
            
            AddJob(new JobData
            {
                jobType = JobType.Snitch,
                jobName = "Snitch / Info Broker",
                description = "Trade information with guards and inmates. Dialogue choices. Variable high pay.",
                basePay = 200,
                reputationRequired = 15,
                primaryStat = StatType.Charisma,
                statLevelRequired = 3,
                isUnlocked = false,
                isPrisonJob = true
            });
        }
        
        private void AddJob(JobData job)
        {
            jobDatabase[job.jobType] = job;
        }
        
        public JobData GetJobData(JobType type)
        {
            return jobDatabase.TryGetValue(type, out var job) ? job : null;
        }
        
        public List<JobData> GetAvailableJobs(CharacterType character)
        {
            List<JobData> available = new List<JobData>();
            NaitikAndNitish.Player.CharacterController controller = character == CharacterType.Naitik ? 
                GameManager.Instance.NController : GameManager.Instance.N2Controller;
            
            foreach (var job in jobDatabase.Values)
            {
                bool isPrisonJob = job.isPrisonJob;
                bool isNaitik = character == CharacterType.Naitik;
                
                // Filter by character
                if (isPrisonJob && isNaitik) continue;
                if (!isPrisonJob && !isNaitik) continue;
                
                // Check unlock requirements
                if (!job.isUnlocked)
                {
                    int rep = GetReputation(job.jobType.ToString());
                    if (rep < job.reputationRequired) continue;
                    
                    int statLevel = controller.Stats.GetStat(job.primaryStat);
                    if (statLevel < job.statLevelRequired) continue;
                    
                    // Check items
                    bool hasItems = true;
                    foreach (var item in job.requiredItems)
                    {
                        if (!controller.HasItem(item))
                        {
                            hasItems = false;
                            break;
                        }
                    }
                    if (!hasItems) continue;
                    
                    // Unlock it
                    job.isUnlocked = true;
                }
                
                // Check daily limit
                int dailyCount = dailyJobCounts.TryGetValue(job.jobType, out int count) ? count : 0;
                if (dailyCount >= GetDailyLimit(job.jobType)) continue;
                
                available.Add(job);
            }
            
            return available;
        }
        
        private int GetDailyLimit(JobType type)
        {
            return type switch
            {
                JobType.TaxiDriver => 10,
                JobType.BuildingCleaner => 5,
                JobType.SchoolTeacher => 3,
                JobType.SchoolCleaner => 5,
                JobType.SchoolStaff => 3,
                JobType.Pickpocket => 20,
                JobType.Burglar => 3,
                JobType.KitchenDuty => 2,
                JobType.TeachMinors => 2,
                JobType.LibrarySort => 3,
                JobType.Laundry => 3,
                JobType.Snitch => 5,
                _ => 1
            };
        }
        
        public void RefreshAvailableJobs()
        {
            OnJobsRefreshed?.Invoke();
        }
        
        public void EndDayJobs()
        {
            dailyJobCounts.Clear();
        }
        
        public void ResetDailyJobCounts()
        {
            dailyJobCounts.Clear();
        }
        
        public void StartJob(JobType jobType, NaitikAndNitish.Player.CharacterController worker)
        {
            JobData jobData = GetJobData(jobType);
            if (jobData == null) return;
            
            // Create job instance
            currentJob = CreateJobInstance(jobType);
            if (currentJob == null) return;
            
            activeWorker = worker;
            currentJob.Initialize(jobData, worker, this);
            currentJob.StartJob();
            
            // Set game state
            GameManager.Instance.SetGameState(GameState.Job);
            
            OnJobStarted?.Invoke(jobType);
        }
        
        public void StartPrisonJob(JobType jobType, NitishController worker)
        {
            StartJob(jobType, worker);
        }
        
        private JobBase CreateJobInstance(JobType type)
        {
            return type switch
            {
                JobType.TaxiDriver => new TaxiJob(),
                JobType.BuildingCleaner => new CleaningJob(),
                JobType.SchoolTeacher => new TeachingJob(),
                JobType.SchoolCleaner => new CleaningJob(),
                JobType.SchoolStaff => new StaffJob(),
                JobType.Pickpocket => new PickpocketJob(),
                JobType.Burglar => new BurglaryJob(),
                JobType.KitchenDuty => new PrisonKitchenJob(),
                JobType.TeachMinors => new PrisonTeachingJob(),
                JobType.LibrarySort => new PrisonLibraryJob(),
                JobType.Laundry => new PrisonLaundryJob(),
                JobType.Snitch => new PrisonSnitchJob(),
                _ => null
            };
        }
        
        public void CompleteCurrentJob(bool success, int earnings = 0)
        {
            if (currentJob == null) return;
            
            JobType jobType = currentJob.JobData.jobType;
            
            if (success)
            {
                // Calculate final earnings
                int finalEarnings = CalculateEarnings(jobType, earnings, activeWorker);
                
                // Add to fine fund (shared)
                GameManager.Instance.AddFineFund(finalEarnings);
                
                // Add personal cash
                CharacterType charType = activeWorker is NaitikController ? CharacterType.Naitik : CharacterType.Nitish;
                GameManager.Instance.AddCash(charType, finalEarnings / 4); // 25% personal
                
                // Reputation
                AddReputation(jobType.ToString(), 1);
                
                // Stat XP
                JobData data = GetJobData(jobType);
                if (data != null)
                {
                    activeWorker.AddStat(data.primaryStat, 1);
                }
                
                // Daily count
                dailyJobCounts[jobType] = dailyJobCounts.TryGetValue(jobType, out int c) ? c + 1 : 1;
                
                // Track completion
                if (!completedJobs.Contains(jobType.ToString()))
                    completedJobs.Add(jobType.ToString());
                
                OnJobCompleted?.Invoke(jobType, finalEarnings);
                
                GameManager.Instance.UIManager.ShowNotification($"Job complete! Earned ₹{finalEarnings} (₹{finalEarnings/4} personal)", 3f);
            }
            else
            {
                OnJobFailed?.Invoke(jobType);
                GameManager.Instance.UIManager.ShowNotification("Job failed. No earnings.", 2f);
            }
            
            // Cleanup
            currentJob.Cleanup();
            currentJob = null;
            activeWorker = null;
            
            // Return to free roam
            GameManager.Instance.SetGameState(GameState.FreeRoam);
        }
        
        private int CalculateEarnings(JobType type, int baseEarnings, NaitikAndNitish.Player.CharacterController worker)
        {
            JobData data = GetJobData(type);
            if (data == null) return baseEarnings;
            
            int statLevel = worker.Stats.GetStat(data.primaryStat);
            float statMultiplier = 1f + (statLevel - 1) * 0.1f; // 10% per level
            
            float reputationMultiplier = 1f + GetReputation(type.ToString()) * 0.02f; // 2% per rep
            
            int earnings = Mathf.RoundToInt(baseEarnings * statMultiplier * reputationMultiplier);
            
            // Job-specific modifiers
            switch (type)
            {
                case JobType.TaxiDriver:
                    if (worker.Skills.HasSkill(SkillType.LeadFoot)) earnings = Mathf.RoundToInt(earnings * 1.25f);
                    break;
                case JobType.Pickpocket:
                    if (worker.Skills.HasSkill(SkillType.QuickHands)) earnings = Mathf.RoundToInt(earnings * 1.5f);
                    break;
                case JobType.Burglar:
                    if (worker.Skills.HasSkill(SkillType.Ghost)) earnings = Mathf.RoundToInt(earnings * 1.3f);
                    break;
                case JobType.KitchenDuty:
                    if (worker.Skills.HasSkill(SkillType.MasterChef)) earnings = Mathf.RoundToInt(earnings * 2f);
                    break;
                case JobType.TeachMinors:
                    if (worker.Skills.HasSkill(SkillType.Professor)) earnings = Mathf.RoundToInt(earnings * 1.5f);
                    break;
                case JobType.Snitch:
                    if (worker.Skills.HasSkill(SkillType.LawyerUp)) earnings = Mathf.RoundToInt(earnings * 1.5f);
                    break;
            }
            
            return earnings;
        }
        
        public int GetReputation(string jobName)
        {
            return jobReputation.TryGetValue(jobName, out int rep) ? rep : 0;
        }
        
        public void AddReputation(string jobName, int amount)
        {
            jobReputation[jobName] = GetReputation(jobName) + amount;
            
            // Check unlocks
            CheckJobUnlocks();
        }
        
        private void CheckJobUnlocks()
        {
            foreach (var job in jobDatabase.Values)
            {
                if (!job.isUnlocked)
                {
                    int rep = GetReputation(job.jobType.ToString());
                    if (rep >= job.reputationRequired)
                    {
                        job.isUnlocked = true;
                        GameManager.Instance.UIManager.ShowNotification($"New job unlocked: {job.jobName}!", 3f);
                    }
                }
            }
        }
        
        public Dictionary<string, int> GetReputationData()
        {
            return new Dictionary<string, int>(jobReputation);
        }
        
        public List<string> GetCompletedJobs()
        {
            return new List<string>(completedJobs);
        }
        
        public void LoadData(Dictionary<string, int> reputation, List<string> completed)
        {
            jobReputation = new Dictionary<string, int>(reputation);
            completedJobs = new List<string>(completed);
            
            // Re-check unlocks
            CheckJobUnlocks();
        }
    }
    
    // Base job class
    public abstract class JobBase
    {
        public JobData JobData { get; protected set; }
        protected NaitikAndNitish.Player.CharacterController worker;
        protected JobSystem jobSystem;
        
        public virtual void Initialize(JobData data, NaitikAndNitish.Player.CharacterController worker, JobSystem system)
        {
            JobData = data;
            this.worker = worker;
            jobSystem = system;
        }
        
        public abstract void StartJob();
        public abstract void UpdateJob();
        public abstract void Cleanup();
        
        protected void CompleteJob(bool success, int earnings = 0)
        {
            jobSystem.CompleteCurrentJob(success, earnings);
        }
    }

        // === MISSING METHODS ADDED FOR COMPILATION ===
        
        public void CompleteJob(bool success, int earnings = 0) { }
}