using UnityEngine;

// Cooled lava crust: sinks into the lava while you're standing on it (landing only - jumping up
// through it does nothing), then floats back up.
[RequireComponent(typeof(Rigidbody2D))]
public class SinkingPlatform : MonoBehaviour
{
    public float sinkSpeed = 0.45f;
    public float riseSpeed = 0.6f;
    public float maxDepth = 0.9f;
    public float bobAmount = 0.04f;
    public Color hotColor = new Color(1f, 0.55f, 0.35f);

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Vector2 home;
    private float depth;
    private bool occupied;
    private float phase;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        sr = GetComponent<SpriteRenderer>();
        home = rb.position;
        phase = Random.value * 10f;
    }

    private Collider2D col;

    private void Start()
    {
        col = GetComponent<Collider2D>();
    }

    private void FixedUpdate()
    {
        occupied = ClimbHelpers.PlayerStandingOn(col);
        depth = occupied
            ? Mathf.Min(maxDepth, depth + sinkSpeed * Time.fixedDeltaTime)
            : Mathf.Max(0f, depth - riseSpeed * Time.fixedDeltaTime);
        occupied = false;
        float bob = Mathf.Sin(Time.time * 1.7f + phase) * bobAmount;
        rb.MovePosition(home + new Vector2(0f, -depth + bob));
        if (sr != null) sr.color = Color.Lerp(Color.white, hotColor, depth / maxDepth);
    }
}
