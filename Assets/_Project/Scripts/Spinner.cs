// Spinner.cs
// All three basic transformations every frame, scaled by Time.deltaTime so the speed doesn't
// depend on the frame rate:
//   TRANSLATE: bob up and down (sine wave)
//   ROTATE:    spin around an axis
//   SCALE:     pulse bigger/smaller
// Used on the floating crystal.
using UnityEngine;

public class Spinner : MonoBehaviour
{
    public float bobHeight = 0.25f;               // metres
    public float bobSpeed = 1.5f;                 // radians per second
    public Vector3 spinDegreesPerSecond = new Vector3(0f, 90f, 20f);
    public float pulseAmount = 0.15f;             // +-15 % size
    public float pulseSpeed = 3f;

    Vector3 startPosition, startScale;
    float time;   // our own clock, advanced by deltaTime (stops when Time.timeScale = 0, i.e. paused)

    void Start()
    {
        startPosition = transform.localPosition;
        startScale = transform.localScale;
    }

    void Update()
    {
        time += Time.deltaTime;

        // Translation: position = start + up * sin(t)
        transform.localPosition = startPosition + Vector3.up * (Mathf.Sin(time * bobSpeed) * bobHeight);

        // Rotation: degrees per second * seconds this frame = degrees this frame
        transform.Rotate(spinDegreesPerSecond * Time.deltaTime, Space.Self);

        // Scale: uniform factor 1 +- pulseAmount
        transform.localScale = startScale * (1f + Mathf.Sin(time * pulseSpeed) * pulseAmount);
    }
}
