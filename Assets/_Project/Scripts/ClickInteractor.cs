// ClickInteractor.cs  (on the camera)
// Left mouse button -> Physics.Raycast from the camera through the screen centre (crosshair).
//   Crate  -> AddForce (knock it over) + sparks
//   Planet -> speed up its orbit for a moment
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class ClickInteractor : MonoBehaviour
{
    public InputActionAsset actions;
    public float maxDistance = 40f;
    public float pushStrength = 6f;       // impulse in N*s

    Camera cam;
    InputAction interactAction;

    void Awake()
    {
        cam = GetComponent<Camera>();
        interactAction = actions.FindAction("Player/Interact", true);
    }

    void OnEnable() => actions.Enable();

    void Update()
    {
        if (GameState.InputBlocked || !interactAction.WasPressedThisFrame()) return;

        // The cursor is locked in the middle of the screen, so shoot the ray from there.
        // ScreenPointToRay undoes the projection: screen pixel -> ray in world space.
        Vector2 centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Ray ray = cam.ScreenPointToRay(centre);

        if (!Physics.Raycast(ray, out RaycastHit hit, maxDistance, ~0, QueryTriggerInteraction.Ignore))
            return;

        // What did we hit? (GetComponentInParent also finds the script on a parent object)
        var crate = hit.collider.GetComponentInParent<Crate>();
        if (crate != null)
        {
            // Push along the ray direction, slightly upward so it tips over
            Vector3 force = (ray.direction + Vector3.up * 0.3f).normalized * pushStrength;
            crate.Hit(force, hit.point);
            return;
        }

        var planet = hit.collider.GetComponent<Orbit>();
        if (planet != null) planet.Boost();
    }

    // A small crosshair so the player knows where the ray goes
    void OnGUI()
    {
        if (GameState.InputBlocked || cam.orthographic) return;
        GUI.Label(new Rect(Screen.width * 0.5f - 6f, Screen.height * 0.5f - 12f, 20f, 24f), "+");
    }
}
