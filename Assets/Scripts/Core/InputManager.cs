using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace NaitikAndNitish.Core
{
    public class InputManager : MonoBehaviour
    {
        public static InputManager Instance { get; private set; }
        
        [Header("Touch Settings")]
        [SerializeField] private float joystickDeadzone = 0.2f;
        [SerializeField] private float joystickRadius = 100f;
        [SerializeField] private float swipeThreshold = 50f;
        
        // Input state
        private Vector2 moveInput = Vector2.zero;
        private Vector2 lookInput = Vector2.zero;
        private bool isRunning = false;
        private bool isCrouching = false;
        private bool jumpPressed = false;
        private bool interactPressed = false;
        private bool attackPressed = false;
        private bool switchCharacterPressed = false;
        private bool pausePressed = false;
        
        // Touch tracking
        private int leftJoystickTouchId = -1;
        private Vector2 leftJoystickStartPos;
        private int rightTouchId = -1;
        private Vector2 rightTouchStartPos;
        private float rightTouchTime;
        
        // Events
        public event Action<Vector2> OnMoveInput;
        public event Action<Vector2> OnLookInput;
        public event Action OnRunPressed;
        public event Action OnRunReleased;
        public event Action OnCrouchPressed;
        public event Action OnCrouchReleased;
        public event Action OnJumpPressed;
        public event Action OnInteractPressed;
        public event Action OnAttackPressed;
        public event Action OnSwitchCharacterPressed;
        public event Action OnPausePressed;
        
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
        
        private void Update()
        {
            // Process touch input for mobile
            ProcessTouchInput();
            
            // Also handle keyboard/gamepad for testing
            ProcessKeyboardInput();
            
            // Fire events
            if (moveInput != Vector2.zero) OnMoveInput?.Invoke(moveInput);
            if (lookInput != Vector2.zero) OnLookInput?.Invoke(lookInput);
        }
        
        private void ProcessTouchInput()
        {
            if (Touchscreen.current == null) return;
            
            var touches = Touchscreen.current.touches;
            
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                
                if (touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    HandleTouchBegan(touch);
                }
                else if (touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Moved)
                {
                    HandleTouchMoved(touch);
                }
                else if (touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended || 
                         touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    HandleTouchEnded(touch);
                }
            }
        }
        
        private void HandleTouchBegan(TouchControl touch)
        {
            Vector2 pos = touch.position.ReadValue();
            
            // Left side = movement joystick
            if (pos.x < Screen.width * 0.5f)
            {
                if (leftJoystickTouchId == -1)
                {
                    leftJoystickTouchId = touch.touchId.ReadValue();
                    leftJoystickStartPos = pos;
                }
            }
            // Right side = look/attack/interact
            else
            {
                if (rightTouchId == -1)
                {
                    rightTouchId = touch.touchId.ReadValue();
                    rightTouchStartPos = pos;
                    rightTouchTime = Time.time;
                }
            }
        }
        
        private void HandleTouchMoved(TouchControl touch)
        {
            int id = touch.touchId.ReadValue();
            Vector2 pos = touch.position.ReadValue();
            
            if (id == leftJoystickTouchId)
            {
                // Calculate joystick offset
                Vector2 offset = pos - leftJoystickStartPos;
                float distance = offset.magnitude;
                
                if (distance > joystickDeadzone)
                {
                    // Clamp to radius
                    if (distance > joystickRadius)
                    {
                        offset = offset.normalized * joystickRadius;
                        distance = joystickRadius;
                    }
                    
                    moveInput = offset / joystickRadius;
                }
                else
                {
                    moveInput = Vector2.zero;
                }
            }
            else if (id == rightTouchId)
            {
                // Look input (relative movement)
                Vector2 delta = pos - rightTouchStartPos;
                lookInput = delta * 0.01f; // Sensitivity
                rightTouchStartPos = pos;
            }
        }
        
        private void HandleTouchEnded(TouchControl touch)
        {
            int id = touch.touchId.ReadValue();
            
            if (id == leftJoystickTouchId)
            {
                leftJoystickTouchId = -1;
                moveInput = Vector2.zero;
            }
            else if (id == rightTouchId)
            {
                // Check for tap vs swipe
                float touchDuration = Time.time - rightTouchTime;
                Vector2 endPos = touch.position.ReadValue();
                Vector2 delta = endPos - rightTouchStartPos;
                
                if (touchDuration < 0.3f && delta.magnitude < swipeThreshold)
                {
                    // Tap = interact
                    interactPressed = true;
                }
                else if (delta.magnitude > swipeThreshold)
                {
                    // Swipe = attack or other
                    attackPressed = true;
                }
                
                rightTouchId = -1;
                lookInput = Vector2.zero;
            }
        }
        
        private void ProcessKeyboardInput()
        {
            // Movement
            Vector2 kbMove = Vector2.zero;
            if (Keyboard.current.wKey.isPressed) kbMove.y += 1;
            if (Keyboard.current.sKey.isPressed) kbMove.y -= 1;
            if (Keyboard.current.aKey.isPressed) kbMove.x -= 1;
            if (Keyboard.current.dKey.isPressed) kbMove.x += 1;
            
            if (kbMove != Vector2.zero)
            {
                moveInput = kbMove.normalized;
            }
            else if (leftJoystickTouchId == -1)
            {
                moveInput = Vector2.zero;
            }
            
            // Run
            if (Keyboard.current.leftShiftKey.wasPressedThisFrame)
            {
                isRunning = true;
                OnRunPressed?.Invoke();
            }
            if (Keyboard.current.leftShiftKey.wasReleasedThisFrame)
            {
                isRunning = false;
                OnRunReleased?.Invoke();
            }
            
            // Crouch
            if (Keyboard.current.leftCtrlKey.wasPressedThisFrame)
            {
                isCrouching = true;
                OnCrouchPressed?.Invoke();
            }
            if (Keyboard.current.leftCtrlKey.wasReleasedThisFrame)
            {
                isCrouching = false;
                OnCrouchReleased?.Invoke();
            }
            
            // Jump
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                jumpPressed = true;
                OnJumpPressed?.Invoke();
            }
            
            // Interact (E key)
            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                interactPressed = true;
                OnInteractPressed?.Invoke();
            }
            
            // Attack (Mouse0)
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                attackPressed = true;
                OnAttackPressed?.Invoke();
            }
            
            // Switch character (Tab)
            if (Keyboard.current.tabKey.wasPressedThisFrame)
            {
                switchCharacterPressed = true;
                OnSwitchCharacterPressed?.Invoke();
            }
            
            // Pause (Escape)
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                pausePressed = true;
                OnPausePressed?.Invoke();
            }
            
            // Look (Mouse delta)
            if (Mouse.current.delta.ReadValue() != Vector2.zero)
            {
                lookInput = Mouse.current.delta.ReadValue() * 0.1f;
            }
        }
        
        // Public getters for NaitikAndNitish.Player.CharacterController
        public Vector2 GetMoveInput() => moveInput;
        public Vector2 GetLookInput() => lookInput;
        public bool IsRunning() => isRunning;
        public bool IsCrouching() => isCrouching;
        public bool IsJumpPressed()
        {
            bool result = jumpPressed;
            jumpPressed = false;
            return result;
        }
        public bool IsInteractPressed()
        {
            bool result = interactPressed;
            interactPressed = false;
            return result;
        }
        public bool IsAttackPressed()
        {
            bool result = attackPressed;
            attackPressed = false;
            return result;
        }
        public bool IsSwitchCharacterPressed()
        {
            bool result = switchCharacterPressed;
            switchCharacterPressed = false;
            return result;
        }
        public bool IsPausePressed()
        {
            bool result = pausePressed;
            pausePressed = false;
            return result;
        }
        
        // UI Button callbacks (for on-screen buttons)
        public void OnJoystickDrag(Vector2 normalizedOffset)
        {
            moveInput = normalizedOffset;
        }
        
        public void OnJoystickRelease()
        {
            moveInput = Vector2.zero;
        }
        
        public void OnLookDrag(Vector2 delta)
        {
            lookInput = delta * 0.01f;
        }
        
        public void OnRunButtonDown() { isRunning = true; OnRunPressed?.Invoke(); }
        public void OnRunButtonUp() { isRunning = false; OnRunReleased?.Invoke(); }
        public void OnCrouchButtonDown() { isCrouching = true; OnCrouchPressed?.Invoke(); }
        public void OnCrouchButtonUp() { isCrouching = false; OnCrouchReleased?.Invoke(); }
        public void OnJumpButton() { jumpPressed = true; OnJumpPressed?.Invoke(); }
        public void OnInteractButton() { interactPressed = true; OnInteractPressed?.Invoke(); }
        public void OnAttackButton() { attackPressed = true; OnAttackPressed?.Invoke(); }
        public void OnSwitchButton() { switchCharacterPressed = true; OnSwitchCharacterPressed?.Invoke(); }
        public void OnPauseButton() { pausePressed = true; OnPausePressed?.Invoke(); }
    }
}