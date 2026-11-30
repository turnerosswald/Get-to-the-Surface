using UnityEngine;

// A memory of the day you fell, left behind as a glowing shard. Touch it to remember.
// Find all seven and the ending changes.
public class MemoryShard : MonoBehaviour
{
    public int index;
    [TextArea] public string text;
    public Sprite[] frames;
    public float radius = 0.9f;
    private SpriteRenderer sr;
    private Vector3 home;
    private bool taken;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        home = transform.position;
    }

    private void Update()
    {
        if (taken) return;
        float t = Time.time + index;
        transform.position = home + new Vector3(0f, Mathf.Sin(t * 2f) * 0.08f, 0f);
        if (sr != null && frames != null && frames.Length > 0) sr.sprite = frames[(int)(t * 6f) % frames.Length];
        Transform p = ClimbGame.PlayerTransform;
        if (p == null || ClimbGame.Instance == null || ClimbGame.Instance.Dying) return;
        if (Vector2.Distance(p.position, transform.position) < radius)
        {
            taken = true;
            if (sr != null) sr.enabled = false;
            ClimbGame.Instance.MemoryFound(index, text);
        }
    }
}
