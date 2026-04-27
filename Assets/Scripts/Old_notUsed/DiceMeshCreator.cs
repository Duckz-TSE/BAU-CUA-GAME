using UnityEngine;
using UnityEditor;

public class DiceMeshCreator
{
    [MenuItem("Tools/Create Dice Prefab")]
    static void CreateDice()
    {
        // Create the mesh
        Mesh mesh = CreateDiceMesh();
        
        // Save the mesh as an asset
        string meshPath = "Assets/DiceMesh.asset";
        
        // Delete old mesh if it exists
        if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null)
        {
            AssetDatabase.DeleteAsset(meshPath);
        }
        
        AssetDatabase.CreateAsset(mesh, meshPath);
        AssetDatabase.SaveAssets();
        
        // Create the GameObject
        GameObject dice = new GameObject("Dice");
        
        // Add components
        MeshFilter meshFilter = dice.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = dice.AddComponent<MeshRenderer>();
        BoxCollider boxCollider = dice.AddComponent<BoxCollider>();
        
        // Assign the saved mesh
        meshFilter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        
        // Create placeholder materials
        Material[] materials = new Material[6];
        for (int i = 0; i < 6; i++)
        {
            materials[i] = new Material(Shader.Find("Standard"));
        }
        materials[0].color = Color.magenta; // Shrimp - top
        materials[1].color = Color.red;     // Crab - bottom
        materials[2].color = Color.blue;    // Fish - front
        materials[3].color = Color.yellow;  // Rooster - back
        materials[4].color = Color.green;   // Gourd - right
        materials[5].color = new Color(1f, 0.5f, 0f); // Tiger - left (orange)
        
        meshRenderer.sharedMaterials = materials;
        
        Debug.Log("Dice created with corrected normals! Replace materials and save as prefab.");
        Selection.activeGameObject = dice;
    }
    
    static Mesh CreateDiceMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "DiceMesh";
        
        // Define vertices (4 per face = 24 total)
        // WINDING ORDER MATTERS - counterclockwise when viewed from outside
        Vector3[] vertices = new Vector3[]
        {
            // Top face (Y+) - Shrimp - Index 0-3
            new Vector3(-0.5f, 0.5f, -0.5f),
            new Vector3(-0.5f, 0.5f, 0.5f),
            new Vector3(0.5f, 0.5f, 0.5f),
            new Vector3(0.5f, 0.5f, -0.5f),
            
            // Bottom face (Y-) - Crab - Index 4-7
            new Vector3(-0.5f, -0.5f, -0.5f),
            new Vector3(0.5f, -0.5f, -0.5f),
            new Vector3(0.5f, -0.5f, 0.5f),
            new Vector3(-0.5f, -0.5f, 0.5f),
            
            // Front face (Z+) - Fish - Index 8-11
            new Vector3(-0.5f, -0.5f, 0.5f),
            new Vector3(0.5f, -0.5f, 0.5f),
            new Vector3(0.5f, 0.5f, 0.5f),
            new Vector3(-0.5f, 0.5f, 0.5f),
            
            // Back face (Z-) - Rooster - Index 12-15
            new Vector3(0.5f, -0.5f, -0.5f),
            new Vector3(-0.5f, -0.5f, -0.5f),
            new Vector3(-0.5f, 0.5f, -0.5f),
            new Vector3(0.5f, 0.5f, -0.5f),
            
            // Right face (X+) - Gourd - Index 16-19
            new Vector3(0.5f, -0.5f, 0.5f),
            new Vector3(0.5f, -0.5f, -0.5f),
            new Vector3(0.5f, 0.5f, -0.5f),
            new Vector3(0.5f, 0.5f, 0.5f),
            
            // Left face (X-) - Tiger - Index 20-23
            new Vector3(-0.5f, -0.5f, -0.5f),
            new Vector3(-0.5f, -0.5f, 0.5f),
            new Vector3(-0.5f, 0.5f, 0.5f),
            new Vector3(-0.5f, 0.5f, -0.5f)
        };
        
        // Define UVs
        Vector2[] uvs = new Vector2[24];
        for (int i = 0; i < 6; i++)
        {
            int offset = i * 4;
            uvs[offset] = new Vector2(0, 0);
            uvs[offset + 1] = new Vector2(1, 0);
            uvs[offset + 2] = new Vector2(1, 1);
            uvs[offset + 3] = new Vector2(0, 1);
        }
        
        mesh.vertices = vertices;
        mesh.uv = uvs;
        
        // Create 6 submeshes (one per face)
        mesh.subMeshCount = 6;
        
        // Define triangles - counterclockwise winding from outside
        int[] topTris = new int[] { 0, 1, 2, 0, 2, 3 };
        int[] bottomTris = new int[] { 4, 5, 6, 4, 6, 7 };
        int[] frontTris = new int[] { 8, 9, 10, 8, 10, 11 };
        int[] backTris = new int[] { 12, 13, 14, 12, 14, 15 };
        int[] rightTris = new int[] { 16, 17, 18, 16, 18, 19 };
        int[] leftTris = new int[] { 20, 21, 22, 20, 22, 23 };
        
        mesh.SetTriangles(topTris, 0);    // Shrimp (top)
        mesh.SetTriangles(bottomTris, 1); // Crab (bottom)
        mesh.SetTriangles(frontTris, 2);  // Fish (front)
        mesh.SetTriangles(backTris, 3);   // Rooster (back)
        mesh.SetTriangles(rightTris, 4);  // Gourd (right)
        mesh.SetTriangles(leftTris, 5);   // Tiger (left)
        
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        
        return mesh;
    }
}