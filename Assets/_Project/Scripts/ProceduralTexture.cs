// ProceduralTexture.cs
// 1) As a component (on each crate): at runtime, generate a checkerboard or Perlin Texture2D
//    pixel by pixel and put it on this object's material.
// 2) Static helpers, also used by the editor builder to create PNGs: seamless Perlin noise
//    (water), a tangent-space normal map (orrery) and a checker floor tile (fallback).
using UnityEngine;

public class ProceduralTexture : MonoBehaviour
{
    public enum Pattern { Checkerboard, Perlin }
    public Pattern pattern = Pattern.Checkerboard;
    public int size = 128;                 // pixels per side (a power of two -> full mip chain)
    public int cells = 4;                  // checkerboard squares per side
    public float perlinScale = 8f;
    public Color colorA = new Color(0.55f, 0.36f, 0.20f);
    public Color colorB = new Color(0.80f, 0.62f, 0.38f);

    void Start()
    {
        Texture2D tex = pattern == Pattern.Checkerboard
            ? MakeChecker(size, cells, colorA, colorB)
            : MakePerlin(size, perlinScale, colorA, colorB);
        // renderer.material makes a per-object copy, so we don't change the shared .mat file.
        // "_BaseMap" is the albedo slot of URP/Lit.
        GetComponent<Renderer>().material.SetTexture("_BaseMap", tex);
    }

    // ---------- Static generators ----------

    public static Texture2D MakeChecker(int size, int cells, Color a, Color b)
    {
        var tex = NewTexture(size);
        var pixels = new Color[size * size];
        int cellSize = size / cells;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            // (cellX + cellY) even -> colour A, odd -> colour B
            bool even = ((x / cellSize) + (y / cellSize)) % 2 == 0;
            pixels[y * size + x] = even ? a : b;
        }
        return Finish(tex, pixels);
    }

    public static Texture2D MakePerlin(int size, float scale, Color a, Color b)
    {
        var tex = NewTexture(size);
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            pixels[y * size + x] = Color.Lerp(a, b, SeamlessPerlin(x, y, size, scale));
        return Finish(tex, pixels);
    }

    // Height map (Perlin) -> tangent-space normal map. RGB = normal * 0.5 + 0.5.
    // Tangent space: +X along U (tangent), +Y along V (bitangent), +Z out of the surface.
    public static Texture2D MakeNormalMap(int size, float scale, float strength)
    {
        var tex = NewTexture(size);
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = SeamlessPerlin(x + 1, y, size, scale) - SeamlessPerlin(x - 1, y, size, scale);
            float dy = SeamlessPerlin(x, y + 1, size, scale) - SeamlessPerlin(x, y - 1, size, scale);
            Vector3 n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
            pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
        }
        return Finish(tex, pixels);
    }

    // Soft round dot for particles: alpha falls off from the centre.
    public static Texture2D MakeSoftDot(int size)
    {
        var tex = NewTexture(size);
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(size, size) * 0.5f) / (size * 0.5f);
            pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d));
        }
        return Finish(tex, pixels);
    }

    // Mathf.PerlinNoise doesn't repeat. Blending 4 shifted copies by position makes the
    // left edge equal the right edge (and top = bottom), so the texture tiles without seams.
    public static float SeamlessPerlin(int x, int y, int size, float scale)
    {
        x = (x % size + size) % size;   // wrap pixel coordinates (handles x = -1 and x = size)
        y = (y % size + size) % size;
        float s = (float)x / size, t = (float)y / size;
        float f = scale / size;
        float n00 = Mathf.PerlinNoise(x * f, y * f);
        float n10 = Mathf.PerlinNoise((x - size) * f, y * f);
        float n01 = Mathf.PerlinNoise(x * f, (y - size) * f);
        float n11 = Mathf.PerlinNoise((x - size) * f, (y - size) * f);
        return Mathf.Lerp(Mathf.Lerp(n00, n10, s), Mathf.Lerp(n01, n11, s), t);
    }

    static Texture2D NewTexture(int size)
    {
        // mipChain: true -> smaller versions are generated, so far-away crates don't shimmer
        return new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,   // blend between mip levels too
            anisoLevel = 4                       // sharper at grazing angles
        };
    }

    static Texture2D Finish(Texture2D tex, Color[] pixels)
    {
        tex.SetPixels(pixels);
        tex.Apply(true);   // upload to the GPU and rebuild the mipmaps
        return tex;
    }
}
