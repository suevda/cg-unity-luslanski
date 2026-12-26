// ProjectConfigurator.cs  ->  menu: Tools > Configure Project
// Applies the required project settings in one click, so they're reproducible and documented in code.
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ProjectConfigurator
{
    [MenuItem("Tools/Configure Project")]
    public static void Configure()
    {
        // --- Color & asset serialization ---
        PlayerSettings.colorSpace = ColorSpace.Linear;              // correct lighting math (no gamma in the shading)
        VersionControlSettings.mode = "Visible Meta Files";          // .meta files in git (they store GUIDs)
        EditorSettings.serializationMode = SerializationMode.ForceText; // scenes/prefabs as readable YAML -> diffable

        // --- WebGL build ---
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        // GitHub Pages doesn't send "Content-Encoding: gzip" for .gz files, so let the
        // Unity loader decompress in JavaScript instead.
        PlayerSettings.WebGL.decompressionFallback = true;

        // --- New Input System only (Player > Active Input Handling: 0 = old, 1 = new, 2 = both) ---
        bool needsRestart = false;
        var playerSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (playerSettings.Length > 0)
        {
            var so = new SerializedObject(playerSettings[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop != null && prop.intValue != 1)
            {
                prop.intValue = 1;
                so.ApplyModifiedProperties();
                needsRestart = true;
            }
        }

        ConfigureUrpAssets();
        AssetDatabase.SaveAssets();

        Debug.Log("[Configure Project] Linear, Visible Meta, Force Text, WebGL Gzip + fallback, Input System (new), URP shadows/HDR set.");
        if (needsRestart)
            EditorUtility.DisplayDialog("Configure Project",
                "Active Input Handling was switched to 'Input System Package (New)'.\nRestart the Unity editor for it to take effect.", "OK");
    }

    // Every URP asset used by any quality level (the template has a PC and a Mobile one; WebGL uses one of them).
    static void ConfigureUrpAssets()
    {
        var assets = new System.Collections.Generic.HashSet<UniversalRenderPipelineAsset>();
        if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset d) assets.Add(d);
        for (int i = 0; i < QualitySettings.count; i++)
            if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset q) assets.Add(q);

        foreach (var urp in assets)
        {
            urp.supportsHDR = true;            // bloom needs values > 1
            urp.msaaSampleCount = 1;           // MSAA off: we use FXAA on the camera (cheaper on WebGL)
            urp.shadowDistance = 40f;          // whole courtyard, no further (shadow map resolution is spread over this)
            urp.shadowCascadeCount = 2;

            // Some settings have no public setter, so we write the serialized fields directly.
            var so = new SerializedObject(urp);
            SetInt(so, "m_MainLightRenderingMode", 1);          // per pixel
            SetBool(so, "m_MainLightShadowsSupported", true);
            SetInt(so, "m_MainLightShadowmapResolution", 2048);
            SetInt(so, "m_AdditionalLightsRenderingMode", 1);   // per pixel (point + spot)
            SetBool(so, "m_AdditionalLightShadowsSupported", true); // lantern + door spot shadows
            SetInt(so, "m_AdditionalLightsShadowmapResolution", 1024);
            SetBool(so, "m_SoftShadowsSupported", true);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(urp);
            Debug.Log($"[Configure Project] URP asset configured: {urp.name}");
        }
    }

    static void SetBool(SerializedObject so, string name, bool value)
    {
        var p = so.FindProperty(name);
        if (p != null) p.boolValue = value; else Debug.LogWarning($"URP field not found: {name}");
    }

    static void SetInt(SerializedObject so, string name, int value)
    {
        var p = so.FindProperty(name);
        if (p != null) p.intValue = value; else Debug.LogWarning($"URP field not found: {name}");
    }
}
