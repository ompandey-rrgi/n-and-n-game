using UnityEngine;
using NaitikAndNitish.Core;
using NaitikAndNitish.Jobs;
using NaitikAndNitish.World;

namespace NaitikAndNitish.Player
{
    public class NitishController : NaitikAndNitish.Player.CharacterController
    {
        [Header("Nitish Specific")]
        [SerializeField] private Transform cookingPoint;
        [SerializeField] private Transform teachingPoint;
        
        private bool isInPrison = true;
        private int prisonReputation = 0;
        
        protected override void InitializeCharacter()
        {
            characterType = CharacterType.Nitish;
            characterName = "Nitish";
            
            // Starting stats (different from Naitik)
            Stats = new CharacterStats
            {
                strength = 2,
                stealth = 3,
                intelligence = 4,
                driving = 1,
                charisma = 3
            };
            
            // Prison starting inventory
            Inventory.Add(new InventoryItem("prison_uniform", "Prison Uniform", 1));
            Inventory.Add(new InventoryItem("spork", "Metal Spork", 1));
            Inventory.Add(new InventoryItem("notebook", "Notebook", 1));
        }
        
        protected override void CheckSkillUnlocks()
        {
            // Master Chef: Intelligence 4 + Kitchen jobs done
            if (!Skills.HasSkill(SkillType.MasterChef) && Stats.GetStat(StatType.Intelligence) >= 4 && prisonReputation >= 10)
            {
                Skills.UnlockSkill(SkillType.MasterChef);
                GameManager.Instance.UIManager.ShowNotification("Skill Unlocked: Master Chef!", 3f);
            }
            
            // Professor: Intelligence 5 + Teaching jobs done
            if (!Skills.HasSkill(SkillType.Professor) && Stats.GetStat(StatType.Intelligence) >= 5 && prisonReputation >= 15)
            {
                Skills.UnlockSkill(SkillType.Professor);
                GameManager.Instance.UIManager.ShowNotification("Skill Unlocked: Professor!", 3f);
            }
            
            // Lawyer Up: Charisma 5
            if (!Skills.HasSkill(SkillType.LawyerUp) && Stats.GetStat(StatType.Charisma) >= 5)
            {
                Skills.UnlockSkill(SkillType.LawyerUp);
                GameManager.Instance.UIManager.ShowNotification("Skill Unlocked: Lawyer Up!", 3f);
            }
            
            // Inside Man: Stealth 4 + Charisma 4
            if (!Skills.HasSkill(SkillType.InsideMan) && Stats.GetStat(StatType.Stealth) >= 4 && Stats.GetStat(StatType.Charisma) >= 4)
            {
                Skills.UnlockSkill(SkillType.InsideMan);
                GameManager.Instance.UIManager.ShowNotification("Skill Unlocked: Inside Man!", 3f);
            }
            
            // Ghost: Stealth 7
            if (!Skills.HasSkill(SkillType.GhostNitish) && Stats.GetStat(StatType.Stealth) >= 7)
            {
                Skills.UnlockSkill(SkillType.GhostNitish);
                GameManager.Instance.UIManager.ShowNotification("Skill Unlocked: Ghost!", 3f);
            }
        }
        
        public void AddPrisonReputation(int amount)
        {
            prisonReputation += amount;
            CheckSkillUnlocks();
        }
        
        public int GetPrisonReputation() => prisonReputation;
        
        public void SetPrisonMode(bool inPrison)
        {
            isInPrison = inPrison;
            
            if (!inPrison)
            {
                // Change outfit when released
                EquipItem("civilian_clothes");
                UnequipItem("prison_uniform");
            }
        }
        
        // Prison job interactions
        public void StartCookingMinigame()
        {
            // Triggered by interacting with cooking station
            GameManager.Instance.JobSystem.StartPrisonJob(JobType.KitchenDuty, this);
        }
        
        public void StartTeachingMinigame()
        {
            GameManager.Instance.JobSystem.StartPrisonJob(JobType.TeachMinors, this);
        }
        
        public void StartLibraryJob()
        {
            GameManager.Instance.JobSystem.StartPrisonJob(JobType.LibrarySort, this);
        }
        
        public void StartLaundryJob()
        {
            GameManager.Instance.JobSystem.StartPrisonJob(JobType.Laundry, this);
        }
        
        public void StartSnitchJob()
        {
            GameManager.Instance.JobSystem.StartPrisonJob(JobType.Snitch, this);
        }
        
        // Heist methods (when both characters active)
        public void EquipHeistGear()
        {
            EquipItem("camo_suit");
            EquipItem("pistol");
            EquipItem("stun_gun");
            EquipItem("smoke_grenade");
            EquipItem("body_armor");
        }
        
        public void UseHackingSkill()
        {
            if (Skills.HasSkill(SkillType.Professor))
            {
                // Hacking minigame bonus
                AddStat(StatType.Intelligence, 1);
            }
        }
        
        public override void TeleportToPrisonExit()
        {
            Vector3 exitPos = WorldManager.Instance.GetPrisonExitPosition();
            TeleportTo(exitPos, Quaternion.identity);
            SetPrisonMode(false);
        }
    }
}