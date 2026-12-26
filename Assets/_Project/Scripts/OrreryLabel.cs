// OrreryLabel.cs
// Draws a label next to the Moon on screen with its localPosition (relative to the Planet)
// and its world position. The local position stays the same, but the world position changes
// every frame because the parents rotate. That is the point of a transform hierarchy.
// It also shows the MVP chain in action: WorldToScreenPoint = Projection * View * world point.
using UnityEngine;

public class OrreryLabel : MonoBehaviour
{
    public Transform moon;
    public Camera cam;
    GUIStyle style;

    void OnGUI()
    {
        if (moon == null || cam == null) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.UpperLeft };
            style.normal.textColor = Color.white;
        }

        // World -> screen pixels (x right, y up, z = distance in front of the camera)
        Vector3 screen = cam.WorldToScreenPoint(moon.position);
        if (screen.z < 0f) return;                       // behind the camera: don't draw

        string text = $"Moon\nlocal: {moon.localPosition.ToString("F2")}\nworld: {moon.position.ToString("F2")}";
        // IMGUI's y axis points DOWN, the screen-point y axis points UP, so flip it.
        var rect = new Rect(screen.x + 15f, Screen.height - screen.y - 30f, 230f, 62f);
        GUI.Box(rect, text, style);
    }
}
