using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The rock's own thoughts: a soft blue bubble over its head (memories, the start, the ending).
// No cutscenes - the story comes back to him a piece at a time while he climbs.
public class PlayerThoughts : MonoBehaviour
{
    public static PlayerThoughts Instance { get; private set; }
    public Sprite bubbleSprite, tailSprite;
    public Texture2D fontAtlas;
    public Vector2 offset = new Vector2(0f, 0.95f);
    public float charsPerSecond = 26f;

    private DialogueBubble bubble;
    private readonly Queue<string> queue = new Queue<string>();
    private float hideAt = -1f;
    public bool Busy => queue.Count > 0 || (bubble != null && bubble.Visible);
    public bool Showing => bubble != null && bubble.Visible;
    public bool waitForNpcs = true;

    // v9: a thought waits until nobody nearby is mid-sentence, so bubbles never cut into each other
    private bool NpcTalkingNear()
    {
        if (!waitForNpcs) return false;
        foreach (DialogueBubble b in DialogueBubble.All)
            if (b != null && b != bubble && b.Visible && !b.IsThought && Vector2.Distance(b.transform.position, transform.position) < 9f)
                return true;
        return false;
    }

    private void Awake()
    {
        Instance = this;
        bubble = DialogueBubble.Create(transform, bubbleSprite, tailSprite, fontAtlas, "");
        bubble.SetColors(new Color(0.78f, 0.86f, 1f, 0.95f), new Color(0.12f, 0.14f, 0.3f));
    }

    public void Think(string text)
    {
        queue.Enqueue(text);
    }

    public IEnumerator ThinkAndWait(string text)
    {
        Think(text);
        while (Busy) yield return null;
    }

    private void LateUpdate()
    {
        if (bubble == null) return;
        // keep the bubble upright above the head, even while the rock is rolling
        bubble.transform.position = transform.position + (Vector3)offset;
        bubble.transform.rotation = Quaternion.identity;

        if (bubble.Visible)
        {
            if (!bubble.Typing && hideAt < 0f) hideAt = Time.time + 2.4f;
            if (hideAt > 0f && Time.time >= hideAt)
            {
                bubble.Hide();
                hideAt = -1f;
            }
        }
        else if (queue.Count > 0 && !NpcTalkingNear())
        {
            bubble.Show(queue.Dequeue(), charsPerSecond, null);
            hideAt = -1f;
        }
    }
}
