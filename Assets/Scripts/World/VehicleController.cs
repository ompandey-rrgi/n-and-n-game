using UnityEngine;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;

namespace NaitikAndNitish.World
{
    public class VehicleController : MonoBehaviour
    {
        public enum VehicleType { Taxi, Boat, Car, Motorcycle }
        
        [Header("Vehicle Settings")]
        [SerializeField] private VehicleType vehicleType = VehicleType.Taxi;
        [SerializeField] private float maxSpeed = 30f;
        [SerializeField] private float acceleration = 10f;
        [SerializeField] private float turnSpeed = 90f;
        [SerializeField] private float brakeForce = 20f;
        [SerializeField] private Transform centerOfMass;
        
        [Header("Entry/Exit")]
        [SerializeField] private Transform driverEntryPoint;
        [SerializeField] private Transform driverExitPoint;
        [SerializeField] private Transform passengerEntryPoint;
        [SerializeField] private Transform passengerExitPoint;
        
        [Header("Visual")]
        [SerializeField] private GameObject driverModel;
        [SerializeField] private ParticleSystem[] wheelParticles;
        [SerializeField] private AudioSource engineAudio;
        [SerializeField] private AudioClip engineStartClip;
        [SerializeField] private AudioClip engineLoopClip;
        [SerializeField] private AudioClip engineStopClip;
        
        // Components
        private Rigidbody rb;
        private NaitikAndNitish.Player.CharacterController currentDriver;
        private bool isEngineRunning = false;
        
        // Input
        private float throttleInput = 0f;
        private float steerInput = 0f;
        private bool brakeInput = false;
        private bool exitPressed = false;
        
        public static VehicleController SpawnTaxi(Vector3 position)
        {
            // Load taxi prefab from Resources or Addressables
            var prefab = Resources.Load<GameObject>("Vehicles/Taxi");
            if (prefab != null)
            {
                var taxi = Instantiate(prefab, position, Quaternion.identity);
                return taxi.GetComponent<VehicleController>();
            }
            return null;
        }
        
        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (rb != null && centerOfMass != null)
                rb.centerOfMass = centerOfMass.localPosition;
            
            // Setup colliders for entry detection
            var entryCollider = gameObject.AddComponent<BoxCollider>();
            entryCollider.isTrigger = true;
            entryCollider.size = new Vector3(3f, 2f, 5f);
            entryCollider.center = Vector3.up;
        }
        
        private void Update()
        {
            if (currentDriver != null)
            {
                HandleDriverInput();
                UpdateEngineAudio();
            }
        }
        
        private void FixedUpdate()
        {
            if (currentDriver != null && isEngineRunning)
            {
                ApplyPhysics();
            }
        }
        
        public void EnterVehicle(NaitikAndNitish.Player.CharacterController driver)
        {
            currentDriver = driver;
            driver.gameObject.SetActive(false);
            
            if (driverModel != null) driverModel.SetActive(true);
            
            // Position driver
            if (driverEntryPoint != null)
            {
                driver.transform.position = driverEntryPoint.position;
                driver.transform.rotation = driverEntryPoint.rotation;
            }
            
            StartEngine();
            
            GameManager.Instance.UIManager.ShowNotification($"Entered {vehicleType}", 1f);
        }
        
        public void ExitVehicle(NaitikAndNitish.Player.CharacterController driver)
        {
            StopEngine();
            
            if (driverModel != null) driverModel.SetActive(false);
            
            driver.gameObject.SetActive(true);
            
            if (driverExitPoint != null)
            {
                driver.TeleportTo(driverExitPoint.position, driverExitPoint.rotation);
            }
            else
            {
                driver.TeleportTo(transform.position + transform.right * 2f, transform.rotation);
            }
            
            currentDriver = null;
            
            GameManager.Instance.UIManager.ShowNotification($"Exited {vehicleType}", 1f);
        }
        
        private void StartEngine()
        {
            isEngineRunning = true;
            
            if (engineAudio != null && engineStartClip != null)
            {
                engineAudio.PlayOneShot(engineStartClip);
                engineAudio.clip = engineLoopClip;
                engineAudio.loop = true;
                engineAudio.PlayDelayed(engineStartClip.length);
            }
        }
        
        private void StopEngine()
        {
            isEngineRunning = false;
            
            if (engineAudio != null)
            {
                engineAudio.Stop();
                if (engineStopClip != null)
                    engineAudio.PlayOneShot(engineStopClip);
            }
        }
        
        private void HandleDriverInput()
        {
            // Get input from InputManager
            throttleInput = InputManager.Instance?.GetMoveInput().y ?? 0f;
            steerInput = InputManager.Instance?.GetMoveInput().x ?? 0f;
            brakeInput = InputManager.Instance?.IsCrouching() ?? false; // Use crouch as brake
            exitPressed = InputManager.Instance?.IsInteractPressed() ?? false;
            
            if (exitPressed)
            {
                ExitVehicle(currentDriver);
            }
        }
        
        private void ApplyPhysics()
        {
            if (rb == null) return;
            
            // Forward/backward
            Vector3 forwardForce = transform.forward * throttleInput * acceleration * rb.mass;
            rb.AddForce(forwardForce);
            
            // Steering
            if (Mathf.Abs(steerInput) > 0.1f && rb.velocity.magnitude > 1f)
            {
                float turnAmount = steerInput * turnSpeed * Time.fixedDeltaTime;
                Quaternion turnRotation = Quaternion.Euler(0f, turnAmount, 0f);
                rb.MoveRotation(rb.rotation * turnRotation);
            }
            
            // Braking
            if (brakeInput)
            {
                Vector3 brakeForceVec = -rb.velocity.normalized * brakeForce * rb.mass;
                rb.AddForce(brakeForceVec);
            }
            
            // Speed limit
            Vector3 flatVel = rb.velocity;
            flatVel.y = 0;
            if (flatVel.magnitude > maxSpeed)
            {
                rb.velocity = flatVel.normalized * maxSpeed + Vector3.up * rb.velocity.y;
            }
            
            // Wheel particles
            UpdateWheelParticles();
        }
        
        private void UpdateWheelParticles()
        {
            bool isMoving = rb.velocity.magnitude > 2f;
            
            foreach (var ps in wheelParticles)
            {
                if (ps != null)
                {
                    var emission = ps.emission;
                    emission.enabled = isMoving && throttleInput > 0.1f;
                }
            }
        }
        
        private void UpdateEngineAudio()
        {
            if (engineAudio != null && engineAudio.isPlaying)
            {
                float speedRatio = rb.velocity.magnitude / maxSpeed;
                engineAudio.pitch = 0.8f + speedRatio * 0.6f;
                engineAudio.volume = 0.3f + speedRatio * 0.4f;
            }
        }
        
        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<NaitikAndNitish.Player.CharacterController>() != null && currentDriver == null)
            {
                // Show enter prompt
                var interactable = GetComponent<Interactable>();
                if (interactable != null)
                {
                    interactable.OnPlayerEnterRange(other.GetComponent<NaitikAndNitish.Player.CharacterController>());
                }
            }
        }
        
        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponent<NaitikAndNitish.Player.CharacterController>() != null)
            {
                var interactable = GetComponent<Interactable>();
                if (interactable != null)
                {
                    interactable.OnPlayerExitRange(other.GetComponent<NaitikAndNitish.Player.CharacterController>());
                }
            }
        }
        
        // Boat-specific
        public void SetBoatMode(bool isBoat)
        {
            if (isBoat)
            {
                rb.useGravity = false;
                rb.drag = 2f;
                rb.angularDrag = 5f;
            }
            else
            {
                rb.useGravity = true;
                rb.drag = 0.1f;
                rb.angularDrag = 0.05f;
            }
        }
    }
}