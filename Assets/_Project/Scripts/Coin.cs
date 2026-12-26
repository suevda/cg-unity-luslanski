// Coin.cs
// A collectible coin. When the player walks into it (trigger collider), it adds one to
// the counter and disappears. (Spinner.cs or BezierPath.cs does the moving.)
using UnityEngine;

public class Coin : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        CoinCounter.Collected++;
        Destroy(gameObject);
    }
}
