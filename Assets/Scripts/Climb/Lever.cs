using UnityEngine;

// Ruins: an old lever. Pull it and a stone bridge grinds out of the wall (SlidingBridge).
public class Lever : Interactable
{
    public Sprite up, down;
    public SlidingBridge bridge;
    private bool pulled;

    protected override bool AnimateIdle => false;

    protected override void Use()
    {
        pulled = !pulled;
        if (sr != null) sr.sprite = pulled ? down : up;
        label = pulled ? "Push the lever back" : "Pull the lever";
        GtsSfx.Crumble();
        if (ClimbGame.Instance != null && ClimbGame.Instance.climbCamera != null) ClimbGame.Instance.climbCamera.Shake(0.08f, 0.6f);
        if (bridge != null) bridge.SetOut(pulled);
        if (ClimbGame.Instance != null && pulled) ClimbGame.Instance.Toast("Something heavy is moving...", 2f);
    }
}
