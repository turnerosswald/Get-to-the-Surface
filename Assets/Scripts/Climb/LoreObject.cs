using UnityEngine;

// Something you can read with Enter: the rune tablet in the ruins, Dr. Marrow's terminal in the lab.
// Opens a panel (ClimbGame.ShowReader) with a title, text pages and an optional picture.
public class LoreObject : Interactable
{
    public string title = "Old tablet";
    [TextArea] public string[] pages;
    public Texture2D picture;
    public Sprite[] glowFrames;         // optional glow that pulses until you've read it
    private SpriteRenderer glow;
    private bool read;

    protected override void Awake()
    {
        base.Awake();
        if (glowFrames != null && glowFrames.Length > 0)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(transform, false);
            glow = go.AddComponent<SpriteRenderer>();
            glow.sortingOrder = (sr != null ? sr.sortingOrder : 0) + 1;
        }
    }

    protected override void Update()
    {
        base.Update();
        if (glow != null)
        {
            glow.sprite = glowFrames[(int)(Time.time * 4f) % glowFrames.Length];
            glow.color = new Color(1f, 1f, 1f, read ? 0.25f : 1f);
        }
    }

    protected override void Use()
    {
        read = true;
        GtsSfx.Secret();
        if (ClimbGame.Instance != null) ClimbGame.Instance.ShowReader(title, pages, picture);
    }
}
