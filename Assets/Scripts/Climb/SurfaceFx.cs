using UnityEngine;

// Lively liquid surfaces: random one-shot sprites (lava bubbles, ripples) along a surface band,
// plus occasional arcing spurts (lava fountains, waterfall spray). Only runs near the camera.
public class SurfaceFx : MonoBehaviour
{
    [Header("Area (world units)")]
    public float minX = -13f, maxX = 13f;
    public float minY = 28f, maxY = 28.5f;

    [Header("One-shot sprites")]
    public Sprite[] frames;
    public float fps = 10f;
    public Vector2 interval = new Vector2(0.25f, 0.9f);
    public Vector2 scale = new Vector2(0.8f, 1.3f);
    public int sortingOrder = -80;

    [Header("Arcing spurts")]
    public Sprite[] drops;
    public Vector2 burstInterval = new Vector2(1.5f, 4f);
    public Vector2Int burstCount = new Vector2Int(5, 12);
    public Vector2 burstSpeed = new Vector2(2f, 6f);
    public float burstSpread = 25f;
    public float gravity = 14f;
    public bool burstSound;

    private float next, nextBurst;

    private void Update()
    {
        if (!ClimbHelpers.CameraNear(minY, maxY, 9f)) return;
        if (frames != null && frames.Length > 0 && Time.time >= next)
        {
            next = Time.time + Random.Range(interval.x, interval.y);
            Vector3 at = new Vector3(Random.Range(minX, maxX), Random.Range(minY, maxY), 0f);
            FrameAnimator.SpawnOnce(frames, at, fps, sortingOrder, Random.Range(scale.x, scale.y));
        }
        if (drops != null && drops.Length > 0 && Time.time >= nextBurst)
        {
            nextBurst = Time.time + Random.Range(burstInterval.x, burstInterval.y);
            Vector2 at = new Vector2(Random.Range(minX, maxX), maxY);
            ArcBurst.Spawn(drops, at, Random.Range(burstCount.x, burstCount.y + 1), burstSpeed, burstSpread, gravity, 1.4f, sortingOrder + 1);
            if (burstSound && Camera.main != null && Mathf.Abs(Camera.main.transform.position.y - at.y) < 6f) GtsSfx.Sizzle();
        }
    }
}
