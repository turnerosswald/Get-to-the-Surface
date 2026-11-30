using UnityEngine;

// Animates the team's rock guy (Sprites/rock_guy) on top of Movement.cs:
//   idle     - the idle sheet, with hands and feet drawn in (the limb objects stay hidden)
//   charging - the charge sheet: winds up as Space is held, then loops the glowing frames
//   hands out- 'handless' idle frames while the glowing hand objects fly and return
//   in the air- tilts toward where it's flying, stretches on launch, flails on long falls
//   landing  - squash + dust; hard landings shake the camera
public class PlayerAnimator : MonoBehaviour
{
    public SpriteRenderer body;
    public Movement movement;
    public RockBody rockBody;
    public ClimbCamera climbCamera;

    [Header("Frames (from Sprites/rock_guy)")]
    public Sprite[] idle;
    public Sprite[] charge;      // 0-1 idle, 2-9 wind-up, 10-19 charged loop
    public Sprite[] handless;
    public Sprite[] limbless;                     // no hands, no feet (all four thrown)
    public Sprite[] limbNormal = new Sprite[4];   // HandL, HandR, FootL, FootR
    public Sprite[] limbGlow = new Sprite[4];
    public Sprite[] limbThrown = new Sprite[4];   // stone colours + magnet rim, shown while flying
    [Tooltip("Blue magnet circle around every limb that's out - two circles = arms, four = all limbs.")]
    public Sprite[] limbHalo;

    [Header("Thrown limbs")]
    public float thrownScale = 1.4f;
    public float spinSpeed = 540f;
    public float trailInterval = 0.035f;
    public float trailLife = 0.22f;

    [Header("FX")]
    public Sprite[] dust;
    public Sprite[] chargeGlow;

    [Header("v6: heat + melting (Core and Magma Caves)")]
    public Breath breath;                 // its underwater tint is mixed in here
    public Sprite[] moltenDrips;          // drops that fall off a hot rock
    public float hotBelowY = 47.125f;     // world y: below this the rock heats up
    public float coreY = 0f;
    [Range(0f, 1f)] public float melt;    // set by ClimbGame for the lava death (1 = puddle)
    public float Heat { get; private set; }
    [Header("v7: cold in the Ice (frost + shiver, cosmetic)")]
    public float coldTopY = 125.6f, coldBottomY = 98.1f;
    public float Cold { get; private set; }
    [System.NonSerialized] public bool walking;    // v8: the ending - he waddles to the rocket
    private float nextDrip;

    private SpriteRenderer[] limbSr = new SpriteRenderer[4];
    private Vector3 bodyScale;
    private float sx = 1f, sy = 1f;
    private float land;
    private float tilt;
    private float idleT;
    private SpriteRenderer glow;
    private AudioSource hum;
    private float[] nextTrail = new float[4];
    private SpriteRenderer[] halo = new SpriteRenderer[4];
    private float[] spinDir = { 1f, -1f, 1f, -1f };
    private readonly System.Collections.Generic.List<SpriteRenderer> trailPool = new System.Collections.Generic.List<SpriteRenderer>();
    private readonly System.Collections.Generic.List<float> trailBorn = new System.Collections.Generic.List<float>();
    private Transform trailRoot;

    private void Start()
    {
        if (body == null) return;
        bodyScale = body.transform.localScale;
        if (movement != null)
        {
            for (int i = 0; i < 4 && i < movement.LimbCount; i++)
            {
                Transform l = movement.GetLimb(i);
                if (l != null) limbSr[i] = l.GetComponent<SpriteRenderer>();
                if (l != null && limbHalo != null && limbHalo.Length > 0)
                {
                    var h = new GameObject("Magnet Circle");
                    h.transform.SetParent(l, false);
                    h.transform.localScale = Vector3.one * 0.8f;
                    halo[i] = h.AddComponent<SpriteRenderer>();
                    halo[i].sprite = limbHalo[0];
                    halo[i].sortingOrder = 12;
                    halo[i].enabled = false;
                }
            }
            movement.MagneticLaunched += OnLaunched;
            movement.ChargeStarted += OnChargeStarted;
            movement.ChargeReleased += OnChargeReleased;
            movement.LaunchDenied += OnDenied;
        }
        if (rockBody != null) rockBody.Landed += OnLanded;

        if (chargeGlow != null && chargeGlow.Length > 0)
        {
            var g = new GameObject("Charge Glow");
            g.transform.SetParent(transform, false);
            glow = g.AddComponent<SpriteRenderer>();
            glow.sortingOrder = body.sortingOrder - 1;
            glow.enabled = false;
        }

        // rising hum while charging
        hum = gameObject.AddComponent<AudioSource>();
        hum.clip = GtsSfx.ChargeHumClip();
        hum.loop = true;
        hum.playOnAwake = false;
        hum.volume = 0f;
    }

    private void OnDestroy()
    {
        if (trailRoot != null) Destroy(trailRoot.gameObject);
        if (movement != null)
        {
            movement.MagneticLaunched -= OnLaunched;
            movement.ChargeStarted -= OnChargeStarted;
            movement.ChargeReleased -= OnChargeReleased;
            movement.LaunchDenied -= OnDenied;
        }
        if (rockBody != null) rockBody.Landed -= OnLanded;
    }

    private void OnChargeStarted()
    {
        if (hum != null) { hum.volume = 0f; hum.Play(); }
    }

    private void OnChargeReleased(float c)
    {
        if (hum != null) hum.Stop();
        sx = 1.18f; sy = 0.8f;   // wind-up snap
    }

    private void OnDenied()
    {
        GtsSfx.Denied();
        if (ClimbGame.Instance != null && GtsSettings.ShowHints) ClimbGame.Instance.Toast(rockBody != null && rockBody.DenyReason.Length > 0 ? rockBody.DenyReason : "Land first", 2f);
    }

    private void OnLaunched(Vector2 added)
    {
        sx = 0.78f; sy = 1.3f;
        float a = Mathf.Atan2(added.y, added.x) * Mathf.Rad2Deg - 90f;
        tilt = Mathf.Clamp(Mathf.DeltaAngle(0f, a), -35f, 35f);
    }

    private void OnLanded(float speed)
    {
        float k = Mathf.Clamp01(speed / 14f);
        land = Mathf.Max(land, 0.12f + k * 0.3f);
        if (speed > 2.5f && dust != null && dust.Length > 0)
        {
            Vector3 feet = Feet();
            FrameAnimator.SpawnOnce(dust, feet + new Vector3(0f, 0.12f, 0f), 14f, 40, 1f + k * 0.6f);
        }
        if (speed > 2f) GtsSfx.Land(k);
        if (speed > 12f && climbCamera != null) climbCamera.Shake(0.08f + k * 0.12f, 0.2f);
    }

    private void Trail(SpriteRenderer src)
    {
        if (trailRoot == null) trailRoot = new GameObject("Limb Trails").transform;
        SpriteRenderer r = null;
        int idx = -1;
        for (int i = 0; i < trailPool.Count; i++)
            if (!trailPool[i].enabled) { r = trailPool[i]; idx = i; break; }
        if (r == null)
        {
            var go = new GameObject("trail");
            go.transform.SetParent(trailRoot, false);
            r = go.AddComponent<SpriteRenderer>();
            trailPool.Add(r);
            trailBorn.Add(0f);
            idx = trailPool.Count - 1;
        }
        r.enabled = true;
        r.sprite = src.sprite;
        r.sortingOrder = src.sortingOrder - 1;
        r.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
        r.transform.localScale = src.transform.lossyScale;
        trailBorn[idx] = Time.time;
    }

    private void UpdateTrails(float t)
    {
        for (int i = 0; i < trailPool.Count; i++)
        {
            SpriteRenderer r = trailPool[i];
            if (!r.enabled) continue;
            float k = (t - trailBorn[i]) / trailLife;
            if (k >= 1f) { r.enabled = false; continue; }
            r.color = new Color(0.55f, 0.95f, 1f, 0.55f * (1f - k));
        }
    }

    private Vector3 Feet()
    {
        var c = GetComponent<Collider2D>();
        if (c == null) return transform.position;
        Bounds b = c.bounds;
        return new Vector3(b.center.x, b.min.y, 0f);
    }

    private void LateUpdate()
    {
        if (body == null || movement == null) return;
        float t = Time.time;
        Vector2 v = rockBody != null ? rockBody.Velocity : Vector2.zero;
        bool grounded = rockBody != null && rockBody.IsGrounded;
        bool water = rockBody != null && rockBody.InWater;
        bool handsOut = !movement.IsLimbAttached(0) || !movement.IsLimbAttached(1);
        bool feetOut = movement.LimbCount > 3 && (!movement.IsLimbAttached(2) || !movement.IsLimbAttached(3));

        // ---------- frame
        if (movement.IsCharging && charge != null && charge.Length >= 20)
        {
            float c = movement.Charge01;
            body.sprite = c < 1f ? charge[2 + Mathf.Min(7, Mathf.FloorToInt(c * 8f))] : charge[10 + Mathf.FloorToInt(t * 12f) % 10];
        }
        else if (feetOut && limbless != null && limbless.Length > 0)
        {
            idleT += Time.deltaTime * 12f;
            body.sprite = limbless[Mathf.FloorToInt(idleT) % limbless.Length];
        }
        else if (handsOut && handless != null && handless.Length > 0)
        {
            idleT += Time.deltaTime * 12f;
            body.sprite = handless[Mathf.FloorToInt(idleT) % handless.Length];
        }
        else if (idle != null && idle.Length > 0)
        {
            float speed = grounded ? 8f : (v.y < -6f ? 16f : 10f);
            idleT += Time.deltaTime * speed;
            body.sprite = idle[Mathf.FloorToInt(idleT) % idle.Length];
        }

        // ---------- limbs: hidden while attached (they're drawn in the body frames)
        for (int i = 0; i < 4; i++)
        {
            if (limbSr[i] == null) continue;
            bool out_ = !movement.IsLimbAttached(i);
            limbSr[i].enabled = out_;
            if (halo[i] != null)
            {
                halo[i].enabled = out_;
                if (out_)
                {
                    halo[i].sprite = limbHalo[Mathf.FloorToInt(t * 14f + i) % limbHalo.Length];
                    halo[i].color = movement.IsLimbThrown(i) ? Color.white : new Color(1f, 1f, 1f, 0.6f);
                }
            }
            if (out_)
            {
                // show the actual hand / foot flying (rimmed so it reads at small size), spinning,
                // a little bigger than life, leaving a short afterimage trail
                Sprite s = limbThrown[i] != null ? limbThrown[i] : limbNormal[i];
                if (s != null) limbSr[i].sprite = s;
                Transform lt = limbSr[i].transform;
                lt.localScale = Vector3.one * thrownScale;
                bool flying = movement.IsLimbThrown(i);
                Rigidbody2D lrb = movement.GetLimb(i) != null ? movement.GetLimb(i).GetComponent<Rigidbody2D>() : null;
                bool resting = flying && lrb != null && lrb.simulated && lrb.linearVelocity.sqrMagnitude < 0.3f;   // landed on a ledge
                float spin = resting ? 0f : flying ? spinSpeed : spinSpeed * 2f;
                lt.rotation = Quaternion.Euler(0f, 0f, lt.eulerAngles.z + spinDir[i] * spin * Time.deltaTime);
                limbSr[i].color = flying ? Color.white : new Color(0.8f, 1f, 1f, 1f);
                if (!resting && t >= nextTrail[i])
                {
                    nextTrail[i] = t + trailInterval;
                    Trail(limbSr[i]);
                }
            }
        }

        UpdateTrails(t);

        // ---------- squash / stretch / tilt
        float tx = 1f, ty = 1f, ttilt = 0f;
        if (!grounded && !water)
        {
            if (v.y > 3f) { tx = 0.93f; ty = 1.08f; }
            else if (v.y < -4f)
            {
                float k = Mathf.Clamp01(-v.y / 16f);
                tx = 0.96f; ty = 1.05f;
                ttilt = Mathf.Sin(t * (10f + 16f * k)) * (4f + 10f * k);   // long falls wobble
            }
            ttilt += Mathf.Clamp(-v.x * 2.5f, -20f, 20f);
        }
        else if (water && !grounded)
        {
            ttilt = Mathf.Sin(t * 2.2f) * 6f;
            ty = 1f + Mathf.Sin(t * 3f) * 0.03f;
        }
        if (walking)
        {
            // a heavy little waddle: rock side to side, squash on every step
            float ph = t * 8f;
            ttilt = Mathf.Sin(ph) * 10f;
            ty = 1f - Mathf.Abs(Mathf.Sin(ph)) * 0.09f;
            tx = 1f + Mathf.Abs(Mathf.Sin(ph)) * 0.05f;
        }
        float k1 = 1f - Mathf.Exp(-14f * Time.deltaTime);
        sx = Mathf.Lerp(sx, tx, k1);
        sy = Mathf.Lerp(sy, ty, k1);
        tilt = Mathf.Lerp(tilt, ttilt, 1f - Mathf.Exp(-8f * Time.deltaTime));
        land = Mathf.MoveTowards(land, 0f, Time.deltaTime * 2.2f);
        // ---------- heat: the rock warms up near the core, more while standing still, and starts to melt
        // a little (glow, sag, molten drips). Cools off quickly higher up.
        float y = transform.position.y;
        float depth = Mathf.Clamp01((hotBelowY - y) / Mathf.Max(1f, hotBelowY - coreY));
        float target = y < hotBelowY ? 0.35f + 0.65f * depth : 0f;
        if (grounded && v.sqrMagnitude < 0.3f) target = Mathf.Min(1f, target + 0.25f);   // sitting still = melting
        Heat = Mathf.MoveTowards(Heat, target, Time.deltaTime * (target > Heat ? 0.18f : 0.6f));
        if (water) Heat = Mathf.MoveTowards(Heat, 0f, Time.deltaTime * 2f);
        if (Heat > 0.35f && moltenDrips != null && moltenDrips.Length > 0 && t >= nextDrip)
        {
            nextDrip = t + Mathf.Lerp(0.9f, 0.18f, (Heat - 0.35f) / 0.65f);
            Vector2 at = (Vector2)body.transform.position + new Vector2(Random.Range(-0.2f, 0.2f), -0.25f);
            ArcBurst.Spawn(moltenDrips, at, 1, new Vector2(0.2f, 0.8f), 30f, 9f, 0.6f, 12, -90f);
        }
        bool inIce = y < coldTopY && y > coldBottomY;
        float coldTarget = inIce ? (grounded && v.sqrMagnitude < 0.3f ? 1f : 0.5f) : 0f;
        Cold = Mathf.MoveTowards(Cold, coldTarget, Time.deltaTime * (coldTarget > Cold ? 0.25f : 0.8f));
        float sag = Heat * 0.08f + melt * 0.78f;
        float fx = sx * (1f + land * 0.6f) * (1f + sag * 0.6f), fy = sy * (1f - land) * (1f - sag);
        body.transform.localScale = new Vector3(bodyScale.x * fx, bodyScale.y * fy, bodyScale.z);
        // keep the feet planted while squashing (sprite pivot is the frame centre, feet 15 px below)
        body.transform.localPosition = new Vector3(0f, (15f / 32f) * (fy - 1f), 0f);
        body.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);

        // colour: heat glow (orange) / melting (red-hot) / out of breath (blue flicker, from Breath)
        float hot = Mathf.Max(Heat * 0.45f * (0.85f + 0.15f * Mathf.Sin(t * 6f)), melt);
        Color tint = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.25f), hot);
        tint = Color.Lerp(tint, new Color(0.78f, 0.9f, 1f), Cold * 0.55f);
        if (walking) body.transform.localPosition += new Vector3(0f, Mathf.Abs(Mathf.Cos(t * 8f)) * 0.07f, 0f);   // step bob
        if (Cold > 0.6f) body.transform.localPosition += new Vector3(Mathf.Sin(t * 55f) * 0.012f * Cold, 0f, 0f);   // shivering
        if (breath != null) tint *= breath.Tint;
        body.color = tint;

        // ---------- charge glow + hum
        if (glow != null)
        {
            glow.enabled = movement.IsCharging;
            if (glow.enabled)
            {
                float c = movement.Charge01;
                glow.sprite = chargeGlow[Mathf.Clamp(Mathf.FloorToInt(c * chargeGlow.Length), 0, chargeGlow.Length - 1)];
                glow.transform.position = Feet() + new Vector3(0f, 0.03f, 0f);
                glow.color = new Color(1f, 1f, 1f, 0.6f + 0.4f * Mathf.Sin(t * 30f) * c);
            }
        }
        if (hum != null && hum.isPlaying)
        {
            float c = movement.Charge01;
            hum.pitch = 0.6f + c * 1.1f + (c >= 1f ? Mathf.Sin(t * 30f) * 0.03f : 0f);
            hum.volume = 0.22f * GtsSettings.SfxVolume;
            if (!movement.IsCharging) hum.Stop();
        }
    }
}
