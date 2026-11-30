using System.Collections.Generic;
using UnityEngine;

// The rock's physical state for the Full Climb (no walking, no WASD - movement is only the
// magnetic propulsion in Movement.cs):
//   * ground detection + landing events (for dust, squash, fall stats),
//   * ground friction (slides on ice), riding moving platforms,
//   * water: lighter gravity and drag, launches always allowed while swimming,
//   * air-launch limit from Settings (default: one launch in the air, refilled on landing).
[RequireComponent(typeof(Rigidbody2D))]
public class RockBody : MonoBehaviour
{
    public Movement movement;

    [Header("Physics")]
    public float gravityScale = 1.6f;
    public float waterGravityScale = 0.45f;
    public float waterDrag = 1.2f;
    public float groundDecel = 16f;
    public float iceDecel = 0.8f;
    public float groundProbe = 0.1f;

    [Header("Depth gravity: lighter near the core, full strength at the surface")]
    [Tooltip("Inside a planet, gravity grows with distance from the centre - so the climb gets heavier as you rise.")]
    public bool depthGravity = true;
    public float coreY = 0f;            // world y of the bottom of the climb
    public float surfaceY = 162.5f;     // world y of the ground at the surface
    [Range(0.1f, 1f)] public float coreGravity = 0.45f;
    public float topY = 220f;           // world y of the launch pad
    [Range(0.1f, 1f)] public float topGravity = 0.7f;

    [Header("All four limbs out: no legs, so the round underside rolls")]
    public float rollRadius = 0.3f;
    public float rollDrift = 1.3f;        // how fast an unbalanced rock creeps along on its own
    public float rollAccel = 2.2f;
    public float uprightSpeed = 720f;     // degrees per second when the legs come back

    [Header("FX (optional)")]
    public Sprite[] waterDrops;
    public Sprite[] foam;

    public bool IsGrounded { get; private set; }
    public Collider2D GroundCollider { get; private set; }   // what we're standing on (null in the air)
    public bool OnIce { get; private set; }
    public bool InWater => waterZones > 0;
    public Vector2 Velocity => body.linearVelocity;
    // v7 throw budget per jump: arms = GtsSettings.ArmThrowCount throws (default 2, the first usually from
    // the ground); all four limbs = ONE big throw, only as the first throw of a jump.
    public int ShotsUsed { get; private set; }
    public int ArmShots => GtsSettings.ArmThrowCount;
    public int ArmShotsLeft => InWater ? 99 : Mathf.Max(0, ArmShots - ShotsUsed);
    public bool FourReady => InWater || ShotsUsed == 0;
    public string DenyReason { get; private set; } = "";
    public int AirLaunchesUsed => ShotsUsed;          // old name, used by older HUD code
    public int AirLaunchesAllowed => ArmShots;
    public float GravityMultiplier
    {
        get
        {
            float boost = Time.time < lowGravityUntil ? lowGravityScale : 1f;   // lab gravity damper
            if (!depthGravity) return boost;
            float py = body != null ? body.position.y : 0f;
            if (py > surfaceY)   // v7: above the ground gravity fades again - you're leaving the planet
                return Mathf.Lerp(1f, topGravity, Mathf.Clamp01((py - surfaceY) / Mathf.Max(1f, topY - surfaceY))) * boost;
            float k = Mathf.Clamp01((body != null ? body.position.y - coreY : 0f) / Mathf.Max(1f, surfaceY - coreY));
            return Mathf.Lerp(coreGravity, 1f, k) * boost;
        }
    }
    public bool CanLaunch => CanThrow(movement != null && movement.ThrowsAllFour);

    public bool CanThrow(bool allFour)
    {
        if (InWater) return true;
        if (allFour)
        {
            if (ShotsUsed == 0) return true;
            DenyReason = "All four limbs is one big throw per jump - land first, or press 1 for the arms";
            return false;
        }
        if (ShotsUsed < ArmShots) return true;
        DenyReason = ArmShots == 1 ? "One throw per jump - land first" : "Out of throws for this jump - land first";
        return false;
    }

    public event System.Action<float> Landed;   // impact speed
    public bool Rolling { get; private set; }
    private float lowGravityUntil = -1f;
    private float lowGravityScale = 1f;
    public bool LowGravity => Time.time < lowGravityUntil;
    public void LowGravityFor(float seconds, float scale)
    {
        lowGravityUntil = Time.time + seconds;
        lowGravityScale = scale;
    }
    public bool Frozen { get; set; }             // dead / respawning: no physics response

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private readonly List<Collider2D> hits = new List<Collider2D>();
    private readonly HashSet<Collider2D> own = new HashSet<Collider2D>();
    private ContactFilter2D filter;
    private int waterZones;
    private float minVy;
    private Rigidbody2D groundBody;
    private float groundedGrace;
    private Collider2D standCollider;
    private CircleCollider2D rollCollider;
    private float rollDir = 1f;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        if (movement == null) movement = GetComponent<Movement>();
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>(true)) own.Add(c);
        filter = new ContactFilter2D();
        filter.useTriggers = false;
        filter.SetLayerMask(Physics2D.AllLayers);
        body.gravityScale = gravityScale;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var mat = new PhysicsMaterial2D("Rock (no friction)") { friction = 0f, bounciness = 0f };
        body.sharedMaterial = mat;
        if (bodyCollider != null) bodyCollider.sharedMaterial = mat;
        standCollider = bodyCollider;

        // round collider used while the legs are off (created here so old prefabs work too)
        rollCollider = gameObject.AddComponent<CircleCollider2D>();
        rollCollider.radius = rollRadius;
        float feet = -0.48f;
        if (standCollider is BoxCollider2D box) feet = box.offset.y - box.size.y * 0.5f;
        else if (standCollider is CapsuleCollider2D cap) feet = cap.offset.y - cap.size.y * 0.5f;
        rollCollider.offset = new Vector2(0f, feet + rollRadius + 0.02f);
        var rollMat = new PhysicsMaterial2D("Rock (rolling)") { friction = 0.4f, bounciness = 0.05f };
        rollCollider.sharedMaterial = rollMat;
        rollCollider.enabled = false;
        own.Add(rollCollider);
    }

    // (re-)enabled colliders forget IgnoreCollision, so tell physics again that our limbs don't hit us
    private void IgnoreLimbs(Collider2D c)
    {
        if (c == null || movement == null) return;
        for (int i = 0; i < movement.LimbCount; i++)
        {
            Transform limb = movement.GetLimb(i);
            if (limb == null) continue;
            foreach (Collider2D lc in limb.GetComponentsInChildren<Collider2D>(true))
                if (lc != null && lc.enabled) Physics2D.IgnoreCollision(c, lc, true);
        }
    }

    private void UpdateRolling()
    {
        bool legsOut = movement != null && movement.LegsOut && !Frozen;
        if (legsOut && !Rolling)
        {
            Rolling = true;
            if (standCollider != null) standCollider.enabled = false;
            rollCollider.enabled = true;
            bodyCollider = rollCollider;
            IgnoreLimbs(rollCollider);
            body.freezeRotation = false;
            body.angularDamping = 0.3f;
            if (Mathf.Abs(body.linearVelocity.x) > 0.2f) rollDir = Mathf.Sign(body.linearVelocity.x);
            else if (movement != null && Mathf.Abs(movement.AimDirection.x) > 0.05f) rollDir = Mathf.Sign(movement.AimDirection.x);
            else rollDir = Random.value < 0.5f ? -1f : 1f;
        }
        else if (!legsOut && Rolling)
        {
            // legs are back: stand up again, then lock rotation
            body.angularVelocity = 0f;
            float a = Mathf.MoveTowardsAngle(body.rotation, 0f, uprightSpeed * Time.fixedDeltaTime);
            body.MoveRotation(a);
            if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 0.5f)
            {
                body.rotation = 0f;
                body.freezeRotation = true;
                rollCollider.enabled = false;
                if (standCollider != null) standCollider.enabled = true;
                bodyCollider = standCollider;
                IgnoreLimbs(standCollider);
                Rolling = false;
            }
        }
    }

    private void OnEnable()
    {
        if (movement != null) movement.LimbThrown += OnLimbThrown;
    }

    private void OnDisable()
    {
        if (movement != null) movement.LimbThrown -= OnLimbThrown;
    }

    private void OnLimbThrown(int limb, Vector2 at)
    {
        // count one air launch per throw (limb 0 is always part of a throw)
        if (limb != 0 || InWater) return;
        // count every throw, from the ground too; all four uses up the whole jump
        ShotsUsed += (movement != null && movement.ThrowsAllFour) ? 99 : 1;
    }

    public void EnterWater()
    {
        waterZones++;
        if (waterZones == 1) Splash();
    }

    public void ExitWater()
    {
        waterZones = Mathf.Max(0, waterZones - 1);
        if (waterZones == 0) Splash();
    }

    public void ResetAirLaunches()
    {
        ShotsUsed = 0;
    }

    private void Splash()
    {
        GtsSfx.Splash();
        Vector2 at = body.position;
        if (waterDrops != null && waterDrops.Length > 0)
            ArcBurst.Spawn(waterDrops, at, 12, new Vector2(2f, 5f), 70f, 18f, 0.8f, 45);
        if (foam != null && foam.Length > 0)
            FrameAnimator.SpawnOnce(foam, new Vector3(at.x, at.y, 0f), 14f, 44, 0.6f);
    }

    private void Update()
    {
        if (movement != null)
        {
            movement.allowLaunch = CanLaunch && !Frozen;
            // v8: the second arm throw of a jump is a quick tap (same power as the first)
            movement.quickThrowReady = !IsGrounded && !InWater && ShotsUsed >= 1 && !movement.ThrowsAllFour;
            movement.chargeTimeScale = GtsSettings.ChargeSpeedMultiplier;
            movement.limbsCling = GtsSettings.LimbsCling;
        }
    }

    private void FixedUpdate()
    {
        UpdateRolling();
        bool was = IsGrounded;
        Probe();

        float g = GravityMultiplier;
        body.gravityScale = (InWater ? waterGravityScale : gravityScale) * g;
        if (movement != null) movement.gravityMultiplier = g;
        body.linearDamping = InWater ? waterDrag : 0f;

        Vector2 v = body.linearVelocity;
        if (!was && IsGrounded)
        {
            Landed?.Invoke(-minVy);
            minVy = 0f;
        }
        if (!IsGrounded) minVy = Mathf.Min(minVy, v.y);
        // the budget refills once you're standing with all limbs home (or swimming)
        if (InWater || (IsGrounded && movement != null && !movement.AnyLimbOut && !Rolling)) ShotsUsed = 0;

        if (IsGrounded && Rolling && movement != null && movement.LegsOut)
        {
            // no feet to brace with: the round underside keeps rolling and can carry you off a ledge
            Vector2 carry = groundBody != null ? groundBody.linearVelocity : Vector2.zero;
            float rel = v.x - carry.x;
            if (Mathf.Abs(rel) > 0.25f) rollDir = Mathf.Sign(rel);
            float decel = OnIce ? iceDecel * 0.5f : 0.6f;
            rel = Mathf.MoveTowards(rel, rollDir * rollDrift, (Mathf.Abs(rel) < rollDrift ? rollAccel : decel) * Time.fixedDeltaTime);
            v.x = rel + carry.x;
            body.linearVelocity = v;
            body.angularVelocity = -rel / Mathf.Max(0.05f, rollRadius) * Mathf.Rad2Deg;
        }
        else if (IsGrounded)
        {
            Vector2 carry = groundBody != null ? groundBody.linearVelocity : Vector2.zero;
            float rel = Mathf.MoveTowards(v.x - carry.x, 0f, (OnIce ? iceDecel : groundDecel) * Time.fixedDeltaTime);
            v.x = rel + carry.x;
            if (carry.y < 0f && v.y > carry.y && v.y < 0.5f) v.y = carry.y;

            // v9: slopes. On a gentle slope (under ~35 degrees, not icy) the rock grips: we cancel the pull of
            // gravity along the slope and stop the slow slide. Steep or slippery slopes still slide.
            Vector2 n = GroundNormal();
            if (n.y < 0.999f && n.y > slopeGripNormalY && !OnIce)
            {
                Vector2 tangent = new Vector2(n.y, -n.x);
                Vector2 grav = Physics2D.gravity * body.gravityScale;
                body.AddForce(-Vector2.Dot(grav, tangent) * tangent * body.mass);
                if ((v - carry).sqrMagnitude < 2.25f && v.y <= 0.5f) v = carry;
            }
            body.linearVelocity = v;
        }
        if (groundedGrace > 0f) groundedGrace -= Time.fixedDeltaTime;
    }

    private readonly ContactPoint2D[] contacts = new ContactPoint2D[12];

    // true if we touch this collider somewhere fairly flat (normal pointing up, under ~40 degrees)
    private bool FlatContact(Collider2D c)
    {
        int n = body.GetContacts(contacts);
        for (int i = 0; i < n; i++)
            if (contacts[i].collider == c && contacts[i].normal.y > 0.75f) return true;
        return false;
    }

    [Tooltip("Slopes flatter than this (normal.y above it, ~35 degrees) are grippy; steeper ones slide.")]
    public float slopeGripNormalY = 0.82f;

    private Vector2 GroundNormal()
    {
        if (GroundCollider == null) return Vector2.up;
        int n = body.GetContacts(contacts);
        Vector2 best = Vector2.up;
        float by = -2f;
        for (int i = 0; i < n; i++)
            if (contacts[i].collider == GroundCollider && contacts[i].normal.y > by) { by = contacts[i].normal.y; best = contacts[i].normal; }
        return by > 0f ? best : Vector2.up;
    }

    private void Probe()
    {
        IsGrounded = false;
        OnIce = false;
        groundBody = null;
        GroundCollider = null;
        if (bodyCollider == null) return;

        Bounds b = bodyCollider.bounds;
        hits.Clear();
        Physics2D.OverlapBox(new Vector2(b.center.x, b.min.y - groundProbe * 0.5f), new Vector2(b.size.x * 0.85f, groundProbe), 0f, filter, hits);
        bool rising = body.linearVelocity.y > 0.6f;
        foreach (Collider2D h in hits)
        {
            if (h == null || own.Contains(h) || h.attachedRigidbody == body) continue;
            bool kinematic = h.attachedRigidbody != null && h.attachedRigidbody.bodyType == RigidbodyType2D.Kinematic;
            if (rising && !kinematic) continue;
            if (h.usedByEffector)
            {
                // v9: works for slanted ledges too - compare with the ledge's surface right under us,
                // not the top of its bounding box (which is the HIGH end of a slope)
                Vector2 cp = h.ClosestPoint(new Vector2(b.center.x, b.max.y + 0.5f));
                if (cp.y > b.min.y + 0.1f) continue;   // we're inside / under a one-way platform
            }
            if (h is EdgeCollider2D && !FlatContact(h)) continue;   // side barriers: you slide off the steep parts
            IsGrounded = true;
            GroundCollider = h;
            groundedGrace = 0.1f;
            if (h.sharedMaterial != null && h.sharedMaterial.friction < 0.05f) OnIce = true;
            if (kinematic) groundBody = h.attachedRigidbody;
        }
    }
}
