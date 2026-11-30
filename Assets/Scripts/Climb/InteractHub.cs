using UnityEngine;
using UnityEngine.InputSystem;

// Enter = interact. Every NPC / lever / terminal near the rock offers itself each frame; the closest one
// wins (decided once per frame, used the next frame), gets the Enter press, and its label is shown at
// the bottom of the screen by ClimbGame.
public static class InteractHub
{
    private static int frame = -1;          // frame the current round of offers belongs to
    private static Object best;
    private static float bestDist;
    private static string bestLabel;
    private static Object winner;           // last finished frame's closest
    private static string winnerLabel;
    private static int winnerFrame = -10;

    private static void Roll()
    {
        if (frame == Time.frameCount) return;
        if (frame == Time.frameCount - 1)
        {
            winner = best;
            winnerLabel = bestLabel;
            winnerFrame = frame;
        }
        else
        {
            winner = null;
            winnerLabel = null;
        }
        frame = Time.frameCount;
        best = null;
        bestDist = float.MaxValue;
        bestLabel = null;
    }

    public static void Offer(Object who, float distance, string label)
    {
        Roll();
        if (distance < bestDist)
        {
            best = who;
            bestDist = distance;
            bestLabel = label;
        }
    }

    private static Object Current
    {
        get
        {
            Roll();
            return winnerFrame >= Time.frameCount - 1 ? winner : null;
        }
    }

    // true for the one nearby thing that should react to Enter this frame
    public static bool Pressed(Object who)
    {
        if (SettingsMenu.IsOpen || who == null) return false;
        var kb = Keyboard.current;
        if (kb == null || !(kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) return false;
        return Current == who;
    }

    public static string Prompt => Current != null ? winnerLabel : null;
}
