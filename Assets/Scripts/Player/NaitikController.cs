using UnityEngine;
using NaitikAndNitish.Core;
using NaitikAndNitish.Jobs;
using NaitikAndNitish.World;
using NaitikAndNitish.Heist;

namespace NaitikAndNitish.Player
{
    public class NaitikController : NaitikAndNitish.Player.CharacterController
    {
        [Header("Naitik Specific")]
        [SerializeField] private Transform meleeAttackPoint;
        [SerializeField] private float meleeRange = 1.5f;
        [SerializeField] private LayerMask enemyLayer;
        [SerializeField] private int meleeDamage = 25;
        
        [Header("Stealth")]
        [SerializeField] private float stealthSpeedMultiplier = 0.7f;
        [SerializeField] private float detectionRadius = 5f;
        
        private bool isInStealth = false;
        private bool canSilentTakedown = false;
        
        protected override void InitializeCharacter()
        {
            characterType = CharacterType.Naitik;
            characterName = "Naitik";
            
            // Starting stats
            Stats = new CharacterStats
            {
                strength = 3,
                stealth = 2,
                intelligence = 2,
                driving = 3,
                charisma = 2
            };
            
            // Starting inventory
            Inventory.Add(new InventoryItem("phone", "Smartphone", 1));
            Inventory.Add(new InventoryItem("wallet", "Wallet", 1));
            Inventory.Add(new InventoryItem("keys", "House Keys", 1));
            
            canSilentTakedown = Skills.HasSkill(SkillType.SilentTakedown);
        }
        
        protected override void CheckSkillUnlocks()
        {
            // Silent Takedown: Stealth 4 + Strength 3
            if (!canSilentTakedown && Stats.GetStat(StatType.Stealth) >= 4 && Stats.GetStat(StatType.Strength) >= 3)
            {
                canSilentTakedown = true;
                Skills.UnlockSkill(SkillType.SilentTakedown);
                GameManager.Instance.UIManager.ShowNotification("Skill Unlocked: Silent Takedown!", 3f);
            }
            
            // Quick Hands: Stealth 5
            if (!Skills.HasSkill(SkillType.QuickHands) && Stats.GetStat(StatType.Stealth) >= 5)
            {
                Skills.UnlockSkill(SkillType.QuickHands);
                GameManager.Instance.UIManager.ShowNotification("Skill Unlocked: Quick Hands!", 3f);
            }
            
            // Silver Tongue: Charisma 5
            if (!Skills.HasSkill(SkillType.SilverTongue) && Stats.GetStat(StatType.Charisma) >= 5)
            {
                Skills.UnlockSkill(SkillType.SilverTongue);
                GameManager.Instance.UIManager.ShowNotification("Skill Unlocked: Silver Tongue!", 3f);
            }
            
            // Lead Foot: Driving 5
            if (!Skills.HasSkill(SkillType.LeadFoot) && Stats.GetStat(StatType.Driving) >= 5)
            {
                Skills.UnlockSkill(SkillType.LeadFoot);
                GameManager.Instance.UIManager.ShowNotification("Skill Unlocked: Lead Foot!", 3f);
            }
            
            // Ghost: Stealth 7 + Strength 5
            if (!Skills.HasSkill(SkillType.Ghost) && Stats.GetStat(StatType.Stealth) >= 7 && Stats.GetStat(StatType.Strength) >= 5)
            {
                Skills.UnlockSkill(SkillType.Ghost);
                GameManager.Instance.UIManager.ShowNotification("Skill Unlocked: Ghost!", 3f);
            }
        }
        
        protected override void HandleMovement()
        {
            // Stealth mode modifier
            if (isInStealth)
            {
                currentSpeed *= stealthSpeedMultiplier;
            }
            
            base.HandleMovement();
        }
        
        public void ToggleStealth()
        {
            isInStealth = !isInStealth;
            animator?.SetBool("Stealth", isInStealth);
            
            // Visual feedback
            if (isInStealth)
            {
                // Reduce collider height slightly for stealth
                if (cc != null) cc.height = 1.5f;
            }
            else
            {
                if (cc != null) cc.height = 1.8f;
            }
        }
        
        public void PerformMeleeAttack()
        {
            if (meleeAttackPoint == null) return;
            
            animator?.SetTrigger("MeleeAttack");
            
            Collider[] hits = Physics.OverlapSphere(meleeAttackPoint.position, meleeRange, enemyLayer);
            foreach (var hit in hits)
            {
                var enemy = hit.GetComponent<EnemyAI>();
                if (enemy != null)
                {
                    enemy.TakeDamage(meleeDamage);
                    
                    // Silent takedown check
                    if (canSilentTakedown && isInStealth && !enemy.IsAlerted)
                    {
                        enemy.Knockout();
                        AddStat(StatType.Stealth, 1);
                    }
                }
            }
        }
        
        public void PerformSilentTakedown(EnemyAI guard)
        {
            if (!canSilentTakedown || !isInStealth) return;
            
            // Play takedown animation
            animator?.SetTrigger("SilentTakedown");
            
            // Guard knockout
            guard.Knockout();
            
            // Reward
            AddStat(StatType.Stealth, 2);
            AddStat(StatType.Strength, 1);
            
            GameManager.Instance.UIManager.ShowNotification("Silent Takedown!", 2f);
        }
        
        // Job-specific methods
        public void StartTaxiJob(TaxiJob job) { /* Handled by JobSystem */ }
        public void StartCleaningJob(CleaningJob job) { /* Handled by JobSystem */ }
        public void StartTeachingJob(TeachingJob job) { /* Handled by JobSystem */ }
        public void StartPickpocketJob(PickpocketJob job) { /* Handled by JobSystem */ }
        
        public override void TeleportToPrisonExit()
        {
            // Naitik doesn't teleport from prison - he visits
            Vector3 prisonExit = WorldManager.Instance.GetPrisonExitPosition();
            TeleportTo(prisonExit, Quaternion.identity);
        }
        
        private void OnDrawGizmosSelected()
        {
            if (meleeAttackPoint != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(meleeAttackPoint.position, meleeRange);
            }
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRadius);
        }
    }
}