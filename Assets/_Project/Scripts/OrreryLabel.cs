// OrreryLabel.cs
// Press L to show/hide a label next to the Moon with its localPosition (relative to the
// Planet: never changes) and its world position (changes every frame because the parents rotate).
using UnityEngine;
using UnityEngine.InputSystem;

public class OrreryLabel : MonoBehaviour
{
    public InputActionAsset actions;
    public Transform moon;
    public Camera cam;

    InputAction labelAction;
    bool visible;   // hidden at start

    void Awake()
    {
        labelAction = actions.FindAction("Player/Label");
    }

    void Update()
    {
        if (labelAction.WasPressedThisFrame()) visible = !visible;
    }

    void OnGUI()
    {
        if (!visible) return;

        // World -> screen pixels (this runs the Model-View-Projection chain on the CPU)
        Vector3 screen = cam.WorldToScreenPoint(moon.position);
        if (screen.z < 0f) return;   // the Moon is behind the camera

        string text = "Moon\nlocal: " + moon.localPosition.ToString("F2") + "\nworld: " + moon.position.ToString("F2");
        // GUI's y axis points down, screen y points up -> flip it
        GUI.Box(new Rect(screen.x + 15f, Screen.height - screen.y, 220f, 55f), text);
    }
}
