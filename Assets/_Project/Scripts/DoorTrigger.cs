// DoorTrigger.cs  (on an invisible trigger box in front of the door)
// When the player walks in, tell the door's Animator to play the "Open" animation.
using UnityEngine;

public class DoorTrigger : MonoBehaviour
{
    public Animator door;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) door.SetTrigger("Open");
    }
}
