using System.Collections.Generic;
using UnityEngine;

// Lightweight sprite particles for background life: embers, bubbles, snow, drips, dust,
// fireflies, star twinkles and sparks. Only runs while the camera is near its area.
public class AmbientParticles : MonoBehaviour
{
    public enum Mode { Rise, Fall, Drift, Twinkle, Along }

    public Sprite[] sprites;
    public Mode mode = Mode.Rise;
    public Rect area = new Rect(-5f, 0f, 10f, 5f);   // world space
    public float ratePerSecond = 5f;
    public Vector2 speedRange = new Vector2(0.3f, 0.8f);
    public Vector2 lifeRange = new Vector2(2f, 4f);
    public float wobble = 0.3f;
    public Vector2 alongDirection = new Vector2(0.3f, 1f);
    public int sortingOrder = -50;
    public int maxParticles = 60;
    public float animFps = 6f;
    public Color tint = Color.white;

    private class P
    {
        public SpriteRenderer sr;
        public Vector2 pos, vel;
        public float age, life, seed;
    }

    private readonly List<P> live = new List<P>();
    private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
    private float acc;

    private void Update()
    {
        bool near = ClimbHelpers.CameraNear(area.yMin, area.yMax, 8f);
        float dt = Time.deltaTime;
        if (near && sprites != null && sprites.Length > 0)
        {
            acc += ratePerSecond * dt;
            while (acc >= 1f)
            {
                acc -= 1f;
                if (live.Count < maxParticles) Spawn();
            }
        }

        for (int i = live.Count - 1; i >= 0; i--)
        {
            P p = live[i];
            p.age += dt;
            if (p.age >= p.life)
            {
                p.sr.enabled = false;
                pool.Push(p.sr);
                live.RemoveAt(i);
                continue;
            }
            float k = p.age / p.life;
            Vector2 w = Vector2.zero;
            if (mode == Mode.Rise || mode == Mode.Fall) w.x = Mathf.Sin(p.age * 2.3f + p.seed) * wobble;
            if (mode == Mode.Drift) w = new Vector2(Mathf.Sin(p.age * 0.9f + p.seed), Mathf.Cos(p.age * 1.3f + p.seed)) * wobble;
            p.pos += (p.vel + w) * dt;
            p.sr.transform.position = new Vector3(p.pos.x, p.pos.y, 0f);
            float a = mode == Mode.Twinkle ? Mathf.Sin(k * Mathf.PI) : Mathf.Clamp01(Mathf.Min(k * 5f, (1f - k) * 4f));
            if (mode == Mode.Drift && sprites.Length == 1) a *= 0.5f + 0.5f * Mathf.Sin(p.age * 4f + p.seed);   // fireflies pulse
            Color c = tint;
            c.a *= a;
            p.sr.color = c;
            if (sprites.Length > 1)
            {
                int f = mode == Mode.Twinkle
                    ? Mathf.Min(sprites.Length - 1, Mathf.FloorToInt(Mathf.Sin(k * Mathf.PI) * sprites.Length))
                    : Mathf.FloorToInt((p.age * animFps + p.seed) % sprites.Length);
                p.sr.sprite = sprites[Mathf.Clamp(f, 0, sprites.Length - 1)];
            }
        }
    }

    private void Spawn()
    {
        SpriteRenderer sr = pool.Count > 0 ? pool.Pop() : NewRenderer();
        sr.enabled = true;
        sr.sprite = sprites[Random.Range(0, sprites.Length)];
        var p = new P { sr = sr, seed = Random.value * 10f };
        p.life = Random.Range(lifeRange.x, lifeRange.y);
        float s = Random.Range(speedRange.x, speedRange.y);
        switch (mode)
        {
            case Mode.Rise:
                p.pos = new Vector2(Random.Range(area.xMin, area.xMax), area.yMin + Random.Range(0f, area.height * 0.3f));
                p.vel = new Vector2(0f, s);
                break;
            case Mode.Fall:
                p.pos = new Vector2(Random.Range(area.xMin, area.xMax), area.yMax - Random.Range(0f, area.height * 0.2f));
                p.vel = new Vector2(Random.Range(-0.15f, 0.15f), -s);
                break;
            case Mode.Along:
                p.pos = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
                p.vel = alongDirection.normalized * s;
                break;
            default:
                p.pos = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
                p.vel = Random.insideUnitCircle * s * 0.3f;
                break;
        }
        sr.transform.position = new Vector3(p.pos.x, p.pos.y, 0f);
        live.Add(p);
    }

    private SpriteRenderer NewRenderer()
    {
        var go = new GameObject("particle");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.6f);
        Gizmos.DrawWireCube(area.center, area.size);
    }
}
