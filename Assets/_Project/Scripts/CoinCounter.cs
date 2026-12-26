// CoinCounter.cs
// Keeps the number of collected coins and shows it in the top-left corner.
using UnityEngine;

public class CoinCounter : MonoBehaviour
{
    public static int Collected;   // static: Coin.cs adds to it directly
    int total;

    void Start()
    {
        Collected = 0;   // static values survive a scene reload (Restart), so reset here
        total = FindObjectsByType<Coin>(FindObjectsSortMode.None).Length;
    }

    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 24 };
        string text = Collected == total ? "All " + total + " coins collected!" : "Coins: " + Collected + " / " + total;
        GUI.Label(new Rect(20f, 15f, 400f, 40f), text, style);
    }
}
