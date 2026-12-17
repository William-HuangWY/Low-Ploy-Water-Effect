using UnityEngine;

public class WaterVertexNoise : MonoBehaviour
{
    public float noisePower = 3;
    public float noiseScale = 1;
    public float timeScale = 1;

    private float offsetX;
    private float offsetY;
    
    private MeshFilter meshFilter;
    private Mesh mesh;

    private Vector3[] originalVertices;
    private Vector3[] vertices;

    void Start() {
        meshFilter = GetComponent<MeshFilter>();
        mesh = meshFilter.mesh;
        mesh.MarkDynamic();

        originalVertices = mesh.vertices;
        vertices = new Vector3[originalVertices.Length];
        MakeNoise();
    }

    void Update() {
        MakeNoise();
        offsetX += Time.deltaTime * timeScale;
        offsetY += Time.deltaTime * timeScale;
    }

    void MakeNoise(){
        for (int i = 0; i < vertices.Length; ++i) {
            Vector3 original = originalVertices[i];
            vertices[i] = original;
            vertices[i].y = CaculateHeight(original.x, original.z) * noisePower;
        }

        mesh.vertices = vertices;
        mesh.RecalculateNormals();
    }

    float CaculateHeight(float x, float y) {
        float xCord = x * noiseScale + offsetX;
        float yCord = y * noiseScale + offsetY;
        return (Mathf.PerlinNoise(xCord, yCord) - 0.5f) * 2f;
    }
}
