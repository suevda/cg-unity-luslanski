// MainMenu.cs  (MainMenu scene): Start, Controls, Quit
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    bool showControls;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;   // we need the mouse for the buttons
        Cursor.visible = true;
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(Screen.width / 2f - 150f, Screen.height / 2f - 130f, 300f, 260f), GUI.skin.box);
        GUILayout.Label("ORRERY COURTYARD");
        if (showControls)
        {
            GUILayout.Label("WASD - move     Shift - run     Space - jump\nMouse - look     Left click - interact     L - Moon label\n" +
                            "C - top-down camera     Esc / P - pause");
            if (GUILayout.Button("Back", GUILayout.Height(40f))) showControls = false;
        }
        else
        {
            if (GUILayout.Button("Start", GUILayout.Height(50f))) SceneManager.LoadScene("Courtyard");
            if (GUILayout.Button("Controls", GUILayout.Height(50f))) showControls = true;
            if (GUILayout.Button("Quit", GUILayout.Height(50f))) Application.Quit();   // no effect in a browser
        }
        GUILayout.EndArea();
    }
}
