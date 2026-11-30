using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// v9 finale: after you survive the debris, the camera pulls back, a black hole opens beside the Earth
// and swallows it - the planet spirals in, stretches, reddens and is gone in a flash - while the rocket
// burns away upward. RocketEnding shows the closing lines once this is done.
public class BlackHoleEnding : MonoBehaviour
{
    public Transform earth;
    public Transform ship;
    public Behaviour[] disableOnStart;     // the camera follow, ship controls...
    public Sprite core;
    public Sprite[] diskBack, diskFront;
    public Sprite[] sparks;
    public Vector2 holeOffset = new Vector2(4.2f, 1.2f);   // from the Earth
    public float holeScale = 1.3f;

    public bool Done { get; private set; }
    public float Flash { get; private set; }

    private Transform hole;
    private SpriteRenderer coreSr, backSr, frontSr;
    private readonly List<(Transform t, SpriteRenderer sr, float ang, float rad, float speed)> debris = new List<(Transform, SpriteRenderer, float, float, float)>();

    public void Play() => StartCoroutine(Run());

    private IEnumerator Run()
    {
        // v10: the black hole is born INSIDE the Earth and eats it from the centre outward
        foreach (var b in disableOnStart) if (b != null) b.enabled = false;
        var shipRb = ship != null ? ship.GetComponent<Rigidbody2D>() : null;
        if (shipRb != null) { shipRb.linearVelocity = Vector2.zero; shipRb.bodyType = RigidbodyType2D.Kinematic; }
        Camera cam = Camera.main;
        float size0 = cam.orthographicSize;
        Vector3 cam0 = cam.transform.position;
        Vector3 earth0 = earth.position;
        Vector3 earthScale0 = earth.localScale;
        var earthSr = earth.GetComponent<SpriteRenderer>();
        float earthR = earthSr != null && earthSr.sprite != null ? earthSr.sprite.bounds.extents.x * earthScale0.x : 6f;

        // 1) turn to look back at the whole Earth (the rocket hangs above it)
        Vector3 camTarget = new Vector3(earth0.x, earth0.y + earthR * 0.35f, cam0.z);
        float sizeTarget = Mathf.Max(size0, earthR * 1.45f);
        for (float t = 0f; t < 2f; t += Time.deltaTime)
        {
            float k = Smooth(t / 2f);
            cam.transform.position = Vector3.Lerp(cam0, camTarget, k);
            cam.orthographicSize = Mathf.Lerp(size0, sizeTarget, k);
            yield return null;
        }

        // 2) something wakes up in the core: the Earth darkens, shudders, glows red
        hole = new GameObject("Black Hole").transform;
        hole.position = earth0;
        backSr = MakeSr("Disk (back)", hole, -51, diskBack.Length > 0 ? diskBack[0] : null);   // behind the Earth
        coreSr = MakeSr("Event Horizon", hole, -45, core);                                      // in front of the Earth
        frontSr = MakeSr("Disk (front)", hole, -44, diskFront.Length > 0 ? diskFront[0] : null);
        backSr.enabled = frontSr.enabled = false;
        hole.localScale = Vector3.zero;
        GtsSfx.Whoosh();
        for (float t = 0f; t < 1.6f; t += Time.deltaTime)
        {
            float k = t / 1.6f;
            if (earthSr != null) earthSr.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.45f), k * (0.6f + 0.4f * Mathf.Sin(t * 25f)));
            Shake(cam, camTarget, 0.04f + 0.06f * k);
            yield return null;
        }

        // 3) the hole grows from the centre until it has swallowed the whole planet; the crust caves in,
        //    debris spirals into it, the surface reddens and darkens
        float coreR1 = 1.25f;                                   // black radius of the core sprite at scale 1
        float fullScale = earthR / coreR1 * 1.05f;
        float dur = 5.5f, nextSpark = 0f;
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float k = t / dur;
            float grow = Mathf.Pow(k, 1.7f);
            hole.localScale = Vector3.one * fullScale * grow;
            hole.rotation = Quaternion.identity;
            // the planet caves in a little as it is eaten
            float cave = Mathf.Lerp(1f, 0.82f, k);
            earth.localScale = earthScale0 * cave * (1f + 0.015f * Mathf.Sin(t * 40f));
            if (earthSr != null) earthSr.color = Color.Lerp(new Color(1f, 0.55f, 0.45f), new Color(0.35f, 0.08f, 0.12f), k);
            Shake(cam, camTarget, 0.08f + 0.22f * k);
            if (Time.time >= nextSpark && sparks != null && sparks.Length > 0)
            {
                nextSpark = Time.time + Mathf.Lerp(0.05f, 0.01f, k);
                float a = Random.value * Mathf.PI * 2f;
                Vector2 rim = (Vector2)earth0 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * earthR * cave * Random.Range(0.85f, 1.05f);
                SpawnDebris(rim, earth0);
            }
            UpdateDebris(earth0);
            yield return null;
        }

        // 4) gone. A flash, and the accretion disk flares out from what's left
        earth.gameObject.SetActive(false);
        GtsSfx.Crumble();
        Flash = 1f;
        backSr.enabled = frontSr.enabled = true;
        float endScale = fullScale * 0.45f;
        float shipV = 0f;
        for (float t = 0f; t < 4f; t += Time.deltaTime)
        {
            Flash = Mathf.MoveTowards(Flash, 0f, Time.deltaTime * 0.8f);
            float k = Smooth(t / 1.5f);
            float pulse = 1f + 0.15f * Mathf.Exp(-t * 2f) * Mathf.Sin(t * 18f);
            hole.localScale = Vector3.one * Mathf.Lerp(fullScale, endScale, k) * pulse;
            Spin(t);
            Shake(cam, camTarget, 0.35f * Mathf.Exp(-t * 1.4f));
            UpdateDebris(earth0);
            // the rocket burns away up and out of the shot
            shipV += Time.deltaTime * 9f;
            if (ship != null) ship.position += new Vector3(0f, shipV * Time.deltaTime, 0f);
            yield return null;
        }
        cam.transform.position = camTarget;
        Done = true;

        // keep it turning quietly behind the closing lines
        float tt = 4f;
        while (true)
        {
            tt += Time.deltaTime;
            Spin(tt);
            UpdateDebris(earth0);
            yield return null;
        }
    }

    private void Spin(float t)
    {
        if (diskBack != null && diskBack.Length > 0) backSr.sprite = diskBack[(int)(t * 10f) % diskBack.Length];
        if (diskFront != null && diskFront.Length > 0) frontSr.sprite = diskFront[(int)(t * 10f) % diskFront.Length];
    }

    private void SpawnDebris(Vector2 from, Vector2 centre)
    {
        var go = new GameObject("debris");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sparks[Random.Range(0, sparks.Length)];
        sr.sortingOrder = -47;   // over the Earth, under the event horizon
        Vector2 rel = from - centre + Random.insideUnitCircle * 1.2f;
        go.transform.position = centre + rel;
        debris.Add((go.transform, sr, Mathf.Atan2(rel.y, rel.x), rel.magnitude, Random.Range(1.5f, 3f)));
    }

    private void UpdateDebris(Vector2 centre)
    {
        for (int i = debris.Count - 1; i >= 0; i--)
        {
            var d = debris[i];
            d.rad -= Time.deltaTime * d.speed * (0.6f + 2f / Mathf.Max(0.3f, d.rad));
            d.ang += Time.deltaTime * 5f / Mathf.Max(0.4f, d.rad);
            if (d.rad < 0.35f) { Destroy(d.t.gameObject); debris.RemoveAt(i); continue; }
            d.t.position = centre + new Vector2(Mathf.Cos(d.ang), Mathf.Sin(d.ang) * 0.4f) * d.rad;
            debris[i] = d;
        }
    }

    private static SpriteRenderer MakeSr(string name, Transform parent, int order, Sprite s)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = order;
        return sr;
    }

    private static void Shake(Camera cam, Vector3 centre, float amount)
    {
        cam.transform.position = centre + (Vector3)(Random.insideUnitCircle * amount);
    }

    private static float Smooth(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    private void OnGUI()
    {
        if (Flash <= 0.001f) return;
        Color old = GUI.color;
        GUI.color = new Color(1f, 0.95f, 0.9f, Flash * 0.85f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
