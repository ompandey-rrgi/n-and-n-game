using UnityEngine;
using NaitikAndNitish.Core;

namespace NaitikAndNitish.Core
{
    public class CameraController : MonoBehaviour
    {
        public static CameraController Instance { get; private set; }
        
        [Header("Camera Settings")]
        [SerializeField] private float followDistance = 4f;
        [SerializeField] private float followHeight = 2f;
        [SerializeField] private float rotationSpeed = 5f;
        [SerializeField] private float zoomSpeed = 5f;
        [SerializeField] private float minDistance = 2f;
        [SerializeField] private float maxDistance = 8f;
        [SerializeField] private LayerMask collisionLayer;
        [SerializeField] private float collisionOffset = 0.2f;
        
        [Header("Offsets per State")]
        [SerializeField] private Vector3 freeRoamOffset = new Vector3(0, 2, -4);
        [SerializeField] private Vector3 jobOffset = new Vector3(0, 1.5f, -3);
        [SerializeField] private Vector3 interiorOffset = new Vector3(0, 1.2f, -2.5f);
        [SerializeField] private Vector3 heistOffset = new Vector3(0, 2.5f, -5);
        [SerializeField] private Vector3 vehicleOffset = new Vector3(0, 3, -6);
        
        private Transform target;
        private Vector3 currentOffset;
        private Vector3 targetOffset;
        private float currentDistance;
        private float targetDistance;
        private float yaw = 0f;
        private float pitch = 15f;
        private float minPitch = -30f;
        private float maxPitch = 60f;
        
        private Camera cam;
        private bool isInVehicle = false;
        private GameState lastState;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            cam = GetComponent<Camera>();
            currentDistance = followDistance;
            targetDistance = followDistance;
            currentOffset = freeRoamOffset;
            targetOffset = freeRoamOffset;
        }
        
        private void LateUpdate()
        {
            if (target == null) return;
            
            HandleInput();
            UpdateOffset();
            FollowTarget();
            HandleCollisions();
        }
        
        private void HandleInput()
        {
            if (InputManager.Instance == null) return;
            
            Vector2 lookInput = InputManager.Instance.GetLookInput();
            yaw += lookInput.x * rotationSpeed;
            pitch -= lookInput.y * rotationSpeed;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            
            // Zoom with pinch or scroll
            float scroll = UnityEngine.Input.mousePosition?.scroll.ReadValue().y ?? 0;
            if (scroll != 0)
            {
                targetDistance = Mathf.Clamp(targetDistance - scroll * zoomSpeed * Time.deltaTime, minDistance, maxDistance);
            }
        }
        
        private void UpdateOffset()
        {
            // Smooth offset transitions based on game state
            GameState state = GameManager.Instance.CurrentState;
            
            if (state != lastState)
            {
                switch (state)
                {
                    case GameState.FreeRoam: targetOffset = freeRoamOffset; break;
                    case GameState.Job: targetOffset = jobOffset; break;
                    case GameState.Prison: targetOffset = interiorOffset; break;
                    case GameState.HeistActive: targetOffset = heistOffset; break;
                    default: targetOffset = freeRoamOffset; break;
                }
                lastState = state;
            }
            
            currentOffset = Vector3.Lerp(currentOffset, targetOffset, Time.deltaTime * 5f);
            currentDistance = Mathf.Lerp(currentDistance, targetDistance, Time.deltaTime * 10f);
        }
        
        private void FollowTarget()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 desiredPosition = target.position + rotation * (currentOffset + Vector3.back * currentDistance);
            
            transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * 10f);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, Time.deltaTime * 10f);
        }
        
        private void HandleCollisions()
        {
            if (cam == null) return;
            
            Vector3 direction = (transform.position - target.position).normalized;
            float distance = Vector3.Distance(transform.position, target.position);
            
            if (Physics.SphereCast(target.position + Vector3.up * followHeight, 0.3f, direction, out RaycastHit hit, distance, collisionLayer))
            {
                float newDistance = hit.distance - collisionOffset;
                transform.position = target.position + direction * Mathf.Max(newDistance, minDistance);
            }
        }
        
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            
            // Reset yaw to face target's forward
            if (target != null)
            {
                yaw = target.eulerAngles.y;
                pitch = 15f;
            }
        }
        
        public void SetVehicleMode(bool inVehicle)
        {
            isInVehicle = inVehicle;
            if (inVehicle)
            {
                targetOffset = vehicleOffset;
            }
        }
        
        public void SetCustomOffset(Vector3 offset, float distance)
        {
            targetOffset = offset;
            targetDistance = Mathf.Clamp(distance, minDistance, maxDistance);
        }
        
        public void ResetOffset()
        {
            targetOffset = freeRoamOffset;
            targetDistance = followDistance;
        }
        
        public void Shake(float intensity, float duration)
        {
            StartCoroutine(ShakeCoroutine(intensity, duration));
        }
        
        private System.Collections.IEnumerator ShakeCoroutine(float intensity, float duration)
        {
            Vector3 originalPos = transform.localPosition;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                float x = Random.Range(-1f, 1f) * intensity;
                float y = Random.Range(-1f, 1f) * intensity;
                transform.localPosition = originalPos + new Vector3(x, y, 0);
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            transform.localPosition = originalPos;
        }
    }
}