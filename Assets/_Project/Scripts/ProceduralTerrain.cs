// ProceduralTerrain.cs
// Builds the ground mesh with the Mesh API: a grid of vertices, two triangles per square,
// normals and UVs. Height = Perlin noise, but only near the edges: the middle stays flat
// for the courtyard and the edges rise into low hills.
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshCollider))]
public class ProceduralTerrain : MonoBehaviour
{
    public float size = 32f;          // metres per side
    public int resolution = 64;       // squares per side (0.5 m each)
    public float flatHalfSize = 11.5f;// flat inside this distance from the centre (courtyard + door alcove)
    public float hillHeight = 3f;     // hills reach about 1.5x this at the very edge
    public float noiseScale = 0.2f;

    public Mesh Build()
    {
        int n = resolution + 1;                       // vertices per side
        float step = size / resolution;
        var vertices = new Vector3[n * n];
        var uvs = new Vector2[n * n];
        var triangles = new int[resolution * resolution * 6];

        for (int z = 0; z < n; z++)
        for (int x = 0; x < n; x++)
        {
            float px = -size / 2f + x * step;
            float pz = -size / 2f + z * step;
            // 0 inside the courtyard, 1 at the outer edge
            float edge = Mathf.InverseLerp(flatHalfSize, size / 2f, Mathf.Max(Mathf.Abs(px), Mathf.Abs(pz)));
            float height = edge * edge * hillHeight * (0.5f + Mathf.PerlinNoise(px * noiseScale, pz * noiseScale));

            int i = z * n + x;                        // 2D grid position -> 1D array index
            vertices[i] = new Vector3(px, height, pz);
            uvs[i] = new Vector2((float)x / resolution, (float)z / resolution);   // 0..1 over the ground
        }

        int t = 0;
        for (int z = 0; z < resolution; z++)
        for (int x = 0; x < resolution; x++)
        {
            int a = z * n + x, b = a + 1, c = a + n, d = c + 1;   // the 4 corners of one square
            // clockwise when seen from above = facing up (Unity's front face)
            triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
            triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
        }

        var mesh = new Mesh { name = "Ground" };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.uv2 = uvs;                 // lightmap UVs (a 0..1 grid never overlaps)
        mesh.triangles = triangles;
        mesh.RecalculateNormals();      // average of the face normals around each vertex
        mesh.RecalculateTangents();     // needed by the floor's normal map

        GetComponent<MeshFilter>().sharedMesh = mesh;
        GetComponent<MeshCollider>().sharedMesh = mesh;
        return mesh;
    }
}
