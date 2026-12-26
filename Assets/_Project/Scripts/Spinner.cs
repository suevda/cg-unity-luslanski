// Spinner.cs
// Moves, rotates AND scales the crystal every frame, using Time.deltaTime so the speed
// is the same at any frame rate.
using UnityEngine;

public class Spinner : MonoBehaviour
{
    public float bobHeight = 0.25f;        // metres up/down
    public float spinSpeed = 90f;          // degrees per second
    public float pulse = 0.15f;            // +-15 % size

    Vector3 startPosition, startScale;
    float time;

    void Start()
    {
        startPosition = transform.position;
        startScale = transform.localScale;
    }

    void Update()
    {
        time += Time.deltaTime;
        transform.position = startPosition + Vector3.up * Mathf.Sin(time * 1.5f) * bobHeight;  // translate
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);                    // rotate
        transform.localScale = startScale * (1f + Mathf.Sin(time * 3f) * pulse);                // scale
    }
}
