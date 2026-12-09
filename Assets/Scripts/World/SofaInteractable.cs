using System;
using UnityEngine;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;

namespace NaitikAndNitish.World
{
    public class SofaInteractable : Interactable
    {
        [Header("Sofa Settings")]
        [SerializeField] private int staminaRegenRate = 10; // per second
        [SerializeField] private bool canWatchTV = true;
        [SerializeField] private Transform sitPosition;
        [SerializeField] private Transform exitPosition;
        
        private bool isSitting = false;
        private float sitStartTime;
        
        protected override void Awake()
        {
            base.Awake();
            interactionType = InteractionType.Sofa;
            promptText = "Sit / Watch TV";
        }
        
        protected override void HandleSofaInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            if (!isSitting)
            {
                GameManager.Instance.UIManager.ShowSofaMenu(
                    () => SitDown(player),
                    () => WatchTV(player),
                    () => StandUp(player)
                );
            }
            else
            {
                StandUp(player);
            }
        }
        
        private void SitDown(NaitikAndNitish.Player.CharacterController player)
        {
            if (sitPosition != null)
            {
                player.TeleportTo(sitPosition.position, sitPosition.rotation);
                player.GetComponent<Animator>()?.SetBool("Sitting", true);
            }
            
            isSitting = true;
            sitStartTime = Time.time;
            
            // Start stamina regen coroutine
            StartCoroutine(RegenerateStamina(player));
            
            GameManager.Instance.UIManager.ShowNotification("Sitting... Stamina regenerating.", 2f);
            player.EndInteraction();
        }
        
        private void WatchTV(NaitikAndNitish.Player.CharacterController player)
        {
            SitDown(player);
            
            // Open TV channels
            if (canWatchTV)
            {
                GameManager.Instance.UIManager.ShowTVChannels();
            }
        }
        
        private void StandUp(NaitikAndNitish.Player.CharacterController player)
        {
            if (exitPosition != null)
            {
                player.TeleportTo(exitPosition.position, exitPosition.rotation);
            }
            else if (sitPosition != null)
            {
                player.TeleportTo(sitPosition.position + Vector3.forward * 1f, sitPosition.rotation);
            }
            
            player.GetComponent<Animator>()?.SetBool("Sitting", false);
            isSitting = false;
            
            StopAllCoroutines();
            
            float sitDuration = Time.time - sitStartTime;
            int staminaRestored = Mathf.FloorToInt(sitDuration * staminaRegenRate);
            
            // player.RestoreStamina(staminaRestored);
            
            GameManager.Instance.UIManager.ShowNotification($"Stood up. Restored {staminaRestored} stamina.", 2f);
            player.EndInteraction();
        }
        
        private System.Collections.IEnumerator RegenerateStamina(NaitikAndNitish.Player.CharacterController player)
        {
            while (isSitting)
            {
                yield return new WaitForSeconds(1f);
                if (isSitting)
                {
                    // player.RestoreStamina(staminaRegenRate);
                }
            }
        }
        
        public override void OnPlayerExitRange(NaitikAndNitish.Player.CharacterController player)
        {
            base.OnPlayerExitRange(player);
            if (isSitting && currentInteractor == player)
            {
                StandUp(player);
            }
        }
    }
}