// CourtyardBuilder.Player.cs - player, camera, menus/labels, and the Idle/Walk/Run blend tree
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public static partial class CourtyardBuilder
{
    static void BuildPlayerAndCamera()
    {
        var actions = Load<InputActionAsset>("Input/Controls.inputactions");

        // Player: CharacterController (collides with walls, walks on the ground mesh) + our script
        var player = new GameObject("Player") { tag = "Player" };
        player.transform.position = new Vector3(0f, 0.05f, -5f);
        var body = player.AddComponent<CharacterController>();
        body.center = new Vector3(0f, 0.9f, 0f);
        body.height = 1.8f;
        body.radius = 0.3f;
        var controller = player.AddComponent<PlayerController>();
        controller.actions = actions;

        var model = Load<GameObject>("Models/Character.fbx");
        if (model != null)   // Mixamo character with the blend tree
        {
            var character = (GameObject)PrefabUtility.InstantiatePrefab(model, player.transform);
            var animator = character.GetComponent<Animator>();
            animator.runtimeAnimatorController = CreatePlayerController();
            animator.applyRootMotion = false;   // "In Place" animations: the script moves the player
            controller.animator = animator;
        }
        else                 // placeholder until the Mixamo files are added
        {
            var capsule = Prim(PrimitiveType.Capsule, "Placeholder", player.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 0.9f, 0.6f), Lit("Player", new Color(0.8f, 0.5f, 0.3f), 0.3f));
            Object.DestroyImmediate(capsule.GetComponent<Collider>());
        }

        // Camera: follow script, click raycasts, FXAA anti-aliasing and post-processing on
        var camGO = new GameObject("Main Camera") { tag = "MainCamera" };
        camGO.transform.position = new Vector3(0f, 3f, -10f);
        var cam = camGO.AddComponent<Camera>();
        cam.orthographicSize = 10f;                  // used by the top-down view
        cam.useOcclusionCulling = true;
        var urpCamera = cam.GetUniversalAdditionalCameraData();
        urpCamera.renderPostProcessing = true;
        urpCamera.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        camGO.AddComponent<AudioListener>();
        var follow = camGO.AddComponent<CameraController>();
        follow.actions = actions;
        follow.target = player.transform;
        camGO.AddComponent<ClickInteractor>().actions = actions;
        controller.cameraTransform = camGO.transform;

        // Background music (2D, loops)
        var music = camGO.AddComponent<AudioSource>();
        music.clip = Load<AudioClip>("Audio/Music.ogg");
        music.loop = true;
        music.volume = 0.4f;

        // Pause menu, the Moon's local/world position label, and the coin counter
        var ui = new GameObject("UI");
        ui.AddComponent<PauseMenu>().actions = actions;
        var label = ui.AddComponent<OrreryLabel>();
        label.actions = actions;
        label.moon = moon;
        label.cam = cam;
        ui.AddComponent<CoinCounter>();
    }

    // 1D blend tree on "Speed" (m/s): 0 = Idle, 2 = Walk, 5 = Run
    static AnimatorController CreatePlayerController()
    {
        string path = Root + "/Animations/PlayerAnimator.controller";
        AssetDatabase.DeleteAsset(path);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.CreateBlendTreeInController("Locomotion", out BlendTree tree);
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(LoadClip("Animations/Idle.fbx"), 0f);
        tree.AddChild(LoadClip("Animations/Walk.fbx"), 2f);
        tree.AddChild(LoadClip("Animations/Run.fbx"), 5f);
        return controller;
    }
}
