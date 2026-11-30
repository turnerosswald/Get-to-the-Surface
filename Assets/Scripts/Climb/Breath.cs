using System.Collections.Generic;
using UnityEngine;

// Holding your breath underwater - no meter on screen. The rock lets out bubbles: a calm trickle at
// first, then more and bigger ones, then it flickers blue and gasps out big bursts. When the air is
// gone it's a death (ClimbGame respawns you). Surfacing, or swimming through a bubble vent, refills it.
public class Breath : MonoBehaviour
{
    public RockBody rockBody;
    public SpriteRenderer tintTarget;
    public Sprite[] smallBubbles;
    public Sprite[] bigBubbles;
    public float maxAir = 13f;           // seconds underwater
    public float refillRate = 5f;        // per second above water
    public Vector2 mouth = new Vector2(0.08f, 0.22f);
    [Header("v9: thin air near the top of the sky")]
    public float thinAirAboveY = 9999f;   // world y; above this the air runs out slowly
    public float thinAirSeconds = 40f;    // a full breath lasts this long up there
    public bool InThinAir { get; private set; }
    public int sortingOrder = 30;

    public float Air01 => air / maxAir;
    public Color Tint { get; private set; } = Color.white;
    private float air;
    private float nextBubble;
    private float gaspTimer;

    private struct B { public SpriteRenderer sr; public Vector2 p; public float t, life, speed, phase; }
    private readonly List<B> live = new List<B>();
    private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
    private Transform root;

    private void Awake()
    {
        air = maxAir;
        if (rockBody == null) rockBody = GetComponent<RockBody>();
    }

    public void Refill(float amount) => air = Mathf.Min(maxAir, air + amount);
    public void ResetAir() => air = maxAir;

    private void Update()
    {
        bool frozen = rockBody == null || rockBody.Frozen || (ClimbGame.Instance != null && ClimbGame.Instance.InCutscene);
        bool water = rockBody != null && rockBody.InWater && !frozen;
        InThinAir = !frozen && !water && transform.position.y > thinAirAboveY;
        bool under = water || InThinAir;
        if (water) air -= Time.deltaTime;
        else if (InThinAir) air -= Time.deltaTime * maxAir / Mathf.Max(1f, thinAirSeconds);
        else air = Mathf.Min(maxAir, air + refillRate * Time.deltaTime);

        float lack = 1f - Mathf.Clamp01(air / maxAir);
        if (under)
        {
            // more and bigger bubbles the less air you have
            if (Time.time >= nextBubble)
            {
                bool big = lack > 0.55f && Random.value < lack;
                Emit(big, 1);
                nextBubble = Time.time + Mathf.Lerp(1.3f, 0.12f, lack * lack);
            }
            if (lack > 0.75f)
            {
                gaspTimer -= Time.deltaTime;
                if (gaspTimer <= 0f)
                {
                    Emit(true, 3 + Random.Range(0, 3));
                    gaspTimer = Mathf.Lerp(1.4f, 0.5f, (lack - 0.75f) / 0.25f);
                    if (water) GtsSfx.Splash(); else GtsSfx.Land(0.2f);   // gasp
                }
            }
            if (air <= 0f && ClimbGame.Instance != null)
            {
                Emit(true, 8);
                ClimbGame.Instance.Kill(water ? "Out of breath" : "The air ran out");
            }
        }

        {
            float t = lack > 0.7f && under ? (lack - 0.7f) / 0.3f * (0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(6f, 18f, lack))) : 0f;
            Tint = Color.Lerp(Color.white, new Color(0.55f, 0.75f, 1f), t);
            if (tintTarget != null) tintTarget.color = Tint;   // only when nothing else colours the sprite
        }

        for (int i = live.Count - 1; i >= 0; i--)
        {
            B b = live[i];
            b.t += Time.deltaTime;
            b.p.y += b.speed * Time.deltaTime;
            float x = b.p.x + Mathf.Sin(b.t * 6f + b.phase) * 0.05f;
            b.sr.transform.position = new Vector3(x, b.p.y, 0f);
            Color c0 = b.sr.color;
            b.sr.color = new Color(c0.r, c0.g, c0.b, 1f - Mathf.Clamp01((b.t - b.life * 0.7f) / (b.life * 0.3f)));
            if (b.t >= b.life)
            {
                b.sr.enabled = false;
                pool.Push(b.sr);
                live.RemoveAt(i);
            }
            else live[i] = b;
        }
    }

    private void Emit(bool big, int n)
    {
        Sprite[] set = big && bigBubbles != null && bigBubbles.Length > 0 ? bigBubbles : smallBubbles;
        Color puff = InThinAir ? new Color(0.92f, 0.96f, 1f, 0.75f) : Color.white;   // in thin air: frosty breath puffs
        if (set == null || set.Length == 0) return;
        if (root == null) root = new GameObject("Breath Bubbles").transform;
        for (int k = 0; k < n; k++)
        {
            SpriteRenderer sr;
            if (pool.Count > 0) sr = pool.Pop();
            else
            {
                var go = new GameObject("bubble");
                go.transform.SetParent(root, false);
                sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = sortingOrder;
            }
            sr.enabled = true;
            sr.sprite = set[Random.Range(0, set.Length)];
            sr.color = puff;
            float s = big ? Random.Range(0.8f, 1.1f) : Random.Range(0.5f, 0.8f);
            sr.transform.localScale = Vector3.one * s;
            Vector2 p = (Vector2)transform.position + new Vector2(mouth.x * (Random.value < 0.5f ? -1f : 1f), mouth.y) + Random.insideUnitCircle * 0.06f;
            live.Add(new B { sr = sr, p = p, t = 0f, life = Random.Range(0.9f, 1.6f), speed = Random.Range(0.9f, 1.6f), phase = Random.value * 6f });
        }
    }

    private void OnDestroy()
    {
        if (root != null) Destroy(root.gameObject);
    }
}
