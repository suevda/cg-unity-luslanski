// CourtyardBuilder.cs  ->  Tools > Build Courtyard Scene, Tools > Bake Lighting and Occlusion
// Builds both scenes from code. The class is split over 4 files ("partial class"):
//   CourtyardBuilder.cs          menus, scenes, ground, walls, sky, moon light, probes, post-processing
//   CourtyardBuilder.Props.cs    orrery, fountain, lantern, crates, door, coins (standing + rolling)
//   CourtyardBuilder.Player.cs   player, camera, UI, Animator controller for the character
//   CourtyardBuilder.Helpers.cs  small helper functions used by the other three
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class CourtyardBuilder
{
    [MenuItem("Tools/Build Courtyard Scene")]
    public static void BuildAll()
    {
        SetupImports();
        BuildMenuScene();
        BuildCourtyardScene();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(Root + "/Scenes/MainMenu.unity", true),    // first scene of the game
            new EditorBuildSettingsScene(Root + "/Scenes/Courtyard.unity", true),
        };
    }

    [MenuItem("Tools/Bake Lighting and Occlusion")]
    public static void Bake()
    {
        StaticOcclusionCulling.Compute();   // which static objects can be seen from where
        Lightmapping.BakeAsync();           // lightmaps + light probes + reflection probe
    }

    static void BuildMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.08f, 0.16f);
        new GameObject("Menu").AddComponent<MainMenu>();
        EditorSceneManager.SaveScene(scene, Root + "/Scenes/MainMenu.unity");
    }

    static void BuildCourtyardScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        BuildEnvironment();
        BuildOrrery();
        BuildFountain();
        BuildLantern();
        BuildCrates();
        BuildDoor();
        BuildCoins();
        BuildPlayerAndCamera();
        Lightmapping.lightingSettings = CreateLightingSettings();
        EditorSceneManager.SaveScene(scene, Root + "/Scenes/Courtyard.unity");
    }

    static void BuildEnvironment()
    {
        // Panoramic dusk sky; ambient light comes from it
        var sky = new Material(Shader.Find("Skybox/Panoramic"));
        sky.SetTexture("_MainTex", Load<Texture>("Textures/Skybox/Skybox.hdr"));
        sky.SetFloat("_Exposure", 0.8f);
        Save(sky, "Materials/Sky.mat");
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Skybox;

        // Ground: procedural mesh, saved as an asset so it can be static and lightmapped
        var floor = Lit("Floor", Color.white, 0.25f);
        floor.SetTexture("_BaseMap", Load<Texture>("Textures/Floor/Floor_Color.png"));
        floor.SetTexture("_BumpMap", Load<Texture>("Textures/Floor/Floor_Normal.png"));
        floor.EnableKeyword("_NORMALMAP");
        // Tiling 15: the ground is 32 m and one texture covers 2.15 m of real floor -> 32 / 2.15 = 15.
        // Offset 0.5: the middle of a texture repeat (not its edge) is under the orrery.
        floor.SetTextureScale("_BaseMap", new Vector2(15f, 15f));
        floor.SetTextureOffset("_BaseMap", new Vector2(0.5f, 0.5f));

        var ground = new GameObject("Ground");
        ground.AddComponent<MeshFilter>();
        ground.AddComponent<MeshRenderer>().sharedMaterial = floor;
        ground.AddComponent<MeshCollider>();
        Save(ground.AddComponent<ProceduralTerrain>().Build(), "Models/Ground.asset");
        GameObjectUtility.SetStaticEditorFlags(ground, StaticFlags);

        // Invisible walls at the edge of the ground, so the player can't walk off the end of the world
        var edges = new GameObject("World Edge").transform;
        foreach (var (position, size) in new[] {
            (new Vector3(0f, 5f, 15.75f), new Vector3(32f, 10f, 0.5f)), (new Vector3(0f, 5f, -15.75f), new Vector3(32f, 10f, 0.5f)),
            (new Vector3(15.75f, 5f, 0f), new Vector3(0.5f, 10f, 32f)), (new Vector3(-15.75f, 5f, 0f), new Vector3(0.5f, 10f, 32f)) })
        {
            var edge = new GameObject("Edge").transform;
            edge.SetParent(edges);
            edge.position = position;
            edge.gameObject.AddComponent<BoxCollider>().size = size;   // a collider with no renderer = invisible wall
        }

        // Walls: 16 x 16 m, 3 m high, with a doorway in the north wall. Walls also block the view (Occluder).
        stone = Lit("Stone", new Color(0.5f, 0.46f, 0.42f), 0.15f);   // shared with the props
        var walls = new GameObject("Walls").transform;
        Wall(walls, new Vector3(0f, 1.5f, -8f), new Vector3(16.5f, 3f, 0.5f), stone);       // south
        Wall(walls, new Vector3(8f, 1.5f, 0f), new Vector3(0.5f, 3f, 16.5f), stone);        // east
        Wall(walls, new Vector3(-8f, 1.5f, 0f), new Vector3(0.5f, 3f, 16.5f), stone);       // west
        Wall(walls, new Vector3(-4.625f, 1.5f, 8f), new Vector3(7.25f, 3f, 0.5f), stone);   // north, left of door
        Wall(walls, new Vector3(4.625f, 1.5f, 8f), new Vector3(7.25f, 3f, 0.5f), stone);    // north, right of door
        Wall(walls, new Vector3(0f, 2.7f, 8f), new Vector3(2f, 0.6f, 0.5f), stone);         // above the door
        // Small room behind the door, with a second door in its back wall that leads out onto the terrain
        Wall(walls, new Vector3(-1.625f, 1.5f, 11f), new Vector3(1.25f, 3f, 0.5f), stone);  // room back, left of door
        Wall(walls, new Vector3(1.625f, 1.5f, 11f), new Vector3(1.25f, 3f, 0.5f), stone);   // room back, right of door
        Wall(walls, new Vector3(0f, 2.7f, 11f), new Vector3(2f, 0.6f, 0.5f), stone);        // above the outer door
        Wall(walls, new Vector3(-2f, 1.5f, 9.5f), new Vector3(0.5f, 3f, 3f), stone);        // alcove left
        Wall(walls, new Vector3(2f, 1.5f, 9.5f), new Vector3(0.5f, 3f, 3f), stone);         // alcove right

        // Moonlight. Every light gets its own shadow bias (see MakeLight in the Helpers file).
        RenderSettings.sun = MakeLight("Moon", LightType.Directional, new Color(0.62f, 0.7f, 1f), 0.9f,
                                       Vector3.zero, Quaternion.Euler(35f, -140f, 0f), 0.5f, 0.6f);

        // Light probes: baked light for moving objects (player, crates, orrery, coins)
        var probes = new GameObject("Light Probes").AddComponent<LightProbeGroup>();
        var positions = new System.Collections.Generic.List<Vector3>();
        for (int x = -6; x <= 6; x += 6)
            for (int z = -6; z <= 6; z += 6)
            {
                positions.Add(new Vector3(x, 0.5f, z));
                positions.Add(new Vector3(x, 3f, z));
            }
        probes.probePositions = positions.ToArray();

        // Global post-processing: ACES tonemapping, bloom, vignette
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        Save(profile, "Scenes/PostFX.asset");
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
        profile.Add<Bloom>(true).intensity.Override(0.8f);
        profile.Add<Vignette>(true).intensity.Override(0.3f);
        foreach (var effect in profile.components) AssetDatabase.AddObjectToAsset(effect, profile);
        var volume = new GameObject("Post Processing").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    // Mixed lighting: indirect (bounced) light is baked into lightmaps, direct light and shadows stay real-time
    static LightingSettings CreateLightingSettings()
    {
        var settings = new LightingSettings
        {
            bakedGI = true,
            realtimeGI = false,
            mixedBakeMode = MixedLightingMode.IndirectOnly,
            lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
            lightmapResolution = 10f,       // texels per metre: small and quick
        };
        Save(settings, "Scenes/Lighting.lighting");
        return settings;
    }
}
