using UnityEngine;

public class EndlessRoad : MonoBehaviour
{
    [Header("Fantasy Landscape Terrain")]
    public float mapSize = 200f;
    public float playableFlatRadius = 85f;
    public float outerHillHeight = 14f;
    public float groundTopY = 0.5f;
    public Material terrainMaterial;
    public TerrainLayer[] terrainLayers;

    private GameObject generatedTerrainObj;

    void Start()
    {
        BuildTerrainMap();

        if (GetComponent<RoadsideScenery>() == null)
        {
            gameObject.AddComponent<RoadsideScenery>();
        }
    }

    void BuildTerrainMap()
    {
        if (terrainLayers == null || terrainLayers.Length == 0)
        {
            return;
        }

        MeshRenderer groundMr = GetComponent<MeshRenderer>();
        if (groundMr != null)
        {
            groundMr.enabled = false;
        }

        TerrainData terrainData = new TerrainData();
        int res = 129;
        terrainData.heightmapResolution = res;
        terrainData.size = new Vector3(mapSize, outerHillHeight, mapSize);
        terrainData.terrainLayers = terrainLayers;

        float[,] heights = new float[res, res];
        float half = mapSize * 0.5f;

        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                float worldX = ((float)x / (res - 1)) * mapSize - half;
                float worldZ = ((float)z / (res - 1)) * mapSize - half;
                float edgeDist = Mathf.Max(Mathf.Abs(worldX), Mathf.Abs(worldZ));

                if (edgeDist <= playableFlatRadius)
                {
                    heights[z, x] = 0f;
                }
                else
                {
                    float t = Mathf.Clamp01((edgeDist - playableFlatRadius) / (half - playableFlatRadius));
                    float noise = Mathf.PerlinNoise((worldX + 200f) * 0.05f, (worldZ + 200f) * 0.05f);
                    heights[z, x] = t * t * (0.4f + 0.6f * noise);
                }
            }
        }
        terrainData.SetHeights(0, 0, heights);

        int alphaRes = 128;
        terrainData.alphamapResolution = alphaRes;
        int layerCount = terrainLayers.Length;
        float[,,] alphamaps = new float[alphaRes, alphaRes, layerCount];

        for (int z = 0; z < alphaRes; z++)
        {
            for (int x = 0; x < alphaRes; x++)
            {
                float worldX = ((float)x / (alphaRes - 1)) * mapSize - half;
                float worldZ = ((float)z / (alphaRes - 1)) * mapSize - half;
                float edgeDist = Mathf.Max(Mathf.Abs(worldX), Mathf.Abs(worldZ));

                float pathCenter = Mathf.Sin(worldZ * 0.055f) * 14f;
                float distToPath = Mathf.Abs(worldX - pathCenter);
                float crossPath = Mathf.Abs(worldZ - Mathf.Sin(worldX * 0.05f) * 10f);
                float minPathDist = Mathf.Min(distToPath, crossPath);

                float nx = (float)x / alphaRes * 8f;
                float nz = (float)z / alphaRes * 8f;
                float n1 = Mathf.PerlinNoise(nx, nz);

                float grassWeight = 1f;
                float roadWeight = 0f;
                float stonesWeight = 0f;
                float rockWeight = 0f;

                if (minPathDist < 4.5f)
                {
                    float blend = 1f - Mathf.Clamp01((minPathDist - 2.2f) / 2.3f);
                    roadWeight = blend * 0.75f;
                    stonesWeight = blend * 0.25f;
                    grassWeight = 1f - roadWeight - stonesWeight;
                }
                else if (edgeDist > playableFlatRadius)
                {
                    rockWeight = Mathf.Clamp01((edgeDist - playableFlatRadius) / 12f);
                    grassWeight = 1f - rockWeight;
                }
                else if (n1 > 0.65f)
                {
                    stonesWeight = Mathf.Clamp01((n1 - 0.65f) * 2.0f) * 0.45f;
                    grassWeight = 1f - stonesWeight;
                }

                if (layerCount >= 4)
                {
                    alphamaps[z, x, 0] = grassWeight;
                    alphamaps[z, x, 1] = roadWeight;
                    alphamaps[z, x, 2] = stonesWeight;
                    alphamaps[z, x, 3] = rockWeight;
                }
                else if (layerCount == 3)
                {
                    alphamaps[z, x, 0] = grassWeight + rockWeight;
                    alphamaps[z, x, 1] = roadWeight;
                    alphamaps[z, x, 2] = stonesWeight;
                }
                else
                {
                    alphamaps[z, x, 0] = 1f;
                }
            }
        }
        terrainData.SetAlphamaps(0, 0, alphamaps);

        generatedTerrainObj = Terrain.CreateTerrainGameObject(terrainData);
        generatedTerrainObj.name = "FantasyTerrain";
        generatedTerrainObj.transform.position = new Vector3(-half, groundTopY, -half);

        Terrain terrain = generatedTerrainObj.GetComponent<Terrain>();
        if (terrain != null && terrainMaterial != null)
        {
            terrain.materialTemplate = terrainMaterial;
        }
    }

    void OnDestroy()
    {
        if (generatedTerrainObj != null)
        {
            Destroy(generatedTerrainObj);
        }
    }
}
