// GameState.cs
// A tiny shared "flag board". Static fields belong to the class rather than to an object,
// so every script can read them without needing a reference.
public static class GameState
{
    public static bool Paused;     // set by PauseMenu
    public static bool DebugOpen;  // set by DebugOverlay

    // While a menu is open, gameplay scripts ignore movement and look input.
    public static bool InputBlocked => Paused || DebugOpen;
}
