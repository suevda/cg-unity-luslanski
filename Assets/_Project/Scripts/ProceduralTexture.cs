// ProceduralTexture.cs
// Creates a Texture2D pixel by pixel when the game starts: a checkerboard (crates)
// or Perlin noise (water), and puts it on this object's material.
using UnityEngine;

public class ProceduralTexture : MonoBehaviour
{
    public bool perlin = false;              // false = checkerboard, true = Perlin noise
    public string textureSlot = "_BaseMap";  // material property to fill (water uses "_NoiseTex")
    public int size = 128;                   // pixels per side
    public int squares = 4;                  // checkerboard squares per side
    public float noiseScale = 8f;
    public Color colorA = new Color(0.55f, 0.36f, 0.20f);
    public Color colorB = new Color(0.80f, 0.62f, 0.38f);

    void Start()
    {
        var texture = new Texture2D(size, size);   // RGBA, with mipmaps

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Color color;
            if (perlin)
                color = Color.Lerp(colorA, colorB, Mathf.PerlinNoise(x * noiseScale / size, y * noiseScale / size));
            else
                color = ((x * squares / size) + (y * squares / size)) % 2 == 0 ? colorA : colorB;
            texture.SetPixel(x, y, color);
        }

        texture.wrapMode = TextureWrapMode.Mirror;     // mirrored repeat: edges always line up
        texture.filterMode = FilterMode.Trilinear;     // blend mip levels: no shimmering far away
        texture.anisoLevel = 4;                        // sharper at grazing angles
        texture.Apply();                               // upload to the GPU and build the mipmaps

        GetComponent<Renderer>().material.SetTexture(textureSlot, texture);
    }
}
