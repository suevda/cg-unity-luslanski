// PauseMenu.cs
// Esc (or P in the browser) pauses the game: Time.timeScale = 0 freezes everything
// that uses Time.deltaTime. Buttons: Resume, Restart, Main Menu.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused;     // static: other scripts read PauseMenu.IsPaused
    public InputActionAsset actions;
    InputAction pauseAction;

    void Awake()
    {
        pauseAction = actions.FindAction("Player/Pause");
        actions.Enable();
        SetPaused(false);
    }

    void Update()
    {
        if (pauseAction.WasPressedThisFrame()) SetPaused(!IsPaused);
    }

    void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        // Hide and lock the mouse while playing (for mouse look); free it in the menu
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }

    void OnGUI()
    {
        if (!IsPaused) return;
        GUILayout.BeginArea(new Rect(Screen.width / 2f - 100f, Screen.height / 2f - 80f, 200f, 160f), GUI.skin.box);
        GUILayout.Label("PAUSED");
        if (GUILayout.Button("Resume", GUILayout.Height(35f))) SetPaused(false);
        if (GUILayout.Button("Restart", GUILayout.Height(35f)))
        {
            SetPaused(false);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        if (GUILayout.Button("Main Menu", GUILayout.Height(35f)))
        {
            SetPaused(false);
            SceneManager.LoadScene("MainMenu");
        }
        GUILayout.EndArea();
    }
}
