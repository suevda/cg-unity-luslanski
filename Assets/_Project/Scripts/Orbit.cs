// Orbit.cs
// Spins this object around its own (local) Y axis. In the hierarchy Sun -> Planet -> Moon
// every child sits at an offset from its parent, so when the parent spins the child orbits.
using UnityEngine;

public class Orbit : MonoBehaviour
{
    public float degreesPerSecond = 20f;

    void Update()
    {
        // Quaternion multiplication = "rotate a bit more" around the local axis (no gimbal lock)
        transform.localRotation *= Quaternion.AngleAxis(degreesPerSecond * Time.deltaTime, Vector3.up);
    }

    // Called by ClickInteractor when the player clicks this body
    public void SpeedUp() => degreesPerSecond = Mathf.Min(degreesPerSecond * 2f, 720f);
}
