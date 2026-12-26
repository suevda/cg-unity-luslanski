// ClickInteractor.cs  (on the camera)
// Left click -> Physics.Raycast from the camera through the middle of the screen.
// A crate gets pushed; an orrery body spins faster.
using UnityEngine;
using UnityEngine.InputSystem;

public class ClickInteractor : MonoBehaviour
{
    public InputActionAsset actions;
    public float pushForce = 6f;
    InputAction clickAction;

    void Awake()
    {
        clickAction = actions.FindAction("Player/Interact");
        actions.Enable();
    }

    void Update()
    {
        if (PauseMenu.IsPaused || !clickAction.WasPressedThisFrame()) return;

        // Screen centre -> ray in the world (the projection run backwards)
        Ray ray = GetComponent<Camera>().ScreenPointToRay(new Vector2(Screen.width / 2f, Screen.height / 2f));

        if (Physics.Raycast(ray, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.TryGetComponent(out Crate crate)) crate.Hit(ray.direction * pushForce, hit.point);
            else if (hit.collider.TryGetComponent(out Orbit body)) body.SpeedUp();
        }
    }

    void OnGUI()   // crosshair in the middle of the screen
    {
        GUI.Label(new Rect(Screen.width / 2f - 5f, Screen.height / 2f - 10f, 20f, 20f), "+");
    }
}
