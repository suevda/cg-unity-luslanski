// CameraController.cs  [B] follow camera written by hand with vectors
// The mouse changes two angles (yaw, pitch). From them we build the offset vector
// behind the player with sin/cos, then aim the camera with Quaternion.LookRotation.
// Press C: switch between perspective and an orthographic top-down view.
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    public InputActionAsset actions;
    public Transform target;               // the player
    public float distance = 4.5f;          // metres behind the player
    public float height = 1.6f;            // look at the head, not the feet
    public float sensitivity = 0.1f;       // degrees per pixel of mouse movement
    public float smoothing = 10f;

    Camera cam;
    InputAction lookAction, cameraModeAction;
    float yaw, pitch = 15f;                // degrees

    void Awake()
    {
        cam = GetComponent<Camera>();
        lookAction = actions.FindAction("Player/Look");
        cameraModeAction = actions.FindAction("Player/CameraMode");
        actions.Enable();
    }

    // LateUpdate runs after the player has moved this frame, so the camera doesn't jitter
    void LateUpdate()
    {
        if (!PauseMenu.IsPaused && cameraModeAction.WasPressedThisFrame())
            cam.orthographic = !cam.orthographic;     // swaps the projection matrix

        Vector3 pivot = target.position + Vector3.up * height;

        if (cam.orthographic)
        {
            // Top-down: high above the player, looking straight down, +Z is "up" on screen
            transform.position = pivot + Vector3.up * 25f;
            transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            return;
        }

        if (!PauseMenu.IsPaused)
        {
            Vector2 mouse = lookAction.ReadValue<Vector2>() * sensitivity;
            yaw += mouse.x;
            pitch = Mathf.Clamp(pitch - mouse.y, -10f, 60f);   // never look past straight up/down
        }

        // Spherical -> Cartesian: unit vector from the player back to the camera
        float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
        Vector3 back = new Vector3(-Mathf.Sin(y) * Mathf.Cos(p), Mathf.Sin(p), -Mathf.Cos(y) * Mathf.Cos(p));

        // position = pivot + direction * distance, smoothed with Lerp
        transform.position = Vector3.Lerp(transform.position, pivot + back * distance, smoothing * Time.deltaTime);
        // rotation whose forward axis points from the camera to the player
        transform.rotation = Quaternion.LookRotation(pivot - transform.position);
    }
}
