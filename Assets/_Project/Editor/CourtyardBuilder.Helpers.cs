// CourtyardBuilder.Helpers.cs - small helpers used by the other builder files
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class CourtyardBuilder
{
    const string Root = "Assets/_Project";
    static Material stone;

    // Static objects never move: they get lightmaps (ContributeGI), static batching,
    // and can be hidden by occlusion culling (Occludee).
    const StaticEditorFlags StaticFlags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                                          StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;

    static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Root + "/" + path);

    static AnimationClip LoadClip(string fbxPath) =>
        AssetDatabase.LoadAllAssetsAtPath(Root + "/" + fbxPath).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));

    static void Save(Object asset, string path)
    {
        AssetDatabase.DeleteAsset(Root + "/" + path);   // replace the old version
        AssetDatabase.CreateAsset(asset, Root + "/" + path);
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    // Walls are static AND block the view of what's behind them (Occluder)
    static void Wall(Transform parent, Vector3 position, Vector3 size, Material material)
    {
        var wall = Prim(PrimitiveType.Cube, "Wall", parent, position, size, material);
        GameObjectUtility.SetStaticEditorFlags(wall, StaticFlags | StaticEditorFlags.OccluderStatic);
    }

    // URP/Lit material (PBR, metallic workflow)
    static Material Lit(string name, Color color, float smoothness)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        Save(material, "Materials/" + name + ".mat");
        return material;
    }

    // Our own Blinn-Phong shader (Shaders/BlinnPhong.shader)
    static Material BlinnPhong(string name, Color color, Texture normalMap, Color emission)
    {
        var material = new Material(Shader.Find("Orrery/BlinnPhong"));
        material.SetColor("_BaseColor", color);
        material.SetTexture("_BumpMap", normalMap);
        material.SetColor("_EmissionColor", emission);
        Save(material, "Materials/" + name + ".mat");
        return material;
    }

    // Every light: Mixed mode (real-time direct light + baked bounce light) and real-time soft shadows.
    // SHADOW ACNE: the shadow map has limited resolution, so a surface can shadow itself in stripes.
    //   "bias" pushes the depth test away from the light, "normalBias" shrinks the caster along its normals.
    // PETER PANNING: too much bias moves the shadow away from the object, so it looks like it floats.
    //   So we use the smallest values that remove the acne.
    static Light MakeLight(string name, LightType type, Color color, float intensity, Vector3 position, Quaternion rotation, float bias, float normalBias)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetPositionAndRotation(position, rotation);
        light.type = type;
        light.color = color;
        light.intensity = intensity;
        light.lightmapBakeType = LightmapBakeType.Mixed;
        light.shadows = LightShadows.Soft;
        light.GetUniversalAdditionalLightData().usePipelineSettings = false;   // use our bias values
        light.shadowBias = bias;
        light.shadowNormalBias = normalBias;
        return light;
    }

    static ParticleSystem Particles(string name, Transform parent, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        var particles = go.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = GraphicsSettings.defaultRenderPipeline.defaultParticleMaterial;
        return particles;
    }

    // Import settings for the downloaded files
    static void SetupImports()
    {
        // Mixamo: Humanoid rig; the animations loop
        foreach (var file in new[] { "Models/Character.fbx", "Animations/Idle.fbx", "Animations/Walk.fbx", "Animations/Run.fbx" })
        {
            if (!(AssetImporter.GetAtPath(Root + "/" + file) is ModelImporter model)) continue;
            model.animationType = ModelImporterAnimationType.Human;
            var clips = model.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.loopTime = true;
                // Mixamo names every clip "mixamo.com"; use the file name (Idle / Walk / Run) instead
                if (file.StartsWith("Animations/")) clip.name = System.IO.Path.GetFileNameWithoutExtension(file);
            }
            model.clipAnimations = clips;
            model.SaveAndReimport();
        }

        // The lantern is static (lightmapped), so Unity must generate a second UV set for the lightmap
        if (AssetImporter.GetAtPath(Root + "/Models/Lantern.fbx") is ModelImporter lantern)
        {
            lantern.generateSecondaryUV = true;
            lantern.SaveAndReimport();
        }

        // Normal maps must be imported as "Normal map"; data textures are not colours -> no sRGB
        Texture("Textures/Lantern/Lantern_Normal.png", TextureImporterType.NormalMap, false);
        Texture("Textures/Floor/Floor_Normal.png", TextureImporterType.NormalMap, false);
        Texture("Textures/Lantern/Lantern_MetallicSmoothness.png", TextureImporterType.Default, false);
        Texture("Textures/Lantern/Lantern_AO.png", TextureImporterType.Default, false);

        // Skybox: no mipmaps (always seen at about one texel per pixel, mips cause a seam), bilinear filtering
        var sky = (TextureImporter)AssetImporter.GetAtPath(Root + "/Textures/Skybox/Skybox.hdr");
        sky.mipmapEnabled = false;
        sky.filterMode = FilterMode.Bilinear;
        sky.maxTextureSize = 2048;
        sky.SaveAndReimport();
    }

    static void Texture(string path, TextureImporterType type, bool sRGB)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Root + "/" + path);
        importer.textureType = type;
        importer.sRGBTexture = sRGB;
        importer.SaveAndReimport();
    }
}
