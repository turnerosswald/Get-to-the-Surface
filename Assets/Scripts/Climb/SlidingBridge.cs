using UnityEngine;

// A stone bridge that slides out of the ruins' east wall when the lever is pulled (and back when pushed).
public class SlidingBridge : MonoBehaviour
{
    public float slide = 7.5f;          // units it travels (it hides inside the wall)
    public float speed = 2.5f;
    private Vector3 outPos;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Collider2D col;
    private float k;                    // 0 = hidden in the wall, 1 = out
    private float target;

    private void Awake()
    {
        outPos = transform.position;
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        Apply();
    }

    public void SetOut(bool on) => target = on ? 1f : 0f;

    private void FixedUpdate()
    {
        if (Mathf.Approximately(k, target)) return;
        k = Mathf.MoveTowards(k, target, speed / slide * Time.fixedDeltaTime);
        Apply();
    }

    private void Apply()
    {
        Vector3 p = outPos + new Vector3((1f - k) * slide, 0f, 0f);
        if (rb != null) rb.MovePosition(p); else transform.position = p;
        if (sr != null) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 3f));
        if (col != null) col.enabled = k > 0.15f;
    }
}
