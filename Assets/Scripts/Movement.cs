using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// GTTS controls:
// CHARGE CONTROLS (default, 'chargeControls' ticked) - two steps, like the original:
//   1 / 2       = choose what to throw: both arms (1) or all four limbs (2, stronger pull, but
//                 without legs your round underside rolls - RockBody handles that).
//   Hold Space  = charge (the rock glows up), aim with the mouse; release = throw the limbs.
//                 A longer charge throws them faster and further.
//   Then YOU choose:
//   Space again = MAGNET: one velocity boost toward the limbs' CURRENT positions, then recall.
//   R / right-click = RETRIEVE the limbs with no boost.
//   (Limbs that drift out of magnet range or stay out too long come back on their own.)
//   Right mouse while charging = cancel the charge.
// CLASSIC CONTROLS ('chargeControls' unticked):
// 1 = throw both arms
// 2 = throw all four limbs
// R = repeat selected throw after recall finishes
// Mouse = aim
// Space = ONE velocity boost toward the limbs' CURRENT positions, then recall
// No walking or normal jumping.
// (Full Climb adds ChargeJump.cs next to this for crouch/charge jumps. The events below are
//  additive hooks used by MagnetFX / PlayerAnimator; they don't change how the throw works.)

[RequireComponent(typeof(Rigidbody2D))]
public class Movement : MonoBehaviour
{
    [Header("Front-view limbs")]
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;
    [SerializeField] private Transform leftLeg;
    [SerializeField] private Transform rightLeg;

    [Header("Player reference")]
    [Tooltip("Optional empty child at the rock body's center. Otherwise use the body's sprite bounds / Rigidbody2D.")]
    [SerializeField] private Transform playerCenterPoint;

    [Header("Throw")]
    [SerializeField, Min(0f)] private float throwSpeed = 6f;
    [SerializeField, Min(0f)] private float limbGravityScale = 1f;
    [Tooltip("Start each thrown limb just outside the body center so the attachment offsets do not bias aim.")]
    [SerializeField] private bool spawnFromBodyCenter = true;
    [SerializeField, Min(0f)] private float throwSpawnDistance = 0.25f;

    [Header("Magnetic propulsion")]
    [Tooltip("Added velocity per unit of AVERAGE limb distance from the body.")]
    [SerializeField, Min(0f)] private float magneticStrengthPerUnit = 6f;
    [Tooltip("Multiplier for four limbs compared with two arms.")]
    [SerializeField, Min(1f)] private float fourLimbMultiplier = 1.5f;
    [SerializeField, Min(0f)] private float maxAddedVelocity = 10f;
    [Tooltip("If the average limb location is too close, recall without a boost.")]
    [SerializeField, Min(0f)] private float minimumPullDistance = 0.3f;

    [Header("Recall")]
    [SerializeField, Min(0.1f)] private float recallSpeed = 35f;
    [SerializeField, Min(0.01f)] private float reattachDistance = 0.06f;

    [Header("Charge controls (hold Space, aim, release)")]
    [SerializeField] private bool chargeControls = true;
    [SerializeField, Min(0.1f)] private float fullChargeTime = 0.8f;
    [SerializeField, Min(0f)] private float minChargeThrowSpeed = 6f;
    [SerializeField, Min(0f)] private float maxChargeThrowSpeed = 14f;
    [Tooltip("How long the hands fly before the magnet pulls (short charge .. full charge).")]
    [SerializeField, Min(0f)] private float minPullDelay = 0.1f;
    [SerializeField, Min(0f)] private float maxPullDelay = 0.26f;
    [Tooltip("Old v3/v4 behaviour: the magnet fires by itself after the pull delay. Off = the player decides when (original GTTS).")]
    [SerializeField] private bool autoPull = false;
    [Tooltip("Thrown limbs further than this from the body lose the magnet and come home (no boost).")]
    [SerializeField, Min(1f)] private float magnetRange = 11f;
    [Tooltip("Thrown limbs come home by themselves after this many seconds (no boost).")]
    [SerializeField, Min(0.5f)] private float maxTimeOut = 4.5f;

    [Header("Diagnostics")]
    [SerializeField] private bool showDebugDirections = true;

    private enum ThrowGroup { Arms, AllFour }
    private enum LimbState { Attached, Thrown, Returning }

    private readonly Transform[] limbs = new Transform[4];
    private readonly Rigidbody2D[] limbBodies = new Rigidbody2D[4];
    private readonly SpriteRenderer[] limbSprites = new SpriteRenderer[4];
    private readonly Transform[] homeParents = new Transform[4];
    private readonly Vector3[] homeLocalPositions = new Vector3[4];
    private readonly Quaternion[] homeLocalRotations = new Quaternion[4];
    private readonly Vector3[] homeLocalScales = new Vector3[4];
    private readonly LimbState[] states = new LimbState[4];
    private readonly Collider2D[][] limbColliders = new Collider2D[4][];

    private Rigidbody2D body;
    private SpriteRenderer[] bodySprites;
    private Collider2D[] bodyColliders;
    private ThrowGroup selectedGroup = ThrowGroup.Arms;
    private bool throwQueued;
    private bool recallQueued;
    private bool retrieveQueued;
    private Vector2 queuedThrowDirection;

    // ---- hooks for FX / animation (Full Climb) ----
    public event System.Action<int, Vector2> LimbThrown;      // limb index, world position
    public event System.Action<int, Vector2> LimbRecalled;    // limb index, world position when Space was pressed
    public event System.Action<int> LimbReattached;           // limb index
    public event System.Action<Vector2> MagneticLaunched;     // velocity that was added
    public int LimbCount => limbs.Length;
    public Transform GetLimb(int i) => limbs[i];
    public bool IsLimbAttached(int i) => states[i] == LimbState.Attached;
    public bool IsLimbThrown(int i) => states[i] == LimbState.Thrown;
    public bool AnyLimbOut
    {
        get
        {
            for (int i = 0; i < states.Length; i++)
                if (states[i] != LimbState.Attached) return true;
            return false;
        }
    }
    public Vector2 PlayerCenter => GetPlayerCenter();

    // ---- charge controls state (read by the animator, aim preview, sounds) ----
    [System.NonSerialized] public bool allowLaunch = true;     // RockBody turns this off when out of air launches
    [System.NonSerialized] public float chargeTimeScale = 1f;  // settings: >1 charges faster
    public bool ChargeControls => chargeControls;
    public bool IsCharging { get; private set; }
    public float Charge01 { get; private set; }
    // v8: the second ARM throw of a jump is instant - a tap of Space re-uses the charge of the first throw
    [System.NonSerialized] public bool quickThrowReady;
    public float LastCharge { get; private set; }
    // v8: all four limbs is the skill throw - its charge swings up and down, release at the peak
    [SerializeField, Min(0.1f)] private float fourLimbSwingTime = 0.55f;
    public bool ChargeSwings => ThrowsAllFour;
    public Vector2 AimDirection { get; private set; } = Vector2.up;
    public event System.Action ChargeStarted;
    public event System.Action<float> ChargeReleased;
    public event System.Action LaunchDenied;
    // numbers the trajectory preview needs
    // eased so short taps are easy to control and the top end is still strong
    public float ThrowSpeedFor(float charge01) => chargeControls ? Mathf.Lerp(minChargeThrowSpeed, maxChargeThrowSpeed, Mathf.Pow(charge01, 1.35f)) : throwSpeed;
    public float PullDelayFor(float charge01) => Mathf.Lerp(minPullDelay, maxPullDelay, charge01);
    public float MagneticStrengthPerUnit => magneticStrengthPerUnit;
    public float MaxAddedVelocity => maxAddedVelocity;
    public float MinimumPullDistance => minimumPullDistance;
    public float LimbGravityScale => limbGravityScale * gravityMultiplier;
    [System.NonSerialized] public float gravityMultiplier = 1f;    // depth gravity (set by RockBody)
    public bool ThrowsAllFour => selectedGroup == ThrowGroup.AllFour;
    public float FourLimbMultiplier => fourLimbMultiplier;
    public event System.Action<bool> ThrowModeChanged;            // true = all four
    public float ThrowSpawnDistance => throwSpawnDistance;
    public float MagnetRange => magnetRange;
    public bool LegsOut => states[2] != LimbState.Attached || states[3] != LimbState.Attached;
    public bool AnyLimbThrown
    {
        get
        {
            for (int i = 0; i < states.Length; i++)
                if (states[i] == LimbState.Thrown) return true;
            return false;
        }
    }
    public float TimeOut01 => thrownAt < 0f ? 0f : Mathf.Clamp01((Time.time - thrownAt) / maxTimeOut);
    [System.NonSerialized] public bool limbsCling;               // settings: limbs stick to the first rock they touch
    public event System.Action LimbsRetrieved;                    // recalled without a boost
    private float thrownAt = -1f;
    private readonly List<Collider2D> clingHits = new List<Collider2D>();

    private float chargeStart;
    private float throwSpeedOverride = -1f;
    private float pendingPullDelay = -1f;
    private float autoRecallAt = -1f;

    public void CancelCharge()
    {
        IsCharging = false;
        Charge01 = 0f;
    }

    // Snaps every limb straight back home (used when respawning at a checkpoint).
    public void RecallAllInstant()
    {
        throwQueued = false;
        recallQueued = false;
        autoRecallAt = -1f;
        pendingPullDelay = -1f;
        thrownAt = -1f;
        CancelCharge();
        for (int i = 0; i < limbs.Length; i++)
        {
            if (limbs[i] == null || states[i] == LimbState.Attached) continue;
            limbBodies[i].bodyType = RigidbodyType2D.Dynamic;
            limbBodies[i].linearVelocity = Vector2.zero;
            limbBodies[i].simulated = false;
            limbs[i].SetParent(homeParents[i], false);
            limbs[i].localPosition = homeLocalPositions[i];
            limbs[i].localRotation = homeLocalRotations[i];
            limbs[i].localScale = homeLocalScales[i];
            states[i] = LimbState.Attached;
            LimbReattached?.Invoke(i);
        }
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.freezeRotation = true;

        limbs[0] = leftArm;
        limbs[1] = rightArm;
        limbs[2] = leftLeg;
        limbs[3] = rightLeg;

        for (int i = 0; i < limbs.Length; i++)
        {
            if (limbs[i] == null || !limbs[i].TryGetComponent(out Rigidbody2D rb))
            {
                Debug.LogError($"Missing limb or Rigidbody2D in slot {i} on '{name}'.", this);
                enabled = false;
                return;
            }
            if (!limbs[i].IsChildOf(transform))
                Debug.LogWarning($"Limb '{limbs[i].name}' does not start under '{name}' in the hierarchy.", this);

            limbBodies[i] = rb;
            limbSprites[i] = limbs[i].GetComponentInChildren<SpriteRenderer>(true);
            homeParents[i] = limbs[i].parent;
            homeLocalPositions[i] = limbs[i].localPosition;
            homeLocalRotations[i] = limbs[i].localRotation;
            homeLocalScales[i] = limbs[i].localScale;
            states[i] = LimbState.Attached;
            rb.simulated = false;
        }

        CacheCollidersAndBodySprites();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (Time.timeScale == 0f) return;   // paused (settings menu open)

        if (chargeControls)
        {
            UpdateChargeControls(keyboard);
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame)
        {
            selectedGroup = ThrowGroup.Arms;
            QueueThrow();
        }
        else if (keyboard.digit2Key.wasPressedThisFrame)
        {
            selectedGroup = ThrowGroup.AllFour;
            QueueThrow();
        }
        else if (keyboard.rKey.wasPressedThisFrame)
        {
            QueueThrow();
        }

        // Don't launch in the same frame as the original throw.
        if (keyboard.spaceKey.wasPressedThisFrame && !throwQueued)
            recallQueued = true;
    }

    private void UpdateChargeControls(Keyboard keyboard)
    {
        bool allHome = true;
        for (int i = 0; i < states.Length; i++)
            if (states[i] != LimbState.Attached) allHome = false;

        if (keyboard.digit1Key.wasPressedThisFrame && selectedGroup != ThrowGroup.Arms)
        {
            selectedGroup = ThrowGroup.Arms;
            ThrowModeChanged?.Invoke(false);
        }
        else if (keyboard.digit2Key.wasPressedThisFrame && selectedGroup != ThrowGroup.AllFour)
        {
            selectedGroup = ThrowGroup.AllFour;
            ThrowModeChanged?.Invoke(true);
        }

        Mouse mouseNow = Mouse.current;
        if (!IsCharging && AnyLimbThrown && !throwQueued)
        {
            // step two: the player decides when to fire the magnet, or to just take the limbs back
            if (keyboard.spaceKey.wasPressedThisFrame) { recallQueued = true; autoRecallAt = -1f; return; }
            if (keyboard.rKey.wasPressedThisFrame || (mouseNow != null && mouseNow.rightButton.wasPressedThisFrame))
            {
                retrieveQueued = true;
                autoRecallAt = -1f;
                return;
            }
        }

        if (!IsCharging && keyboard.spaceKey.wasPressedThisFrame && quickThrowReady && allHome && !throwQueued && allowLaunch && !ThrowsAllFour)
        {
            // the second arm throw: no charging, same power as the first one, aimed at the mouse now
            if (TryGetAimDirection(out Vector2 quickAim)) AimDirection = quickAim;
            throwSpeedOverride = ThrowSpeedFor(LastCharge);
            pendingPullDelay = PullDelayFor(LastCharge);
            QueueThrow();
            if (throwQueued) ChargeReleased?.Invoke(LastCharge);
            return;
        }

        if (!IsCharging && keyboard.spaceKey.wasPressedThisFrame)
        {
            if (allHome && !throwQueued && autoRecallAt < 0f && allowLaunch)
            {
                IsCharging = true;
                chargeStart = Time.time;
                Charge01 = 0f;
                ChargeStarted?.Invoke();
            }
            else if (!allowLaunch)
            {
                LaunchDenied?.Invoke();
            }
        }

        if (!IsCharging) return;

        if (ThrowsAllFour)
        {
            // swings 0 -> 1 -> 0 ... : let go right at the top for the full pull
            float ph = (Time.time - chargeStart) * chargeTimeScale / fourLimbSwingTime;
            Charge01 = Mathf.PingPong(ph, 1f);
        }
        else Charge01 = Mathf.Clamp01((Time.time - chargeStart) * chargeTimeScale / fullChargeTime);
        if (TryGetAimDirection(out Vector2 aim)) AimDirection = aim;

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.wasPressedThisFrame)
        {
            CancelCharge();
            return;
        }

        if (!keyboard.spaceKey.isPressed)
        {
            float c = Charge01;
            IsCharging = false;
            LastCharge = c;
            if (!allowLaunch) { Charge01 = 0f; LaunchDenied?.Invoke(); return; }
            throwSpeedOverride = ThrowSpeedFor(c);
            pendingPullDelay = PullDelayFor(c);
            QueueThrow();
            if (throwQueued) ChargeReleased?.Invoke(c);
            Charge01 = 0f;
        }
    }

    private void FixedUpdate()
    {
        if (throwQueued)
        {
            ThrowSelectedGroup(queuedThrowDirection);
            throwQueued = false;
            throwSpeedOverride = -1f;
            thrownAt = Time.time;
            if (chargeControls && autoPull && pendingPullDelay >= 0f)
                autoRecallAt = Time.time + pendingPullDelay;
            pendingPullDelay = -1f;
        }

        if (AnyLimbThrown)
        {
            UpdateThrownLimbs();
            // out of magnet range, or out too long: the limbs come home without a boost
            if (thrownAt >= 0f && Time.time - thrownAt > maxTimeOut) retrieveQueued = true;
            Vector2 c = GetPlayerCenter();
            for (int i = 0; i < limbs.Length; i++)
                if (states[i] == LimbState.Thrown && (GetLimbCenter(i) - c).sqrMagnitude > magnetRange * magnetRange)
                    retrieveQueued = true;
        }

        if (retrieveQueued && !recallQueued)
        {
            retrieveQueued = false;
            RecallWithoutBoost();
        }
        retrieveQueued = false;

        if (autoRecallAt >= 0f && Time.time >= autoRecallAt)
        {
            autoRecallAt = -1f;
            recallQueued = true;
        }

        if (recallQueued)
        {
            MagneticLaunchAndRecall();
            recallQueued = false;
            thrownAt = -1f;
        }

        UpdateReturningLimbs();
    }

    private void QueueThrow()
    {
        if (throwQueued) return;
        for (int i = 0; i < states.Length; i++)
            if (states[i] != LimbState.Attached) return;

        if (!TryGetAimDirection(out Vector2 direction)) return;
        queuedThrowDirection = direction;
        throwQueued = true;

        if (showDebugDirections)
            Debug.Log($"THROW AIM: direction={direction}, player={GetPlayerCenter()}, object='{name}'", this);
    }

    private bool TryGetAimDirection(out Vector2 direction)
    {
        direction = Vector2.zero;
        Camera cam = Camera.main;
        Mouse mouse = Mouse.current;
        if (cam == null || mouse == null)
        {
            Debug.LogWarning("GTTS needs a camera tagged MainCamera and a mouse.", this);
            return false;
        }

        Vector2 screen = mouse.position.ReadValue();
        Vector2 origin = GetPlayerCenter();
        float depth = Vector3.Dot((Vector3)origin - cam.transform.position, cam.transform.forward);
        Vector3 mouseWorld = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
        direction = (Vector2)mouseWorld - origin;
        if (direction.sqrMagnitude < 0.0001f) return false;
        direction.Normalize();
        return true;
    }

    private void ThrowSelectedGroup(Vector2 direction)
    {
        RefreshBodyColliders();   // RockBody adds a rolling collider at runtime
        ThrowLimb(0, direction);
        ThrowLimb(1, direction);
        if (selectedGroup == ThrowGroup.AllFour)
        {
            ThrowLimb(2, direction);
            ThrowLimb(3, direction);
        }
    }

    private void ThrowLimb(int i, Vector2 direction)
    {
        if (states[i] != LimbState.Attached) return;

        // Work out visual sprite center *before* removing the parent.
        Vector2 pivotToVisualCenter = GetLimbCenter(i) - (Vector2)limbs[i].position;
        Vector2 playerCenter = GetPlayerCenter();
        limbs[i].SetParent(null, true);

        if (spawnFromBodyCenter)
        {
            Vector2 desiredVisualCenter = playerCenter + direction * throwSpawnDistance;
            Vector2 newPivot = desiredVisualCenter - pivotToVisualCenter;
            Vector3 oldPivot = limbs[i].position;
            limbs[i].position = new Vector3(newPivot.x, newPivot.y, oldPivot.z);
        }

        Rigidbody2D rb = limbBodies[i];
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.simulated = true;
        // Sync the Rigidbody2D to the newly chosen visual spawn position.
        // This avoids a stale physics position restoring the old socket offset.
        rb.position = limbs[i].position;
        rb.gravityScale = limbGravityScale * gravityMultiplier;
        rb.angularVelocity = 0f;
        float speed = throwSpeedOverride > 0f ? throwSpeedOverride : throwSpeed;
        rb.linearVelocity = direction * speed; // No inherited player drift.
        states[i] = LimbState.Thrown;

        IgnoreLimbCollisions(i);
        LimbThrown?.Invoke(i, GetLimbCenter(i));
    }

    private void MagneticLaunchAndRecall()
    {
        // All points below are world-space positions at the moment Space is pressed.
        Vector2 playerCenter = GetPlayerCenter();
        Vector2 sumOfOffsets = Vector2.zero;
        int count = 0;

        for (int i = 0; i < limbs.Length; i++)
        {
            if (states[i] != LimbState.Thrown) continue;
            Vector2 limbCenter = GetLimbCenter(i);
            Vector2 offset = limbCenter - playerCenter; // FROM body TO limb.
            sumOfOffsets += offset;
            count++;

            if (showDebugDirections)
            {
                Debug.DrawLine(playerCenter, limbCenter, Color.yellow, 2f);
                Debug.Log($"PULL ARM '{limbs[i].name}': body={playerCenter}, limb={limbCenter}, offset={offset}", this);
            }
        }
        if (count == 0) return;

        // Using an average instead of a sum prevents 4 clustered limbs
        // from creating a huge boost merely because we counted 4 offsets.
        Vector2 averageOffset = sumOfOffsets / count;
        Vector2 addedVelocity = Vector2.zero;
        Vector2 velocityBefore = body.linearVelocity;

        if (averageOffset.magnitude >= minimumPullDistance)
        {
            // v6: the cap is for the arms; four limbs pull 1.5x harder ON TOP of it, so the legs always
            // make a real difference (before, both hit the same cap and flew the same distance)
            float limbMultiplier = (count == 4) ? fourLimbMultiplier : 1f;
            addedVelocity = Vector2.ClampMagnitude(averageOffset * magneticStrengthPerUnit, maxAddedVelocity) * limbMultiplier;

            // CRITICAL: add to current velocity, never replace it.
            body.linearVelocity = velocityBefore + addedVelocity;
            MagneticLaunched?.Invoke(addedVelocity);
        }

        if (showDebugDirections)
        {
            Debug.DrawRay(playerCenter, addedVelocity, Color.cyan, 2f);
            Debug.Log($"MAGNETIC LAUNCH: player={playerCenter}, averageOffset={averageOffset}, " +
                      $"count={count}, previousVelocity={velocityBefore}, addedVelocity={addedVelocity}, " +
                      $"resultVelocity={body.linearVelocity}", this);
        }

        // Start recall *after* sampling the current positions and adding velocity.
        for (int i = 0; i < limbs.Length; i++)
        {
            if (states[i] != LimbState.Thrown) continue;
            Rigidbody2D rb = limbBodies[i];
            LimbRecalled?.Invoke(i, GetLimbCenter(i));
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = false;
            states[i] = LimbState.Returning;
        }
    }

    // The velocity the magnet WOULD add if it fired right now (used by the pull preview).
    public Vector2 PreviewPullVelocity()
    {
        Vector2 playerCenter = GetPlayerCenter();
        Vector2 sum = Vector2.zero;
        int count = 0;
        for (int i = 0; i < limbs.Length; i++)
        {
            if (states[i] != LimbState.Thrown) continue;
            sum += GetLimbCenter(i) - playerCenter;
            count++;
        }
        if (count == 0) return Vector2.zero;
        Vector2 avg = sum / count;
        if (avg.magnitude < minimumPullDistance) return Vector2.zero;
        float mult = count == 4 ? fourLimbMultiplier : 1f;
        return Vector2.ClampMagnitude(avg * magneticStrengthPerUnit, maxAddedVelocity) * mult;
    }

    // Take the limbs back with no velocity change (R / right-click, magnet range, time-out).
    public void RecallWithoutBoost()
    {
        bool any = false;
        for (int i = 0; i < limbs.Length; i++)
        {
            if (states[i] != LimbState.Thrown) continue;
            LimbRecalled?.Invoke(i, GetLimbCenter(i));
            Rigidbody2D rb = limbBodies[i];
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.simulated = false;
            states[i] = LimbState.Returning;
            any = true;
        }
        thrownAt = -1f;
        autoRecallAt = -1f;
        if (any) LimbsRetrieved?.Invoke();
    }

    // Thrown limbs are real little rocks: they land on ledges and slide down walls. With 'limbsCling'
    // (Settings) they stick to the first rock they touch instead, like a magnet.
    private void UpdateThrownLimbs()
    {
        for (int i = 0; i < limbs.Length; i++)
        {
            if (states[i] != LimbState.Thrown) continue;
            Rigidbody2D rb = limbBodies[i];
            rb.gravityScale = limbGravityScale * gravityMultiplier;
            if (!limbsCling || rb.bodyType == RigidbodyType2D.Kinematic) continue;
            clingHits.Clear();
            ContactFilter2D f = new ContactFilter2D();
            f.useTriggers = false;
            f.SetLayerMask(Physics2D.AllLayers);
            Physics2D.OverlapCircle(GetLimbCenter(i), 0.12f, f, clingHits);
            foreach (Collider2D h in clingHits)
            {
                if (h == null || h.attachedRigidbody == body || IsLimbChild(h.transform)) continue;
                if (h.usedByEffector && rb.linearVelocity.y > 0f) continue;   // passing up through a one-way ledge
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.bodyType = RigidbodyType2D.Kinematic;
                break;
            }
        }
    }

    private void UpdateReturningLimbs()
    {
        for (int i = 0; i < limbs.Length; i++)
        {
            if (states[i] != LimbState.Returning) continue;
            Transform parent = homeParents[i];
            Vector3 target = parent != null
                ? parent.TransformPoint(homeLocalPositions[i])
                : transform.TransformPoint(homeLocalPositions[i]);

            limbs[i].position = Vector3.MoveTowards(
                limbs[i].position, target, recallSpeed * Time.fixedDeltaTime);

            if (Vector3.Distance(limbs[i].position, target) <= reattachDistance)
            {
                limbs[i].SetParent(parent, false);
                limbs[i].localPosition = homeLocalPositions[i];
                limbs[i].localRotation = homeLocalRotations[i];
                limbs[i].localScale = homeLocalScales[i];
                states[i] = LimbState.Attached;
                LimbReattached?.Invoke(i);
            }
        }
    }

    private Vector2 GetPlayerCenter()
    {
        if (playerCenterPoint != null) return playerCenterPoint.position;
        bool found = false;
        Bounds b = new Bounds();
        if (bodySprites != null)
        {
            foreach (SpriteRenderer sprite in bodySprites)
            {
                if (sprite == null || !sprite.enabled) continue;
                if (!found) { b = sprite.bounds; found = true; }
                else b.Encapsulate(sprite.bounds);
            }
        }
        return found ? (Vector2)b.center : body.position;
    }

    private Vector2 GetLimbCenter(int i)
    {
        SpriteRenderer sprite = limbSprites[i];
        return (sprite != null && sprite.enabled)
            ? (Vector2)sprite.bounds.center
            : (Vector2)limbs[i].position;
    }

    private bool IsLimbChild(Transform t)
    {
        foreach (Transform limb in limbs)
            if (t == limb || t.IsChildOf(limb)) return true;
        return false;
    }

    private void CacheCollidersAndBodySprites()
    {
        var sprites = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
            if (!IsLimbChild(sr.transform)) sprites.Add(sr);
        bodySprites = sprites.ToArray();

        var colliders = new List<Collider2D>();
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>(true))
            if (!IsLimbChild(col.transform)) colliders.Add(col);
        bodyColliders = colliders.ToArray();

        for (int i = 0; i < limbs.Length; i++)
            limbColliders[i] = limbs[i].GetComponentsInChildren<Collider2D>(true);
    }

    private void RefreshBodyColliders()
    {
        var colliders = new List<Collider2D>();
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>(true))
            if (!IsLimbChild(col.transform)) colliders.Add(col);
        bodyColliders = colliders.ToArray();
    }

    private void IgnoreLimbCollisions(int index)
    {
        foreach (Collider2D limbCollider in limbColliders[index])
        {
            if (limbCollider == null) continue;
            foreach (Collider2D bodyCollider in bodyColliders)
                if (bodyCollider != null)
                    Physics2D.IgnoreCollision(limbCollider, bodyCollider, true);
            for (int j = 0; j < limbs.Length; j++)
            {
                if (j == index) continue;
                foreach (Collider2D other in limbColliders[j])
                    if (other != null)
                        Physics2D.IgnoreCollision(limbCollider, other, true);
            }
        }
    }
}
