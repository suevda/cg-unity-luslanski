// Orbit.cs
// Rotates this object around its own LOCAL axis. In the orrery hierarchy
//   Sun -> Planet -> Moon
// a child is offset from its parent, so when the parent rotates, the child orbits around it.
// World matrix of the Moon = Sun.localToWorld * Planet.local * Moon.local (composition of transforms).
using UnityEngine;

public class Orbit : MonoBehaviour
{
    public float degreesPerSecond = 20f;
    public Vector3 localAxis = Vector3.up;

    [Header("Click boost (from ClickInteractor)")]
    public float boostMultiplier = 5f;   // speed multiplier right after a click
    public float boostDecay = 1.5f;      // how fast it returns to normal (per second)
    float boost = 1f;

    void Update()
    {
        // Ease the boost back to 1x.
        boost = Mathf.MoveTowards(boost, 1f, boostDecay * Time.deltaTime);

        // Rotation as a quaternion: AngleAxis(angle, axis). Multiplying on the RIGHT applies it
        // in local space (around our own axis). No Euler angles, so no gimbal lock.
        Quaternion step = Quaternion.AngleAxis(degreesPerSecond * boost * Time.deltaTime, localAxis);
        transform.localRotation = transform.localRotation * step;
    }

    // Called when the player clicks this planet.
    public void Boost() => boost = boostMultiplier;
}
