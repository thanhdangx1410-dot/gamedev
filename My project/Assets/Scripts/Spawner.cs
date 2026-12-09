using System.Collections.Generic;
using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Header("Target & Prefabs")]
    public Transform player;
    public GameObject obstaclePrefab;
    public GameObject[] obstaclePrefabs;
    public GameObject coinPrefab;
    public GameObject xpGemPrefab;

    [Header("Square Map Spawn Settings")]
    public float mapHalfSize = 80f;
    public float minSpawnDistanceFromPlayer = 10f;
    public float maxSpawnDistanceFromPlayer = 36f;
    public float itemSpacing = 2.0f;
    public int maxActiveItems = 70;
    [Range(0f, 1f)]
    public float coinChance = 0.35f;
    [Range(0f, 1f)]
    public float xpGemChance = 0.35f;

    [Header("Height & Size Adjustment")]
    public float groundTopY = 0.5f;
    public float coinY = 1.2f;
    public float xpGemY = 1.15f;
    public float minObstacleSize = 1.35f;

    private float spawnTimer;
    private int obstacleCounter = 0;
    private readonly List<GameObject> activeItems = new List<GameObject>();

    void Start()
    {
        if (player == null)
        {
            PlayerMovement pm = Object.FindAnyObjectByType<PlayerMovement>();
            if (pm != null) player = pm.transform;
        }

        for (int i = 0; i < 18; i++)
        {
            SpawnItemAroundPlayer();
        }
    }

    void Update()
    {
        if (player == null) return;
        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;

        CleanupNullItems();

        spawnTimer += Time.deltaTime;
        float interval = Mathf.Max(0.4f, itemSpacing * 0.25f);
        if (spawnTimer >= interval && activeItems.Count < maxActiveItems)
        {
            spawnTimer = 0f;
            SpawnItemAroundPlayer();
        }
    }

    void SpawnItemAroundPlayer()
    {
        if (player == null) return;

        Vector2 dir = Random.insideUnitCircle.normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
        float dist = Random.Range(minSpawnDistanceFromPlayer, maxSpawnDistanceFromPlayer);
        Vector3 basePos = new Vector3(
            Mathf.Clamp(player.position.x + dir.x * dist, -mapHalfSize, mapHalfSize),
            groundTopY,
            Mathf.Clamp(player.position.z + dir.y * dist, -mapHalfSize, mapHalfSize)
        );

        if (Vector3.Distance(new Vector3(basePos.x, 0f, basePos.z), new Vector3(player.position.x, 0f, player.position.z)) < 6f)
        {
            return;
        }

        float roll = Random.value;

        if (roll < xpGemChance && xpGemPrefab != null)
        {
            Vector3 spawnPos = new Vector3(basePos.x, xpGemY, basePos.z);
            GameObject gem = Instantiate(xpGemPrefab, spawnPos, Quaternion.identity);
            activeItems.Add(gem);
        }
        else if (roll < xpGemChance + coinChance && coinPrefab != null)
        {
            Vector3 spawnPos = new Vector3(basePos.x, coinY, basePos.z);
            GameObject coin = Instantiate(coinPrefab, spawnPos, Quaternion.identity);
            activeItems.Add(coin);
        }
        else
        {
            GameObject obstacle = SpawnObstacle(basePos);
            if (obstacle != null)
            {
                activeItems.Add(obstacle);
            }
        }
    }

    GameObject SpawnObstacle(Vector3 pos)
    {
        GameObject chosen = null;
        if (obstaclePrefabs != null && obstaclePrefabs.Length > 0)
        {
            chosen = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
        }

        if (chosen == null)
        {
            chosen = obstaclePrefab;
        }

        if (chosen == null)
        {
            return null;
        }

        GameObject obs = Instantiate(chosen, pos, chosen.transform.rotation);
        obs.transform.Rotate(0f, Random.Range(0f, 360f), 0f, Space.World);
        obstacleCounter++;
        obs.name = "Obstacle_" + obstacleCounter + "_" + chosen.name;

        Renderer[] renderers = obs.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }

            float maxDim = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (maxDim > 0.001f && maxDim < minObstacleSize)
            {
                obs.transform.localScale *= (minObstacleSize / maxDim);
            }

            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }
            obs.transform.position += new Vector3(0f, groundTopY - b.min.y, 0f);
        }

        Collider existingCol = obs.GetComponentInChildren<Collider>();
        if (existingCol == null)
        {
            BoxCollider box = obs.AddComponent<BoxCollider>();
            box.size = new Vector3(1.2f, 1.2f, 1.2f);
            box.center = new Vector3(0f, 0.6f, 0f);
        }

        return obs;
    }

    void CleanupNullItems()
    {
        for (int i = activeItems.Count - 1; i >= 0; i--)
        {
            if (activeItems[i] == null)
            {
                activeItems.RemoveAt(i);
            }
        }
    }
}
