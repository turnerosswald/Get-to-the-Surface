using UnityEngine;

// Lab: Dr. Marrow's experimental gravity damper. Press it and the rock feels light for a few seconds.
public class GravityButton : Interactable
{
    public Sprite idle, pressed;
    public float seconds = 10f;
    public float gravityScale = 0.35f;
    private float until;

    protected override bool AnimateIdle => false;

    protected override void Update()
    {
        base.Update();
        if (sr != null) sr.sprite = Time.time < until ? pressed : idle;
    }

    protected override void Use()
    {
        until = Time.time + seconds;
        var rock = ClimbGame.PlayerTransform != null ? ClimbGame.PlayerTransform.GetComponent<RockBody>() : null;
        if (rock != null) rock.LowGravityFor(seconds, gravityScale);
        GtsSfx.Secret();
        if (ClimbGame.Instance != null) ClimbGame.Instance.Toast("WARNING: experimental gravity damper engaged (" + seconds.ToString("0") + " s)", 3f);
    }
}
