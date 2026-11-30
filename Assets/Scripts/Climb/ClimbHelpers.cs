using UnityEngine;

// Shared helpers for the Full Climb scripts.
public static class ClimbHelpers
{
    // True if this collider belongs to the player (the Rock Elemental's body, not a thrown limb).
    public static bool IsPlayer(Collider2D other)
    {
        return other != null && other.attachedRigidbody != null && other.attachedRigidbody.GetComponent<RockBody>() != null;
    }

    public static bool IsPlayer(Rigidbody2D rb)
    {
        return rb != null && rb.GetComponent<RockBody>() != null;
    }

    // True only when the player has actually LANDED on this collider (standing on it), not while
    // passing up through a one-way platform or brushing its side.
    public static bool PlayerStandingOn(Collider2D col)
    {
        Transform p = ClimbGame.PlayerTransform;
        if (p == null || col == null) return false;
        var rock = p.GetComponent<RockBody>();
        return rock != null && rock.IsGrounded && rock.GroundCollider == col;
    }

    // Is the main camera within 'range' units (vertically) of the band y0..y1?
    public static bool CameraNear(float y0, float y1, float range)
    {
        Camera cam = Camera.main;
        if (cam == null) return true;
        float cy = cam.transform.position.y;
        return cy > Mathf.Min(y0, y1) - range && cy < Mathf.Max(y0, y1) + range;
    }
}
