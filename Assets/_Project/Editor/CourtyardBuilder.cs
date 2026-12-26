// CourtyardBuilder.cs  ->  menu: Tools > Build Courtyard Scene
//                           menu: Tools > Bake Lighting and Occlusion
// Creates EVERYTHING from code: both scenes, every GameObject, light, probe, volume, material,
// generated texture, the door animation and both Animator controllers.
// Running it again deletes and rebuilds the generated assets, so it's always reproducible.
//
// Optional files it picks up if they exist (exact names, any supported extension):
//   Models/Lantern.fbx, Models/Character.fbx, Animations/Idle.fbx, Walk.fbx, Run.fbx
//   Textures/Lantern/Lantern_Color, _Normal, _Metallic, _Roughness, _AO
//   Textures/Floor/Floor_Color, Floor_Normal       Textures/Skybox/Skybox (.hdr/.exr)
//   Audio/Music, Thud, Fountain, DoorCreak
// Anything missing gets a placeholder, so the scene always works.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class CourtyardBuilder
{
    const string Root      = "Assets/_Project";
    const string MatDir    = Root + "/Materials";
    const string TexDir    = Root + "/Textures";
    const string GenDir    = Root + "/Textures/Generated";
    const string AnimDir   = Root + "/Animations";
    const string ModelDir  = Root + "/Models";
    const string AudioDir  = Root + "/Audio";
    const string SceneDir  = Root + "/Scenes";
    const string MenuScenePath = SceneDir + "/MainMenu.unity";
    const string GameScenePath = SceneDir + "/Courtyard.unity";

    // Static flags. Walls block the view (Occluder) and are hidden when blocked (Occludee).
    // ContributeGI = included in the lightmap bake. Batching = merged into big meshes at build time.
    const StaticEditorFlags SmallStatic = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic |
                                          StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic;
    const StaticEditorFlags WallStatic  = SmallStatic | StaticEditorFlags.OccluderStatic;

    static InputActionAsset actions;

    // =====================================================================================
    [MenuItem("Tools/Build Courtyard Scene")]
    public static void BuildAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureFolders();
        PrepareImports();

        actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "/Input/Controls.inputactions");
        if (actions == null) { Debug.LogError("Controls.inputactions not found"); return; }

        BuildMainMenuScene();
        BuildCourtyardScene();   // built last, so it stays open

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScenePath, true),   // index 0 = first scene in the build
            new EditorBuildSettingsScene(GameScenePath, true),
        };
        Debug.Log("[Builder] Done. Next: Tools > Bake Lighting and Occlusion (or Window > Rendering > Lighting > Generate Lighting).");
    }

    [MenuItem("Tools/Bake Lighting and Occlusion")]
    public static void Bake()
    {
        // Occlusion culling: split the scene into cells and precompute what's visible from each one.
        StaticOcclusionCulling.smallestOccluder = 1f;   // metres (walls are 3 m tall)
        StaticOcclusionCulling.smallestHole = 0.25f;
        StaticOcclusionCulling.Compute();
        // Lightmaps + light probes + reflection probe (asynchronous: watch the progress bar bottom-right)
        Lightmapping.BakeAsync();
    }

    // =====================================================================================
    // IMPORT SETTINGS (rig, loops, texture types, skybox filtering)
    // =====================================================================================
    static void PrepareImports()
    {
        // Mixamo: Humanoid rig. The animations loop and have their root motion baked into the pose ("In Place").
        SetupHumanoid(FindFile(ModelDir, "Character"), isAnimation: false);
        foreach (var n in new[] { "Idle", "Walk", "Run" }) SetupHumanoid(FindFile(AnimDir, n), isAnimation: true);

        // Lantern FBX: generate a lightmap UV set (UV2) because the lantern is static.
        if (AssetImporter.GetAtPath(FindFile(ModelDir, "Lantern") ?? "") is ModelImporter lantern && !lantern.generateSecondaryUV)
        {
            lantern.generateSecondaryUV = true;
            lantern.SaveAndReimport();
        }

        // Downloaded PBR textures: normal maps flagged as such; data maps (metal/rough/AO) are NOT colour -> linear.
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexDir + "/Lantern", TexDir + "/Floor" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) continue;
            string name = Path.GetFileNameWithoutExtension(path);
            if (name.EndsWith("_Normal")) imp.textureType = TextureImporterType.NormalMap;
            imp.sRGBTexture = name.EndsWith("_Color");      // only albedo is stored in sRGB
            imp.mipmapEnabled = true;                        // floor/lantern are seen at many distances
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = name.StartsWith("Floor") ? 8 : 4;  // the floor is seen at grazing angles
            imp.isReadable = false;
            imp.maxTextureSize = 1024;                       // enough for WebGL, keeps the download small
            imp.SaveAndReimport();
        }

        // Skybox: see README "Filtering & mipmaps"
        string sky = FindFile(TexDir + "/Skybox", "Skybox");
        if (sky != null && AssetImporter.GetAtPath(sky) is TextureImporter skyImp)
        {
            skyImp.textureShape = TextureImporterShape.Texture2D;   // equirectangular image for Skybox/Panoramic
            skyImp.mipmapEnabled = false;   // always seen at ~1 texel per pixel; mips cause a seam at u = 0/1
            skyImp.filterMode = FilterMode.Bilinear;
            skyImp.wrapModeU = TextureWrapMode.Repeat;  // wraps around 360 degrees horizontally
            skyImp.wrapModeV = TextureWrapMode.Clamp;   // don't bleed the zenith into the nadir
            skyImp.maxTextureSize = 2048;               // 2048x1024 is plenty at WebGL resolutions
            skyImp.SaveAndReimport();
        }
    }

    static void SetupHumanoid(string path, bool isAnimation)
    {
        if (path == null || !(AssetImporter.GetAtPath(path) is ModelImporter imp)) return;
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.importAnimation = isAnimation;
        if (isAnimation)
        {
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.loopTime = true;                 // Idle/Walk/Run repeat forever
                c.lockRootRotation = true;         // "Bake Into Pose": no root motion, our script moves the character
                c.lockRootHeightY = true;
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
            }
            imp.clipAnimations = clips;
        }
        imp.SaveAndReimport();
    }

    // =====================================================================================
    // MAIN MENU SCENE
    // =====================================================================================
    static void BuildMainMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGO = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f, 0.08f, 0.16f);   // dusk purple
        camGO.AddComponent<AudioListener>();

        new GameObject("Menu").AddComponent<MainMenu>();
        AddMusic(null);

        EditorSceneManager.SaveScene(scene, MenuScenePath);
    }

    // =====================================================================================
    // COURTYARD SCENE
    // =====================================================================================
    static void BuildCourtyardScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- Generated textures (saved as PNG so they're real, inspectable assets) ----------
        var orreryNormal = SavePng(ProceduralTexture.MakeNormalMap(256, 10f, 6f), GenDir + "/OrreryNormal.png", TextureImporterType.NormalMap, false);
        var waterNoise   = SavePng(ProceduralTexture.MakePerlin(256, 6f, Color.black, Color.white), GenDir + "/WaterNoise.png", TextureImporterType.Default, false);
        var softDot      = SavePng(ProceduralTexture.MakeSoftDot(64), GenDir + "/SoftDot.png", TextureImporterType.Default, true);
        var floorChecker = SavePng(ProceduralTexture.MakeChecker(256, 2, new Color(0.42f, 0.40f, 0.38f), new Color(0.55f, 0.52f, 0.48f)),
                                   GenDir + "/FloorChecker.png", TextureImporterType.Default, true);

        // ---------- Materials ----------
        var stone   = LitMaterial("Stone",   new Color(0.50f, 0.46f, 0.42f), 0.15f);
        var wood    = LitMaterial("DoorWood", new Color(0.40f, 0.25f, 0.14f), 0.25f);
        var crateM  = LitMaterial("Crate",   Color.white, 0.2f);   // albedo comes from ProceduralTexture at runtime
        var droneM  = LitMaterial("Drone",   new Color(0.15f, 0.15f, 0.18f), 0.6f, metallic: 0.8f);
        var crystal = LitMaterial("Crystal", new Color(0.3f, 0.9f, 1f), 0.9f, emission: new Color(0.3f, 1.6f, 2.2f));
        var droneEye = LitMaterial("DroneEye", Color.red, 0.5f, emission: new Color(3f, 0.2f, 0.1f));

        // Floor tiles: DELIBERATE tiling/offset. The ground is 34 m wide with UVs 0..1. The Poly Haven
        // "Patio Tiles" texture covers 2.15 m of real floor (5x5 tiles of about 43 cm). Tiling 16 -> one repeat
        // every 34/16 = 2.125 m, so the tiles appear at their true real-world size. Offset 0.5 moves the
        // centre of a repeat (not its edge) under the orrery, the focal point of the scene.
        var floor = LitMaterial("FloorTiles", Color.white, 0.25f);
        var floorTex = LoadTex(TexDir + "/Floor", "Floor_Color") ?? floorChecker;
        floor.SetTexture("_BaseMap", floorTex);
        floor.SetTextureScale("_BaseMap", new Vector2(16f, 16f));
        floor.SetTextureOffset("_BaseMap", new Vector2(0.5f, 0.5f));
        var floorNormal = LoadTex(TexDir + "/Floor", "Floor_Normal");
        if (floorNormal != null) { floor.SetTexture("_BumpMap", floorNormal); floor.EnableKeyword("_NORMALMAP"); }

        var lanternM = LanternPbrMaterial();

        // Custom HLSL shaders
        var sunM    = BlinnPhongMaterial("Sun",    new Color(1f, 0.75f, 0.3f), orreryNormal, 0.3f, 16f, new Color(2.5f, 1.2f, 0.3f));
        var planetM = BlinnPhongMaterial("Planet", new Color(0.25f, 0.45f, 0.9f), orreryNormal, 1f, 64f, Color.black);
        var moonM   = BlinnPhongMaterial("Moon",   new Color(0.75f, 0.75f, 0.78f), orreryNormal, 1.5f, 24f, Color.black);
        var brassM  = BlinnPhongMaterial("Brass",  new Color(0.75f, 0.55f, 0.25f), null, 1f, 96f, Color.black);

        var waterM = new Material(Shader.Find("Orrery/Water")) { name = "Water" };
        waterM.SetTexture("_NoiseTex", waterNoise);
        waterM.SetTextureScale("_NoiseTex", new Vector2(2f, 2f));
        SaveAsset(waterM, MatDir + "/Water.mat");

        var particleBase = GraphicsSettings.defaultRenderPipeline.defaultParticleMaterial;  // URP Particles/Unlit
        var sprayM  = ParticleMaterial("Spray",  particleBase, softDot, new Color(0.7f, 0.85f, 1f, 0.6f));
        var sparksM = ParticleMaterial("Sparks", particleBase, softDot, new Color(4f, 2f, 0.6f, 1f)); // HDR -> bloom

        // ---------- Environment: skybox + ambient ----------
        RenderSettings.skybox = SkyboxMaterial();
        RenderSettings.ambientMode = AmbientMode.Skybox;   // ambient light (SH) comes from the sky
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

        // ---------- Ground (procedural mesh, saved as an asset so it's static and lightmapped) ----------
        var ground = new GameObject("Ground (ProceduralTerrain)");
        ground.AddComponent<MeshFilter>();
        ground.AddComponent<MeshRenderer>().sharedMaterial = floor;
        ground.AddComponent<MeshCollider>();
        var terrain = ground.AddComponent<ProceduralTerrain>();
        var groundMesh = terrain.Build();
        SaveAsset(groundMesh, ModelDir + "/CourtyardGround.asset");
        terrain.Apply(groundMesh);
        GameObjectUtility.SetStaticEditorFlags(ground, SmallStatic);

        // ---------- Walls: 20 x 20 m, 3 m high, doorway (2 m x 2.4 m) in the north wall ----------
        var walls = new GameObject("Walls");
        Box("Wall_South", walls.transform, new Vector3(0f, 1.5f, -10f), new Vector3(20.5f, 3f, 0.5f), stone, WallStatic);
        Box("Wall_East",  walls.transform, new Vector3(10f, 1.5f, 0f),  new Vector3(0.5f, 3f, 20.5f), stone, WallStatic);
        Box("Wall_West",  walls.transform, new Vector3(-10f, 1.5f, 0f), new Vector3(0.5f, 3f, 20.5f), stone, WallStatic);
        Box("Wall_North_L", walls.transform, new Vector3(-5.625f, 1.5f, 10f), new Vector3(9.25f, 3f, 0.5f), stone, WallStatic);
        Box("Wall_North_R", walls.transform, new Vector3(5.625f, 1.5f, 10f),  new Vector3(9.25f, 3f, 0.5f), stone, WallStatic);
        Box("Wall_North_Lintel", walls.transform, new Vector3(0f, 2.7f, 10f), new Vector3(2f, 0.6f, 0.5f), stone, WallStatic);

        // Invisible boundary at the edge of the hills so nobody falls off the world
        var bounds = new GameObject("WorldBounds");
        foreach (var (pos, size) in new[] {
                     (new Vector3(0, 5, 17), new Vector3(34, 10, 1)), (new Vector3(0, 5, -17), new Vector3(34, 10, 1)),
                     (new Vector3(17, 5, 0), new Vector3(1, 10, 34)), (new Vector3(-17, 5, 0), new Vector3(1, 10, 34)) })
        {
            var b = new GameObject("Bound");
            b.transform.SetParent(bounds.transform);
            b.transform.position = pos;
            b.AddComponent<BoxCollider>().size = size;
        }

        // ---------- Lights ----------
        // SHADOW BIAS: the shadow map has limited resolution, so a surface can wrongly shadow ITSELF
        // in a striped/moire pattern = SHADOW ACNE. "Bias" pushes the depth comparison away from the light,
        // "Normal Bias" shrinks casters along their normals. Too much bias detaches the shadow from its
        // object so it looks like it floats = PETER PANNING. We use the smallest values without visible acne.
        var moon = MakeLight("Moon (Directional)", LightType.Directional, new Color(0.62f, 0.70f, 1f), 0.9f,
                             Vector3.zero, Quaternion.Euler(35f, -140f, 0f), LightmapBakeType.Mixed, bias: 0.5f, normalBias: 0.6f);
        RenderSettings.sun = moon;   // the procedural sky draws its "sun" disk where this light points

        // ---------- Orrery: Sun -> Planet -> Moon (centre of the courtyard) ----------
        var orrery = new GameObject("Orrery");
        var pedestal = Prim(PrimitiveType.Cylinder, "Pedestal", orrery.transform, new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 0.5f, 1.2f), stone);
        GameObjectUtility.SetStaticEditorFlags(pedestal, SmallStatic);
        var rod = Prim(PrimitiveType.Cylinder, "Rod", orrery.transform, new Vector3(0f, 1.35f, 0f), new Vector3(0.08f, 0.35f, 0.08f), brassM);
        Object.DestroyImmediate(rod.GetComponent<Collider>());

        var sun = Prim(PrimitiveType.Sphere, "Sun", orrery.transform, new Vector3(0f, 2.2f, 0f), Vector3.one, sunM);
        sun.AddComponent<Orbit>().degreesPerSecond = 12f;          // rotating the Sun carries the Planet around it
        var planet = Prim(PrimitiveType.Sphere, "Planet", sun.transform, new Vector3(2.2f, 0f, 0f), Vector3.one * 0.35f, planetM);
        planet.AddComponent<Orbit>().degreesPerSecond = 60f;       // rotating the Planet carries the Moon around it
        var moonBody = Prim(PrimitiveType.Sphere, "Moon", planet.transform, new Vector3(1.6f, 0f, 0f), Vector3.one * 0.4f, moonM);
        moonBody.AddComponent<Orbit>().degreesPerSecond = 30f;     // the Moon spins on its own axis
        // Note: scale is inherited too. Moon world size = 1 * 0.35 * 0.4 = 0.14 m.

        // ---------- Fountain + reflection probe ----------
        var fountain = new GameObject("Fountain");
        fountain.transform.position = new Vector3(-5f, 0f, 4f);
        var basin = Prim(PrimitiveType.Cylinder, "Basin", fountain.transform, new Vector3(0f, 0.35f, 0f), new Vector3(3f, 0.35f, 3f), stone);
        GameObjectUtility.SetStaticEditorFlags(basin, SmallStatic);
        var column = Prim(PrimitiveType.Cylinder, "Column", fountain.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.3f, 0.9f, 0.3f), stone);
        GameObjectUtility.SetStaticEditorFlags(column, SmallStatic);
        var water = Prim(PrimitiveType.Cylinder, "Water", fountain.transform, new Vector3(0f, 0.72f, 0f), new Vector3(2.75f, 0.01f, 2.75f), waterM);
        Object.DestroyImmediate(water.GetComponent<Collider>());
        water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;  // transparent water casts no shadow

        var spray = MakeParticles("Spray", fountain.transform, new Vector3(0f, 1.8f, 0f), sprayM, looping: true);
        var sprayMain = spray.main;
        sprayMain.startLifetime = 1.1f; sprayMain.startSpeed = 3.5f; sprayMain.startSize = 0.08f;
        sprayMain.gravityModifier = 1f; sprayMain.startColor = new Color(0.8f, 0.9f, 1f, 0.6f);
        var sprayEmission = spray.emission; sprayEmission.rateOverTime = 120f;
        var sprayShape = spray.shape; sprayShape.shapeType = ParticleSystemShapeType.Cone; sprayShape.angle = 15f; sprayShape.radius = 0.05f;
        spray.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // the cone emits along local +Z -> point it up

        var probeGO = new GameObject("ReflectionProbe (Fountain)");
        probeGO.transform.SetParent(fountain.transform, false);
        probeGO.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        var probe = probeGO.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Baked;       // baked together with the lightmaps (cheap at runtime)
        probe.size = new Vector3(7f, 4f, 7f);
        probe.boxProjection = true;                   // reflections line up with nearby geometry
        probe.resolution = 128;

        AddLoopingAudio(fountain.transform, "Fountain");

        // ---------- Lantern (Blender model or placeholder) + point light ----------
        var lantern = new GameObject("Lantern");
        lantern.transform.position = new Vector3(5f, 0f, 5f);
        string lanternFbx = FindFile(ModelDir, "Lantern");
        if (lanternFbx != null)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(lanternFbx), lantern.transform);
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => lanternM).ToArray();
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) r.gameObject.AddComponent<MeshCollider>();
        }
        else
        {
            Prim(PrimitiveType.Cylinder, "Placeholder_Pole", lantern.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.15f, 0.6f, 0.15f), lanternM);
            Prim(PrimitiveType.Cube, "Placeholder_Head", lantern.transform, new Vector3(0f, 1.4f, 0f), new Vector3(0.35f, 0.4f, 0.35f), lanternM);
        }
        foreach (Transform t in lantern.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, SmallStatic);
        var lanternLight = MakeLight("Lantern (Point)", LightType.Point, new Color(1f, 0.62f, 0.28f), 3f,
                                     new Vector3(5f, 1.75f, 4.6f), Quaternion.identity, LightmapBakeType.Mixed, bias: 0.3f, normalBias: 0.4f);
        lanternLight.range = 8f;
        lanternLight.transform.SetParent(lantern.transform, true);

        // ---------- Door (hinge pivot with Animator) + trigger + spot light ----------
        var doorClip = CreateDoorClip();
        var doorController = CreateDoorController(doorClip);
        var hinge = new GameObject("DoorHinge");
        hinge.transform.position = new Vector3(-1f, 0f, 10f);   // left edge of the doorway: the door swings around this point
        var doorAnimator = hinge.AddComponent<Animator>();
        doorAnimator.runtimeAnimatorController = doorController;
        // Box takes a WORLD centre: the middle of the doorway. As a child of the hinge it ends up 1 m to the
        // hinge's right, so rotating the hinge swings the panel like a real door. Not static: it moves.
        Box("DoorPanel", hinge.transform, new Vector3(0f, 1.2f, 10f), new Vector3(1.96f, 2.38f, 0.12f), wood, 0);

        var trigger = new GameObject("DoorTriggerZone");
        trigger.transform.position = new Vector3(0f, 1f, 8.6f);
        var triggerBox = trigger.AddComponent<BoxCollider>();
        triggerBox.isTrigger = true;
        triggerBox.size = new Vector3(3f, 2f, 2.5f);
        trigger.AddComponent<Rigidbody>().isKinematic = true;   // guarantees trigger events with the CharacterController
        var doorTrigger = trigger.AddComponent<DoorTrigger>();
        doorTrigger.doorAnimator = doorAnimator;
        doorTrigger.creak = AddOneShotAudio(trigger.transform, "DoorCreak");

        var doorSpot = MakeLight("Door (Spot)", LightType.Spot, new Color(1f, 0.9f, 0.75f), 6f,
                                 new Vector3(0f, 3.6f, 8.2f), Quaternion.Euler(65f, 0f, 0f), LightmapBakeType.Realtime, bias: 0.3f, normalBias: 0.4f);
        doorSpot.range = 9f;
        doorSpot.spotAngle = 70f;

        // ---------- Crates (Rigidbody, procedural checker texture) + sparks ----------
        var sparks = MakeParticles("Sparks", null, Vector3.zero, sparksM, looping: false);
        var sparksMain = sparks.main;
        sparksMain.playOnAwake = false;
        sparksMain.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
        sparksMain.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        sparksMain.startSize = 0.05f;
        sparksMain.gravityModifier = 1f;
        var sparksEmission = sparks.emission; sparksEmission.enabled = false;   // only Emit() from Crate.Hit
        var sparksShape = sparks.shape; sparksShape.shapeType = ParticleSystemShapeType.Sphere; sparksShape.radius = 0.05f;

        var thud = FindAsset<AudioClip>(AudioDir, "Thud");
        var crates = new GameObject("Crates");
        Vector3 crateBase = new Vector3(5f, 0f, -5f);
        const float s = 0.8f;   // crate size in metres
        Vector3[] stack = {   // a small pyramid: 3 + 2 + 1
            new Vector3(-s, 0, 0), new Vector3(0, 0, 0), new Vector3(s, 0, 0),
            new Vector3(-s * 0.5f, s, 0), new Vector3(s * 0.5f, s, 0), new Vector3(0, 2 * s, 0) };
        for (int i = 0; i < stack.Length; i++)
        {
            var crate = Prim(PrimitiveType.Cube, "Crate_" + i, crates.transform, crateBase + stack[i] + Vector3.up * (s * 0.5f + 0.01f), Vector3.one * s, crateM);
            var body = crate.AddComponent<Rigidbody>();
            body.mass = 3f;                      // kg; gravity is on by default
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var audio = crate.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;             // 3D sound
            var c = crate.AddComponent<Crate>();
            c.thud = thud;
            c.sparks = sparks;
            crate.AddComponent<ProceduralTexture>();   // runtime checkerboard
        }

        // ---------- Floating crystal (Spinner) on a pillar ----------
        var pillar = Prim(PrimitiveType.Cylinder, "CrystalPillar", null, new Vector3(-5f, 0.6f, -5f), new Vector3(0.5f, 0.6f, 0.5f), stone);
        GameObjectUtility.SetStaticEditorFlags(pillar, SmallStatic);
        var crystalGO = Prim(PrimitiveType.Cube, "Crystal (Spinner)", null, new Vector3(-5f, 2f, -5f), new Vector3(0.3f, 0.55f, 0.3f), crystal);
        crystalGO.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        Object.DestroyImmediate(crystalGO.GetComponent<Collider>());
        crystalGO.AddComponent<Spinner>();

        // ---------- Bezier path + drone ----------
        var pathGO = new GameObject("DronePath (Bezier)");
        var path = pathGO.AddComponent<BezierPath>();
        Vector3[] cps = { new Vector3(-6f, 4f, 0f), new Vector3(-6f, 5.5f, 7f), new Vector3(6f, 3f, 7f), new Vector3(6f, 4f, 0f) };
        for (int i = 0; i < 4; i++)
        {
            var cp = new GameObject("P" + i);
            cp.transform.SetParent(pathGO.transform);
            cp.transform.position = cps[i];
            path.controlPoints[i] = cp.transform;
        }
        var drone = new GameObject("Drone");
        var droneBody = Prim(PrimitiveType.Cube, "Body", drone.transform, Vector3.zero, new Vector3(0.45f, 0.12f, 0.45f), droneM);
        var droneEyeGO = Prim(PrimitiveType.Sphere, "Eye", drone.transform, new Vector3(0f, 0f, 0.25f), Vector3.one * 0.12f, droneEye);
        Object.DestroyImmediate(droneBody.GetComponent<Collider>());
        Object.DestroyImmediate(droneEyeGO.GetComponent<Collider>());
        path.rider = drone.transform;
        drone.transform.position = cps[0];

        // ---------- Light probes (for dynamic objects: player, crates, orrery, drone) ----------
        var probesGO = new GameObject("LightProbeGroup");
        var probeGroup = probesGO.AddComponent<LightProbeGroup>();
        var positions = new System.Collections.Generic.List<Vector3>();
        for (float x = -8f; x <= 8f; x += 4f)
        for (float z = -8f; z <= 8f; z += 4f)
        {
            positions.Add(new Vector3(x, 0.5f, z));
            positions.Add(new Vector3(x, 3f, z));
        }
        probeGroup.probePositions = positions.ToArray();

        // ---------- Player (Mixamo character or capsule placeholder) ----------
        var player = new GameObject("Player") { tag = "Player" };
        player.transform.position = new Vector3(0f, 0.05f, -6f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0f, 0.9f, 0f);
        var pc = player.AddComponent<PlayerController>();
        pc.actions = actions;
        pc.animator = CreateCharacterVisual(player.transform);

        // ---------- Camera ----------
        var camGO = new GameObject("Main Camera") { tag = "MainCamera" };
        camGO.transform.position = new Vector3(0f, 3f, -11f);
        var cam = camGO.AddComponent<Camera>();
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 150f;
        cam.useOcclusionCulling = true;
        cam.allowMSAA = false;
        camGO.AddComponent<AudioListener>();
        var camData = cam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = true;
        camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;   // FXAA: cheap screen-space AA (WebGL)
        var follow = camGO.AddComponent<CameraController>();
        follow.actions = actions;
        follow.target = player.transform;
        camGO.AddComponent<ClickInteractor>().actions = actions;
        pc.cameraRig = follow;

        // ---------- Post-processing volume ----------
        var volumeGO = new GameObject("Global Volume (PostFX)");
        var volume = volumeGO.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.sharedProfile = CreatePostProfile();

        // ---------- UI / game logic ----------
        var ui = new GameObject("GameUI");
        ui.AddComponent<PauseMenu>().actions = actions;
        var debug = ui.AddComponent<DebugOverlay>();
        debug.actions = actions; debug.cam = cam;
        var label = ui.AddComponent<OrreryLabel>();
        label.moon = moonBody.transform; label.cam = cam;
        AddMusic(ui.transform);

        // ---------- Lighting settings (mixed lighting, baked indirect) ----------
        Lightmapping.lightingSettings = CreateLightingSettings();

        EditorSceneManager.SaveScene(scene, GameScenePath);
    }

    // =====================================================================================
    // HELPERS: objects
    // =====================================================================================
    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // Box in WORLD coordinates (used for walls and the door panel)
    static GameObject Box(string name, Transform parent, Vector3 worldCentre, Vector3 size, Material mat, StaticEditorFlags flags)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = worldCentre;
        go.transform.localScale = size;
        go.transform.SetParent(parent, true);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        GameObjectUtility.SetStaticEditorFlags(go, flags);
        return go;
    }

    static Light MakeLight(string name, LightType type, Color color, float intensity, Vector3 pos, Quaternion rot,
                           LightmapBakeType mode, float bias, float normalBias)
    {
        var go = new GameObject(name);
        go.transform.SetPositionAndRotation(pos, rot);
        var light = go.AddComponent<Light>();
        light.type = type;
        light.color = color;
        light.intensity = intensity;
        light.lightmapBakeType = mode;          // Mixed = realtime direct light + baked indirect bounce
        light.shadows = LightShadows.Soft;      // real-time shadows on every light
        light.shadowStrength = 0.85f;
        // Use our own bias values instead of the URP asset's defaults (see the acne/Peter Panning note above)
        light.GetUniversalAdditionalLightData().usePipelineSettings = false;
        light.shadowBias = bias;
        light.shadowNormalBias = normalBias;
        return light;
    }

    static ParticleSystem MakeParticles(string name, Transform parent, Vector3 localPos, Material mat, bool looping)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = looping;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 400;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        return ps;
    }

    static Animator CreateCharacterVisual(Transform player)
    {
        string charPath = FindFile(ModelDir, "Character");
        if (charPath == null)
        {
            // Placeholder: capsule + a "nose" so you can see which way it faces
            var body = Prim(PrimitiveType.Capsule, "Placeholder_Body", player, new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 0.9f, 0.6f),
                            LitMaterial("PlayerPlaceholder", new Color(0.8f, 0.5f, 0.3f), 0.3f));
            Object.DestroyImmediate(body.GetComponent<Collider>());
            var nose = Prim(PrimitiveType.Cube, "Placeholder_Nose", player, new Vector3(0f, 1.5f, 0.3f), new Vector3(0.15f, 0.15f, 0.2f),
                            AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/PlayerPlaceholder.mat"));
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            return null;
        }

        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(charPath), player);
        model.transform.localPosition = Vector3.zero;
        var animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.applyRootMotion = false;   // "In Place" clips; PlayerController moves the character
        animator.runtimeAnimatorController = CreatePlayerController();
        return animator;
    }

    // Idle -> Walk -> Run, 1D blend tree on "Speed" (m/s)
    static AnimatorController CreatePlayerController()
    {
        string path = AnimDir + "/PlayerAnimator.controller";
        AssetDatabase.DeleteAsset(path);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        float[] thresholds = { 0f, 2f, 5f };   // same numbers as walkSpeed/runSpeed in PlayerController
        string[] names = { "Idle", "Walk", "Run" };
        for (int i = 0; i < 3; i++)
        {
            var clip = LoadClip(FindFile(AnimDir, names[i]));
            if (clip != null) tree.AddChild(clip, thresholds[i]);
            else Debug.LogWarning($"[Builder] Animations/{names[i]}.fbx missing - blend tree has no {names[i]} clip.");
        }
        EditorUtility.SetDirty(tree);
        return controller;
    }

    // Door: 0 -> -100 degrees around Y in 1.5 s with an ease-in-out curve (slow start, fast middle, slow end)
    // Created only ONCE: if DoorOpen.anim already exists we keep it, so curves you tweak by hand
    // in the Animation window survive re-running the builder. Delete the file to regenerate it.
    static AnimationClip CreateDoorClip()
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/DoorOpen.anim");
        if (existing != null) return existing;

        var clip = new AnimationClip { name = "DoorOpen" };
        var y = AnimationCurve.EaseInOut(0f, 0f, 1.5f, -100f);   // negative = swings outward (+Z)
        var zero = AnimationCurve.Constant(0f, 1.5f, 0f);
        // "localEulerAnglesRaw" is the property the Animation window uses for Rotation in Euler mode
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.x"), zero);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.y"), y);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.z"), zero);
        SaveAsset(clip, AnimDir + "/DoorOpen.anim");
        return clip;
    }

    // Closed --(trigger "Open")--> Open (plays DoorOpen once and holds the last frame)
    static AnimatorController CreateDoorController(AnimationClip openClip)
    {
        string path = AnimDir + "/DoorController.controller";
        AssetDatabase.DeleteAsset(path);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Open", AnimatorControllerParameterType.Trigger);
        var sm = controller.layers[0].stateMachine;
        var closed = sm.AddState("Closed");
        var open = sm.AddState("Open");
        open.motion = openClip;
        sm.defaultState = closed;
        var transition = closed.AddTransition(open);
        transition.AddCondition(AnimatorConditionMode.If, 0f, "Open");
        transition.hasExitTime = false;   // react immediately
        transition.duration = 0f;
        return controller;
    }

    static VolumeProfile CreatePostProfile()
    {
        string path = SceneDir + "/CourtyardPostFX.asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        var tone = profile.Add<Tonemapping>(true);
        tone.mode.Override(TonemappingMode.ACES);   // filmic HDR -> LDR mapping
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1f);              // only HDR values > 1 glow (sun, crystal, sparks)
        bloom.intensity.Override(0.8f);
        bloom.scatter.Override(0.6f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.3f);
        vignette.smoothness.Override(0.4f);

        // Volume components must be stored as sub-assets of the profile
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    static LightingSettings CreateLightingSettings()
    {
        string path = SceneDir + "/CourtyardLighting.lighting";
        AssetDatabase.DeleteAsset(path);
        var ls = new LightingSettings
        {
            name = "CourtyardLighting",
            bakedGI = true,                                    // lightmaps for static objects
            realtimeGI = false,                                // Enlighten off (not supported on WebGL anyway)
            mixedBakeMode = MixedLightingMode.IndirectOnly,    // "Baked Indirect": direct + shadows stay real-time
            lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
            lightmapResolution = 10f,                          // texels per metre (small = quick bake, small download)
            lightmapMaxSize = 1024,
            directionalityMode = LightmapsMode.NonDirectional, // cheaper on WebGL
            indirectSampleCount = 256,
        };
        AssetDatabase.CreateAsset(ls, path);
        return ls;
    }

    // =====================================================================================
    // HELPERS: materials & assets
    // =====================================================================================
    static Material LitMaterial(string name, Color color, float smoothness, float metallic = 0f, Color? emission = null)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);   // HDR > 1 -> picked up by bloom
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        SaveAsset(m, $"{MatDir}/{name}.mat");
        return m;
    }

    static Material BlinnPhongMaterial(string name, Color color, Texture2D normal, float bumpScale, float shininess, Color emission)
    {
        var m = new Material(Shader.Find("Orrery/BlinnPhong")) { name = name };
        m.SetColor("_BaseColor", color);
        if (normal != null) m.SetTexture("_BumpMap", normal);
        m.SetFloat("_BumpScale", bumpScale);
        m.SetFloat("_Shininess", shininess);
        m.SetColor("_EmissionColor", emission);
        SaveAsset(m, $"{MatDir}/{name}.mat");
        return m;
    }

    // PBR (URP/Lit, metallic workflow): albedo + normal + metallic/smoothness + AO
    static Material LanternPbrMaterial()
    {
        const string dir = TexDir + "/Lantern";
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "LanternPBR" };
        m.SetColor("_BaseColor", Color.white);

        var albedo = LoadTex(dir, "Lantern_Color");
        if (albedo != null) m.SetTexture("_BaseMap", albedo);
        else m.SetColor("_BaseColor", new Color(0.25f, 0.22f, 0.2f));

        var normal = LoadTex(dir, "Lantern_Normal");
        if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }

        // URP wants metallic in R and smoothness (= 1 - roughness) in A of ONE texture -> pack it.
        var packed = PackMetallicSmoothness(FindFile(dir, "Lantern_Metallic"), FindFile(dir, "Lantern_Roughness"));
        if (packed != null)
        {
            m.SetTexture("_MetallicGlossMap", packed);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Smoothness", 1f);   // multiplier on the map's alpha
        }
        else { m.SetFloat("_Metallic", 0.8f); m.SetFloat("_Smoothness", 0.45f); }

        var ao = LoadTex(dir, "Lantern_AO");
        if (ao != null) { m.SetTexture("_OcclusionMap", ao); m.EnableKeyword("_OCCLUSIONMAP"); }

        SaveAsset(m, MatDir + "/LanternPBR.mat");
        return m;
    }

    static Texture2D PackMetallicSmoothness(string metalPath, string roughPath)
    {
        if (roughPath == null) return null;
        // LoadImage decodes the PNG/JPG file directly, so the import settings don't need Read/Write enabled
        var rough = new Texture2D(2, 2); rough.LoadImage(File.ReadAllBytes(roughPath));
        Texture2D metal = null;
        if (metalPath != null) { metal = new Texture2D(2, 2); metal.LoadImage(File.ReadAllBytes(metalPath)); }

        const int size = 1024;
        var outTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
            float metallic = metal != null ? metal.GetPixelBilinear(u, v).r : 1f;   // no map -> fully metal
            float smoothness = 1f - rough.GetPixelBilinear(u, v).r;
            pixels[y * size + x] = new Color(metallic, 0f, 0f, smoothness);
        }
        outTex.SetPixels(pixels);
        outTex.Apply();
        return SavePng(outTex, GenDir + "/Lantern_MetallicSmoothness.png", TextureImporterType.Default, false);
    }

    static Material ParticleMaterial(string name, Material baseMat, Texture2D tex, Color color)
    {
        var m = new Material(baseMat) { name = name };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", color);
        SaveAsset(m, $"{MatDir}/{name}.mat");
        return m;
    }

    static Material SkyboxMaterial()
    {
        Material m;
        var hdr = LoadTex(TexDir + "/Skybox", "Skybox");
        if (hdr != null)
        {
            m = new Material(Shader.Find("Skybox/Panoramic")) { name = "SkyboxDusk" };
            m.SetTexture("_MainTex", hdr);
            m.SetFloat("_Mapping", 1f);     // Latitude-Longitude (equirectangular) layout
            m.SetFloat("_ImageType", 0f);   // full 360 degrees
            m.SetFloat("_Exposure", 0.8f);
        }
        else
        {
            // Placeholder until the Poly Haven HDRI is downloaded
            m = new Material(Shader.Find("Skybox/Procedural")) { name = "SkyboxDusk" };
            m.SetColor("_SkyTint", new Color(0.55f, 0.35f, 0.55f));
            m.SetColor("_GroundColor", new Color(0.15f, 0.12f, 0.15f));
            m.SetFloat("_AtmosphereThickness", 1.6f);
            m.SetFloat("_Exposure", 0.7f);
            m.SetFloat("_SunSize", 0.02f);
        }
        SaveAsset(m, MatDir + "/SkyboxDusk.mat");
        return m;
    }

    static void AddMusic(Transform parent)
    {
        var clip = FindAsset<AudioClip>(AudioDir, "Music");
        if (clip == null) return;
        var go = new GameObject("Music");
        go.transform.SetParent(parent, false);
        var src = go.AddComponent<AudioSource>();
        src.clip = clip; src.loop = true; src.playOnAwake = true; src.volume = 0.4f;
        src.spatialBlend = 0f;   // 2D: same volume everywhere
    }

    static void AddLoopingAudio(Transform parent, string clipName)
    {
        var clip = FindAsset<AudioClip>(AudioDir, clipName);
        if (clip == null) return;
        var src = parent.gameObject.AddComponent<AudioSource>();
        src.clip = clip; src.loop = true; src.playOnAwake = true;
        src.spatialBlend = 1f;                       // 3D: louder when you're close
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 2f; src.maxDistance = 14f;
    }

    static AudioSource AddOneShotAudio(Transform parent, string clipName)
    {
        var clip = FindAsset<AudioClip>(AudioDir, clipName);
        if (clip == null) return null;
        var src = parent.gameObject.AddComponent<AudioSource>();
        src.clip = clip; src.playOnAwake = false; src.spatialBlend = 1f;
        return src;
    }

    // Finds "folder/name.<any extension>" (exact file name, not a substring match)
    static string FindFile(string folder, string name)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return null;
        return AssetDatabase.FindAssets(name, new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == name && !AssetDatabase.IsValidFolder(p));
    }

    static T FindAsset<T>(string folder, string name) where T : Object
    {
        string p = FindFile(folder, name);
        return p == null ? null : AssetDatabase.LoadAssetAtPath<T>(p);
    }

    static Texture2D LoadTex(string folder, string name) => FindAsset<Texture2D>(folder, name);

    static AnimationClip LoadClip(string fbxPath)
    {
        if (fbxPath == null) return null;
        return AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }

    static Texture2D SavePng(Texture2D tex, string path, TextureImporterType type, bool sRGB)
    {
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = type;
        imp.sRGBTexture = sRGB;                       // colour = sRGB, data (noise, masks) = linear
        imp.alphaIsTransparency = sRGB;
        imp.mipmapEnabled = true;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.filterMode = FilterMode.Trilinear;
        imp.anisoLevel = 4;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void SaveAsset(Object obj, string path)
    {
        AssetDatabase.DeleteAsset(path);   // rebuild from scratch every time
        AssetDatabase.CreateAsset(obj, path);
    }

    static void EnsureFolders()
    {
        foreach (var dir in new[] { MatDir, GenDir, AnimDir, ModelDir, AudioDir, SceneDir, TexDir + "/Lantern", TexDir + "/Floor", TexDir + "/Skybox" })
            Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
    }
}
