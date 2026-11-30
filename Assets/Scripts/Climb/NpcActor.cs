using UnityEngine;
using UnityEngine.InputSystem;

// An interactive NPC: idles, turns to face you, and talks when you come within talkRadius.
// The first visit plays the intro lines (auto-advancing, E to skip ahead); later visits play
// one short "again" line each time. ENTER (v6) makes the one you're next to say something new.
// 'annoying' ones (on the fastest route up) talk from further away and shout after you when you leave.
// Dialogue text lives in NpcLore.cs.
[RequireComponent(typeof(SpriteRenderer))]
public class NpcActor : MonoBehaviour
{
    public string npcId = "cinder";
    public float talkRadius = 1.8f;
    public bool facePlayer = true;
    public bool spriteFacesRight = true;
    [Tooltip("Where the bubble's tail points (local, above the head).")]
    public Vector2 bubbleOffset = new Vector2(0f, 1.2f);
    public bool annoying;

    [Header("Assets (set by the builder)")]
    public Sprite bubbleSprite;
    public Sprite tailSprite;
    public Texture2D fontAtlas;
    public Sprite[] talkIcon;

    private NpcLore.Entry lore;
    private SpriteRenderer sr;
    private DialogueBubble bubble;
    private SpriteRenderer icon;
    private int introIndex;
    private int againIndex;
    private bool introDone;
    private bool engaged;
    private float lineDoneAt = -1f;
    private int blipCount;
    private Vector3 baseScale;
    private float iconT;
    private int byeIndex;
    private float memoryAt = -1f;
    private float byeUntil = -1f;

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        NpcLore.All.TryGetValue(npcId, out lore);
        string speaker = lore != null ? lore.name : npcId;
        bubble = DialogueBubble.Create(transform, bubbleSprite, tailSprite, fontAtlas, speaker);
        bubble.transform.localPosition = bubbleOffset;

        if (talkIcon != null && talkIcon.Length > 0)
        {
            var go = new GameObject("Talk Icon");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = bubbleOffset + new Vector2(0f, 0.05f);
            icon = go.AddComponent<SpriteRenderer>();
            icon.sprite = talkIcon[0];
            icon.sortingOrder = 150;
        }
    }

    private void Update()
    {
        if (lore == null || bubble == null) return;
        Transform player = ClimbGame.PlayerTransform;
        if (player == null) return;

        Vector2 d = (Vector2)player.position - (Vector2)transform.position;
        float dist = d.magnitude;

        if (facePlayer && Mathf.Abs(d.x) > 0.15f)
            sr.flipX = spriteFacesRight ? d.x < 0f : d.x > 0f;

        // talk icon bob until you've heard the intro
        if (icon != null)
        {
            icon.enabled = !introDone && !engaged && sr.color.a > 0.5f;   // stays hidden inside secret rooms
            iconT += Time.deltaTime;
            if (talkIcon.Length > 1) icon.sprite = talkIcon[(int)(iconT * 3f) % talkIcon.Length];
        }

        bool thinking = PlayerThoughts.Instance != null && PlayerThoughts.Instance.Showing;   // v9: never talk over his thoughts
        if (!engaged && dist < talkRadius && !thinking)
        {
            engaged = true;
            SpeakNext();
        }
        else if (engaged && dist > talkRadius * 1.9f)
        {
            engaged = false;
            lineDoneAt = -1f;
            if (annoying && lore.bye != null && lore.bye.Length > 0 && dist < talkRadius * 6f)
            {
                // ...and they shout after you
                current = lore.bye[byeIndex++ % lore.bye.Length];
                blipCount = 0;
                bubble.Show(current, 40f, OnChar);
                byeUntil = Time.time + 2.2f + 0.04f * current.Length;
            }
            else bubble.Hide();
        }
        if (!engaged && byeUntil > 0f && Time.time > byeUntil)
        {
            byeUntil = -1f;
            bubble.Hide();
        }

        if (memoryAt > 0f && Time.time >= memoryAt && !bubble.Visible)
        {
            memoryAt = -1f;
            if (ClimbGame.Instance != null) ClimbGame.Instance.RememberNext();
        }

        // Enter: say something new (or finish the line being typed)
        if (dist < talkRadius * 1.2f && sr.color.a > 0.5f)
        {
            InteractHub.Offer(this, dist, "Talk to " + lore.name);
            if (InteractHub.Pressed(this))
            {
                if (!engaged) { engaged = true; }
                if (bubble.Visible && bubble.Typing) bubble.Finish();
                else SpeakNext(true);
            }
        }

        if (engaged)
        {
            bool skip = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
            if (bubble.Typing)
            {
                if (skip) bubble.Finish();
            }
            else if (bubble.Visible)
            {
                if (lineDoneAt < 0f) lineDoneAt = Time.time;
                bool moreIntro = !introDone;
                float hold = 1.6f + 0.035f * CurrentLineLength();
                if (moreIntro && (skip || Time.time - lineDoneAt > hold))
                    SpeakNext();
                else if (!moreIntro && Time.time - lineDoneAt > hold + 1.5f)
                    bubble.Hide();
            }
        }

        // little talking bounce
        float bounce = (bubble.Visible && bubble.Typing) ? Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 0.06f : 0f;
        transform.localScale = new Vector3(baseScale.x * (1f - bounce * 0.5f), baseScale.y * (1f + bounce), baseScale.z);
    }

    private string current = "";

    private int CurrentLineLength() => current.Length;

    // v8: used by the ending to make Flint say a line
    public void Say(string line)
    {
        engaged = true;
        current = line;
        blipCount = 0;
        lineDoneAt = -1f;
        bubble.Show(line, 30f, OnChar);
    }

    public bool Talking => bubble != null && bubble.Visible && bubble.Typing;

    private void SpeakNext(bool fromEnter = false)
    {
        lineDoneAt = -1f;
        byeUntil = -1f;
        if (fromEnter && introDone && lore.extra != null && lore.extra.Length > 0 && againIndex % 2 == 1)
        {
            // Enter digs deeper: extra lines you only hear by asking
            current = lore.extra[(againIndex / 2) % lore.extra.Length];
            againIndex++;
        }
        else if (!introDone && lore.intro != null && introIndex < lore.intro.Length)
        {
            current = lore.intro[introIndex++];
            if (introIndex >= lore.intro.Length)
            {
                introDone = true;
                // v8: every conversation shakes a memory loose (Dr. Marrow tells you everything instead)
                if (npcId != "marrow") memoryAt = Time.time + current.Length / 34f + 1.6f;
            }
        }
        else if (lore.again != null && lore.again.Length > 0)
        {
            introDone = true;
            current = lore.again[againIndex % lore.again.Length];
            againIndex++;
        }
        else return;

        blipCount = 0;
        bubble.Show(current, 34f, OnChar);
    }

    private void OnChar(char c)
    {
        if (c == ' ' || c == '.' || c == ',') return;
        if (blipCount++ % 2 == 0) GtsSfx.Blip(lore.pitch, lore.voice);
    }
}
