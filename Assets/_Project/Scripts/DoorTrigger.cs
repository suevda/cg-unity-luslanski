// DoorTrigger.cs  (on an invisible trigger box in front of the door)
// When the player walks in, OnTriggerEnter tells the door's Animator to play "Open".
// The animation itself (DoorOpen.anim) uses ease-in-out curves.
using UnityEngine;

public class DoorTrigger : MonoBehaviour
{
    public Animator doorAnimator;   // Animator on the door hinge (DoorController.controller)
    public AudioSource creak;       // optional sound
    bool opened;

    // Called once when another collider enters this trigger collider.
    // Needs "Is Trigger" on our BoxCollider, and a Rigidbody or CharacterController on one
    // of the two objects (we also add a kinematic Rigidbody here to be safe).
    void OnTriggerEnter(Collider other)
    {
        if (opened || !other.CompareTag("Player")) return;
        opened = true;
        doorAnimator.SetTrigger("Open");          // Animator: Closed --(Open trigger)--> Open
        if (creak != null && creak.clip != null) creak.Play();
    }
}
