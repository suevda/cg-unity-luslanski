// MainMenu.cs  (MainMenu scene)
// Start -> load the Courtyard scene, Controls -> show the key list, Quit -> exit.
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public string gameScene = "Courtyard";
    bool showControls;

    const string ControlsText =
        "WASD / Arrows  -  Move\n" +
        "Shift  -  Run\n" +
        "Mouse  -  Look around\n" +
        "Left mouse  -  Interact (knock crates, speed up planets)\n" +
        "C  -  Perspective / top-down camera\n" +
        "Esc or P  -  Pause\n" +
        "F1 or `  -  Debug overlay (FPS, toggles)";

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;   // we need the mouse to click buttons
        Cursor.visible = true;
    }

    void OnGUI()
    {
        GUI.skin.button.fontSize = 22;
        GUI.skin.label.fontSize = 18;
        var title = new GUIStyle(GUI.skin.label) { fontSize = 42, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(0f, Screen.height * 0.15f, Screen.width, 60f), "Orrery Courtyard", title);

        var area = new Rect(Screen.width * 0.5f - 160f, Screen.height * 0.35f, 320f, 400f);
        GUILayout.BeginArea(area);
        if (showControls)
        {
            GUILayout.Box(ControlsText);
            if (GUILayout.Button("Back", GUILayout.Height(50f))) showControls = false;
        }
        else
        {
            if (GUILayout.Button("Start", GUILayout.Height(55f))) SceneManager.LoadScene(gameScene);
            if (GUILayout.Button("Controls", GUILayout.Height(55f))) showControls = true;
            if (GUILayout.Button("Quit", GUILayout.Height(55f))) Quit();
        }
        GUILayout.EndArea();
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // stop Play mode in the editor
#else
        Application.Quit();   // closes the Windows build; does nothing in a WebGL page
#endif
    }
}
