// CameraController.cs   [B] manual follow camera written with vectors (no Cinemachine)
// Perspective mode: an orbit camera behind the player. Mouse = yaw/pitch.
//   The offset direction is built by hand from spherical coordinates (sin/cos),
//   and the camera is aimed with Quaternion.LookRotation.
// Press C: switch to an orthographic top-down view and back at runtime.
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    public InputActionAsset actions;
    public Transform target;                 // the player

    [Header("Perspective follow")]
    public float distance = 5f;              // metres behind the pivot
    public float pivotHeight = 1.6f;         // look at the head, not the feet
    public float mouseSensitivity = 0.12f;   // degrees per pixel of mouse movement
    public float minPitch = -10f, maxPitch = 60f;
    public float followSharpness = 12f;      // position smoothing
    public LayerMask collisionMask = ~0;     // what can block the camera (walls)

    [Header("Orthographic top-down")]
    public float topDownHeight = 30f;
    public float topDownSize = 13f;          // half the visible height, in metres

    Camera cam;
    InputAction lookAction, cameraModeAction;
    float yaw;            // degrees around world Y
    float pitch = 15f;    // degrees above the horizon

    // The player moves relative to this angle. In top-down mode W always means world +Z ("north").
    public float MoveYaw => cam.orthographic ? 0f : yaw;

    void Awake()
    {
        cam = GetComponent<Camera>();
        lookAction = actions.FindAction("Player/Look", true);
        cameraModeAction = actions.FindAction("Player/CameraMode", true);
        yaw = target.eulerAngles.y;          // start behind the player
    }

    void OnEnable() => actions.Enable();

    void Update()
    {
        if (!GameState.InputBlocked && cameraModeAction.WasPressedThisFrame())
        {
            // Change the projection matrix at runtime: perspective <-> orthographic
            cam.orthographic = !cam.orthographic;
            cam.orthographicSize = topDownSize;
        }
    }

    // LateUpdate runs after every Update, so the player has already moved this frame (no jitter).
    void LateUpdate()
    {
        Vector3 pivot = target.position + Vector3.up * pivotHeight;

        if (cam.orthographic)
        {
            // Straight above the player, looking down. "Up" on screen = world +Z.
            transform.position = pivot + Vector3.up * topDownHeight;
            transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            return;
        }

        // 1) Mouse look changes the yaw and pitch angles (pitch is clamped so we can't flip over).
        if (!GameState.InputBlocked)
        {
            Vector2 delta = lookAction.ReadValue<Vector2>() * mouseSensitivity;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);
        }

        // 2) Spherical -> Cartesian. Unit vector pointing from the pivot BACK toward the camera:
        //    horizontal part = -(sin yaw, cos yaw) * cos pitch, vertical part = sin pitch.
        float yawRad = yaw * Mathf.Deg2Rad, pitchRad = pitch * Mathf.Deg2Rad;
        Vector3 back = new Vector3(-Mathf.Sin(yawRad) * Mathf.Cos(pitchRad),
                                    Mathf.Sin(pitchRad),
                                   -Mathf.Cos(yawRad) * Mathf.Cos(pitchRad));

        // 3) Don't go through walls: sphere-cast from the pivot toward the camera; stop at the first hit.
        float dist = distance;
        bool blocked = Physics.SphereCast(pivot, 0.2f, back, out RaycastHit hit, distance,
                                          collisionMask, QueryTriggerInteraction.Ignore);
        if (blocked) dist = hit.distance;

        // 4) Position = pivot + direction * distance  (vector addition), smoothed with Lerp.
        Vector3 desired = pivot + back * dist;
        float t = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        transform.position = blocked ? desired : Vector3.Lerp(transform.position, desired, t);

        // 5) Aim: LookRotation builds a rotation whose forward (+Z) points along (pivot - camera).
        transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
    }
}
