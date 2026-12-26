// PlayerController.cs
// Third-person movement for the Mixamo character.
// - Reads WASD + Shift from the Input System actions asset
// - Moves with a CharacterController (handles walls and slopes for us)
// - Turns smoothly toward the move direction with Quaternion.Slerp (no Euler angles)
// - Sends the current speed to the Animator, which drives the Idle/Walk/Run 1D blend tree
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    public InputActionAsset actions;     // Assets/_Project/Input/Controls.inputactions
    public CameraController cameraRig;   // gives us the camera yaw, so "W" means "away from the camera"
    public Animator animator;            // optional: the placeholder capsule has no Animator

    [Header("Movement (metres per second)")]
    public float walkSpeed = 2f;         // matches the "Walk" threshold in the blend tree
    public float runSpeed = 5f;          // matches the "Run" threshold in the blend tree
    public float acceleration = 10f;     // how fast currentSpeed reaches the target speed
    public float turnSharpness = 10f;    // higher = turns faster
    public float gravity = -9.81f;

    CharacterController controller;
    InputAction moveAction, runAction;
    float currentSpeed;       // horizontal speed this frame
    float verticalVelocity;   // falling speed (gravity)

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        // Look the actions up by "Map/Action" name. "true" = throw an error if the name is wrong.
        moveAction = actions.FindAction("Player/Move", true);
        runAction  = actions.FindAction("Player/Run", true);
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void OnEnable() => actions.Enable();

    void Update()
    {
        // 1) Read the input (a 2D vector: x = A/D, y = W/S). Ignore it while a menu is open.
        Vector2 input = GameState.InputBlocked ? Vector2.zero : moveAction.ReadValue<Vector2>();

        // 2) Make it camera-relative: rotate the (x, 0, y) vector by the camera's yaw around world Y.
        //    Multiplying a quaternion by a vector rotates that vector.
        Quaternion cameraYaw = Quaternion.Euler(0f, cameraRig.MoveYaw, 0f);
        Vector3 moveDir = cameraYaw * new Vector3(input.x, 0f, input.y);
        if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();   // so diagonals aren't faster

        // 3) Pick the target speed (walk or run) and ease toward it.
        float targetSpeed = (runAction.IsPressed() ? runSpeed : walkSpeed) * moveDir.magnitude;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);

        // 4) Turn with Quaternion.Slerp (spherical interpolation between two rotations).
        //    t = 1 - e^(-k*dt) gives the same smoothing at any frame rate.
        if (moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir, Vector3.up);
            float t = 1f - Mathf.Exp(-turnSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
        }

        // 5) Gravity: keep a small downward push while grounded so isGrounded stays reliable.
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        // 6) Move. When there's no input we keep sliding forward while decelerating.
        Vector3 horizontal = (moveDir.sqrMagnitude > 0.001f ? moveDir.normalized : transform.forward) * currentSpeed;
        Vector3 velocity = horizontal + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);   // velocity (m/s) * time (s) = displacement (m)

        // 7) Animation: the blend tree mixes Idle (0), Walk (2) and Run (5) by this value.
        //    The damping arguments (0.1 s) smooth out sudden jumps.
        if (animator != null) animator.SetFloat("Speed", currentSpeed, 0.1f, Time.deltaTime);
    }
}
