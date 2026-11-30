using UnityEngine;

// Plays a list of sprites on a SpriteRenderer. Used for every looping animation in the climb:
// lava, waterfalls, kelp, NPC idles, campfires, the rocket flame, FX that play once, etc.
[RequireComponent(typeof(SpriteRenderer))]
public class FrameAnimator : MonoBehaviour
{
    public Sprite[] frames;
    [Min(0.1f)] public float fps = 8f;
    public bool randomStart = true;
    public bool pingPong;
    [Tooltip("Play once, then hide (or destroy).")]
    public bool playOnce;
    public bool destroyWhenDone;
    [Tooltip("Only animate while the main camera is within this many units vertically (0 = always).")]
    public float activeRange = 14f;

    private SpriteRenderer sr;
    private float t;
    private int last = -1;

    public void Setup(Sprite[] sprites, float framesPerSecond, bool loopRandomStart = true)
    {
        frames = sprites;
        fps = framesPerSecond;
        randomStart = loopRandomStart;
    }

    public void Restart()
    {
        t = 0f;
        last = -1;
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        sr.enabled = true;
        Apply(0);
    }

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (randomStart && !playOnce && frames != null && frames.Length > 0)
            t = Random.Range(0f, frames.Length / fps);
    }

    private void OnEnable()
    {
        if (playOnce) Restart();
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        if (activeRange > 0f && !playOnce)
        {
            Camera cam = Camera.main;
            if (cam != null && Mathf.Abs(cam.transform.position.y - transform.position.y) > activeRange + sr.bounds.extents.y)
                return;
        }

        t += Time.deltaTime;
        int n = frames.Length;
        int i = Mathf.FloorToInt(t * fps);
        if (playOnce)
        {
            if (i >= n)
            {
                if (destroyWhenDone) Destroy(gameObject);
                else sr.enabled = false;
                return;
            }
        }
        else if (pingPong && n > 1)
        {
            int period = 2 * n - 2;
            i %= period;
            if (i >= n) i = period - i;
        }
        else
        {
            i %= n;
        }
        Apply(i);
    }

    private void Apply(int i)
    {
        if (i == last || frames == null || frames.Length == 0) return;
        last = i;
        sr.sprite = frames[Mathf.Clamp(i, 0, frames.Length - 1)];
    }

    // Spawns a one-shot effect (ring, dust, splash) at a world position.
    public static FrameAnimator SpawnOnce(Sprite[] sprites, Vector3 position, float framesPerSecond, int sortingOrder,
                                          float scale = 1f, Color? tint = null)
    {
        if (sprites == null || sprites.Length == 0) return null;
        var go = new GameObject("FX");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites[0];
        sr.sortingOrder = sortingOrder;
        if (tint.HasValue) sr.color = tint.Value;
        var fa = go.AddComponent<FrameAnimator>();
        fa.frames = sprites;
        fa.fps = framesPerSecond;
        fa.randomStart = false;
        fa.playOnce = true;
        fa.destroyWhenDone = true;
        fa.activeRange = 0f;
        return fa;
    }
}
