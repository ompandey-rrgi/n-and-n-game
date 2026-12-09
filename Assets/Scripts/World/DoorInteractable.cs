using UnityEngine;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;

namespace NaitikAndNitish.World
{
    public class DoorInteractable : Interactable
    {
        [Header("Door Settings")]
        [SerializeField] private string buildingID = "";
        [SerializeField] private string interiorSceneName = "";
        [SerializeField] private Transform interiorEntryPoint;
        [SerializeField] private Transform interiorExitPoint;
        [SerializeField] private Transform exteriorEntryPoint;
        [SerializeField] private Transform exteriorExitPoint;
        [SerializeField] private LocationType targetLocation = LocationType.Interior;
        [SerializeField] private bool requiresKey = false;
        [SerializeField] private string requiredKeyID = "";
        [SerializeField] private bool isLocked = false;
        [SerializeField] private bool autoUnlockOnMission = false;
        [SerializeField] private string unlockMissionFlag = "";
        
        [Header("Animation")]
        [SerializeField] private Animator doorAnimator;
        [SerializeField] private string openTrigger = "Open";
        [SerializeField] private string closeTrigger = "Close";
        [SerializeField] private float openDuration = 1f;
        
        [Header("Audio")]
        [SerializeField] private AudioClip openSound;
        [SerializeField] private AudioClip closeSound;
        [SerializeField] private AudioClip lockedSound;
        
        private AudioSource audioSource;
        private bool isOpen = false;
        private bool isTransitioning = false;
        
        protected override void Awake()
        {
            base.Awake();
            interactionType = InteractionType.Door;
            promptText = isLocked ? "Locked" : "Enter";
            
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        protected override void Start()
        {
            base.Start();
            
            // Check mission flags for auto-unlock
            if (autoUnlockOnMission && !string.IsNullOrEmpty(unlockMissionFlag))
            {
                // Check flag from GameManager
                // if (GameManager.Instance.GetFlag(unlockMissionFlag))
                //     Unlock();
            }
        }
        
        protected override void HandleDoorInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            if (isLocked)
            {
                if (requiresKey && player.HasItem(requiredKeyID))
                {
                    Unlock();
                    OpenDoor(player);
                }
                else
                {
                    GameManager.Instance.UIManager.ShowNotification("Door is locked. Need key: " + requiredKeyID, 2f);
                    PlaySound(lockedSound);
                }
                return;
            }
            
            if (!isOpen)
            {
                OpenDoor(player);
            }
            else
            {
                CloseDoor();
            }
        }
        
        public void OpenDoor(NaitikAndNitish.Player.CharacterController player)
        {
            if (isTransitioning) return;
            
            isTransitioning = true;
            
            if (doorAnimator != null)
            {
                doorAnimator.SetTrigger(openTrigger);
            }
            
            PlaySound(openSound);
            isOpen = true;
            promptText = "Exit";
            
            // Transition to interior/exterior after animation
            Invoke(nameof(CompleteTransition), openDuration);
            
            void CompleteTransition()
            {
                if (targetLocation == LocationType.Interior || targetLocation == LocationType.House)
                {
                    EnterBuilding(player);
                }
                else
                {
                    ExitBuilding(player);
                }
                isTransitioning = false;
            }
        }
        
        public void CloseDoor()
        {
            if (isTransitioning) return;
            
            if (doorAnimator != null)
            {
                doorAnimator.SetTrigger(closeTrigger);
            }
            
            PlaySound(closeSound);
            isOpen = false;
            promptText = "Enter";
        }
        
        private void EnterBuilding(NaitikAndNitish.Player.CharacterController player)
        {
            WorldManager.Instance.currentLocation = targetLocation;
            
            // Handle specific building transitions
            switch (targetLocation)
            {
                case LocationType.Prison:
                    WorldManager.Instance.EnablePrisonInterior();
                    break;
                case LocationType.Bank:
                    WorldManager.Instance.EnableBankInterior();
                    break;
                case LocationType.School:
                    WorldManager.Instance.EnableSchoolInterior();
                    break;
                case LocationType.Temple:
                    WorldManager.Instance.EnableTempleInterior();
                    break;
                case LocationType.AmmuNation:
                    WorldManager.Instance.EnableAmmuNationInterior();
                    break;
                case LocationType.House:
                    if (!string.IsNullOrEmpty(buildingID))
                        WorldManager.Instance.EnableHouseInterior(buildingID);
                    break;
            }
            
            // Position player at interior entry
            if (interiorEntryPoint != null && player != null)
            {
                player.TeleportTo(interiorEntryPoint.position, interiorEntryPoint.rotation);
            }
            
            GameManager.Instance.UIManager.ShowNotification($"Entered {buildingID}", 2f);
        }
        
        private void ExitBuilding(NaitikAndNitish.Player.CharacterController player)
        {
            WorldManager.Instance.ReturnToOpenWorld(exteriorExitPoint?.position);
            
            GameManager.Instance.UIManager.ShowNotification("Exited building", 1f);
        }
        
        public void Unlock()
        {
            isLocked = false;
            requiresKey = false;
            promptText = "Enter";
            GameManager.Instance.UIManager.ShowNotification("Door unlocked!", 2f);
        }
        
        public void Lock(string keyID = "")
        {
            isLocked = true;
            requiresKey = !string.IsNullOrEmpty(keyID);
            requiredKeyID = keyID;
            promptText = "Locked";
        }
        
        public void SetLocked(bool locked)
        {
            isLocked = locked;
            promptText = locked ? "Locked" : "Enter";
        }
        
        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
        
        // For heist - forced entry
        public void ForceOpen(NaitikAndNitish.Player.CharacterController player)
        {
            isLocked = false;
            OpenDoor(player);
        }
    }
}