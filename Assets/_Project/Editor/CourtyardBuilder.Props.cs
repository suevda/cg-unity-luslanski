// CourtyardBuilder.Props.cs - the objects inside the courtyard
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class CourtyardBuilder
{
    static Transform moon;   // remembered for the on-screen label (Player file)

    // Sun -> Planet -> Moon. Each body spins (Orbit.cs); children are offset, so they orbit their parent.
    static void BuildOrrery()
    {
        var normal = Load<Texture>("Textures/Lantern/Lantern_Normal.png");   // metal plate bumps
        var orrery = new GameObject("Orrery").transform;
        var pedestal = Prim(PrimitiveType.Cylinder, "Pedestal", orrery, new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 0.5f, 1.2f), stone);
        GameObjectUtility.SetStaticEditorFlags(pedestal, StaticFlags);

        var sun = Prim(PrimitiveType.Sphere, "Sun", orrery, new Vector3(0f, 1.8f, 0f), Vector3.one, BlinnPhong("Sun", new Color(1f, 0.75f, 0.3f), normal, new Color(2.5f, 1.2f, 0.3f)));
        sun.AddComponent<Orbit>().degreesPerSecond = 12f;
        var planet = Prim(PrimitiveType.Sphere, "Planet", sun.transform, new Vector3(2.2f, 0f, 0f), Vector3.one * 0.35f, BlinnPhong("Planet", new Color(0.25f, 0.45f, 0.9f), normal, Color.black));
        planet.AddComponent<Orbit>().degreesPerSecond = 60f;
        var moonGO = Prim(PrimitiveType.Sphere, "Moon", planet.transform, new Vector3(1.6f, 0f, 0f), Vector3.one * 0.4f, BlinnPhong("Moon", new Color(0.75f, 0.75f, 0.78f), normal, Color.black));
        moonGO.AddComponent<Orbit>().degreesPerSecond = 30f;
        moon = moonGO.transform;
    }

    static void BuildFountain()
    {
        var fountain = new GameObject("Fountain").transform;
        fountain.position = new Vector3(-3.5f, 0f, 2.5f);
        var basin = Prim(PrimitiveType.Cylinder, "Basin", fountain, new Vector3(0f, 0.35f, 0f), new Vector3(2.4f, 0.35f, 2.4f), stone);
        GameObjectUtility.SetStaticEditorFlags(basin, StaticFlags);

        // Water surface just above the basin; its noise texture is made at runtime by ProceduralTexture
        var waterMat = new Material(Shader.Find("Orrery/Water"));
        Save(waterMat, "Materials/Water.mat");
        var water = Prim(PrimitiveType.Cylinder, "Water", fountain, new Vector3(0f, 0.72f, 0f), new Vector3(2.2f, 0.01f, 2.2f), waterMat);
        Object.DestroyImmediate(water.GetComponent<Collider>());
        water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        var noise = water.AddComponent<ProceduralTexture>();
        noise.perlin = true;
        noise.textureSlot = "_NoiseTex";
        noise.colorA = Color.black;
        noise.colorB = Color.white;

        // Spray: particles shot upward in a narrow cone, pulled down by gravity
        var spray = Particles("Spray", fountain, new Vector3(0f, 0.75f, 0f));
        spray.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);    // the cone points along local +Z -> up
        var main = spray.main;
        main.startSpeed = 3.5f;
        main.startLifetime = 1.1f;
        main.startSize = 0.08f;
        main.gravityModifier = 1f;
        main.startColor = new Color(0.8f, 0.9f, 1f, 0.6f);
        var shape = spray.shape;
        shape.angle = 15f;
        shape.radius = 0.05f;

        // Reflection probe: a baked cube map of the surroundings, used by the water's Fresnel rim
        var probe = new GameObject("Reflection Probe").AddComponent<ReflectionProbe>();
        probe.transform.position = fountain.position + Vector3.up * 1.5f;
        probe.mode = ReflectionProbeMode.Baked;
        probe.size = new Vector3(6f, 4f, 6f);
    }

    // Blender model with a PBR material (albedo, normal, metallic/smoothness, AO), plus a point light
    static void BuildLantern()
    {
        var pbr = Lit("Lantern", Color.white, 1f);
        pbr.SetTexture("_BaseMap", Load<Texture>("Textures/Lantern/Lantern_Color.png"));
        pbr.SetTexture("_BumpMap", Load<Texture>("Textures/Lantern/Lantern_Normal.png"));
        pbr.SetTexture("_MetallicGlossMap", Load<Texture>("Textures/Lantern/Lantern_MetallicSmoothness.png"));
        pbr.SetTexture("_OcclusionMap", Load<Texture>("Textures/Lantern/Lantern_AO.png"));
        pbr.EnableKeyword("_NORMALMAP");
        pbr.EnableKeyword("_METALLICSPECGLOSSMAP");
        pbr.EnableKeyword("_OCCLUSIONMAP");

        var lantern = new GameObject("Lantern").transform;
        lantern.position = new Vector3(4f, 0f, 4f);
        var model = Load<GameObject>("Models/Lantern.fbx");
        if (model != null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, lantern);
            foreach (var r in instance.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = pbr;
                r.gameObject.AddComponent<MeshCollider>();   // so the player can't walk through it
            }
        }
        else   // placeholder until Lantern.fbx is made in Blender
        {
            Prim(PrimitiveType.Cylinder, "Placeholder Pole", lantern, new Vector3(0f, 0.6f, 0f), new Vector3(0.15f, 0.6f, 0.15f), pbr);
            Prim(PrimitiveType.Cube, "Placeholder Head", lantern, new Vector3(0f, 1.4f, 0f), new Vector3(0.35f, 0.4f, 0.35f), pbr);
        }
        foreach (Transform t in lantern.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticFlags);

        var light = MakeLight("Lantern Light", LightType.Point, new Color(1f, 0.62f, 0.28f), 3f,
                              new Vector3(4f, 1.75f, 3.6f), Quaternion.identity, 0.3f, 0.4f);
        light.range = 8f;
    }

    // Three physics crates (Rigidbody + gravity) with a runtime checkerboard texture
    static void BuildCrates()
    {
        var sparks = Particles("Sparks", null, Vector3.zero);
        var main = sparks.main;
        main.playOnAwake = false;
        main.startSpeed = 4f;
        main.startLifetime = 0.5f;
        main.startSize = 0.05f;
        main.gravityModifier = 1f;
        main.startColor = new Color(1f, 0.6f, 0.2f);
        var emission = sparks.emission;
        emission.enabled = false;   // only Crate.Hit() emits sparks

        var crateMat = Lit("Crate", Color.white, 0.2f);
        Vector3[] positions = { new Vector3(2.6f, 0.41f, -2.5f), new Vector3(3.4f, 0.41f, -2.5f), new Vector3(3f, 1.22f, -2.5f) };
        foreach (var position in positions)
        {
            var crate = Prim(PrimitiveType.Cube, "Crate", null, position, Vector3.one * 0.8f, crateMat);
            crate.AddComponent<Rigidbody>().mass = 3f;
            crate.AddComponent<AudioSource>().clip = Load<AudioClip>("Audio/Thud.ogg");
            crate.GetComponent<AudioSource>().playOnAwake = false;
            crate.GetComponent<AudioSource>().spatialBlend = 1f;   // 3D sound
            crate.AddComponent<Crate>().sparks = sparks;
            crate.AddComponent<ProceduralTexture>();
        }
    }

    // A coin that rolls around a Bezier loop on the floor (BezierPath.cs moves it)
    static void BuildRollingCoin(Material gold)
    {
        var path = new GameObject("Coin Path").AddComponent<BezierPath>();
        // y = 0.2 = the coin's radius, so its edge touches the floor
        Vector3[] points = { new Vector3(-6.5f, 0.2f, 0f), new Vector3(-6.5f, 0.2f, 7f), new Vector3(6.5f, 0.2f, 7f), new Vector3(6.5f, 0.2f, 0f) };
        var controls = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            controls[i] = new GameObject("P" + i).transform;
            controls[i].SetParent(path.transform);
            controls[i].position = points[i];
        }
        path.p0 = controls[0]; path.p1 = controls[1]; path.p2 = controls[2]; path.p3 = controls[3];

        // The path turns the parent to face along the curve; the coin child is turned 90 degrees
        // around Z so its flat sides face left/right, like a wheel rolling forward
        var carrier = new GameObject("Rolling Coin").transform;
        carrier.position = points[0];
        path.drone = carrier;
        var coin = Prim(PrimitiveType.Cylinder, "Coin", carrier, Vector3.zero, new Vector3(0.4f, 0.03f, 0.4f), gold);   // local (0,0,0) = right on the path
        coin.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        coin.GetComponent<Collider>().isTrigger = true;
        coin.AddComponent<Rigidbody>().isKinematic = true;
        coin.AddComponent<Coin>();
    }

    // Two doors that share one Animator Controller: the courtyard door, and the outer door at the
    // back of the small room behind it, which opens onto the terrain.
    static void BuildDoor()
    {
        var controller = CreateDoorController();
        var wood = Lit("Wood", new Color(0.4f, 0.25f, 0.14f), 0.25f);   // made once, shared by both doors
        MakeDoor("Door", new Vector3(-1f, 0f, 8f), new Vector3(0f, 1f, 6.6f), new Vector3(3f, 2f, 2.5f), controller, wood);
        MakeDoor("Outer Door", new Vector3(-1f, 0f, 11f), new Vector3(0f, 1f, 10f), new Vector3(2.5f, 2f, 1.5f), controller, wood);

        var spot = MakeLight("Door Light", LightType.Spot, new Color(1f, 0.9f, 0.75f), 3f,
                             new Vector3(0f, 3.6f, 5f), Quaternion.Euler(55f, 0f, 0f), 0.3f, 0.4f);
        spot.range = 9f;
        spot.spotAngle = 70f;
    }

    // A door = a hinge with an Animator. Walking into the trigger box plays DoorOpen.anim.
    static void MakeDoor(string name, Vector3 hingePosition, Vector3 triggerPosition, Vector3 triggerSize, AnimatorController controller, Material wood)
    {
        var hinge = new GameObject(name + " Hinge");
        hinge.transform.position = hingePosition;                        // left edge of the doorway
        Prim(PrimitiveType.Cube, name, hinge.transform, new Vector3(1f, 1.2f, 0f), new Vector3(1.96f, 2.38f, 0.12f), wood);
        var animator = hinge.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        var trigger = new GameObject(name + " Trigger");
        trigger.transform.position = triggerPosition;
        var box = trigger.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = triggerSize;
        trigger.AddComponent<Rigidbody>().isKinematic = true;   // makes sure trigger events fire
        trigger.AddComponent<DoorTrigger>().door = animator;
    }

    // 7 gold coins standing on the ground (one is hidden behind the door) + 1 rolling coin.
    // The standing coins sink/rise, spin and pulse (Spinner.cs).
    static void BuildCoins()
    {
        var gold = Lit("Gold", new Color(1f, 0.78f, 0.25f), 0.8f);
        gold.SetFloat("_Metallic", 1f);
        Vector3[] spots = { new Vector3(-6.5f, 0f, -6.5f), new Vector3(6.5f, 0f, -6.5f), new Vector3(-6.5f, 0f, 6.5f), new Vector3(6.5f, 0f, 6.5f),
                            new Vector3(0f, 0f, -2.5f), new Vector3(-3f, 0f, -2.5f), new Vector3(0f, 0f, 9.5f) };
        var coins = new GameObject("Coins").transform;
        foreach (var spot in spots)
        {
            // A flat cylinder turned on its edge: 0.4 m wide, its bottom 2 cm into the ground
            var coin = Prim(PrimitiveType.Cylinder, "Coin", coins, spot + Vector3.up * 0.18f, new Vector3(0.4f, 0.03f, 0.4f), gold);
            coin.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            coin.GetComponent<Collider>().isTrigger = true;           // walk through it -> OnTriggerEnter
            coin.AddComponent<Rigidbody>().isKinematic = true;        // makes sure trigger events fire
            coin.AddComponent<Coin>();
            coin.AddComponent<Spinner>();
        }
        BuildRollingCoin(gold);
    }

    // States: Closed --("Open" trigger)--> Open. DoorOpen.anim turns the hinge 0 -> -100 degrees
    // in 1.5 s with an ease-in-out curve. The clip is only created once, so hand edits are kept.
    static AnimatorController CreateDoorController()
    {
        string clipPath = Root + "/Animations/DoorOpen.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            var curve = AnimationCurve.EaseInOut(0f, 0f, 1.5f, -100f);   // slow start, fast middle, slow end
            var zero = AnimationCurve.Constant(0f, 1.5f, 0f);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.x"), zero);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.y"), curve);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "localEulerAnglesRaw.z"), zero);
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        string path = Root + "/Animations/DoorController.controller";
        AssetDatabase.DeleteAsset(path);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Open", AnimatorControllerParameterType.Trigger);
        var states = controller.layers[0].stateMachine;
        var closed = states.AddState("Closed");
        var open = states.AddState("Open");
        open.motion = clip;
        var transition = closed.AddTransition(open);
        transition.AddCondition(AnimatorConditionMode.If, 0f, "Open");
        transition.hasExitTime = false;
        transition.duration = 0f;
        return controller;
    }
}
