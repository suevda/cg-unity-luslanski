// BuildTasks.cs  ->  menu: Tools > Build WebGL to docs, Tools > Build Windows, Tools > Capture README Screenshots
// The same methods can run from the command line (no editor window), e.g.
//   Unity -batchmode -projectPath . -executeMethod BuildTasks.BakeLighting -quit
//   Unity -batchmode -projectPath . -executeMethod BuildTasks.BuildWebGL -quit
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class BuildTasks
{
    const string GameScene = "Assets/_Project/Scenes/Courtyard.unity";

    // Synchronous version of "Bake Lighting and Occlusion" (the menu version runs in the background)
    public static void BakeLighting()
    {
        EditorSceneManager.OpenScene(GameScene);
        StaticOcclusionCulling.smallestOccluder = 1f;
        StaticOcclusionCulling.smallestHole = 0.25f;
        StaticOcclusionCulling.Compute();
        bool ok = Lightmapping.Bake();   // lightmaps + light probes + reflection probe
        EditorSceneManager.SaveOpenScenes();
        Debug.Log($"[BuildTasks] Bake finished: {ok}");
        if (!ok && Application.isBatchMode) EditorApplication.Exit(1);
    }

    [MenuItem("Tools/Build WebGL to docs")]
    public static void BuildWebGL()
    {
        // GitHub Pages serves docs/. Keep our own files there (slides, screenshots) safe during the build.
        string backup = Path.Combine("Temp", "docs_backup");
        if (Directory.Exists(backup)) Directory.Delete(backup, true);
        Directory.CreateDirectory(backup);
        foreach (var keep in new[] { "Slides.md", "screenshots" })
        {
            string src = Path.Combine("docs", keep);
            if (File.Exists(src)) File.Copy(src, Path.Combine(backup, keep));
            else if (Directory.Exists(src)) FileUtil.CopyFileOrDirectory(src, Path.Combine(backup, keep));
        }

        Build(BuildTarget.WebGL, "docs");

        foreach (var keep in new[] { "Slides.md", "screenshots" })
        {
            string src = Path.Combine(backup, keep), dst = Path.Combine("docs", keep);
            if (File.Exists(src) && !File.Exists(dst)) File.Copy(src, dst);
            else if (Directory.Exists(src) && !Directory.Exists(dst)) FileUtil.CopyFileOrDirectory(src, dst);
        }
    }

    [MenuItem("Tools/Build Windows")]
    public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/OrreryCourtyard.exe");

    static void Build(BuildTarget target, string path)
    {
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            target = target,
            targetGroup = BuildPipeline.GetBuildTargetGroup(target),
            locationPathName = path,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        Debug.Log($"[BuildTasks] {target}: {s.result}, {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalTime}");
        if (s.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
    }

    // Renders a few views of the (edit-mode) scene to docs/screenshots/*.png for the README.
    [MenuItem("Tools/Capture README Screenshots")]
    public static void CaptureScreenshots()
    {
        EditorSceneManager.OpenScene(GameScene);
        Directory.CreateDirectory("docs/screenshots");
        Shot("overview", new Vector3(-8f, 6f, -9f), new Vector3(1f, 0.8f, 1f), false);
        Shot("orrery",   new Vector3(2.2f, 2.6f, -3.2f), new Vector3(0f, 2.1f, 0f), false);
        Shot("fountain", new Vector3(-1.5f, 2.2f, 0f), new Vector3(-5f, 0.8f, 4f), false);
        Shot("door",     new Vector3(0f, 2f, 3f), new Vector3(0f, 1.4f, 10f), false);
        Shot("topdown",  new Vector3(0f, 30f, 0f), Vector3.zero, true);
        AssetDatabase.Refresh();
    }

    static void Shot(string name, Vector3 position, Vector3 lookAt, bool ortho)
    {
        var go = new GameObject("ScreenshotCamera");
        var cam = go.AddComponent<Camera>();
        go.transform.position = position;
        go.transform.rotation = ortho ? Quaternion.LookRotation(Vector3.down, Vector3.forward)
                                      : Quaternion.LookRotation(lookAt - position);
        cam.orthographic = ortho;
        cam.orthographicSize = 13f;
        cam.fieldOfView = 55f;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes($"docs/screenshots/{name}.png", tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(go);
    }
}
