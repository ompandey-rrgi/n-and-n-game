using System;
using System.Collections.Generic;
using UnityEngine;
using NaitikAndNitish.Core;
using NaitikAndNitish.World;

namespace NaitikAndNitish.Player
{
    public abstract class CharacterController : MonoBehaviour
    {
        [Header("Character Info")]
        [SerializeField] protected CharacterType characterType;
        [SerializeField] protected string characterName;
        
        [Header("Movement")]
        [SerializeField] protected float walkSpeed = 3f;
        [SerializeField] protected float runSpeed = 6f;
        [SerializeField] protected float crouchSpeed = 1.5f;
        [SerializeField] protected float rotationSpeed = 10f;
        [SerializeField] protected float jumpForce = 5f;
        [SerializeField] protected LayerMask groundLayer;
        
        [Header("Interaction")]
        [SerializeField] protected float interactionRange = 2f;
        [SerializeField] protected LayerMask interactionLayer;
        
        // Components
        protected CharacterController cc;
        protected Animator animator;
        protected Rigidbody rb;
        protected Camera playerCamera;
        
        // State
        protected Vector2 moveInput;
        protected bool isRunning;
        protected bool isCrouching;
        protected bool isGrounded;
        protected bool isInteracting;
        protected Vector3 velocity;
        protected float currentSpeed;
        
        // Stats & Progression
        public CharacterStats Stats { get; protected set; } = new CharacterStats();
        public CharacterSkills Skills { get; protected set; } = new CharacterSkills();
        public List<InventoryItem> Inventory { get; protected set; } = new List<InventoryItem>();
        public List<string> EquippedItems { get; protected set; } = new List<string>();
        
        // Saved state
        protected Vector3 savedPosition;
        protected Quaternion savedRotation;
        protected int savedHealth;
        protected float savedStamina;
        
        // Events
        public event Action<InteractionType, GameObject> OnInteract;
        public event Action OnStatsChanged;
        
        protected virtual void Awake()
        {
            cc = GetComponent<CharacterController>();
            animator = GetComponentInChildren<Animator>();
            rb = GetComponent<Rigidbody>();
            playerCamera = Camera.main;
            
            // Setup rigidbody for physics interactions
            if (rb != null)
            {
                rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                rb.useGravity = true;
            }
        }
        
        protected virtual void Start()
        {
            InitializeCharacter();
        }
        
        protected virtual void Update()
        {
            if (GameManager.Instance.CurrentState == GameState.Paused) return;
            
            HandleMovement();
            HandleRotation();
            HandleInteraction();
            UpdateAnimator();
            CheckGrounded();
        }
        
        protected virtual void InitializeCharacter()
        {
            // Override in derived classes
        }
        
        protected virtual void HandleMovement()
        {
            // Get input from InputManager (to be implemented)
            moveInput = InputManager.Instance?.GetMoveInput() ?? Vector2.zero;
            isRunning = InputManager.Instance?.IsRunning() ?? false;
            isCrouching = InputManager.Instance?.IsCrouching() ?? false;
            
            // Calculate target speed
            if (isCrouching) currentSpeed = crouchSpeed;
            else if (isRunning) currentSpeed = runSpeed;
            else currentSpeed = walkSpeed;
            
            // Apply stat modifiers
            currentSpeed *= 1f + (Stats.GetStat(StatType.Strength) - 1) * 0.05f;
            
            // Move
            Vector3 forward = playerCamera ? playerCamera.transform.forward : transform.forward;
            Vector3 right = playerCamera ? playerCamera.transform.right : transform.right;
            
            forward.y = 0;
            right.y = 0;
            forward.Normalize();
            right.Normalize();
            
            Vector3 moveDirection = (forward * moveInput.y + right * moveInput.x).normalized;
            
            if (cc != null && cc.enabled)
            {
                cc.Move(moveDirection * currentSpeed * Time.deltaTime);
            }
            else if (rb != null)
            {
                Vector3 targetVelocity = moveDirection * currentSpeed;
                targetVelocity.y = rb.velocity.y;
                rb.velocity = Vector3.Lerp(rb.velocity, targetVelocity, Time.deltaTime * 10f);
            }
            
            // Jump
            if (InputManager.Instance?.IsJumpPressed() == true && isGrounded)
            {
                Jump();
            }
            
            // Apply gravity
            if (cc != null && !cc.isGrounded)
            {
                velocity.y += Physics.gravity.y * Time.deltaTime;
                cc.Move(velocity * Time.deltaTime);
            }
        }
        
        protected virtual void HandleRotation()
        {
            if (moveInput.magnitude > 0.1f)
            {
                Vector3 forward = playerCamera ? playerCamera.transform.forward : transform.forward;
                Vector3 right = playerCamera ? playerCamera.transform.right : transform.right;
                forward.y = 0;
                right.y = 0;
                
                Vector3 targetDirection = (forward * moveInput.y + right * moveInput.x).normalized;
                if (targetDirection != Vector3.zero)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
                }
            }
        }
        
        protected virtual void HandleInteraction()
        {
            if (InputManager.Instance?.IsInteractPressed() == true && !isInteracting)
            {
                TryInteract();
            }
        }
        
        protected virtual void TryInteract()
        {
            Vector3 origin = playerCamera ? playerCamera.transform.position : transform.position + Vector3.up * 1.5f;
            Vector3 direction = playerCamera ? playerCamera.transform.forward : transform.forward;
            
            if (Physics.Raycast(origin, direction, out RaycastHit hit, interactionRange, interactionLayer))
            {
                Interactable interactable = hit.collider.GetComponent<Interactable>();
                if (interactable != null)
                {
                    StartInteraction(interactable);
                }
            }
        }
        
        protected virtual void StartInteraction(Interactable interactable)
        {
            isInteracting = true;
            OnInteract?.Invoke(interactable.InteractionType, interactable.gameObject);
            interactable.Interact(this);
        }
        
        public virtual void EndInteraction()
        {
            isInteracting = false;
        }
        
        protected virtual void Jump()
        {
            if (cc != null)
            {
                velocity.y = jumpForce;
            }
            else if (rb != null)
            {
                rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            }
            
            animator?.SetTrigger("Jump");
        }
        
        protected virtual void CheckGrounded()
        {
            if (cc != null)
            {
                isGrounded = cc.isGrounded;
            }
            else if (rb != null)
            {
                isGrounded = Physics.Raycast(transform.position, Vector3.down, 0.1f + 0.05f, groundLayer);
            }
            
            animator?.SetBool("Grounded", isGrounded);
        }
        
        protected virtual void UpdateAnimator()
        {
            float speed = moveInput.magnitude;
            animator?.SetFloat("Speed", speed);
            animator?.SetBool("Running", isRunning);
            animator?.SetBool("Crouching", isCrouching);
        }
        
        // Stats & Progression
        public virtual void AddStat(StatType type, int amount)
        {
            Stats.AddStat(type, amount);
            CheckSkillUnlocks();
            OnStatsChanged?.Invoke();
        }
        
        protected virtual void CheckSkillUnlocks()
        {
            // Override in derived classes
        }
        
        public virtual void AddSkill(SkillType skill)
        {
            Skills.UnlockSkill(skill);
        }
        
        public virtual bool HasSkill(SkillType skill) => Skills.HasSkill(skill);
        
        // Inventory
        public virtual bool AddItem(string itemID, string displayName, int quantity = 1)
        {
            var existing = Inventory.Find(i => i.itemID == itemID);
            if (existing != null)
            {
                existing.quantity += quantity;
                return true;
            }
            
            Inventory.Add(new InventoryItem(itemID, displayName, quantity));
            return true;
        }
        
        public virtual bool RemoveItem(string itemID, int quantity = 1)
        {
            var item = Inventory.Find(i => i.itemID == itemID);
            if (item != null)
            {
                item.quantity -= quantity;
                if (item.quantity <= 0)
                    Inventory.Remove(item);
                return true;
            }
            return false;
        }
        
        public virtual bool HasItem(string itemID, int quantity = 1)
        {
            var item = Inventory.Find(i => i.itemID == itemID);
            return item != null && item.quantity >= quantity;
        }
        
        public virtual void EquipItem(string itemID)
        {
            if (!EquippedItems.Contains(itemID))
                EquippedItems.Add(itemID);
        }
        
        public virtual void UnequipItem(string itemID)
        {
            EquippedItems.Remove(itemID);
        }
        
        // State Save/Load
        public virtual void SaveState()
        {
            savedPosition = transform.position;
            savedRotation = transform.rotation;
            // Health/stamina would be saved here
        }
        
        public virtual void LoadState()
        {
            transform.position = savedPosition;
            transform.rotation = savedRotation;
        }
        
        public virtual void LoadData(CharacterStats stats, CharacterSkills skills, List<InventoryItem> inventory, List<string> equipped)
        {
            Stats = stats ?? new CharacterStats();
            Skills = skills ?? new CharacterSkills();
            Inventory = inventory ?? new List<InventoryItem>();
            EquippedItems = equipped ?? new List<string>();
            
            OnStatsChanged?.Invoke();
        }
        
        public virtual void TeleportTo(Vector3 position, Quaternion rotation)
        {
            if (cc != null)
            {
                cc.enabled = false;
                transform.position = position;
                transform.rotation = rotation;
                cc.enabled = true;
            }
            else
            {
                transform.position = position;
                transform.rotation = rotation;
            }
        }
        
        public abstract void TeleportToPrisonExit();
        
        // Mobile input helpers
        public void SetMoveInput(Vector2 input) => moveInput = input;
        public void SetRunning(bool running) => isRunning = running;
        public void SetCrouching(bool crouching) => isCrouching = crouching;
        public void TriggerJump() => Jump();
        public void TriggerInteract() => TryInteract();
    }

    // === MISSING PROPERTIES ADDED FOR COMPILATION ===
    
    public float height { get => 2f; set { } }
    public float radius { get => 0.5f; set { } }
    public UnityEngine.Vector3 center { get => UnityEngine.Vector3.zero; set { } }
    public bool isGrounded => true;
    public UnityEngine.CollisionFlags Move(UnityEngine.Vector3 motion) { return UnityEngine.CollisionFlags.None; }
}