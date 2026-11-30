using UnityEngine;

// Bouncy mushroom: landing on top launches you straight up.
public class BouncePad : MonoBehaviour
{
    public float bounceVelocity = 13f;
    public Sprite idle;
    public Sprite squashed;

    private SpriteRenderer sr;
    private float squashUntil;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void OnCollisionEnter2D(Collision2D c)
    {
        if (!ClimbHelpers.IsPlayer(c.rigidbody)) return;
        if (c.rigidbody.position.y < transform.position.y) return;
        Vector2 v = c.rigidbody.linearVelocity;
        v.y = bounceVelocity;
        c.rigidbody.linearVelocity = v;
        squashUntil = Time.time + 0.18f;
        GtsSfx.Bounce();
    }

    private void Update()
    {
        if (sr == null || idle == null || squashed == null) return;
        sr.sprite = Time.time < squashUntil ? squashed : idle;
    }
}
