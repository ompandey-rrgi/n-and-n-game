using UnityEngine;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;

namespace NaitikAndNitish.World
{
    public class BedInteractable : Interactable
    {
        [Header("Bed Settings")]
        [SerializeField] private bool isOwnedBed = true;
        [SerializeField] private int healAmount = 100;
        [SerializeField] private int staminaRestore = 100;
        [SerializeField] private bool canPassTime = true;
        [SerializeField] private int hoursPerSleep = 8;
        
        [Header("Animation")]
        [SerializeField] private Transform sleepPosition;
        [SerializeField] private Transform wakePosition;
        
        protected override void Awake()
        {
            base.Awake();
            interactionType = InteractionType.Bed;
            promptText = isOwnedBed ? "Sleep (Pass Time)" : "Rest";
        }
        
        protected override void HandleBedInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            if (isOwnedBed || player.Stats.GetStat(StatType.Charisma) >= 3) // Can sleep anywhere with high charisma
            {
                GameManager.Instance.UIManager.ShowSleepMenu(hoursPerSleep, healAmount, staminaRestore, 
                    () => StartSleep(player), 
                    () => StartRest(player));
            }
            else
            {
                GameManager.Instance.UIManager.ShowNotification("This bed isn't yours. Need higher Charisma to rest here.", 3f);
            }
        }
        
        private void StartSleep(NaitikAndNitish.Player.CharacterController player)
        {
            // Teleport to bed position
            if (sleepPosition != null)
            {
                player.TeleportTo(sleepPosition.position, sleepPosition.rotation);
                player.GetComponent<Animator>()?.SetTrigger("Sleep");
            }
            
            // Pass time
            if (canPassTime)
            {
                GameManager.Instance.worldTime.hour += hoursPerSleep;
                if (GameManager.Instance.worldTime.hour >= 24)
                {
                    GameManager.Instance.worldTime.hour -= 24;
                    GameManager.Instance.worldTime.day++;
                }
                GameManager.Instance.OnTimeChanged?.Invoke(GameManager.Instance.worldTime);
            }
            
            // Heal
            // player.Heal(healAmount); // Would need health system
            // player.RestoreStamina(staminaRestore);
            
            GameManager.Instance.UIManager.ShowNotification($"Slept for {hoursPerSleep} hours. Health & Stamina restored.", 3f);
            
            // Auto-save
            GameManager.Instance.saveSystem.AutoSave(GameManager.Instance.CreateSaveData());
            
            // Return to wake position
            if (wakePosition != null)
            {
                player.TeleportTo(wakePosition.position, wakePosition.rotation);
            }
            
            player.EndInteraction();
        }
        
        private void StartRest(NaitikAndNitish.Player.CharacterController player)
        {
            if (sleepPosition != null)
            {
                player.TeleportTo(sleepPosition.position, sleepPosition.rotation);
                player.GetComponent<Animator>()?.SetTrigger("Sit");
            }
            
            // Small heal, no time pass
            // player.Heal(healAmount / 2);
            // player.RestoreStamina(staminaRestore / 2);
            
            GameManager.Instance.UIManager.ShowNotification("Rested. Some health & stamina restored.", 2f);
            
            // Return after short delay
            Invoke(nameof(DelayedWake), 3f);
        }
    }

    void DelayedWake()
    {
        if (wakePosition != null)
        {
            var player = NaitikAndNitish.GameManager.Instance.GetActiveController();
            if (player != null)
                player.TeleportTo(wakePosition.position, wakePosition.rotation);
            player?.EndInteraction();
        }
    }
}