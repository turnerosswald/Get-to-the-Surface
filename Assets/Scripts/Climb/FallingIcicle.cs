using UnityEngine;

// Hangs under a ledge, shivers when you pass underneath, then drops. A hit is deadly
// (ClimbGame respawns you on your last ledge, or the start of the layer - see Settings). Regrows.
public class FallingIcicle : MonoBehaviour
{
    public float triggerWidth = 0.6f;
    public float triggerDepth = 7f;
    public float shakeTime = 0.45f;
    public float gravity = 22f;
    public float knockDown = -7f;
    public float regrowTime = 3.5f;

    private enum State { Hanging, Shaking, Falling, Gone }
    private State state;
    private Vector3 home;
    private float timer;
    private float vy;
    private SpriteRenderer sr;

    private void Awake()
    {
        home = transform.position;
        sr = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        Transform p = ClimbGame.PlayerTransform;
        switch (state)
        {
            case State.Hanging:
                if (p != null && Mathf.Abs(p.position.x - home.x) < triggerWidth &&
                    p.position.y < home.y && p.position.y > home.y - triggerDepth)
                {
                    state = State.Shaking;
                    timer = shakeTime;
                }
                break;
            case State.Shaking:
                timer -= Time.deltaTime;
                transform.position = home + new Vector3(Mathf.Sin(Time.time * 70f) * 0.03f, 0f, 0f);
                if (timer <= 0f) { state = State.Falling; vy = 0f; transform.position = home; }
                break;
            case State.Falling:
                vy -= gravity * Time.deltaTime;
                Vector3 next = transform.position + new Vector3(0f, vy * Time.deltaTime, 0f);
                bool blocked = home.y - next.y > 14f;
                foreach (RaycastHit2D hit in Physics2D.RaycastAll(transform.position, Vector2.down, -vy * Time.deltaTime + 0.3f))
                {
                    if (hit.collider == null || hit.collider.isTrigger || ClimbHelpers.IsPlayer(hit.collider)) continue;
                    if (hit.collider.transform == transform) continue;
                    blocked = true;
                }
                if (blocked)
                {
                    Shatter();
                    break;
                }
                transform.position = next;
                break;
            case State.Gone:
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    transform.position = home;
                    if (sr != null) sr.enabled = true;
                    state = State.Hanging;
                }
                break;
        }
    }

    private void Shatter()
    {
        state = State.Gone;
        timer = regrowTime;
        if (sr != null) sr.enabled = false;
        GtsSfx.Crumble();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (state != State.Falling || !ClimbHelpers.IsPlayer(other)) return;
        Shatter();
        if (ClimbGame.Instance != null) ClimbGame.Instance.Kill("Crushed by an icicle");
    }
}
