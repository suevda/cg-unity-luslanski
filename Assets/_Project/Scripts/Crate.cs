// Crate.cs
// A physics crate: Rigidbody with gravity + BoxCollider (added by the builder).
// - OnCollisionEnter: plays a "thud" when it hits something hard enough
// - Hit(): called by ClickInteractor -> pushes the crate with AddForce and emits sparks
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(AudioSource))]
public class Crate : MonoBehaviour
{
    public AudioClip thud;
    public ParticleSystem sparks;          // one shared spark system in the scene
    public float minImpactSpeed = 1f;      // ignore tiny bumps (m/s)

    Rigidbody body;
    AudioSource audioSource;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();
    }

    // Unity calls this when our collider starts touching another (non-trigger) collider.
    void OnCollisionEnter(Collision collision)
    {
        float impact = collision.relativeVelocity.magnitude;   // how hard the two bodies met
        if (thud == null || impact < minImpactSpeed) return;
        // Louder for harder hits (volume 0..1)
        audioSource.PlayOneShot(thud, Mathf.Clamp01(impact / 8f));
    }

    // force: a world-space vector (direction * strength), point: where the ray hit the crate
    public void Hit(Vector3 force, Vector3 point)
    {
        // Impulse = instant change in momentum. Applying it at the hit point (not the centre)
        // also makes the crate spin (torque = r x F).
        body.AddForceAtPosition(force, point, ForceMode.Impulse);

        if (sparks != null)
        {
            sparks.transform.position = point;
            sparks.Emit(30);   // spawn 30 particles right now
        }
    }
}
