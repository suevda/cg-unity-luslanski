// PauseMenu.cs
// Esc (or P) pauses: Time.timeScale = 0 freezes everything that uses Time.deltaTime.
// Menu buttons: Resume, Restart, Main Menu. Also owns the mouse cursor:
// locked and hidden while playing (mouse look), free while any menu is open.
// Note: in a browser the first Esc only releases the mouse pointer, so P is also bound.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public InputActionAsset actions;
    public string mainMenuScene = "MainMenu";
    InputAction pauseAction;

    void Awake()
    {
        // Static values survive scene loads, so reset them whenever the courtyard starts.
        GameState.Paused = false;
        GameState.DebugOpen = false;
        Time.timeScale = 1f;
        pauseAction = actions.FindAction("Player/Pause", true);
    }

    void OnEnable() => actions.Enable();

    void Update()
    {
        if (pauseAction.WasPressedThisFrame()) SetPaused(!GameState.Paused);

        CursorLockMode wanted = GameState.InputBlocked ? CursorLockMode.None : CursorLockMode.Locked;
        if (Cursor.lockState != wanted)
        {
            Cursor.lockState = wanted;
            Cursor.visible = wanted != CursorLockMode.Locked;
        }
    }

    void SetPaused(bool paused)
    {
        GameState.Paused = paused;
        Time.timeScale = paused ? 0f : 1f;   // 0 = frozen, 1 = normal speed
        AudioListener.pause = paused;
    }

    void OnGUI()
    {
        if (!GameState.Paused) return;
        GUI.skin.button.fontSize = 20;
        var panel = new Rect(Screen.width * 0.5f - 130f, Screen.height * 0.5f - 120f, 260f, 240f);
        GUI.Box(panel, "PAUSED");
        GUILayout.BeginArea(new Rect(panel.x + 20f, panel.y + 40f, 220f, 190f));
        if (GUILayout.Button("Resume", GUILayout.Height(45f))) SetPaused(false);
        if (GUILayout.Button("Restart", GUILayout.Height(45f)))
        {
            SetPaused(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        if (GUILayout.Button("Main Menu", GUILayout.Height(45f)))
        {
            SetPaused(false);
            SceneManager.LoadScene(mainMenuScene);
        }
        GUILayout.EndArea();
    }
}
