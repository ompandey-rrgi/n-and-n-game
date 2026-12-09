using System;
using UnityEngine;
using UnityEngine.Events;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;

namespace NaitikAndNitish.World
{
    public class Interactable : MonoBehaviour
    {
        [Header("Interaction Settings")]
        [SerializeField] protected InteractionType interactionType;
        [SerializeField] protected string promptText = "Interact";
        [SerializeField] private float interactionDuration = 0f; // 0 = instant
        [SerializeField] private bool requireSpecificCharacter = false;
        [SerializeField] private CharacterType requiredCharacter;
        [SerializeField] private bool oneTimeUse = false;
        [SerializeField] private string requiredItem = "";
        
        [Header("Visual")]
        [SerializeField] private GameObject interactionPrompt;
        [SerializeField] private Material highlightMaterial;
        
        [Header("Events")]
        public UnityEvent<NaitikAndNitish.Player.CharacterController> OnInteractionStart;
        public UnityEvent<NaitikAndNitish.Player.CharacterController> OnInteractionComplete;
        public UnityEvent<NaitikAndNitish.Player.CharacterController> OnInteractionCancel;
        
        private Material originalMaterial;
        private Renderer objectRenderer;
        private bool isPlayerInRange = false;
        protected NaitikAndNitish.Player.CharacterController currentInteractor;
        private float interactionTimer = 0f;
        private bool isInteracting = false;
        
        public InteractionType InteractionType => interactionType;
        public string PromptText => promptText;
        
        protected virtual void Awake()
        {
            objectRenderer = GetComponent<Renderer>();
            if (objectRenderer != null)
                originalMaterial = objectRenderer.material;
            
            if (interactionPrompt != null)
                interactionPrompt.SetActive(false);
        }
        
        protected virtual void Update()
        {
            if (isInteracting && currentInteractor != null)
            {
                interactionTimer += Time.deltaTime;
                
                // Check if player moved away
                float dist = Vector3.Distance(currentInteractor.transform.position, transform.position);
                if (dist > 3f)
                {
                    CancelInteraction();
                }
                
                if (interactionDuration > 0 && interactionTimer >= interactionDuration)
                {
                    CompleteInteraction();
                }
            }
        }
        
        public virtual void OnPlayerEnterRange(NaitikAndNitish.Player.CharacterController player)
        {
            if (requireSpecificCharacter && player.GetType().Name != GetCharacterControllerType(requiredCharacter))
                return;
            
            if (!string.IsNullOrEmpty(requiredItem) && !player.HasItem(requiredItem))
                return;
            
            isPlayerInRange = true;
            ShowPrompt(true);
            Highlight(true);
        }
        
        public virtual void OnPlayerExitRange(NaitikAndNitish.Player.CharacterController player)
        {
            isPlayerInRange = false;
            ShowPrompt(false);
            Highlight(false);
            
            if (isInteracting && currentInteractor == player)
            {
                CancelInteraction();
            }
        }
        
        public virtual void Interact(NaitikAndNitish.Player.CharacterController player)
        {
            if (requireSpecificCharacter && player.GetType().Name != GetCharacterControllerType(requiredCharacter))
            {
                GameManager.Instance.UIManager.ShowNotification($"Only {requiredCharacter} can use this.", 2f);
                return;
            }
            
            if (!string.IsNullOrEmpty(requiredItem) && !player.HasItem(requiredItem))
            {
                GameManager.Instance.UIManager.ShowNotification($"Requires: {requiredItem}", 2f);
                return;
            }
            
            currentInteractor = player;
            isInteracting = true;
            interactionTimer = 0f;
            
            ShowPrompt(false);
            OnInteractionStart?.Invoke(player);
            
            // Instant interaction
            if (interactionDuration <= 0)
            {
                CompleteInteraction();
            }
        }
        
        protected virtual void CompleteInteraction()
        {
            if (!isInteracting) return;
            
            isInteracting = false;
            OnInteractionComplete?.Invoke(currentInteractor);
            
            HandleInteractionEffect(currentInteractor);
            
            if (oneTimeUse)
            {
                gameObject.SetActive(false);
            }
            
            currentInteractor.EndInteraction();
            currentInteractor = null;
        }
        
        protected virtual void CancelInteraction()
        {
            if (!isInteracting) return;
            
            isInteracting = false;
            OnInteractionCancel?.Invoke(currentInteractor);
            currentInteractor.EndInteraction();
            currentInteractor = null;
            
            if (isPlayerInRange)
                ShowPrompt(true);
        }
        
        protected virtual void HandleInteractionEffect(NaitikAndNitish.Player.CharacterController player)
        {
            // Override in derived classes for specific effects
            switch (interactionType)
            {
                case InteractionType.Bed:
                    HandleBedInteraction(player);
                    break;
                case InteractionType.Sofa:
                    HandleSofaInteraction(player);
                    break;
                case InteractionType.TV:
                    HandleTVInteraction(player);
                    break;
                case InteractionType.Kitchen:
                    HandleKitchenInteraction(player);
                    break;
                case InteractionType.Door:
                    HandleDoorInteraction(player);
                    break;
                case InteractionType.JobBoard:
                    HandleJobBoardInteraction(player);
                    break;
                case InteractionType.Shop:
                    HandleShopInteraction(player);
                    break;
                case InteractionType.NPC:
                    HandleNPCInteraction(player);
                    break;
                case InteractionType.Vehicle:
                    HandleVehicleInteraction(player);
                    break;
                case InteractionType.ATM:
                    HandleATMInteraction(player);
                    break;
                case InteractionType.Vault:
                    HandleVaultInteraction(player);
                    break;
                case InteractionType.Transformer:
                    HandleTransformerInteraction(player);
                    break;
                case InteractionType.Guard:
                    HandleGuardInteraction(player);
                    break;
                case InteractionType.Boat:
                    HandleBoatInteraction(player);
                    break;
            }
        }
        
        // Interaction handlers - override in specific interactables
        protected virtual void HandleBedInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GameManager.Instance.UIManager.ShowSleepMenu();
        }
        
        protected virtual void HandleSofaInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GameManager.Instance.UIManager.ShowSofaMenu();
        }
        
        protected virtual void HandleTVInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GameManager.Instance.UIManager.ShowTVChannels();
        }
        
        protected virtual void HandleKitchenInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GameManager.Instance.UIManager.ShowKitchenMenu();
        }
        
        protected virtual void HandleDoorInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            // Handled by Door script
        }
        
        protected virtual void HandleJobBoardInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GameManager.Instance.UIManager.OpenJobBoard();
        }
        
        protected virtual void HandleShopInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GameManager.Instance.UIManager.OpenShop(GetComponent<ShopInventory>());
        }
        
        protected virtual void HandleNPCInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GetComponent<NPCDialogue>()?.StartDialogue(player);
        }
        
        protected virtual void HandleVehicleInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GetComponent<VehicleController>()?.EnterVehicle(player);
        }
        
        protected virtual void HandleATMInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GameManager.Instance.UIManager.OpenATM();
        }
        
        protected virtual void HandleVaultInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GameManager.Instance.HeistSystem.InteractWithVault(player);
        }
        
        protected virtual void HandleTransformerInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GameManager.Instance.HeistSystem.InteractWithTransformer(player);
        }
        
        protected virtual void HandleGuardInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GameManager.Instance.HeistSystem.InteractWithGuard(player);
        }
        
        protected virtual void HandleBoatInteraction(NaitikAndNitish.Player.CharacterController player)
        {
            GameManager.Instance.HeistSystem.TriggerBoatEscape();
        }
        
        private void ShowPrompt(bool show)
        {
            if (interactionPrompt != null)
                interactionPrompt.SetActive(show);
        }
        
        private void Highlight(bool highlight)
        {
            if (objectRenderer != null && highlightMaterial != null)
            {
                if (highlight)
                    objectRenderer.material = highlightMaterial;
                else
                    objectRenderer.material = originalMaterial;
            }
        }
        
        private string GetCharacterControllerType(CharacterType type)
        {
            return type == CharacterType.Naitik ? "NaitikController" : "NitishController";
        }
        
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 2f);
        }
    }
}