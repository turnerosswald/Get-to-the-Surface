using UnityEngine;

// Fish, birds and background clouds that wander across the screen.
public class DriftingDecor : MonoBehaviour
{
    public enum Mode { PingPong, Wrap }
    public Mode mode = Mode.PingPong;
    public float minX = -14f, maxX = 14f;
    public float speed = 1f;
    public float bobAmount = 0.1f;
    public float bobSpeed = 1.5f;
    public bool spriteFacesRight = true;

    private SpriteRenderer sr;
    private float baseY;
    private int dir = 1;
    private float seed;

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        baseY = transform.position.y;
        seed = Random.value * 10f;
        if (Random.value < 0.5f) dir = -1;
    }

    private void Update()
    {
        Vector3 p = transform.position;
        p.x += dir * speed * Time.deltaTime;
        if (mode == Mode.PingPong)
        {
            if (p.x > maxX) { p.x = maxX; dir = -1; }
            if (p.x < minX) { p.x = minX; dir = 1; }
        }
        else
        {
            dir = speed >= 0 ? 1 : -1;
            float w = maxX - minX;
            if (p.x > maxX) p.x -= w;
            if (p.x < minX) p.x += w;
        }
        p.y = baseY + Mathf.Sin(Time.time * bobSpeed + seed) * bobAmount;
        transform.position = p;
        if (sr != null && mode == Mode.PingPong) sr.flipX = spriteFacesRight ? dir < 0 : dir > 0;
    }
}
