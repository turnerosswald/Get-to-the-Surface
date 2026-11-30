using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Full Climb manager. Foddian rules: no checkpoints - the bottom of the Core is the floor of the whole
// game, and a fall is just a fall. Only real hazards kill (spiked ledges, icicles, drowning); then you
// come back on the last ledge you stood on (or the start of the layer - Settings). Also: region
// banners, the fake "you made it" moment at the Surface, the HUD, the tutorial, and the rocket hand-off.
public class ClimbGame : MonoBehaviour
{
    public static ClimbGame Instance { get; private set; }
    public static Transform PlayerTransform { get; private set; }

    [Header("Player")]
    public Rigidbody2D player;
    public Movement movement;
    public RockBody rockBody;
    public ClimbCamera climbCamera;

    [Header("World")]
    public float worldBottomY = 0f;
    public float metersPerUnit = 2f;
    public string rocketSceneName = "RocketEscape";
    [Tooltip("A drop bigger than this (units) counts as a fall in the stats.")]
    public float bigFallUnits = 5f;

    [Header("Region banners (shown the first time you rise above each line)")]
    public string startTitle = "The Core";
    public string startSubtitle = "The very bottom. Light as ash down here.";
    public float[] bannerLineY = new float[0];
    public string[] bannerTitle = new string[0];
    public string[] bannerSubtitle = new string[0];

    [Header("Deaths")]
    public Sprite[] deathShards;
    [Tooltip("Start of each layer (world positions), used when Settings > After a death = Start of layer.")]
    public Vector2[] layerStart = new Vector2[0];
    public float[] layerBottomY = new float[0];
    public Breath breath;
    public PlayerAnimator animator;
    public Sprite[] meltDrips;

    [Header("The decoy ending at the Surface")]
    public float surfaceY = 162.5f;     // world y of the riverbank
    public float surfaceMinX = -15f, surfaceMaxX = 6.5f;

    [Header("HUD")]
    public bool showControls = true;
    public float controlsSeconds = 45f;

    // stats (read by the rocket scene's ending card)
    public static int Falls;
    public static float BiggestFallMeters;
    public static float BestHeightMeters;
    public static float ClimbSeconds;
    public static bool FoundLab;
    public static int Deaths;
    public static int MemoriesFound;
    public const int MemoriesTotal = 7;

    public void RememberNext()
    {
        if (MemoriesFound >= MemoriesTotal || memories == null || MemoriesFound >= memories.Length || player == null) return;
        string text = memories[MemoriesFound];
        MemoriesFound++;
        GtsSfx.Secret();
        var th = player.GetComponent<PlayerThoughts>();
        if (th != null) th.Think(text);
        Toast($"Memory {MemoriesFound} / {MemoriesTotal}", 2.5f);
    }

    [Header("Story (v8: thoughts, not cutscenes)")]
    [TextArea] public string[] introThoughts =
    {
        "...ow. The Core? I fell from the very TOP.",
        "They needed my magnet to open the ship. I opened it. Then they threw me off.",
        "I can't walk. But I can throw. Up, then.",
    };
    // v9 story: a black hole is coming. Dr. Marrow's ship only opens for one elemental (him). His family
    // dragged him up to open it, threw him off, and Marrow locked the ship. They never got in.
    [TextArea] public string[] memories =
    {
        "(Mom, at the window: 'The stars are going out, sweetheart. Something out there is eating them.')",
        "(Dr. Marrow on the radio: 'The ship is keyed to his magnet. Only he can open the hatch. Only him.')",
        "(Dad, not looking at me: 'You're the chosen one now, son. You'll open it for us. Won't you?')",
        "(The long climb up. Shale carrying me like luggage. Nobody asking what I wanted.)",
        "(The hatch hissing open under my hands. Mom smiling at me for the first time in weeks.)",
        "(Then Dad's hands on my back. 'One less seat to worry about.' Then nothing under me but sky.)",
        "(Falling past the clouds. The last thing I heard: the hatch locking itself shut. And Flint, screaming.)",
    };
    public bool InCutscene { get; set; }
    public bool playIntro = true;
    [TextArea] public string[] introCards =
    {
        "Dr. Marrow built a rocket that could carry one rock elemental past the sky.",
        "She built it for you. You could always throw further than anyone.",
        "Your family wanted the seat.",
        "At the edge of the sinkhole, a hand on your back. Warm. Familiar.",
        "You fell through the sea, the ice, the ruins and the caves. All the way down to the Core.",
        "You can't walk. But you can throw.\n\nClimb.",
    };
    public bool Dying { get; private set; }

    private float lastGroundY;
    private bool wasGrounded = true;
    private float fade = 1f;
    private bool ending;
    private bool[] bannerShown;
    private string curTitle, curSub;
    private float bannerUntil;
    private string toast;
    private float toastUntil;
    private float startTime;
    private bool hideHud;
    private int launches;
    private int pulls, retrieves;
    private bool everAllFour;
    private Vector2 lastSafe;
    private float safeTimer;
    private float invulnerableUntil;
    private string deathMsg;
    private string deathTip;
    private readonly System.Collections.Generic.Dictionary<string, int> deathCounts = new System.Collections.Generic.Dictionary<string, int>();

    // why you died, and what to do about it (v7)
    private string DeathTip(string message)
    {
        deathCounts.TryGetValue(message, out int n);
        deathCounts[message] = ++n;
        string tip;
        string m = message.ToLowerInvariant();
        if (m.Contains("lava wall")) tip = "The orange walls of the Core are lava. Aim your throws up the middle, away from the sides.";
        else if (m.Contains("dripping")) tip = "Lava drips glow just before they fall. Wait for the splash, then go.";
        else if (m.Contains("lava")) tip = "Lava kills on touch. Falling into the lake is deadly - rising up through it from the Core is fine.";
        else if (m.Contains("spike")) tip = "The teeth under those ledges are sharp. You can't pass up through them - go around the side.";
        else if (m.Contains("icicle")) tip = "Icicles shiver before they drop. Don't wait underneath - throw past them quickly.";
        else if (m.Contains("breath")) tip = "Your bubbles get faster when you're low on air. Swim through a bubble vent (or surface) to breathe.";
        else if (m.Contains("air ran out")) tip = "The air is thin up here: your breath puffs get faster as it runs out. Keep moving, or drop back below the clouds to breathe.";
        else tip = "Every hazard warns you first. Watch for the glow, the shiver, or the bubbles.";
        if (n >= 3) tip += "\nStuck? Esc > Settings has assists: aim arc, more arm throws, sticky limbs, slower game speed.";
        return tip;
    }
    private float deathMsgUntil;
    private bool surfaceReached;
    private float congratsUntil;
    private GUIStyle hud, hudSmall, big, sub, center, tipStyle, storyStyle;

    private void Awake()
    {
        Instance = this;
        if (player != null)
        {
            PlayerTransform = player.transform;
            lastGroundY = player.position.y;
            lastSafe = player.position;
        }
        Falls = 0;
        Deaths = 0;
        MemoriesFound = 0;
        BiggestFallMeters = 0f;
        BestHeightMeters = 0f;
        FoundLab = false;
        startTime = Time.time;
        bannerShown = new bool[bannerLineY.Length];
    }

    private float nextStatsSave;

    private void PushStats() =>
        PlayerStats.UpdateRun(Time.time - startTime, Falls, Deaths, MemoriesFound, FoundLab, BestHeightMeters, BiggestFallMeters);

    private void OnDestroy()
    {
        // quitting to the title or closing the game mid-climb: the run is saved as unfinished
        if (PlayerStats.Current != null && !ending) { PushStats(); PlayerStats.EndRun(false); }
    }

    private void Start()
    {
        PlayerStats.BeginRun();   // v12: every climb is recorded (see PlayerStats / RunUploader)
        StartCoroutine(FadeTo(0f, 0.8f));
        if (movement != null)
        {
            movement.MagneticLaunched += v => pulls++;
            movement.LimbsRetrieved += () => retrieves++;
            movement.LimbThrown += (i, p) => { if (i == 0) launches++; if (i == 3) everAllFour = true; };
        }
        ShowBanner(startTitle, startSubtitle);
        // v8: no cutscene - the rock just comes to, and thinks
        if (playIntro && player != null)
        {
            var th = player.GetComponent<PlayerThoughts>();
            if (th != null) foreach (string line in introThoughts) th.Think(line);
        }
    }

    // ------------------------------------------------------------------ story cards (v7)
    private string[] storyCards;
    private int storyIndex;
    private float storyStart;
    private bool storyBlack;
    private int storyOpenedFrame;
    public bool InStory => storyCards != null;

    // Full-screen text cards. Enter / Space / click = next, Esc = skip. The game pauses meanwhile.
    public void PlayStory(string[] cards, bool black = false)
    {
        if (cards == null || cards.Length == 0) return;
        storyCards = cards;
        storyIndex = 0;
        storyStart = Time.unscaledTime;
        storyBlack = black;
        storyOpenedFrame = Time.frameCount;
        Time.timeScale = 0f;
    }

    public IEnumerator StoryRoutine(string[] cards, bool black = false)
    {
        PlayStory(cards, black);
        while (storyCards != null) yield return null;
    }

    private void UpdateStory()
    {
        if (storyCards == null || Time.frameCount == storyOpenedFrame) return;
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        bool next = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                    || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        bool skip = kb != null && kb.escapeKey.wasPressedThisFrame;
        string card = storyCards[storyIndex];
        int shown = Mathf.FloorToInt((Time.unscaledTime - storyStart) * 40f);
        if (next && shown < card.Length) { storyStart -= 100f; return; }   // first press: finish typing
        if (next) { storyIndex++; storyStart = Time.unscaledTime; }
        if (skip || storyIndex >= storyCards.Length)
        {
            storyCards = null;
            Time.timeScale = SettingsMenu.IsOpen ? 0f : GtsSettings.GameSpeedScale;
        }
    }

    private void DrawStory(float s, float pad)
    {
        if (storyCards == null) return;
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, storyBlack ? 0.94f : 0.78f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
        string card = storyCards[storyIndex];
        int shown = Mathf.Clamp(Mathf.FloorToInt((Time.unscaledTime - storyStart) * 40f), 0, card.Length);
        float w = Mathf.Min(Screen.width - pad * 6f, 820 * s);
        Shadowed(new Rect((Screen.width - w) / 2f, Screen.height * 0.32f, w, Screen.height * 0.3f), card.Substring(0, shown), storyStyle, Text);
        string hint = (storyIndex < storyCards.Length - 1 ? "Enter / Space  next" : "Enter / Space  continue") + "      Esc  skip";
        Shadowed(new Rect(0, Screen.height * 0.78f, Screen.width, 30 * s), hint, hudSmall, new Color(Soft.r, Soft.g, Soft.b, 0.6f));
    }

    public string[] EndingCards()
    {
        var list = new System.Collections.Generic.List<string>
        {
            "They got here before you.",
            "The rocket only answers to one elemental: the one it was built for.",
            "It wouldn't start for them. They sat down beside it to wait. Up here the air is thin, and very cold.",
        };
        if (MemoriesFound >= MemoriesTotal)
        {
            list.Add("You remember all of it now. Mom's hand. Dad's voice. Flint, crying at the top of the hole.");
            list.Add("You forgive them. Not for them. For you.");
            list.Add("You close their eyes. You take your seat.");
        }
        else
        {
            list.Add("You don't remember all of it. Maybe that's a mercy.");
            list.Add("You don't look at them for long. You take your seat.");
        }
        return list.ToArray();
    }

    public void MemoryFound(int index, string text) => RememberNext();   // (v7 shards - no longer placed)

    public void ShowBanner(string title, string subtitle)
    {
        curTitle = title;
        curSub = subtitle;
        bannerUntil = Time.time + 3.5f;
    }

    public void Toast(string message, float seconds = 2.2f)
    {
        toast = message;
        toastUntil = Time.time + seconds;
    }

    public void SecretFound(string name)
    {
        if (FoundLab) return;
        FoundLab = true;
        GtsSfx.Secret();
        ShowBanner("Secret found", name);
    }

    // ------------------------------------------------------------------ deaths
    public void Kill(string message) => Kill(message, false);

    // melt = lava: the rock sags into a glowing puddle instead of shattering
    public void Kill(string message, bool melt)
    {
        if (Dying || ending || Time.time < invulnerableUntil || player == null) return;
        StartCoroutine(DieRoutine(message, melt));
    }

    private IEnumerator MeltAway()
    {
        if (movement != null) { movement.RecallAllInstant(); movement.enabled = false; }
        if (rockBody != null) rockBody.Frozen = true;
        player.linearVelocity = Vector2.zero;
        player.simulated = false;
        GtsSfx.Splash();
        float t = 0f;
        while (t < 1.1f)
        {
            t += Time.deltaTime;
            if (animator != null) animator.melt = Mathf.Clamp01(t / 1f);
            if (meltDrips != null && meltDrips.Length > 0 && Random.value < 0.5f)
                ArcBurst.Spawn(meltDrips, player.position + new Vector2(Random.Range(-0.3f, 0.3f), -0.2f), 1,
                               new Vector2(0.5f, 2.5f), 70f, 10f, 0.7f, 45);
            yield return null;
        }
    }

    private IEnumerator DieRoutine(string message, bool melt)
    {
        Dying = true;
        Deaths++;
        deathMsg = message;
        deathTip = DeathTip(message);
        deathMsgUntil = Time.time + (GtsSettings.ShowHints ? 5f : 2.4f);
        Vector2 at = player.position;
        GtsSfx.Hurt();
        if (climbCamera != null) climbCamera.Shake(0.25f, 0.3f);
        if (melt) yield return MeltAway();
        else
        {
            GtsSfx.Crumble();
            if (deathShards != null && deathShards.Length > 0)
                ArcBurst.Spawn(deathShards, at, 8, new Vector2(1.5f, 4f), 80f, 14f, 0.7f, 4);
        }
        if (rockBody != null) rockBody.Frozen = true;
        player.linearVelocity = Vector2.zero;
        player.simulated = false;
        var sprites = player.GetComponentsInChildren<SpriteRenderer>();
        foreach (var sr in sprites) sr.enabled = false;
        if (movement != null) { movement.RecallAllInstant(); movement.enabled = false; }

        // v12: first run = back to the bottom of the Core. After beating the game: last ledge or layer start.
        Vector2 spot = lastSafe;
        if (GtsSettings.Respawn == 0 && layerStart.Length > 0) spot = layerStart[0];
        else if (GtsSettings.Respawn == 2 && layerStart.Length > 0)
        {
            int best = 0;   // the layer you died in: the highest layer whose bottom is below you
            for (int i = 0; i < layerStart.Length && i < layerBottomY.Length; i++)
                if (at.y >= layerBottomY[i] - 0.5f) best = i;
            spot = layerStart[best];
        }
        yield return new WaitForSeconds(0.45f);
        // a soft dip for a short hop; a proper fade when you're sent a long way back down
        yield return FadeTo(Vector2.Distance(at, spot) > 12f ? 1f : 0.45f, 0.3f);
        player.transform.rotation = Quaternion.identity;
        player.position = spot;
        player.transform.position = new Vector3(spot.x, spot.y, player.transform.position.z);
        player.rotation = 0f;
        player.simulated = true;
        player.linearVelocity = Vector2.zero;
        player.angularVelocity = 0f;
        foreach (var sr in sprites) if (sr != null) sr.enabled = true;
        if (animator != null) animator.melt = 0f;
        if (rockBody != null) { rockBody.Frozen = false; rockBody.ResetAirLaunches(); }
        if (movement != null) movement.enabled = true;
        if (breath != null) breath.ResetAir();
        lastGroundY = spot.y;
        if (climbCamera != null) climbCamera.SnapToTarget();
        invulnerableUntil = Time.time + 1.2f;
        Dying = false;
        if (deathShards != null && deathShards.Length > 0)
            ArcBurst.Spawn(deathShards, spot, 6, new Vector2(0.5f, 1.5f), 70f, 4f, 0.5f, 4);   // a little puff as he re-forms
        yield return FadeTo(0f, 0.3f);
    }

    // ------------------------------------------------------------------ reading things (tablet, terminal)
    private string readerTitle;
    private string[] readerPages;
    private int readerPage;
    private Texture2D readerPicture;
    public bool Reading => readerPages != null;

    public void ShowReader(string title, string[] pages, Texture2D picture)
    {
        readerTitle = title;
        readerPages = pages != null && pages.Length > 0 ? pages : new[] { "" };
        readerPage = 0;
        readerPicture = picture;
        readerOpenedFrame = Time.frameCount;
    }
    private int readerOpenedFrame;

    private void UpdateReader()
    {
        if (readerPages == null || Time.frameCount == readerOpenedFrame) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        bool next = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
        if (next)
        {
            readerPage++;
            if (readerPage >= readerPages.Length) readerPages = null;
        }
        if (kb.escapeKey.wasPressedThisFrame) readerPages = null;
        if (player != null && readerPages != null && player.linearVelocity.sqrMagnitude > 9f) readerPages = null;   // you flew off
    }

    private void DrawReader(float s, float pad)
    {
        if (readerPages == null) return;
        float w = Mathf.Min(Screen.width - pad * 4f, 760 * s);
        bool pic = readerPicture != null && readerPage == 0;
        float picH = pic ? Mathf.Min(260 * s, (w - pad * 4f) * readerPicture.height / readerPicture.width) : 0f;
        string body = readerPages[readerPage];
        float textH = tipStyle.CalcHeight(new GUIContent(body), w - pad * 4f);
        float h = pad * 2f + 34 * s + picH + (pic ? pad : 0f) + textH + 30 * s + pad;
        Rect r = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        Panel(r);
        Panel(r);
        float y = r.y + pad;
        Shadowed(new Rect(r.x, y, r.width, 34 * s), readerTitle, center, Gold);
        y += 34 * s;
        if (pic)
        {
            float pw = picH * readerPicture.width / readerPicture.height;
            GUI.DrawTexture(new Rect(r.x + (r.width - pw) / 2f, y, pw, picH), readerPicture, ScaleMode.ScaleToFit);
            y += picH + pad;
        }
        Shadowed(new Rect(r.x + pad * 2f, y, r.width - pad * 4f, textH), body, tipStyle, Text);
        y += textH;
        string more = readerPage < readerPages.Length - 1 ? $"Enter  next ({readerPage + 1}/{readerPages.Length})" : "Enter  close";
        Shadowed(new Rect(r.x, y + pad * 0.5f, r.width, 26 * s), more, hudSmall, new Color(Soft.r, Soft.g, Soft.b, 0.8f));
    }

    // Called by the rocket at the top of the world.
    public void BeginEnding(float delay)
    {
        if (ending) return;
        ending = true;
        GtsMusic.PlayOutro();        // already playing if the walk-to-the-rocket ending ran
        StartCoroutine(EndRoutine(delay));
    }

    private IEnumerator EndRoutine(float delay)
    {
        ClimbSeconds = Time.time - startTime;
        // v12: you beat the climb - record it, and unlock checkpoints and the other assists for next time
        PushStats();
        PlayerStats.EndRun(true);
        bool firstWin = !GtsSettings.Unlocked;
        GtsSettings.Unlocked = true;
        if (firstWin) Toast("Unlocked: checkpoints and all assists (Esc > Settings)", 5f);
        yield return new WaitForSeconds(delay);
        yield return FadeTo(1f, 1.2f);
        if (Application.CanStreamedLevelBeLoaded(rocketSceneName))
            SceneManager.LoadScene(rocketSceneName);
        else
            Debug.LogWarning($"Scene '{rocketSceneName}' isn't in Build Settings. Run GTS > Build Everything.");
    }

    public IEnumerator FadeTo(float target, float time)
    {
        float start = fade;
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            fade = Mathf.Lerp(start, target, Mathf.Clamp01(t / time));
            yield return null;
        }
        fade = target;
    }

    private void Update()
    {
        if (player == null) return;
        if (Time.time >= nextStatsSave) { nextStatsSave = Time.time + 5f; PushStats(); }
        float y = player.position.y;
        float h = (y - worldBottomY) * metersPerUnit;
        if (h > BestHeightMeters) BestHeightMeters = h;

        for (int i = 0; i < bannerLineY.Length; i++)
        {
            if (bannerShown[i] || y < bannerLineY[i]) continue;
            bannerShown[i] = true;
            ShowBanner(i < bannerTitle.Length ? bannerTitle[i] : "", i < bannerSubtitle.Length ? bannerSubtitle[i] : "");
        }

        if (rockBody != null)
        {
            bool g = rockBody.IsGrounded;
            if (g && !wasGrounded)
            {
                float drop = lastGroundY - y;
                if (drop > bigFallUnits)
                {
                    Falls++;
                    float m = drop * metersPerUnit;
                    if (m > BiggestFallMeters) BiggestFallMeters = m;
                    Toast($"Fell {m:0} m", 1.8f);
                    if (Falls == 2 && GtsSettings.ShowHints) Toast("Tip: Esc has assist options (aim arc, extra air throws, sticky limbs, game speed)", 4.5f);
                }
            }
            if (g) lastGroundY = y;
            wasGrounded = g;

            // remember a safe ledge to come back to after a death: a still, solid ledge (not one that
            // crumbles, sinks, moves or blinks), standing upright for a moment
            Collider2D ground = rockBody.GroundCollider;
            bool steady = g && !Dying && !rockBody.Rolling && ground != null && ground.attachedRigidbody == null
                          && ground.GetComponent<CrumblingPlatform>() == null && ground.GetComponent<BlinkPlatform>() == null
                          && player.linearVelocity.sqrMagnitude < 0.5f;
            safeTimer = steady ? safeTimer + Time.deltaTime : 0f;
            if (safeTimer > 0.35f) lastSafe = player.position + new Vector2(0f, 0.05f);

            // the decoy "ending": the first time you stand on the Surface
            if (!surfaceReached && g && y > surfaceY - 0.5f && y < surfaceY + 2.5f && player.position.x > surfaceMinX && player.position.x < surfaceMaxX)
            {
                surfaceReached = true;
                congratsUntil = Time.time + 7f;
                GtsSfx.Secret();
            }
        }

        var kb = Keyboard.current;
        if (kb != null && kb.hKey.wasPressedThisFrame) hideHud = !hideHud;
        UpdateReader();
        UpdateStory();
    }

    // ------------------------------------------------------------------ HUD
    private void Styles(float s)
    {
        if (hud == null)
        {
            hud = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            hudSmall = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            big = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sub = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            center = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            tipStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            storyStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Normal, alignment = TextAnchor.UpperCenter, wordWrap = true };
        }
        storyStyle.fontSize = Mathf.RoundToInt(26 * s);
        GtsFonts.Apply(hud, hudSmall, big, sub, center, tipStyle, storyStyle);
        // v11: bigger again (still kept to the edges of the screen)
        hud.fontSize = Mathf.RoundToInt(19 * s);
        hudSmall.fontSize = Mathf.RoundToInt(16 * s);
        big.fontSize = Mathf.RoundToInt(30 * s);
        sub.fontSize = Mathf.RoundToInt(19 * s);
        center.fontSize = Mathf.RoundToInt(22 * s);
        tipStyle.fontSize = Mathf.RoundToInt(19 * s);
    }

    private static readonly Color Text = new Color(0.93f, 0.92f, 0.88f);
    private static readonly Color Soft = new Color(0.66f, 0.84f, 0.92f);
    private static readonly Color Gold = new Color(0.98f, 0.84f, 0.48f);

    // the next thing to learn, one step at a time
    private string TutorialTip()
    {
        if (movement == null) return null;
        if (launches == 0) return "Hold SPACE and point the mouse at a ledge above you. Let go to throw your arms.";
        if (pulls == 0 && movement.AnyLimbThrown) return "Now press SPACE again: the magnet pulls you toward your arms.";
        if (pulls == 0) return "Throw again, then press SPACE while your arms are still out.";
        if (pulls == 1) return "Tip: let the arms land on a ledge first. The further away they are, the harder the pull.";
        if (retrieves == 0 && pulls < 4) return "Bad throw? Press R (or right-click) to take your limbs back without moving.";
        if (pulls < 4) return "In the air, just TAP Space for a second arm throw - it has the same power as your first one.";
        if (!everAllFour && pulls < 9) return "Press 2 for all four limbs: one big throw per jump. Its charge swings up and down - let go right at the top.";
        return null;
    }

    private void OnGUI()
    {
        float s = Mathf.Clamp(Screen.height / 1080f, 0.8f, 2f);
        Styles(s);
        float pad = 10 * s;

        // v10 layout: everything lives at the EDGES of the screen - nothing over the middle where you play.
        //   top-left: stats  |  top-centre: dialogue (DialogueBubble)  |  top-right: banners, deaths, notes
        //   bottom-left: tutorial tip  |  bottom-centre: "Enter ..." prompt and the control reminder
        if (!hideHud && player != null && !InCutscene)
        {
            float h = (player.position.y - worldBottomY) * metersPerUnit;
            string line1 = $"{h:0} m   {Falls} falls" + (Deaths > 0 ? $"   {Deaths} deaths" : "") +
                           (MemoriesFound > 0 ? $"   memories {MemoriesFound}/{MemoriesTotal}" : "");
            string line2;
            if (rockBody != null && rockBody.InWater) line2 = "Underwater: throw freely";
            else
            {
                string mode = movement != null && movement.ThrowsAllFour ? "All four" : "Arms";
                string arms = rockBody == null ? "-" : rockBody.ArmShots >= 99 ? "inf" : rockBody.ArmShotsLeft.ToString();
                string four = rockBody != null && rockBody.FourReady ? "ready" : "used";
                line2 = $"{mode}   arm throws {arms}   all-four {four}" + (rockBody != null ? $"   {rockBody.GravityMultiplier:0.00}g" : "");
                if (movement != null && movement.quickThrowReady && rockBody != null && rockBody.ArmShotsLeft > 0) line2 += "   tap SPACE";
            }
            float lh = hud.fontSize * 1.4f;
            float w = Mathf.Max(hud.CalcSize(new GUIContent(line1)).x, hud.CalcSize(new GUIContent(line2)).x) + pad * 2f;
            Panel(new Rect(pad * 0.6f, pad * 0.6f, w, lh * 2f + pad * 0.6f));
            Shadowed(new Rect(pad * 1.6f, pad * 0.9f, w, lh), line1, hud, Text);
            Shadowed(new Rect(pad * 1.6f, pad * 0.9f + lh, w, lh), line2, hud, Soft);

            // control reminder: one thin line at the very bottom, for the first minute
            if (showControls && GtsSettings.ShowHints && Time.time - startTime < controlsSeconds)
            {
                string c = "1/2 arms or all four    hold SPACE + mouse: throw    SPACE: pull    R: take back    Enter: talk    Esc: settings";
                float ch = hudSmall.fontSize * 1.7f;
                Rect r = new Rect(0, Screen.height - ch, Screen.width, ch);
                Color oc = GUI.color; GUI.color = new Color(0f, 0f, 0f, 0.35f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = oc;
                Shadowed(r, c, hudSmall, new Color(Text.r, Text.g, Text.b, 0.75f));
            }
        }

        // tutorial tip: bottom-left, small
        string tip = GtsSettings.ShowHints && !SettingsMenu.IsOpen && readerPages == null && storyCards == null && !InCutscene && Time.time - startTime > 6f ? TutorialTip() : null;
        if (!string.IsNullOrEmpty(tip))
        {
            float tw = Mathf.Min(Screen.width * 0.36f, 460 * s);
            float th = tipStyle.CalcHeight(new GUIContent(tip), tw - pad * 2f) + pad;
            Rect r = new Rect(pad * 0.6f, Screen.height - th - pad * 3.2f, tw, th);
            Panel(r);
            Shadowed(new Rect(r.x + pad, r.y + pad * 0.5f, r.width - pad * 2f, r.height - pad), tip, tipStyle, new Color(1f, 0.96f, 0.82f, 0.9f));
        }

        // "Enter  Talk to Chip": small, bottom-centre
        string prompt = InteractHub.Prompt;
        if (!string.IsNullOrEmpty(prompt) && readerPages == null && !Dying && !InCutscene)
        {
            string ptxt = "Enter  " + prompt;
            float pw = hud.CalcSize(new GUIContent(ptxt)).x + pad * 2f;
            Rect pr = new Rect((Screen.width - pw) / 2f, Screen.height - hud.fontSize * 1.7f - pad * 3.2f, pw, hud.fontSize * 1.6f);
            Panel(pr);
            Shadowed(new Rect(pr.x + pad, pr.y, pw, pr.height), ptxt, hud, Gold);
        }
        DrawReader(s, pad);

        // v12 top-right column, top to bottom: who's talking, the rock's thought, then the death reason + tip,
        // region banner, congratulations and notes - all one stack, so nothing ever overlaps
        colW = Mathf.Round(Mathf.Min(560f * s, Screen.width * 0.36f));
        colX = Mathf.Round(Screen.width - colW - 10f * s);
        float ny = Mathf.Round(8f * s);
        ny = DialogueBubble.DrawColumn(colX, ny, colW, s);
        if (Time.time < deathMsgUntil && !string.IsNullOrEmpty(deathMsg))
        {
            float a = Mathf.Clamp01((deathMsgUntil - Time.time) / 0.5f);
            RightNote(ref ny, deathMsg, center, new Color(1f, 0.62f, 0.5f, a), a, s, pad);
            if (GtsSettings.ShowHints && !string.IsNullOrEmpty(deathTip)) RightNote(ref ny, deathTip, tipStyle, new Color(1f, 0.95f, 0.85f, a), a, s, pad);
        }
        if (Time.time < bannerUntil && !string.IsNullOrEmpty(curTitle))
        {
            float a = Mathf.Clamp01((bannerUntil - Time.time) / 0.6f) * Mathf.Clamp01((Time.time - (bannerUntil - 3.5f)) / 0.3f);
            RightNote(ref ny, curTitle, big, new Color(Gold.r, Gold.g, Gold.b, a), a, s, pad);
            if (!string.IsNullOrEmpty(curSub)) RightNote(ref ny, curSub, sub, new Color(Text.r, Text.g, Text.b, a * 0.9f), a, s, pad);
        }
        if (Time.time < congratsUntil)
        {
            float a = Mathf.Clamp01((congratsUntil - Time.time) / 1f) * Mathf.Clamp01((Time.time - (congratsUntil - 7f)) / 0.5f);
            RightNote(ref ny, "CONGRATULATIONS!", big, new Color(Gold.r, Gold.g, Gold.b, a), a, s, pad);
            RightNote(ref ny, $"You made it to the Surface.  {Falls} falls, {Mathf.FloorToInt((Time.time - startTime) / 60f)} min", sub, new Color(Text.r, Text.g, Text.b, a), a, s, pad);
        }
        if (Time.time < toastUntil && !string.IsNullOrEmpty(toast))
        {
            float a = Mathf.Clamp01((toastUntil - Time.time) / 0.5f);
            RightNote(ref ny, toast, sub, new Color(Text.r, Text.g, Text.b, a), a, s, pad);
        }

        DrawStory(s, pad);

        if (fade > 0.001f)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, fade);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }

    private static float colX, colW;

    // one card in the top-right column (same width as the dialogue cards above it)
    private static void RightNote(ref float y, string text, GUIStyle style, Color color, float alpha, float s, float pad)
    {
        var gc = new GUIContent(text);
        var oldAlign = style.alignment;
        bool oldWrap = style.wordWrap;
        style.alignment = TextAnchor.UpperLeft;
        style.wordWrap = true;
        float tw = Mathf.Round(colW - pad * 2.4f);
        float h = Mathf.Ceil(style.CalcHeight(gc, tw));
        Rect card = new Rect(colX, y, colW, Mathf.Round(h + pad * 1.1f));
        Color oc = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        Panel(card);
        GUI.color = oc;
        Shadowed(new Rect(colX + pad * 1.4f, y + pad * 0.55f, tw, h), text, style, color);
        style.alignment = oldAlign;
        style.wordWrap = oldWrap;
        y += card.height + Mathf.Round(6f * s);
    }

    private static void Panel(Rect r)
    {
        Color old = GUI.color;
        GUI.color = new Color(0.05f, 0.04f, 0.08f, 0.58f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = new Color(0.55f, 0.8f, 0.9f, 0.35f);
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1), Texture2D.whiteTexture);
        GUI.color = old;
    }

    // text with a thin dark outline - readable on any background without looking heavy
    public static void Shadowed(Rect r, string text, GUIStyle style, Color color)
    {
        // v11: whole pixels only - text drawn at fractional positions comes out blurry
        r = new Rect(Mathf.Round(r.x), Mathf.Round(r.y), Mathf.Round(r.width), Mathf.Round(r.height));
        Color old = style.normal.textColor;
        style.normal.textColor = new Color(0.02f, 0.02f, 0.05f, 0.85f * color.a);
        GUI.Label(new Rect(r.x - 1, r.y, r.width, r.height), text, style);
        GUI.Label(new Rect(r.x + 1, r.y, r.width, r.height), text, style);
        GUI.Label(new Rect(r.x, r.y - 1, r.width, r.height), text, style);
        GUI.Label(new Rect(r.x + 1, r.y + 2, r.width, r.height), text, style);
        style.normal.textColor = color;
        GUI.Label(r, text, style);
        style.normal.textColor = old;
    }

    // kept for the other scripts that already call it
    public static void Outlined(Rect r, string text, GUIStyle style, Color color) => Shadowed(r, text, style, color);
}
