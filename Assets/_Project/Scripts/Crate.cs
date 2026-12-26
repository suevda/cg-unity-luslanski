// Crate.cs
// Physics crate (Rigidbody with gravity). Thuds when it lands; can be pushed by a click.
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(AudioSource))]
public class Crate : MonoBehaviour
{
    public ParticleSystem sparks;

    // Called by Unity when this crate starts touching another collider
    void OnCollisionEnter(Collision collision)
    {
        if (collision.relativeVelocity.magnitude > 1f)   // ignore tiny bumps
            GetComponent<AudioSource>().Play();           // the clip is the thud sound
    }

    // Called by ClickInteractor
    public void Hit(Vector3 force, Vector3 point)
    {
        // Impulse at the hit point: the crate moves AND spins (torque)
        GetComponent<Rigidbody>().AddForceAtPosition(force, point, ForceMode.Impulse);
        sparks.transform.position = point;
        sparks.Emit(30);
    }
}
