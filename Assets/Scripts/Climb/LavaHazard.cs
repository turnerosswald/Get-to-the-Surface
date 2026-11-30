using UnityEngine;

// Anything molten you can touch: the Core's lava walls (solid edge colliders), the lava pools and the
// lava lake (triggers). Touching it is a death by melting.
public class LavaHazard : MonoBehaviour
{
    public string message = "Melted!";
    [Tooltip("Only deadly while falling into it (the lava lake: from the Core you rise up THROUGH it to the rafts).")]
    public bool onlyWhenFalling;

    private void OnTriggerEnter2D(Collider2D other) => Hit(other);
    private void OnTriggerStay2D(Collider2D other) => Hit(other);
    private void OnCollisionEnter2D(Collision2D c) => Hit(c.collider);
    private void OnCollisionStay2D(Collision2D c) => Hit(c.collider);

    private void Hit(Collider2D other)
    {
        if (!ClimbHelpers.IsPlayer(other) || ClimbGame.Instance == null) return;
        if (onlyWhenFalling && other.attachedRigidbody.linearVelocity.y > -0.5f) return;
        ClimbGame.Instance.Kill(message, true);
    }
}
