using System;
using System.Collections;
using UnityEngine;

// Visual-only charge/fire animation controller.
// Your existing player controller remains responsible for input and Rigidbody2D propulsion.
public class RockChargeFireVisuals : MonoBehaviour
{
    [Serializable]
    public class Limb
    {
        public Transform motion;                 // NEW empty parent of the existing limb sprite
        public bool risesDuringCharge;           // True for arms, normally false for legs
        public Vector2 shootDirection = Vector2.right; // Direction in character LOCAL space
        public SpriteRenderer blueRing;          // Optional child sprite under motion
        [NonSerialized] public Vector3 restLocalPosition;
    }

    [Header("Existing animation setup")]
    [SerializeField] private Animator animator;
    [SerializeField] private Limb[] limbs;

    [Header("Charge")]
    [Min(0.01f)] [SerializeField] private float secondsToFullCharge = 1.2f;
    [Min(0f)] [SerializeField] private float maximumArmRise = 0.25f;

    [Header("Firing")]
    [Min(0f)] [SerializeField] private float minimumExtension = 0.2f;
    [Min(0f)] [SerializeField] private float maximumExtension = 0.7f;
    [Min(0.01f)] [SerializeField] private float extendSeconds = 0.12f;
    [Min(0.01f)] [SerializeField] private float retractSeconds = 0.18f;
    [Min(0.01f)] [SerializeField] private float flashSeconds = 0.10f;
    [SerializeField] private SpriteRenderer blueFlash; // Child of character root, no Animator keys

    [Header("Collision while limbs are extended")]
    [SerializeField] private BoxCollider2D bodyCollider;
    [SerializeField] private Vector2 firingColliderSize = new Vector2(0.45f, 0.55f);
    [SerializeField] private Vector2 firingColliderOffset = new Vector2(0f, 0.1f);
    [SerializeField] private Collider2D[] extraLimbColliders; // Optional; do NOT include bodyCollider

    private Vector2 normalColliderSize;
    private Vector2 normalColliderOffset;
    private bool[] normalLimbColliderEnabled;
    private Vector3 originalFlashScale;
    private Color originalFlashColor;
    private float chargeSeconds;
    private bool isCharging;
    private bool isFiring;
    private bool initialized;

    private void Awake()
    {
        if (limbs == null) limbs = new Limb[0];
        if (extraLimbColliders == null) extraLimbColliders = new Collider2D[0];

        foreach (Limb limb in limbs)
        {
            if (limb == null || limb.motion == null) continue;
            limb.restLocalPosition = limb.motion.localPosition;
            if (limb.blueRing != null) limb.blueRing.enabled = false;
        }

        if (bodyCollider != null)
        {
            normalColliderSize = bodyCollider.size;
            normalColliderOffset = bodyCollider.offset;
        }

        normalLimbColliderEnabled = new bool[extraLimbColliders.Length];
        for (int i = 0; i < extraLimbColliders.Length; i++)
        {
            if (extraLimbColliders[i] != null)
                normalLimbColliderEnabled[i] = extraLimbColliders[i].enabled;
        }

        if (blueFlash != null)
        {
            originalFlashScale = blueFlash.transform.localScale;
            originalFlashColor = blueFlash.color;
            blueFlash.enabled = false;
        }

        initialized = true;
    }

    private void Update()
    {
        if (!isCharging || isFiring) return;

        chargeSeconds = Mathf.Min(chargeSeconds + Time.deltaTime, secondsToFullCharge);
        float fraction = ChargeFraction;
        foreach (Limb limb in limbs)
        {
            if (limb == null || limb.motion == null || !limb.risesDuringCharge) continue;
            limb.motion.localPosition = limb.restLocalPosition + Vector3.up * (maximumArmRise * fraction);
        }

        // Play the charge-end/hold animation exactly when the arms are fully raised.
        if (animator != null && fraction >= 1f)
            animator.SetBool("IsFullyCharged", true);
    }

    public float ChargeFraction => Mathf.Clamp01(chargeSeconds / Mathf.Max(0.01f, secondsToFullCharge));

    // Call when the existing controller detects that the charge button is pressed.
    public void BeginCharge()
    {
        if (isCharging || isFiring) return;
        chargeSeconds = 0f;
        isCharging = true;

        if (animator != null)
        {
            animator.SetBool("IsFullyCharged", false);
            animator.SetBool("IsCharging", true);
        }
    }

    // Call at the SAME time your existing controller performs the actual launch.
    public void ReleaseAndFire()
    {
        if (!isCharging || isFiring) return;
        float power = ChargeFraction;
        isCharging = false;

        if (animator != null)
        {
            animator.SetBool("IsCharging", false);
            animator.SetBool("IsFullyCharged", false);
        }

        StartCoroutine(FireRoutine(power));
    }

    private IEnumerator FireRoutine(float power)
    {
        isFiring = true;
        SetFiringCollider(true);

        Vector3[] from = new Vector3[limbs.Length];
        Vector3[] extended = new Vector3[limbs.Length];
        Vector3[] home = new Vector3[limbs.Length];
        float distance = Mathf.Lerp(minimumExtension, maximumExtension, power);

        for (int i = 0; i < limbs.Length; i++)
        {
            Limb limb = limbs[i];
            if (limb == null || limb.motion == null) continue;
            from[i] = limb.motion.localPosition;
            home[i] = limb.restLocalPosition;
            Vector2 direction = limb.shootDirection.sqrMagnitude > 0.0001f
                ? limb.shootDirection.normalized : Vector2.right;
            extended[i] = from[i] + new Vector3(direction.x, direction.y, 0f) * distance;
            if (limb.blueRing != null) limb.blueRing.enabled = true;
        }

        yield return MoveLimbs(from, extended, extendSeconds);
        yield return PlayBlueFlash();
        yield return MoveLimbs(extended, home, retractSeconds);

        foreach (Limb limb in limbs)
        {
            if (limb == null) continue;
            if (limb.motion != null) limb.motion.localPosition = limb.restLocalPosition;
            if (limb.blueRing != null) limb.blueRing.enabled = false;
        }

        SetFiringCollider(false);
        chargeSeconds = 0f;
        isFiring = false;
    }

    private IEnumerator MoveLimbs(Vector3[] start, Vector3[] end, float seconds)
    {
        float elapsed = 0f;
        seconds = Mathf.Max(0.01f, seconds);

        while (elapsed < seconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / seconds));
            for (int i = 0; i < limbs.Length; i++)
            {
                Limb limb = limbs[i];
                if (limb == null || limb.motion == null) continue;
                limb.motion.localPosition = Vector3.LerpUnclamped(start[i], end[i], t);
                if (limb.blueRing != null)
                {
                    Color color = limb.blueRing.color;
                    color.a = 0.7f + 0.3f * Mathf.Sin(Time.time * 26f);
                    limb.blueRing.color = color;
                }
            }
            yield return null;
        }

        for (int i = 0; i < limbs.Length; i++)
            if (limbs[i] != null && limbs[i].motion != null)
                limbs[i].motion.localPosition = end[i];
    }

    private IEnumerator PlayBlueFlash()
    {
        if (blueFlash == null) yield break;

        blueFlash.enabled = true;
        float elapsed = 0f;
        while (elapsed < flashSeconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, flashSeconds));
            blueFlash.transform.localScale = originalFlashScale * Mathf.Lerp(0.6f, 1.6f, t);
            Color color = originalFlashColor;
            color.a = originalFlashColor.a * (1f - t);
            blueFlash.color = color;
            yield return null;
        }
        blueFlash.enabled = false;
        blueFlash.transform.localScale = originalFlashScale;
        blueFlash.color = originalFlashColor;
    }

    private void SetFiringCollider(bool firing)
    {
        if (bodyCollider != null)
        {
            bodyCollider.size = firing ? firingColliderSize : normalColliderSize;
            bodyCollider.offset = firing ? firingColliderOffset : normalColliderOffset;
        }

        for (int i = 0; i < extraLimbColliders.Length; i++)
        {
            Collider2D collider = extraLimbColliders[i];
            if (collider != null && collider != bodyCollider)
                collider.enabled = firing ? false : normalLimbColliderEnabled[i];
        }
    }

    private void OnDisable()
    {
        if (!initialized) return;
        isCharging = false;
        isFiring = false;
        SetFiringCollider(false);
        foreach (Limb limb in limbs)
        {
            if (limb == null) continue;
            if (limb.motion != null) limb.motion.localPosition = limb.restLocalPosition;
            if (limb.blueRing != null) limb.blueRing.enabled = false;
        }
        if (blueFlash != null)
        {
            blueFlash.enabled = false;
            blueFlash.transform.localScale = originalFlashScale;
            blueFlash.color = originalFlashColor;
        }
    }
}
