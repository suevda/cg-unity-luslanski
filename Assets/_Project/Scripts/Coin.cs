// Coin.cs
// A coin standing on the ground that spins in place. When the player walks into it
// (trigger collider), it adds one to the counter and disappears.
using UnityEngine;

public class Coin : MonoBehaviour
{
    public float spinSpeed = 120f;   // degrees per second

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);   // spin around the vertical axis
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        CoinCounter.Collected++;
        Destroy(gameObject);
    }
}
