// ProceduralTerrain.cs
// Builds the courtyard ground with the Mesh API: a square grid of vertices whose heights come
// from Perlin noise. The middle (inside the walls) is flat; hills rise toward the edges.
// The editor builder calls Build() once and saves the mesh as an asset, so the ground exists
// in edit mode and can be marked Static and lightmapped. If the mesh is missing at runtime,
// Awake() builds it again.
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public class ProceduralTerrain : MonoBehaviour
{
    public float size = 34f;          // metres per side
    public int resolution = 68;       // quads per side (68 -> 0.5 m per quad)
    public float flatHalfSize = 10.5f;// |x| or |z| below this = flat courtyard floor
    public float hillHeight = 4f;     // maximum hill height in metres
    public float noiseScale = 0.15f;  // Perlin frequency (smaller = wider hills)
    public float seed = 7.3f;         // shifts the noise so we get a different landscape

    void Awake()
    {
        if (GetComponent<MeshFilter>().sharedMesh == null) Apply(Build());
    }

    // Height function y = f(x, z)
    public float HeightAt(float x, float z)
    {
        // "Square distance" from the centre, so the flat area matches the square walls
        float d = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
        // 0 inside the courtyard, rising smoothly to 1 at the outer edge
        float edgeMask = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(flatHalfSize, size * 0.5f, d));
        // PerlinNoise returns 0..1, smooth and continuous
        float noise = Mathf.PerlinNoise(x * noiseScale + seed, z * noiseScale + seed);
        return edgeMask * (0.3f + noise) * hillHeight;
    }

    public Mesh Build()
    {
        int n = resolution + 1;                  // vertices per side
        float step = size / resolution;          // distance between neighbouring vertices
        float half = size * 0.5f;

        var vertices = new Vector3[n * n];
        var normals  = new Vector3[n * n];
        var uvs      = new Vector2[n * n];
        var triangles = new int[resolution * resolution * 6];   // 2 triangles * 3 indices per quad

        // --- Vertices, normals, UVs ---
        for (int z = 0; z < n; z++)
        for (int x = 0; x < n; x++)
        {
            int i = z * n + x;                   // 2D grid index -> 1D array index
            float wx = -half + x * step;
            float wz = -half + z * step;
            vertices[i] = new Vector3(wx, HeightAt(wx, wz), wz);

            // Normal from central differences: the surface slope in x and z.
            // n = normalize(-dh/dx, 1, -dh/dz), written without the division as:
            float hL = HeightAt(wx - step, wz), hR = HeightAt(wx + step, wz);
            float hD = HeightAt(wx, wz - step), hU = HeightAt(wx, wz + step);
            normals[i] = new Vector3(hL - hR, 2f * step, hD - hU).normalized;

            // UV 0..1 over the whole ground. Tiling is set on the MATERIAL (deliberate tiling/offset).
            uvs[i] = new Vector2((float)x / resolution, (float)z / resolution);
        }

        // --- Triangles: two per quad, clockwise seen from above (Unity's front-face winding) ---
        int t = 0;
        for (int z = 0; z < resolution; z++)
        for (int x = 0; x < resolution; x++)
        {
            int a = z * n + x;     // bottom-left
            int b = a + 1;         // bottom-right
            int c = a + n;         // top-left
            int d = c + 1;         // top-right
            triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
            triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
        }

        var mesh = new Mesh { name = "CourtyardGround" };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.uv2 = uvs;          // UV2 = lightmap UVs. A 0..1 grid never overlaps, so it's valid.
        mesh.triangles = triangles;
        mesh.RecalculateTangents();   // needed by normal-mapped materials
        mesh.RecalculateBounds();     // needed for frustum/occlusion culling
        return mesh;
    }

    public void Apply(Mesh mesh)
    {
        GetComponent<MeshFilter>().sharedMesh = mesh;
        GetComponent<MeshCollider>().sharedMesh = mesh;   // the player walks on the same mesh
    }

    [ContextMenu("Rebuild")]
    void Rebuild() => Apply(Build());
}
