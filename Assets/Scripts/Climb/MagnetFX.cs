using System.Collections.Generic;
using UnityEngine;

// Magnetic propulsion effects:
//   * blue rings burst out where each limb is ejected,
//   * rings pulse at the limbs and the body when Space pulls them back,
//   * a small ring + snap when a limb clicks home,
//   * a dotted blue tether from the body to every limb that's out.
public class MagnetFX : MonoBehaviour
{
    public Movement movement;
    public ClimbCamera climbCamera;
    public Sprite[] ringFrames;
    public Sprite tetherDot;
    public int dotsPerTether = 9;
    public int sortingOrder = 60;
    public Color recallTint = new Color(0.75f, 1f, 1f, 1f);

    private readonly List<SpriteRenderer>[] tethers = new List<SpriteRenderer>[4];
    private float lastOutSfx, lastPullSfx, lastSnapSfx;
    private Transform dotRoot;

    private void OnEnable()
    {
        if (movement == null) movement = GetComponent<Movement>();
        if (movement == null) return;
        movement.LimbThrown += OnThrown;
        movement.LimbRecalled += OnRecalled;
        movement.LimbReattached += OnReattached;
        movement.MagneticLaunched += OnLaunched;
    }

    private void OnDisable()
    {
        if (movement == null) return;
        movement.LimbThrown -= OnThrown;
        movement.LimbRecalled -= OnRecalled;
        movement.LimbReattached -= OnReattached;
        movement.MagneticLaunched -= OnLaunched;
    }

    private void Ring(Vector2 at, float scale, float fps, Color tint, bool reverse = false)
    {
        if (ringFrames == null || ringFrames.Length == 0) return;
        Sprite[] frames = ringFrames;
        if (reverse)
        {
            frames = (Sprite[])ringFrames.Clone();
            System.Array.Reverse(frames);
        }
        FrameAnimator.SpawnOnce(frames, new Vector3(at.x, at.y, 0f), fps, sortingOrder, scale, tint);
    }

    private void OnThrown(int limb, Vector2 at)
    {
        Ring(at, 0.5f, 26f, Color.white);                                   // small burst where the limb leaves
        if (limb == 0) Ring(movement.PlayerCenter, 0.9f, 22f, Color.white);   // and one from the body
        if (Time.time - lastOutSfx > 0.1f) { GtsSfx.MagnetOut(); lastOutSfx = Time.time; }
    }

    private void OnRecalled(int limb, Vector2 at)
    {
        Ring(at, 1.1f, 18f, recallTint, reverse: true);     // collapses in on the hand...
        Ring(at, 0.8f, 22f, recallTint);                    // ...with a burst
        if (Time.time - lastPullSfx > 0.1f)
        {
            Ring(movement.PlayerCenter, 1.3f, 18f, recallTint);
            GtsSfx.MagnetPull();
            lastPullSfx = Time.time;
        }
    }

    private void OnReattached(int limb)
    {
        Transform t = movement.GetLimb(limb);
        Vector2 at = t != null ? (Vector2)t.position : movement.PlayerCenter;
        Ring(at, 0.45f, 26f, Color.white);
        if (Time.time - lastSnapSfx > 0.08f) { GtsSfx.Snap(); lastSnapSfx = Time.time; }
    }

    private void OnLaunched(Vector2 added)
    {
        if (climbCamera != null) climbCamera.Shake(Mathf.Clamp(added.magnitude * 0.01f, 0.03f, 0.12f), 0.15f);
    }

    private void LateUpdate()
    {
        if (movement == null || tetherDot == null) return;
        if (dotRoot == null)
        {
            dotRoot = new GameObject("Magnet Tethers").transform;
        }
        Vector2 center = movement.PlayerCenter;
        int n = Mathf.Min(4, movement.LimbCount);
        for (int i = 0; i < n; i++)
        {
            if (tethers[i] == null) tethers[i] = new List<SpriteRenderer>();
            List<SpriteRenderer> dots = tethers[i];
            bool show = !movement.IsLimbAttached(i) && movement.GetLimb(i) != null;
            if (!show)
            {
                foreach (SpriteRenderer d in dots) d.enabled = false;
                continue;
            }
            while (dots.Count < dotsPerTether)
            {
                var go = new GameObject("dot");
                go.transform.SetParent(dotRoot, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = tetherDot;
                sr.sortingOrder = sortingOrder - 1;
                dots.Add(sr);
            }
            Vector2 end = movement.GetLimb(i).position;
            SpriteRenderer limbSr = movement.GetLimb(i).GetComponentInChildren<SpriteRenderer>();
            if (limbSr != null) end = limbSr.bounds.center;
            bool returning = !movement.IsLimbThrown(i);
            float dist = Vector2.Distance(center, end);
            for (int k = 0; k < dots.Count; k++)
            {
                float u = (k + 1f) / (dots.Count + 1f);
                // dots travel toward the body while being pulled, outward while flying
                float flow = (Time.time * (returning ? -2.5f : 0.8f) + u) % 1f;
                if (flow < 0f) flow += 1f;
                Vector2 p = Vector2.Lerp(center, end, u);
                p += Vector2.Perpendicular((end - center).normalized) * Mathf.Sin(u * 9f + Time.time * 6f) * 0.03f * Mathf.Min(1f, dist);
                SpriteRenderer d = dots[k];
                d.enabled = dist > 0.25f;
                d.transform.position = new Vector3(p.x, p.y, 0f);
                float a = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin((flow + u) * Mathf.PI * 2f));
                d.color = new Color(1f, 1f, 1f, a);
            }
        }
    }

    private void OnDestroy()
    {
        if (dotRoot != null) Destroy(dotRoot.gameObject);
    }
}
