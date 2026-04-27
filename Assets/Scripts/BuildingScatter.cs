using UnityEngine;

public class BuildingScatter : MonoBehaviour
{
    [Header("Building Prefabs")]
    public GameObject[] buildingPrefabs;

    [Header("Grid Settings")]
    public int columns = 6;             // buildings across (left to right)
    public int rows = 3;                // rows going deeper (back)
    public float columnSpacing = 6f;    // gap between buildings left/right
    public float rowSpacing = 8f;       // gap between rows going back

    [Header("Scale Randomization")]
    public float minScale = 0.8f;
    public float maxScale = 1.2f;

    [ContextMenu("Scatter Buildings")]
    public void ScatterBuildings()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);

        if (buildingPrefabs == null || buildingPrefabs.Length == 0)
        {
            Debug.LogWarning("BuildingScatter: no prefabs assigned.");
            return;
        }

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                GameObject prefab = buildingPrefabs[Random.Range(0, buildingPrefabs.Length)];

                float x = -columnSpacing * (columns - 1) / 2f + col * columnSpacing;
                float z = row * rowSpacing;
                Vector3 pos = transform.position + new Vector3(x, 0f, z);

                GameObject building = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, transform);
                building.transform.position = pos;
                building.transform.rotation = Quaternion.identity;

                float scale = Random.Range(minScale, maxScale);
                building.transform.localScale = Vector3.one * scale;
            }
        }

        Debug.Log($"BuildingScatter: placed {columns * rows} buildings.");
    }
}
