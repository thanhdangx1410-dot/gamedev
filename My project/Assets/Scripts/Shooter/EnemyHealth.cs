using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace ShooterGame
{
    public class EnemyHealth : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 60f;
        [SerializeField] private int coinDropAmount = 10;
        [SerializeField] private int coinDropCount = 1;
        [SerializeField] private float destroyDelay = 2.0f;

        private float currentHealth;
        private bool isDead;
        private Animator animator;
        private Renderer[] renderers;

        public bool IsDead => isDead;

        public void ConfigureStats(float hp, int dropAmount, int dropCount)
        {
            maxHealth = hp;
            currentHealth = hp;
            coinDropAmount = dropAmount;
            coinDropCount = Mathf.Max(1, dropCount);
        }

        private void Awake()
        {
            currentHealth = maxHealth;
            animator = GetComponentInChildren<Animator>();
            renderers = GetComponentsInChildren<Renderer>();
        }

        public void TakeDamage(float amount, Vector3 hitDirection = default)
        {
            if (isDead) return;
            currentHealth -= amount;
            StartCoroutine(FlashHit());

            if (hitDirection.sqrMagnitude > 0.001f)
            {
                Vector3 kb = new Vector3(hitDirection.x, 0f, hitDirection.z).normalized * 0.16f;
                NavMeshAgent agent = GetComponent<NavMeshAgent>();
                if (agent != null && agent.enabled && agent.isOnNavMesh)
                {
                    agent.Move(kb);
                }
            }

            if (currentHealth <= 0f)
            {
                currentHealth = 0f;
                Die();
            }
        }

        private IEnumerator FlashHit()
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].material.HasProperty("_BaseColor"))
                {
                    renderers[i].material.SetColor("_BaseColor", new Color(1f, 0.35f, 0.35f, 1f));
                }
            }
            yield return new WaitForSeconds(0.08f);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].material.HasProperty("_BaseColor"))
                {
                    renderers[i].material.SetColor("_BaseColor", Color.white);
                }
            }
        }

        private void Die()
        {
            isDead = true;

            NavMeshAgent agent = GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.isStopped = true;
                agent.enabled = false;
            }

            Collider[] cols = GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++)
            {
                cols[i].enabled = false;
            }

            if (animator != null)
            {
                animator.SetBool("IsDead", true);
                animator.SetTrigger("Death");
            }

            SpawnCoins();

            if (gameObject.name.Contains("MonsterX"))
            {
                GameObject bossFx = Resources.Load<GameObject>("Shooter/VFX/VFX_BossExplosion");
                if (bossFx != null)
                {
                    GameObject fx = Instantiate(bossFx, transform.position + Vector3.up * 1.2f, Quaternion.identity);
                    Destroy(fx, 2.0f);
                }
            }

            if (ShooterGameManager.Instance != null)
            {
                ShooterGameManager.Instance.RegisterEnemyKilled();
            }

            WaveSpawner spawner = FindAnyObjectByType<WaveSpawner>();
            if (spawner != null)
            {
                spawner.NotifyEnemyDied();
            }

            Destroy(gameObject, destroyDelay);
        }

        private void SpawnCoins()
        {
            GameObject coinPrefab = Resources.Load<GameObject>("Shooter/CoinPickup");
            if (coinPrefab == null) return;

            int perCoin = Mathf.Max(1, coinDropAmount / coinDropCount);
            for (int i = 0; i < coinDropCount; i++)
            {
                Vector2 rand = Random.insideUnitCircle * 0.9f;
                Vector3 spawnPos = transform.position + new Vector3(rand.x, 0.65f, rand.y);
                GameObject coinObj = Instantiate(coinPrefab, spawnPos, Quaternion.identity);
                LootCoin loot = coinObj.GetComponent<LootCoin>();
                if (loot == null) loot = coinObj.AddComponent<LootCoin>();
                loot.SetCoinValue(perCoin);
            }
        }
    }
}
