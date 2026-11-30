using UnityEngine;

// Crumbling rock / rotten log: starts shaking only once you LAND on it (passing up through it from
// below does nothing), drops away, then rebuilds after a few seconds.
[RequireComponent(typeof(Collider2D))]
public class CrumblingPlatform : MonoBehaviour
{
    public float shakeTime = 0.7f;
    public float fallSpeed = 7f;
    public float respawnTime = 3.5f;
    public Sprite[] dust;

    private enum State { Solid, Shaking, Falling, Gone }
    private State state;
    private Collider2D col;
    private SpriteRenderer sr;
    private Vector3 home;
    private float timer;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        home = transform.position;
    }

    private void Update()
    {
        switch (state)
        {
            case State.Solid:
                if (ClimbHelpers.PlayerStandingOn(col))
                {
                    state = State.Shaking;
                    timer = shakeTime;
                }
                break;
            case State.Shaking:
                timer -= Time.deltaTime;
                transform.position = home + new Vector3(Mathf.Sin(Time.time * 60f) * 0.03f, 0f, 0f);
                if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.75f, 0.7f), 1f - timer / shakeTime);
                if (timer <= 0f)
                {
                    state = State.Falling;
                    col.enabled = false;
                    GtsSfx.Crumble();
                    if (dust != null && dust.Length > 0 && sr != null)
                        ArcBurst.Spawn(dust, transform.position, 10, new Vector2(1f, 3f), 80f, 12f, 0.7f, 6);
                    timer = 0.8f;
                }
                break;
            case State.Falling:
                timer -= Time.deltaTime;
                transform.position += Vector3.down * fallSpeed * Time.deltaTime;
                if (sr != null) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(timer / 0.8f));
                if (timer <= 0f)
                {
                    state = State.Gone;
                    if (sr != null) sr.enabled = false;
                    timer = respawnTime;
                }
                break;
            case State.Gone:
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    transform.position = home;
                    if (sr != null) { sr.enabled = true; sr.color = Color.white; }
                    col.enabled = true;
                    state = State.Solid;
                }
                break;
        }
    }
}
