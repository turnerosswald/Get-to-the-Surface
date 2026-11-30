using System.Collections.Generic;
using UnityEngine;

// Drips of lava from the crust above (Drip), or blobs flung up out of the lava lake (Spurt).
// Each one glows for a moment first so you can see it coming. A hit is a death by melting.
public class LavaDripper : MonoBehaviour
{
    public enum Mode { Drip, Spurt }
    public Mode mode = Mode.Drip;
    public Sprite[] dropFrames;
    public Sprite glow;
    public float period = 3f;
    public float phase;
    public float warnTime = 0.7f;
    public Vector2 spurtSpeed = new Vector2(6f, 9f);
    public float gravity = 12f;
    public float radius = 0.16f;
    public int sortingOrder = 4;   // v10: just behind the ledges, part of the scenery

    private struct Drop { public Transform t; public SpriteRenderer sr; public Vector2 v; public float age; }
    private readonly List<Drop> drops = new List<Drop>();
    private SpriteRenderer warn;
    private float next;
    private bool warned;

    private void Start()
    {
        next = Time.time + phase + period;
        if (glow != null)
        {
            var go = new GameObject("Warning Glow");
            go.transform.SetParent(transform, false);
            warn = go.AddComponent<SpriteRenderer>();
            warn.sprite = glow;
            warn.sortingOrder = sortingOrder - 1;
            warn.color = new Color(1f, 0.6f, 0.2f, 0f);
        }
    }

    private void Update()
    {
        if (!ClimbHelpers.CameraNear(transform.position.y, transform.position.y - 14f, 14f)) { next = Mathf.Max(next, Time.time + 0.5f); return; }

        float toGo = next - Time.time;
        if (warn != null)
        {
            float k = Mathf.Clamp01(1f - toGo / warnTime);
            warn.color = new Color(1f, 0.55f, 0.15f, k * (0.35f + 0.15f * Mathf.Sin(Time.time * 20f)));
            warn.transform.localScale = Vector3.one * (0.4f + k * 0.4f);
        }
        if (toGo <= 0f)
        {
            Spawn();
            next = Time.time + period * Random.Range(0.85f, 1.15f);
        }

        for (int i = drops.Count - 1; i >= 0; i--)
        {
            Drop d = drops[i];
            d.age += Time.deltaTime;
            d.v.y -= gravity * Time.deltaTime;
            Vector2 p = (Vector2)d.t.position + d.v * Time.deltaTime;
            d.t.position = p;
            if (dropFrames != null && dropFrames.Length > 1) d.sr.sprite = dropFrames[(int)(d.age * 12f) % dropFrames.Length];
            bool gone = d.age > 5f || (mode == Mode.Spurt && d.v.y < 0f && p.y < transform.position.y - 0.2f);
            foreach (Collider2D c in Physics2D.OverlapCircleAll(p, radius))
            {
                if (c == null || c.isTrigger) continue;
                if (ClimbHelpers.IsPlayer(c))
                {
                    if (ClimbGame.Instance != null) ClimbGame.Instance.Kill("Hit by dripping lava", true);
                    gone = true;
                    break;
                }
                if (c.attachedRigidbody != null && c.attachedRigidbody.GetComponentInParent<Movement>() != null) continue;   // thrown limbs
                if (mode == Mode.Drip || d.v.y < 0f) gone = true;    // splats on rock / ledges
            }
            if (gone)
            {
                Destroy(d.t.gameObject);
                drops.RemoveAt(i);
            }
            else drops[i] = d;
        }
    }

    private void Spawn()
    {
        var go = new GameObject("Lava Drop (deadly)");
        go.transform.position = transform.position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = dropFrames != null && dropFrames.Length > 0 ? dropFrames[0] : null;
        sr.sortingOrder = sortingOrder;
        go.transform.localScale = Vector3.one * 1.1f;
        Vector2 v = mode == Mode.Spurt
            ? new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(spurtSpeed.x, spurtSpeed.y))
            : Vector2.zero;
        drops.Add(new Drop { t = go.transform, sr = sr, v = v });
        if (mode == Mode.Spurt) GtsSfx.Splash();
    }

    private void OnDestroy()
    {
        foreach (Drop d in drops) if (d.t != null) Destroy(d.t.gameObject);
    }
}
