using UnityEngine;

// Base for things in the world you use with Enter (levers, tablets, the lab terminal...).
public abstract class Interactable : MonoBehaviour
{
    public float radius = 1.6f;
    public string label = "Use";
    public Sprite[] frames;           // optional idle animation
    public float fps = 6f;
    [Tooltip("Hidden objects (inside the secret lab) can only be used once they're visible.")]
    public bool needsVisible;

    protected SpriteRenderer sr;
    private float t;

    protected virtual void Awake() => sr = GetComponent<SpriteRenderer>();

    protected virtual void Update()
    {
        if (sr != null && frames != null && frames.Length > 1 && AnimateIdle)
        {
            t += Time.deltaTime;
            sr.sprite = frames[(int)(t * fps) % frames.Length];
        }
        Transform p = ClimbGame.PlayerTransform;
        if (p == null) return;
        if (needsVisible && sr != null && sr.color.a < 0.5f) return;
        float d = Vector2.Distance(p.position, transform.position);
        if (d > radius) return;
        InteractHub.Offer(this, d, label);
        if (InteractHub.Pressed(this)) Use();
    }

    protected virtual bool AnimateIdle => true;
    protected abstract void Use();
}
