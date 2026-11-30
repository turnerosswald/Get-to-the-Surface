using UnityEngine;
using UnityEngine.InputSystem;

// Follow camera for the tall world: smooth on both axes, looks a little ahead of your velocity,
// keeps more room above you than below while climbing, follows quickly during big falls,
// lets you look down with S while standing, and never shows past the world edges.
[RequireComponent(typeof(Camera))]
public class ClimbCamera : MonoBehaviour
{
    public Transform target;
    public Rigidbody2D targetBody;
    public RockBody rockBody;
    public Movement movement;

    [Header("World bounds (units)")]
    public float minX = -15f, maxX = 15f, minY = 0f, maxY = 225f;

    [Header("Framing")]
    public float upBias = 1.2f;
    public float lookAheadX = 0.35f;
    public float maxLookAhead = 2f;
    public float lookDownDistance = 3.5f;
    public float smoothX = 0.25f;
    public float smoothY = 0.18f;
    public float fallSmoothY = 0.06f;

    private Camera cam;
    private float vx, vy;
    private float lookDown;
    private float aheadX;
    private float shakeAmount, shakeUntil;
    private Vector3 shakeOffset;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Start()
    {
        SnapToTarget();
    }

    public void Shake(float amount, float time)
    {
        if (!GtsSettings.ScreenShake) return;
        shakeAmount = Mathf.Max(shakeAmount, amount);
        shakeUntil = Mathf.Max(shakeUntil, Time.time + time);
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        Vector3 p = Clamp(new Vector3(target.position.x, target.position.y + upBias, transform.position.z));
        transform.position = p;
        vx = vy = 0f;
    }

    private Vector3 Clamp(Vector3 p)
    {
        if (cam == null) cam = GetComponent<Camera>();
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        p.x = (maxX - minX <= halfW * 2f) ? (minX + maxX) * 0.5f : Mathf.Clamp(p.x, minX + halfW, maxX - halfW);
        p.y = (maxY - minY <= halfH * 2f) ? (minY + maxY) * 0.5f : Mathf.Clamp(p.y, minY + halfH, maxY - halfH);
        return p;
    }

    private void LateUpdate()
    {
        if (target == null) return;
        Vector3 pos = transform.position - shakeOffset;
        Vector2 vel = targetBody != null ? targetBody.linearVelocity : Vector2.zero;

        // look ahead horizontally
        float wantAhead = Mathf.Clamp(vel.x * lookAheadX, -maxLookAhead, maxLookAhead);
        aheadX = Mathf.Lerp(aheadX, wantAhead, 1f - Mathf.Exp(-3f * Time.deltaTime));

        // look down while standing still with S held
        bool wantDown = false;
        var kb = Keyboard.current;
        if (kb != null && rockBody != null && rockBody.IsGrounded && (movement == null || !movement.IsCharging) &&
            (kb.sKey.isPressed || kb.downArrowKey.isPressed))
            wantDown = true;
        lookDown = Mathf.MoveTowards(lookDown, wantDown ? lookDownDistance : 0f, Time.deltaTime * 6f);

        float bias = vel.y < -6f ? -0.8f : upBias;   // during big falls, show what's coming
        Vector3 goal = new Vector3(target.position.x + aheadX, target.position.y + bias - lookDown, pos.z);
        goal = Clamp(goal);

        float sy = vel.y < -6f ? fallSmoothY : smoothY;
        pos.x = Mathf.SmoothDamp(pos.x, goal.x, ref vx, smoothX);
        pos.y = Mathf.SmoothDamp(pos.y, goal.y, ref vy, sy);
        pos = Clamp(pos);

        // never let the player leave the screen vertically, even with smoothing
        float halfH = cam.orthographicSize;
        float margin = 1.2f;
        if (target.position.y < pos.y - halfH + margin) pos.y = Mathf.Max(minY + halfH, target.position.y + halfH - margin);
        if (target.position.y > pos.y + halfH - margin) pos.y = Mathf.Min(maxY - halfH, target.position.y - halfH + margin);

        shakeOffset = Vector3.zero;
        if (Time.time < shakeUntil)
        {
            Vector2 r = Random.insideUnitCircle * shakeAmount;
            shakeOffset = new Vector3(r.x, r.y, 0f);
        }
        else shakeAmount = 0f;

        transform.position = pos + shakeOffset;
    }
}
