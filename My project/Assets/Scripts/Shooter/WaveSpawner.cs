using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ShooterGame
{
    public class WaveSpawner : MonoBehaviour
    {
        [SerializeField] private float minSpawnRadius = 18f;
        [SerializeField] private float maxSpawnRadius = 35f;
        [SerializeField] private float spawnIntervalSeconds = 5.0f;
        [SerializeField] private int baseSpawnCount = 3;
        [SerializeField] private int maxAliveEnemies = 45;

        private float elapsedTime;
        private int waveTick;
        private Transform playerTransform;
        private readonly List<GameObject> activeEnemies = new List<GameObject>();

        public float ElapsedTime => elapsedTime;
        public int CurrentWave => Mathf.Max(1, waveTick);
        public int AliveEnemies
        {
            get
            {
                PruneDeadEnemies();
                return activeEnemies.Count;
            }
        }

        private void Start()
        {
            EnsureNavMeshReady();
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
            StartCoroutine(SurvivalSpawnLoop());
        }

        private void Update()
        {
            if (ShooterGameManager.Instance != null && (ShooterGameManager.Instance.IsPaused || ShooterGameManager.Instance.IsGameOver))
            {
                return;
            }

            elapsedTime += Time.deltaTime;
            if (ShooterHUD.Instance != null)
            {
                ShooterHUD.Instance.UpdateSurvivalTime(elapsedTime);
            }
            if (ShooterGameManager.Instance != null)
            {
                ShooterGameManager.Instance.UpdateSurvivalTime(elapsedTime);
            }
        }

        public void NotifyEnemyDied()
        {
            PruneDeadEnemies();
        }

        private void PruneDeadEnemies()
        {
            for (int i = activeEnemies.Count - 1; i >= 0; i--)
            {
                GameObject go = activeEnemies[i];
                if (go == null)
                {
                    activeEnemies.RemoveAt(i);
                    continue;
                }
                EnemyHealth eh = go.GetComponent<EnemyHealth>();
                if (eh != null && eh.IsDead)
                {
                    activeEnemies.RemoveAt(i);
                }
            }
        }

        private void EnsureNavMeshReady()
        {
            NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
            if (tri.vertices != null && tri.vertices.Length > 0) return;

            System.Type surfaceType = System.Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
            if (surfaceType == null) return;

            UnityEngine.Object surface = FindAnyObjectByType(surfaceType);
            if (surface != null)
            {
                System.Reflection.MethodInfo buildMethod = surfaceType.GetMethod("BuildNavMesh");
                if (buildMethod != null)
                {
                    buildMethod.Invoke(surface, null);
                }
            }
        }

        private IEnumerator SurvivalSpawnLoop()
        {
            yield return new WaitForSeconds(1.2f);

            while (true)
            {
                if (ShooterGameManager.Instance != null && ShooterGameManager.Instance.IsGameOver)
                {
                    yield break;
                }

                waveTick++;
                if (ShooterHUD.Instance != null)
                {
                    ShooterHUD.Instance.UpdateWave(waveTick);
                }

                PruneDeadEnemies();
                int count = baseSpawnCount + Mathf.FloorToInt(elapsedTime / 60f);
                int availableSlots = Mathf.Max(0, maxAliveEnemies - activeEnemies.Count);
                int toSpawn = Mathf.Min(count, availableSlots);

                for (int i = 0; i < toSpawn; i++)
                {
                    bool forceBoss = (waveTick % 3 == 0) && (i == 0);
                    SpawnSingleEnemy(forceBoss);
                }

                float waitSec = GameSettingsManager.Instance != null
                    ? GameSettingsManager.Instance.GetSpawnInterval()
                    : spawnIntervalSeconds;
                yield return new WaitForSeconds(waitSec);
            }
        }

        private void SpawnSingleEnemy(bool forceBoss)
        {
            if (playerTransform == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }

            Vector3 center = playerTransform != null ? playerTransform.position : Vector3.zero;
            Vector3 spawnPos = center;
            bool foundValid = false;

            for (int attempt = 0; attempt < 20; attempt++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float radius = Random.Range(minSpawnRadius, maxSpawnRadius);
                Vector3 candidate = center + new Vector3(Mathf.Cos(angle) * radius, 2.0f, Mathf.Sin(angle) * radius);
                candidate.x = Mathf.Clamp(candidate.x, -86f, 86f);
                candidate.z = Mathf.Clamp(candidate.z, -86f, 86f);

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 12f, NavMesh.AllAreas))
                {
                    spawnPos = hit.position;
                    foundValid = true;
                    break;
                }
            }

            if (!foundValid)
            {
                if (NavMesh.SamplePosition(center, out NavMeshHit fallbackHit, 40f, NavMesh.AllAreas))
                {
                    spawnPos = fallbackHit.position;
                    foundValid = true;
                }
            }

            if (!foundValid) return;

            int minute = Mathf.FloorToInt(elapsedTime / 60f);
            string prefabPath;
            float hp;
            float speed;
            float dmg;
            float attackRange;
            int dropCoins;
            int dropCount;

            float roll = Random.value;
            if (forceBoss || roll > 0.82f)
            {
                prefabPath = "Shooter/Enemies/Enemy_MonsterX";
                hp = 280f + minute * 50f;
                speed = 3.3f + Mathf.Min(1.0f, minute * 0.12f);
                dmg = 28f + minute * 4f;
                attackRange = 2.6f;
                dropCoins = 40;
                dropCount = 4;
            }
            else if (roll > 0.50f)
            {
                prefabPath = "Shooter/Enemies/Enemy_Mutant7";
                hp = 120f + minute * 25f;
                speed = 4.0f + Mathf.Min(1.2f, minute * 0.14f);
                dmg = 18f + minute * 2.5f;
                attackRange = 2.2f;
                dropCoins = 20;
                dropCount = 2;
            }
            else
            {
                prefabPath = "Shooter/Enemies/Enemy_Mons6";
                hp = 55f + minute * 12f;
                speed = 4.8f + Mathf.Min(1.5f, minute * 0.15f);
                dmg = 12f + minute * 1.5f;
                attackRange = 1.9f;
                dropCoins = 10;
                dropCount = 1;
            }

            GameObject prefab = Resources.Load<GameObject>(prefabPath);
            if (prefab == null) return;

            GameObject enemy = Instantiate(prefab, spawnPos, Quaternion.identity);
            NavMeshAgent agent = enemy.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.Warp(spawnPos);
            }

            float diffMult = GameSettingsManager.Instance != null
                ? GameSettingsManager.Instance.GetEnemyStatMultiplier()
                : 1.0f;

            EnemyHealth eh = enemy.GetComponent<EnemyHealth>();
            if (eh == null) eh = enemy.AddComponent<EnemyHealth>();
            eh.ConfigureStats(hp * diffMult, dropCoins, dropCount);

            EnemyAI ai = enemy.GetComponent<EnemyAI>();
            if (ai == null) ai = enemy.AddComponent<EnemyAI>();
            ai.ConfigureCombat(speed, attackRange, dmg * diffMult, 1.2f);

            activeEnemies.Add(enemy);
        }
    }
}
