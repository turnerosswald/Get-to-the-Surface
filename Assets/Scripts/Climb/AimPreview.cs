using System.Collections.Generic;
using UnityEngine;

// Aim help (Settings):
//   while charging - a dotted aim line toward the cursor; with 'Full arc', the flight path the LIMBS
//                    will take (worked out with the same numbers Movement.cs uses).
//   limbs out      - with 'Full arc', where YOU would go if you fired the magnet right now. It updates
//                    as the limbs fly, so you can see the best moment to press Space.
public class AimPreview : MonoBehaviour
{
    public Movement movement;
    public Rigidbody2D body;
    public Sprite dot;
    public int sortingOrder = 55;
    public float arcSeconds = 1.6f;
    [Tooltip("With Aim help = Auto, the full arc is shown below this height (world y), the aim line above it.")]
    public float autoArcBelowY = 61f;

    private readonly List<SpriteRenderer> dots = new List<SpriteRenderer>();
    private Transform root;
    private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
    private ContactFilter2D filter;
    private bool filterReady;

    private void LateUpdate()
    {
        int used = 0;
        int mode = GtsSettings.Trajectory;
        bool full = mode == 2 || (mode == 3 && body != null && body.position.y < autoArcBelowY);
        if (movement != null && dot != null && mode > 0)
        {
            Vector2 c = movement.PlayerCenter;
            if (movement.IsCharging)
            {
                Vector2 dir = movement.AimDirection;
                float ch = movement.Charge01;
                int n = 3 + Mathf.RoundToInt(ch * 5f);
                for (int i = 1; i <= n; i++)
                    Place(ref used, c + dir * (0.22f * i), new Color(0.6f, 0.95f, 1f, 0.9f - i * 0.06f));
                if (full)
                {
                    // where the limbs will fly
                    Vector2 p = c + dir * movement.ThrowSpawnDistance;
                    Vector2 v = dir * movement.ThrowSpeedFor(ch);
                    used = Path(used, p, v, movement.LimbGravityScale, 1.1f, new Color(0.55f, 0.9f, 1f), 3);
                }
            }
            else if (full && movement.quickThrowReady && movement.allowLaunch && !movement.AnyLimbOut)
            {
                // v8: the quick second arm throw - same power as the first, aimed at the mouse
                Vector2 dir = movement.AimDirection;
                if (Camera.main != null && UnityEngine.InputSystem.Mouse.current != null)
                {
                    Vector2 m = Camera.main.ScreenToWorldPoint(UnityEngine.InputSystem.Mouse.current.position.ReadValue());
                    if ((m - c).sqrMagnitude > 0.01f) dir = (m - c).normalized;
                }
                Vector2 p = c + dir * movement.ThrowSpawnDistance;
                used = Path(used, p, dir * movement.ThrowSpeedFor(movement.LastCharge), movement.LimbGravityScale, 0.8f, new Color(0.55f, 0.9f, 1f), 3);
            }
            else if (full && movement.AnyLimbThrown && body != null)
            {
                // where you'd go if the magnet fired now
                Vector2 v = body.linearVelocity + movement.PreviewPullVelocity();
                used = Path(used, c, v, body.gravityScale, arcSeconds, new Color(1f, 1f, 1f), 2);
            }
        }
        for (int i = used; i < dots.Count; i++) dots[i].gameObject.SetActive(false);
    }

    private int Path(int used, Vector2 p, Vector2 v, float gScale, float seconds, Color col, int every)
    {
        Vector2 g = Physics2D.gravity * gScale;
        float dt = 0.05f;
        int steps = Mathf.RoundToInt(seconds / dt);
        for (int i = 0; i < steps; i++)
        {
            Vector2 next = p + v * dt + 0.5f * g * dt * dt;
            v += g * dt;
            if (Blocked(p, next)) break;
            p = next;
            if (i % every == 0)
                Place(ref used, p, new Color(col.r, col.g, col.b, Mathf.Lerp(0.85f, 0.15f, i / (float)steps)));
        }
        return used;
    }

    private bool Blocked(Vector2 a, Vector2 b)
    {
        if (!filterReady)
        {
            filter = new ContactFilter2D();
            filter.useTriggers = false;
            filter.SetLayerMask(Physics2D.AllLayers);
            filterReady = true;
        }
        hits.Clear();
        int n = Physics2D.Linecast(a, b, filter, hits);
        for (int i = 0; i < n && i < hits.Count; i++)
        {
            Collider2D col = hits[i].collider;
            if (col == null || col.isTrigger || col.attachedRigidbody == body) continue;
            if (col.usedByEffector && b.y > a.y) continue;   // passes up through one-way platforms
            return true;
        }
        return false;
    }

    private void Place(ref int used, Vector2 p, Color color)
    {
        if (root == null) root = new GameObject("Aim Preview").transform;
        if (used >= dots.Count)
        {
            var go = new GameObject("dot");
            go.transform.SetParent(root, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = dot;
            sr.sortingOrder = sortingOrder;
            dots.Add(sr);
            // v10: a dark halo under every dot so the aim reads on the bright sky too
            var sh = new GameObject("outline").AddComponent<SpriteRenderer>();
            sh.transform.SetParent(go.transform, false);
            sh.transform.localScale = Vector3.one * 1.7f;
            sh.sprite = dot;
            sh.sortingOrder = sortingOrder - 1;
            sh.color = new Color(0.05f, 0.05f, 0.12f, 0.55f);
        }
        SpriteRenderer d = dots[used++];
        d.gameObject.SetActive(true);
        d.enabled = true;
        d.transform.position = new Vector3(p.x, p.y, 0f);
        d.color = color;
        if (d.transform.childCount > 0)
            d.transform.GetChild(0).GetComponent<SpriteRenderer>().color = new Color(0.05f, 0.05f, 0.12f, 0.55f * color.a);
    }

    private void OnDestroy()
    {
        if (root != null) Destroy(root.gameObject);
    }
}
