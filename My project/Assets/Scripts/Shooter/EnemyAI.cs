using UnityEngine;
using UnityEngine.AI;

namespace ShooterGame
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyAI : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 3.8f;
        [SerializeField] private float attackRange = 2.0f;
        [SerializeField] private float attackDamage = 15f;
        [SerializeField] private float attackCooldown = 1.25f;

        private NavMeshAgent agent;
        private Animator animator;
        private EnemyHealth health;
        private Transform playerTransform;
        private PlayerShooterController playerController;
        private float nextAttackTime;

        public void ConfigureCombat(float speed, float range, float damage, float cooldown)
        {
            moveSpeed = speed;
            attackRange = range;
            attackDamage = damage;
            attackCooldown = cooldown;
            if (agent != null)
            {
                agent.speed = moveSpeed;
                agent.stoppingDistance = Mathf.Max(1.0f, attackRange * 0.75f);
            }
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponentInChildren<Animator>();
            health = GetComponent<EnemyHealth>();
        }

        private void Start()
        {
            agent.speed = moveSpeed;
            agent.angularSpeed = 540f;
            agent.acceleration = 20f;
            agent.stoppingDistance = Mathf.Max(1.0f, attackRange * 0.75f);
            FindPlayer();
        }

        private void FindPlayer()
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
                playerController = playerObj.GetComponent<PlayerShooterController>();
            }
        }

        private void Update()
        {
            if (health != null && health.IsDead) return;
            if (ShooterGameManager.Instance != null && ShooterGameManager.Instance.IsGameOver)
            {
                if (agent.isOnNavMesh) agent.isStopped = true;
                if (animator != null) animator.SetFloat("Speed", 0f);
                return;
            }

            if (playerTransform == null)
            {
                FindPlayer();
                if (playerTransform == null) return;
            }

            float dist = Vector3.Distance(transform.position, playerTransform.position);

            if (dist > attackRange)
            {
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                    agent.SetDestination(playerTransform.position);
                }
                if (animator != null)
                {
                    animator.SetFloat("Speed", agent.velocity.magnitude, 0.08f, Time.deltaTime);
                }
            }
            else
            {
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                }
                if (animator != null)
                {
                    animator.SetFloat("Speed", 0f, 0.08f, Time.deltaTime);
                }

                Vector3 lookDir = playerTransform.position - transform.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 12f);
                }

                if (Time.time >= nextAttackTime)
                {
                    nextAttackTime = Time.time + attackCooldown;
                    if (animator != null)
                    {
                        animator.CrossFadeInFixedTime("Attack", 0.1f, 0);
                    }
                    if (playerController != null && !playerController.IsDead)
                    {
                        playerController.TakeDamage(attackDamage);
                        if (AudioManager.Instance != null) AudioManager.Instance.PlayEnemyAttack();
                    }
                }
            }
        }
    }
}
