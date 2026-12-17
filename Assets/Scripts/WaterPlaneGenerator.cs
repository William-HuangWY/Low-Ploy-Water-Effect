using System.Collections.Generic;
using UnityEngine;

public class WaterPlaneGenerator : MonoBehaviour
{
    public float size = 1;
    public int gridSize = 16;

    private MeshFilter meshFilter;

    void Awake() {
        meshFilter = GetComponent<MeshFilter>();
        meshFilter.mesh = GenerateMesh();
    }

    private Mesh GenerateMesh() {
        Mesh mesh = new Mesh();
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        for (int i = 0; i <= gridSize; ++i) {
            for (int j = 0; j <= gridSize; ++j) {
                vertices.Add(new Vector3(-size * 0.5f + size * ((float)i / gridSize), 0, -size * 0.5f + size * ((float)j / gridSize)));
                uvs.Add(new Vector2((float)i / gridSize, (float)j / gridSize));
            }
        }

        var triangles = new List<int>();
        var vertexCount = gridSize + 1;
        for (int i = 0; i < gridSize; ++i) {
            for (int j = 0; j < gridSize; ++j) {
                int index = i * vertexCount + j;

                triangles.AddRange(new int[] {
                    index + vertexCount + 1,
                    index + vertexCount,
                    index,

                    index,
                    index + 1,
                    index + vertexCount + 1
                });
            }
        }

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }
}
