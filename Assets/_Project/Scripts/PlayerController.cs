// PlayerController.cs
// Third-person movement: WASD to walk, Shift to run.
// Turns toward the move direction with Quaternion.Slerp and tells the Animator the speed
// (the Animator blends Idle -> Walk -> Run from that number).
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public InputActionAsset actions;
    public Transform cameraTransform;
    public Animator animator;              // empty while the placeholder capsule is used
    public float walkSpeed = 2f;           // m/s, same as the "Walk" threshold in the blend tree
    public float runSpeed = 5f;            // m/s, same as the "Run" threshold
    public float turnSpeed = 10f;

    CharacterController controller;
    InputAction moveAction, runAction;
    float fallSpeed;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        moveAction = actions.FindAction("Player/Move");
        runAction = actions.FindAction("Player/Run");
        actions.Enable();
    }

    void Update()
    {
        Vector2 input = PauseMenu.IsPaused ? Vector2.zero : moveAction.ReadValue<Vector2>();

        // Make W mean "away from the camera": rotate the input by the camera's yaw (Y angle).
        Quaternion cameraYaw = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f);
        Vector3 direction = cameraYaw * new Vector3(input.x, 0f, input.y);

        float speed = (runAction.IsPressed() ? runSpeed : walkSpeed) * direction.magnitude;

        // Turn smoothly toward the move direction (quaternion interpolation, no Euler angles)
        if (direction != Vector3.zero)
        {
            Quaternion target = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        // Gravity: small push down while grounded, otherwise fall faster every frame
        fallSpeed = controller.isGrounded ? -1f : fallSpeed - 9.81f * Time.deltaTime;

        // velocity (m/s) * time (s) = distance this frame
        controller.Move((direction * speed + Vector3.up * fallSpeed) * Time.deltaTime);

        if (animator != null) animator.SetFloat("Speed", speed, 0.1f, Time.deltaTime);
    }
}
