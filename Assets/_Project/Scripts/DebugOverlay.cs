// DebugOverlay.cs   [B] F1 (or backquote, because F1 opens browser help in Chrome)
// Shows FPS / frame time and lets you toggle real-time shadows and post-processing,
// to check the >= 30 FPS WebGL target and see what each feature costs.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public class DebugOverlay : MonoBehaviour
{
    public InputActionAsset actions;
    public Camera cam;

    InputAction debugAction;
    float smoothedDelta = 1f / 60f;
    bool shadowsOn = true, postOn = true;
    Light[] lights;
    LightShadows[] originalShadows;   // remember each light's shadow type so we can restore it

    void Awake()
    {
        debugAction = actions.FindAction("Player/Debug", true);
        lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        originalShadows = new LightShadows[lights.Length];
        for (int i = 0; i < lights.Length; i++) originalShadows[i] = lights[i].shadows;
    }

    void OnEnable() => actions.Enable();

    void Update()
    {
        if (debugAction.WasPressedThisFrame()) GameState.DebugOpen = !GameState.DebugOpen;
        // unscaledDeltaTime keeps working while paused. Exponential smoothing -> readable number.
        smoothedDelta = Mathf.Lerp(smoothedDelta, Time.unscaledDeltaTime, 0.05f);
    }

    void OnGUI()
    {
        if (!GameState.DebugOpen) return;
        GUILayout.BeginArea(new Rect(10f, 10f, 230f, 130f), GUI.skin.box);
        GUILayout.Label($"FPS: {1f / smoothedDelta:F0}   ({smoothedDelta * 1000f:F1} ms)");

        bool newShadows = GUILayout.Toggle(shadowsOn, " Real-time shadows");
        if (newShadows != shadowsOn)
        {
            shadowsOn = newShadows;
            for (int i = 0; i < lights.Length; i++)
                lights[i].shadows = shadowsOn ? originalShadows[i] : LightShadows.None;
        }

        bool newPost = GUILayout.Toggle(postOn, " Post-processing");
        if (newPost != postOn)
        {
            postOn = newPost;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = postOn;
        }
        GUILayout.Label("F1 / ` to close");
        GUILayout.EndArea();
    }
}
