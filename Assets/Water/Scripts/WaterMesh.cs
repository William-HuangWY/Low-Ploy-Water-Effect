using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace Water {
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]

    public class WaterMesh : MonoBehaviour {
        const int MaxCellsPerSide = 1000;

        [SerializeField] Vector2 size = new Vector2(60f, 60f);          // X, Z width and length, in meters
        [SerializeField] Vector2Int cells = new Vector2Int(200, 200);   // X and Z direction cell counts
        [SerializeField] bool logBuildInfo = true;                      // Log build information when rebuilding
        Mesh mesh;
        bool dirty;

        void OnEnable() {
            Build();
        }

        void OnValidate() {
            // OnValidate only runs in the editor, so we need to mark the mesh as dirty to rebuild it in play mode
            dirty = true;
        }

        void Update() {
            if (dirty) {
                dirty = false;
                Build();
            }
        }

        void Build() {
            if (mesh == null) {
                mesh = new Mesh();
                mesh.name = "WaterMesh (generated)";
            }

            int cellsX = Mathf.Clamp(cells.x, 1, MaxCellsPerSide);
            int cellsZ = Mathf.Clamp(cells.y, 1, MaxCellsPerSide);
            int vertsX = cellsX + 1;
            int vertsZ = cellsZ + 1;
            int vertexCount = vertsX * vertsZ;
            mesh.indexFormat = vertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;

            var vertices = new List<Vector3>(vertexCount);
            var uvs = new List<Vector2>(vertexCount);
            for (int z = 0; z < vertsZ; z++) {
                for (int x = 0; x < vertsX; x++) {
                    float u = (float)x / cellsX;
                    float v = (float)z / cellsZ;
                    vertices.Add(new Vector3((u - 0.5f) * size.x, 0f, (v - 0.5f) * size.y));
                    uvs.Add(new Vector2(u, v));
                }
            }

            var triangles = new int[cellsX * cellsZ * 6];
            int t = 0;
            for (int z = 0; z < cellsZ; z++) {
                for (int x = 0; x < cellsX; x++) {
                    int bottomLeft = z * vertsX + x;
                    int bottomRight = bottomLeft + 1;
                    int topLeft = bottomLeft + vertsX;
                    int topRight = topLeft + 1;

                    // Clockwise winding order for front face (upwards)
                    triangles[t++] = bottomLeft;
                    triangles[t++] = topLeft;
                    triangles[t++] = bottomRight;

                    triangles[t++] = bottomRight;
                    triangles[t++] = topLeft;
                    triangles[t++] = topRight;
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0, true, 0);
            mesh.RecalculateNormals();
            var tangents = new Vector4[vertexCount];
            for (int i = 0; i < vertexCount; i++) tangents[i] = new Vector4(1f, 0f, 0f, -1f);
            mesh.tangents = tangents;
            GetComponent<MeshFilter>().sharedMesh = mesh;
            if (logBuildInfo) Debug.Log($"WaterMesh: {cellsX} x {cellsZ} cells, {vertexCount} vertices, index format {mesh.indexFormat}", this);
        }
    }

}
