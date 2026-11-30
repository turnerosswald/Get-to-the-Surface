using System.Collections.Generic;
using UnityEngine;

// Droplets that fly out in arcs and fall back: lava spurts, water splashes, rock dust.
// ArcBurst.Spawn(...) from anywhere; one hidden runner moves every droplet.
public class ArcBurst : MonoBehaviour
{
    private class Drop
    {
        public SpriteRenderer sr;
        public Vector2 pos, vel;
        public float age, life, gravity;
    }

    private static ArcBurst runner;
    private readonly List<Drop> live = new List<Drop>();
    private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

    // count droplets from 'at', speed range (units/s), spread (degrees around straight up),
    // gravity (units/s^2), life (s), sorting order. 'up' tilts the burst direction.
    public static void Spawn(Sprite[] sprites, Vector2 at, int count, Vector2 speed, float spreadDeg, float gravity,
                             float life, int sortingOrder, float upAngleDeg = 90f)
    {
        if (sprites == null || sprites.Length == 0) return;
        if (runner == null)
        {
            var go = new GameObject("Arc Bursts");
            runner = go.AddComponent<ArcBurst>();
        }
        for (int i = 0; i < count; i++)
        {
            float a = (upAngleDeg + Random.Range(-spreadDeg, spreadDeg)) * Mathf.Deg2Rad;
            float s = Random.Range(speed.x, speed.y);
            SpriteRenderer sr = runner.pool.Count > 0 ? runner.pool.Pop() : runner.NewRenderer();
            sr.enabled = true;
            sr.sprite = sprites[Random.Range(0, sprites.Length)];
            sr.sortingOrder = sortingOrder;
            sr.color = Color.white;
            runner.live.Add(new Drop
            {
                sr = sr,
                pos = at,
                vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s,
                life = life * Random.Range(0.7f, 1.2f),
                gravity = gravity,
            });
            sr.transform.position = new Vector3(at.x, at.y, 0f);
        }
    }

    private SpriteRenderer NewRenderer()
    {
        var go = new GameObject("drop");
        go.transform.SetParent(transform, false);
        return go.AddComponent<SpriteRenderer>();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            Drop d = live[i];
            d.age += dt;
            if (d.age >= d.life)
            {
                d.sr.enabled = false;
                pool.Push(d.sr);
                live.RemoveAt(i);
                continue;
            }
            d.vel.y -= d.gravity * dt;
            d.pos += d.vel * dt;
            d.sr.transform.position = new Vector3(d.pos.x, d.pos.y, 0f);
            float k = d.age / d.life;
            d.sr.color = new Color(1f, 1f, 1f, k < 0.75f ? 1f : (1f - k) * 4f);
        }
    }

    private void OnDestroy()
    {
        if (runner == this) runner = null;
    }
}
