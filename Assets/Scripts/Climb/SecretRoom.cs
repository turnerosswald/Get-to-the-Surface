using UnityEngine;

// Hidden room: the rock in front stays opaque until you slip inside, then the room fades in
// (Celeste-style). Used for Dr. Marrow's lab inside the surface cliff.
[RequireComponent(typeof(Collider2D))]
public class SecretRoom : MonoBehaviour
{
    public string secretName = "Dr. Marrow's Lab";
    public SpriteRenderer[] reveal;
    public float fadeSpeed = 4f;

    private int inside;
    private float alpha;

    private void Start()
    {
        Apply();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!ClimbHelpers.IsPlayer(other)) return;
        inside++;
        if (ClimbGame.Instance != null) ClimbGame.Instance.SecretFound(secretName);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!ClimbHelpers.IsPlayer(other)) return;
        inside = Mathf.Max(0, inside - 1);
    }

    private void Update()
    {
        float target = inside > 0 ? 1f : 0f;
        if (Mathf.Approximately(alpha, target)) return;
        alpha = Mathf.MoveTowards(alpha, target, fadeSpeed * Time.deltaTime);
        Apply();
    }

    private void Apply()
    {
        if (reveal == null) return;
        foreach (SpriteRenderer r in reveal)
        {
            if (r == null) continue;
            Color c = r.color;
            c.a = alpha;
            r.color = c;
        }
    }
}
