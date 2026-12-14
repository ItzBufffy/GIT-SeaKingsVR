using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SubdividedOceanMesh : MonoBehaviour
{
    [Header("Grid Resolution & Size")]
    [Range(10, 250)] public int subdivisions = 150;
    public float oceanSize = 250f;

    void Awake()
    {
        GenerateMesh();
    }

    [ContextMenu("Generate Ocean Mesh Now")]
    public void GenerateMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "SeaKings_SubdividedOcean";

        int vertCountPerSide = subdivisions + 1;
        Vector3[] vertices = new Vector3[vertCountPerSide * vertCountPerSide];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[subdivisions * subdivisions * 6];

        float halfSize = oceanSize * 0.5f;
        float step = oceanSize / subdivisions;

        for (int z = 0, i = 0; z < vertCountPerSide; z++)
        {
            for (int x = 0; x < vertCountPerSide; x++, i++)
            {
                float posX = -halfSize + (x * step);
                float posZ = -halfSize + (z * step);
                vertices[i] = new Vector3(posX, 0f, posZ);
                uvs[i] = new Vector2((float)x / subdivisions, (float)z / subdivisions);
            }
        }

        for (int z = 0, ti = 0, vi = 0; z < subdivisions; z++, vi++)
        {
            for (int x = 0; x < subdivisions; x++, ti += 6, vi++)
            {
                triangles[ti] = vi;
                triangles[ti + 1] = vi + vertCountPerSide;
                triangles[ti + 2] = vi + 1;

                triangles[ti + 3] = vi + 1;
                triangles[ti + 4] = vi + vertCountPerSide;
                triangles[ti + 5] = vi + vertCountPerSide + 1;
            }
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
    }
}
