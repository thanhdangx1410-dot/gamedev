using System.Collections.Generic;
using UnityEngine;

public class RoadsideScenery : MonoBehaviour
{
    [Header("Fantasy Landscape Bounds")]
    public float mapHalfSize = 82f;
    public float safeCenterRadius = 11f;
    public float groundTopY = 0.5f;
    public int buildingCount = 12;
    public int treeCount = 85;
    public int propCount = 130;

    [Header("Fantasy Prefabs")]
    public GameObject[] buildingPrefabs;
    public GameObject[] treePrefabs;
    public GameObject[] naturePropPrefabs;

    private Transform sceneryContainer;
    private readonly List<GameObject> spawnedProps = new List<GameObject>();
    private readonly List<Vector3> occupiedSpots = new List<Vector3>();

    void Start()
    {
        GameObject containerObj = new GameObject("FantasyLandscapeScenery");
        sceneryContainer = containerObj.transform;

        SpawnBuildings();
        SpawnBatch(treePrefabs, treeCount, "FantasyTree", 0.9f, 1.3f, true);
        SpawnBatch(naturePropPrefabs, propCount, "FantasyProp", 0.9f, 1.25f, false);
    }

    void SpawnBuildings()
    {
        if (buildingPrefabs == null || buildingPrefabs.Length == 0) return;

        for (int i = 0; i < buildingCount; i++)
        {
            GameObject chosen = buildingPrefabs[i % buildingPrefabs.Length];
            if (chosen == null) continue;

            float angle = ((float)i / buildingCount) * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
            float radius = Random.Range(24f, 68f);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, groundTopY, Mathf.Sin(angle) * radius);

            GameObject building = Instantiate(chosen, pos, chosen.transform.rotation, sceneryContainer);
            building.name = "FantasyBuilding_" + i + "_" + chosen.name;

            Vector3 lookDir = new Vector3(-pos.x, 0f, -pos.z);
            if (lookDir.sqrMagnitude > 0.01f)
            {
                Quaternion facing = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                building.transform.rotation = facing * chosen.transform.rotation;
            }

            EnsureSolidCollider(building, false);
            AlignBottomToGround(building);
            occupiedSpots.Add(pos);
            spawnedProps.Add(building);
        }
    }

    void SpawnBatch(GameObject[] prefabs, int count, string prefix, float minScale, float maxScale, bool isTree)
    {
        if (prefabs == null || prefabs.Length == 0) return;

        for (int i = 0; i < count; i++)
        {
            GameObject chosen = prefabs[Random.Range(0, prefabs.Length)];
            if (chosen == null) continue;

            Vector3 pos = GetRandomMapPosition();
            GameObject instance = Instantiate(chosen, pos, chosen.transform.rotation, sceneryContainer);
            instance.name = prefix + "_" + i + "_" + chosen.name;
            instance.transform.Rotate(0f, Random.Range(0f, 360f), 0f, Space.World);
            instance.transform.localScale *= Random.Range(minScale, maxScale);

            string lowerName = chosen.name.ToLower();
            bool isSolidRock = lowerName.Contains("rock") || lowerName.Contains("stone");

            if (isSolidRock)
            {
                EnsureSolidCollider(instance, false);
            }
            else
            {
                Collider[] cols = instance.GetComponentsInChildren<Collider>(true);
                for (int c = 0; c < cols.Length; c++)
                {
                    Destroy(cols[c]);
                }

                if (isTree)
                {
                    CapsuleCollider trunkCol = instance.AddComponent<CapsuleCollider>();
                    trunkCol.radius = 0.4f;
                    trunkCol.height = 3.5f;
                    trunkCol.center = new Vector3(0f, 1.75f, 0f);
                }
            }

            AlignBottomToGround(instance);
            spawnedProps.Add(instance);
        }
    }

    void EnsureSolidCollider(GameObject obj, bool isTree)
    {
        Collider[] cols = obj.GetComponentsInChildren<Collider>(true);
        for (int c = 0; c < cols.Length; c++)
        {
            cols[c].isTrigger = false;
        }
        if (cols.Length == 0 && !isTree)
        {
            BoxCollider box = obj.AddComponent<BoxCollider>();
            Bounds b = CalculateBounds(obj);
            box.center = obj.transform.InverseTransformPoint(b.center);
            box.size = b.size;
        }
    }

    Vector3 GetRandomMapPosition()
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            float x = Random.Range(-mapHalfSize, mapHalfSize);
            float z = Random.Range(-mapHalfSize, mapHalfSize);
            if (x * x + z * z < safeCenterRadius * safeCenterRadius) continue;

            bool nearBuilding = false;
            for (int b = 0; b < occupiedSpots.Count; b++)
            {
                if ((new Vector2(x - occupiedSpots[b].x, z - occupiedSpots[b].z)).sqrMagnitude < 100f)
                {
                    nearBuilding = true;
                    break;
                }
            }
            if (!nearBuilding)
            {
                return new Vector3(x, groundTopY, z);
            }
        }
        return new Vector3(safeCenterRadius + 3f, groundTopY, safeCenterRadius + 3f);
    }

    Bounds CalculateBounds(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(obj.transform.position, Vector3.one);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    void AlignBottomToGround(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        Bounds bounds = CalculateBounds(obj);
        float yShift = groundTopY - bounds.min.y;
        obj.transform.position += new Vector3(0f, yShift, 0f);
    }

    void OnDestroy()
    {
        if (sceneryContainer != null)
        {
            Destroy(sceneryContainer.gameObject);
        }
    }
}
