using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;

namespace NaitikAndNitish.Heist
{
    public class EnemyAI : MonoBehaviour
    {
        public enum EnemyType { Guard, Police, SWAT }
        public enum AIState { Patrol, Investigate, Chase, Combat, Search, Knockout, Dead }
        
        [Header("Enemy Settings")]
        [SerializeField] private EnemyType enemyType = EnemyType.Guard;
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private int meleeDamage = 15;
        [SerializeField] private float detectionRange = 15f;
        [SerializeField] private float attackRange = 2f;
        [SerializeField] private float fieldOfView = 90f;
        [SerializeField] private LayerMask obstacleLayer;
        [SerializeField] private LayerMask playerLayer;
        
        [Header("Patrol")]
        [SerializeField] private List<Transform> patrolPoints = new List<Transform>();
        [SerializeField] private float patrolWaitTime = 3f;
        [SerializeField] private bool randomPatrol = false;
        
        [Header("Combat")]
        [SerializeField] private float shootCooldown = 1f;
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private int scoreValue = 100;
        
        // Components
        private NavMeshAgent agent;
        private Animator animator;
        private NaitikAndNitish.Player.CharacterController target;
        
        // State
        private AIState currentState = AIState.Patrol;
        private int currentHealth;
        private int currentPatrolIndex = 0;
        private float stateTimer = 0f;
        private float shootTimer = 0f;
        private Vector3 lastKnownPlayerPosition;
        private bool isAlerted = false;
        private bool isUnconscious = false;
        
        // Properties
        public bool IsAlive => currentHealth > 0 && !isDead;
        public bool IsUnconscious => isUnconscious;
        public bool IsAlerted => isAlerted;
        public EnemyType Type => enemyType;
        
        private bool isDead = false;
        
        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponentInChildren<Animator>();
            currentHealth = maxHealth;
            
            if (agent != null)
            {
                agent.speed = enemyType == EnemyType.Police ? 4f : 3f;
                agent.acceleration = 8f;
                agent.stoppingDistance = attackRange;
            }
        }
        
        public void Initialize(EnemyType type, List<Transform> points)
        {
            enemyType = type;
            patrolPoints = points ?? new List<Transform>();
            
            if (patrolPoints.Count > 0)
            {
                currentPatrolIndex = UnityEngine.UnityEngine.Random.Range(0, patrolPoints.Count);
                SetDestination(patrolPoints[currentPatrolIndex].position);
            }
        }
        
        private void Update()
        {
            if (isDead || isUnconscious) return;
            
            shootTimer += Time.deltaTime;
            stateTimer += Time.deltaTime;
            
            // Detect player
            DetectPlayer();
            
            // State machine
            switch (currentState)
            {
                case AIState.Patrol:
                    UpdatePatrol();
                    break;
                case AIState.Investigate:
                    UpdateInvestigate();
                    break;
                case AIState.Chase:
                    UpdateChase();
                    break;
                case AIState.Combat:
                    UpdateCombat();
                    break;
                case AIState.Search:
                    UpdateSearch();
                    break;
            }
            
            UpdateAnimator();
        }
        
        private void DetectPlayer()
        {
            if (target == null)
            {
                target = GameManager.Instance?.GetActiveController();
                if (target == null) return;
            }
            
            float dist = Vector3.Distance(transform.position, target.transform.position);
            
            if (dist <= detectionRange)
            {
                // Check line of sight
                Vector3 dirToPlayer = (target.transform.position - transform.position).normalized;
                float angle = Vector3.Angle(transform.forward, dirToPlayer);
                
                if (angle < fieldOfView * 0.5f)
                {
                    // Raycast for obstacles
                    if (!Physics.Raycast(transform.position + Vector3.up * 1.5f, dirToPlayer, dist, obstacleLayer))
                    {
                        // Player detected!
                        if (currentState == AIState.Patrol || currentState == AIState.Search)
                        {
                            Alert();
                        }
                        lastKnownPlayerPosition = target.transform.position;
                    }
                }
                
                // Hear player (if running close)
                if (dist < 5f && target.GetComponent<NaitikAndNitish.Player.CharacterController>().GetType().GetField("isRunning")?.GetValue(target) as bool? == true)
                {
                    if (currentState == AIState.Patrol)
                    {
                        Investigate(target.transform.position);
                    }
                }
            }
        }
        
        private void UpdatePatrol()
        {
            if (patrolPoints.Count == 0) return;
            
            if (!agent.pathPending && agent.remainingDistance < 0.5f)
            {
                stateTimer = 0f;
                currentPatrolIndex = randomPatrol ? UnityEngine.UnityEngine.Random.Range(0, patrolPoints.Count) : (currentPatrolIndex + 1) % patrolPoints.Count;
                Invoke(nameof(ContinuePatrol), patrolWaitTime);
            }
        }
        
        private void ContinuePatrol()
        {
            if (currentState == AIState.Patrol)
            {
                SetDestination(patrolPoints[currentPatrolIndex].position);
            }
        }
        
        private void UpdateInvestigate()
        {
            if (!agent.pathPending && agent.remainingDistance < 1f)
            {
                // Look around
                if (stateTimer > 5f)
                {
                    if (target != null && Vector3.Distance(transform.position, target.transform.position) < detectionRange)
                    {
                        Alert();
                    }
                    else
                    {
                        currentState = AIState.Search;
                        stateTimer = 0f;
                    }
                }
            }
        }
        
        private void UpdateChase()
        {
            if (target != null)
            {
                lastKnownPlayerPosition = target.transform.position;
                SetDestination(lastKnownPlayerPosition);
                
                float dist = Vector3.Distance(transform.position, target.transform.position);
                if (dist <= attackRange)
                {
                    currentState = AIState.Combat;
                }
                else if (dist > detectionRange * 1.5f)
                {
                    // Lost player
                    currentState = AIState.Search;
                    stateTimer = 0f;
                }
            }
        }
        
        private void UpdateCombat()
        {
            if (target == null) { currentState = AIState.Search; return; }
            
            float dist = Vector3.Distance(transform.position, target.transform.position);
            
            // Face target
            Vector3 lookDir = (target.transform.position - transform.position).normalized;
            lookDir.y = 0;
            if (lookDir != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 5f);
            
            if (dist <= attackRange)
            {
                // Attack
                if (shootTimer >= shootCooldown)
                {
                    Attack();
                    shootTimer = 0f;
                }
            }
            else
            {
                // Move closer
                currentState = AIState.Chase;
            }
            
            // Check if target lost
            if (dist > detectionRange * 2f)
            {
                currentState = AIState.Search;
                stateTimer = 0f;
            }
        }
        
        private void UpdateSearch()
        {
            // Search around last known position
            if (stateTimer > 10f)
            {
                // Give up, return to patrol
                isAlerted = false;
                currentState = AIState.Patrol;
                if (patrolPoints.Count > 0)
                {
                    SetDestination(patrolPoints[currentPatrolIndex].position);
                }
            }
        }
        
        private void Attack()
        {
            if (enemyType == EnemyType.Guard)
            {
                // Melee attack
                animator?.SetTrigger("Attack");
                StartCoroutine(MeleeAttackRoutine());
            }
            else
            {
                // Shoot
                animator?.SetTrigger("Shoot");
                Shoot();
            }
        }
        
        private IEnumerator MeleeAttackRoutine()
        {
            yield return new WaitForSeconds(0.5f); // Animation windup
            
            if (target != null && Vector3.Distance(transform.position, target.transform.position) <= attackRange * 1.2f)
            {
                target.GetComponent<NaitikAndNitish.Player.CharacterController>()?.AddStat(StatType.Strength, 0); // Placeholder for damage
                // target.TakeDamage(meleeDamage);
            }
        }
        
        private void Shoot()
        {
            if (bulletPrefab != null && muzzlePoint != null)
            {
                var bullet = Instantiate(bulletPrefab, muzzlePoint.position, muzzlePoint.rotation);
                var rb = bullet.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.velocity = muzzlePoint.forward * 50f;
                }
                Destroy(bullet, 5f);
            }
        }
        
        public void Alert()
        {
            isAlerted = true;
            currentState = AIState.Chase;
            animator?.SetBool("Alerted", true);
            
            // Call nearby allies
            AlertNearby();
        }
        
        public void Investigate(Vector3 position)
        {
            if (currentState == AIState.Patrol)
            {
                currentState = AIState.Investigate;
                lastKnownPlayerPosition = position;
                SetDestination(position);
                stateTimer = 0f;
            }
        }
        
        private void AlertNearby()
        {
            var enemies = Physics.OverlapSphere(transform.position, 20f, LayerMask.GetMask("Enemy"));
            foreach (var e in enemies)
            {
                if (e.TryGetComponent(out EnemyAI ai) && ai != this)
                {
                    ai.Investigate(lastKnownPlayerPosition);
                }
            }
        }
        
        public void TakeDamage(int damage)
        {
            if (isDead || isUnconscious) return;
            
            currentHealth -= damage;
            
            if (currentHealth <= 0)
            {
                Die();
            }
            else
            {
                animator?.SetTrigger("Hit");
                
                if (!isAlerted)
                {
                    Alert();
                }
            }
        }
        
        public void Knockout()
        {
            isUnconscious = true;
            currentState = AIState.Knockout;
            
            if (agent != null) agent.enabled = false;
            GetComponent<Collider>().enabled = false;
            animator?.SetTrigger("Knockout");
            
            // Wake up after time (for guards)
            if (enemyType == EnemyType.Guard)
            {
                Invoke(nameof(WakeUp), 120f); // 2 minutes
            }
        }
        
        private void WakeUp()
        {
            isUnconscious = false;
            currentHealth = maxHealth / 2;
            GetComponent<Collider>().enabled = true;
            if (agent != null) agent.enabled = true;
            currentState = AIState.Patrol;
            animator?.SetTrigger("WakeUp");
        }
        
        private void Die()
        {
            isDead = true;
            currentState = AIState.Dead;
            
            if (agent != null) agent.enabled = false;
            GetComponent<Collider>().enabled = false;
            animator?.SetTrigger("Die");
            
            // Drop loot
            DropLoot();
            
            // Score
            // GameManager.Instance.AddScore(scoreValue);
            
            Destroy(gameObject, 10f);
        }
        
        private void DropLoot()
        {
            // Drop ammo, armor, etc.
        }
        
        public void SetTarget(Transform newTarget)
        {
            target = newTarget.GetComponent<NaitikAndNitish.Player.CharacterController>();
            if (target != null)
            {
                Alert();
            }
        }
        
        private void SetDestination(Vector3 destination)
        {
            if (agent != null && agent.isActiveAndEnabled)
            {
                agent.SetDestination(destination);
            }
        }
        
        private void UpdateAnimator()
        {
            if (animator == null) return;
            
            float speed = agent != null ? agent.velocity.magnitude : 0f;
            animator.SetFloat("Speed", speed);
            animator.SetBool("Alerted", isAlerted);
            animator.SetInteger("State", (int)currentState);
        }
        
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            
            Gizmos.color = Color.red;
            Vector3 leftRay = Quaternion.Euler(0, -fieldOfView * 0.5f, 0) * transform.forward;
            Vector3 rightRay = Quaternion.Euler(0, fieldOfView * 0.5f, 0) * transform.forward;
            Gizmos.DrawRay(transform.position + Vector3.up * 1.5f, leftRay * detectionRange);
            Gizmos.DrawRay(transform.position + Vector3.up * 1.5f, rightRay * detectionRange);
            
            Gizmos.color = Color.green;
            foreach (var point in patrolPoints)
            {
                if (point != null)
                    Gizmos.DrawWireSphere(point.position, 0.5f);
            }
        }
    }
}