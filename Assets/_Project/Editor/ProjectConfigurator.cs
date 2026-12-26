// ProjectConfigurator.cs  ->  Tools > Configure Project
// Applies the required project settings with one click.
using Unity.CodeEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class ProjectConfigurator
{
    [MenuItem("Tools/Configure Project")]
    public static void Configure()
    {
        PlayerSettings.productName = "Orrery Courtyard";
        PlayerSettings.colorSpace = ColorSpace.Linear;                    // physically correct lighting maths
        VersionControlSettings.mode = "Visible Meta Files";               // .meta files go into git
        EditorSettings.serializationMode = SerializationMode.ForceText;   // scenes saved as readable text

        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;   // GitHub Pages doesn't send gzip headers

        // Real-time shadows for the point and spot lights too, in every URP quality asset
        for (int i = 0; i < QualitySettings.count; i++)
        {
            if (!(QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset urp)) continue;
            urp.shadowDistance = 40f;
            urp.msaaSampleCount = 1;          // we use FXAA on the camera instead (cheaper on WebGL)
            var so = new SerializedObject(urp);
            so.FindProperty("m_AdditionalLightsRenderingMode").intValue = 1;        // per pixel
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 2048;   // room for 7 shadow maps (point = 6 + spot = 1)
            so.ApplyModifiedProperties();
        }

        // Visual Studio Code = the script editor; also writes the .sln/.csproj files it needs
        CodeEditor.SetExternalScriptEditor("/Applications/Visual Studio Code.app");
        CodeEditor.CurrentEditor.SyncAll();

        AssetDatabase.SaveAssets();
        Debug.Log("[Configure Project] done");
    }
}
