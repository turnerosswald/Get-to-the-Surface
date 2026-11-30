using UnityEngine;

// The secret route above the Surface: these ledges are barely visible from the ground (so the Surface
// really looks like the end), and fade in as the rock gets close to them.
public class FaintReveal : MonoBehaviour
{
    [Range(0f, 1f)] public float faintAlpha = 0.32f;
    public float revealNear = 4f;     // units: fully visible
    public float revealFar = 12f;     // units: faint
    public bool stayRevealed = true;  // once found, it stays a bit brighter

    private SpriteRenderer sr;
    private float found;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        if (sr == null) return;
        Transform p = ClimbGame.PlayerTransform;
        float k = 0f;
        if (p != null)
        {
            float d = Vector2.Distance(p.position, sr.bounds.center);
            k = 1f - Mathf.Clamp01((d - revealNear) / (revealFar - revealNear));
        }
        if (stayRevealed) found = Mathf.Max(found, k * 0.6f);
        float a = Mathf.Lerp(faintAlpha, 1f, Mathf.Max(k, found));
        Color c = sr.color;
        sr.color = new Color(c.r, c.g, c.b, a);
    }
}
