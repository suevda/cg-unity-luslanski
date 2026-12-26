// BuildTasks.cs  ->  Tools > Build WebGL / Tools > Build Windows
// Also callable from the command line:
//   Unity -batchmode -projectPath . -executeMethod BuildTasks.BuildWebGL -quit
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildTasks
{
    static readonly string[] Scenes = { "Assets/_Project/Scenes/MainMenu.unity", "Assets/_Project/Scenes/Courtyard.unity" };

    [MenuItem("Tools/Build WebGL (docs folder)")]
    public static void BuildWebGL() => Build(BuildTarget.WebGL, "docs");

    [MenuItem("Tools/Build Windows")]
    public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/OrreryCourtyard.exe");

    static void Build(BuildTarget target, string path)
    {
        var report = BuildPipeline.BuildPlayer(Scenes, path, target, BuildOptions.None);
        Debug.Log($"[Build] {target}: {report.summary.result}");
    }

    // Same as Tools > Bake Lighting and Occlusion, but waits until the bake is finished
    public static void BakeLighting()
    {
        EditorSceneManager.OpenScene(Scenes[1]);
        StaticOcclusionCulling.Compute();
        Lightmapping.Bake();
        EditorSceneManager.SaveOpenScenes();
    }

    // Used to open the editor straight into the courtyard: Unity -projectPath . -executeMethod BuildTasks.OpenCourtyard
    public static void OpenCourtyard() => EditorSceneManager.OpenScene(Scenes[1]);
}
