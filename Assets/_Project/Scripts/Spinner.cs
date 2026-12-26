// Spinner.cs
// Moves, rotates AND scales the crystal every frame, using Time.deltaTime so the speed
// is the same at any frame rate. The crystal stands on its pillar: it sinks into the
// pillar and rises back, so it is always touching it (never floating).
using UnityEngine;

public class Spinner : MonoBehaviour
{
    public float sinkDepth = 0.2f;         // how far it sinks into the pillar (metres)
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
        float sink = (Mathf.Sin(time * 1.5f) + 1f) / 2f * sinkDepth;                           // 0 .. sinkDepth
        transform.position = startPosition + Vector3.down * sink;                               // translate
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);                    // rotate
        transform.localScale = startScale * (1f + Mathf.Sin(time * 3f) * pulse);                // scale
    }
}
