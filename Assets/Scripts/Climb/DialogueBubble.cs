using System.Collections.Generic;
using UnityEngine;

// A speech bubble that follows something in the world, with a typewriter effect.
// v9: drawn on screen with the same font as the HUD (crisp at any window size or fullscreen) instead of
// the world-space pixel font, and bubbles never draw on top of each other: if two would overlap, the
// later one is pushed up above the first. Thought bubbles (the rock's own) are blue with "thinking" dots.
public class DialogueBubble : MonoBehaviour
{
    public const int MaxChars = 26;   // kept for older code

    private string speaker;
    private string message = "";
    private int totalChars;
    private float shown;
    private float charsPerSecond = 32f;
    private System.Action<char> onChar;
    private float pop;
    private bool visible;
    private Color backColor = new Color(0.98f, 0.96f, 0.9f, 0.97f);
    private Color textColor = new Color(0.12f, 0.1f, 0.16f);
    private bool thought;

    public bool Typing => visible && shown < totalChars;
    public bool Visible => visible;
    public bool IsThought => thought;

    public static readonly List<DialogueBubble> All = new List<DialogueBubble>();

    private static GUIStyle textStyle, nameStyle;

    public static DialogueBubble Create(Transform parent, Sprite bubble, Sprite tailSprite, Texture2D font, string speaker)
    {
        var go = new GameObject("Dialogue Bubble");
        go.transform.SetParent(parent, false);
        var b = go.AddComponent<DialogueBubble>();
        b.speaker = speaker;
        return b;
    }

    private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    private void OnDisable() { All.Remove(this); }

    public void SetColors(Color back, Color text)
    {
        backColor = back;
        textColor = text;
        thought = true;
    }

    public void Show(string msg, float cps, System.Action<char> charCallback)
    {
        message = msg ?? "";
        totalChars = message.Length;
        shown = 0f;
        charsPerSecond = cps;
        onChar = charCallback;
        pop = 0f;
        visible = true;
    }

    public void Hide() => visible = false;

    public void Finish() => shown = totalChars;

    private void Update()
    {
        if (!visible) return;
        pop = Mathf.Min(1f, pop + Time.deltaTime * 8f);
        if (shown < totalChars)
        {
            int before = Mathf.FloorToInt(shown);
            shown = Mathf.Min(totalChars, shown + charsPerSecond * Time.deltaTime);
            int after = Mathf.FloorToInt(shown);
            if (after != before && onChar != null) onChar(message[Mathf.Clamp(after - 1, 0, message.Length - 1)]);
        }
    }

    private static int drawnFrame = -1;

    // v10: dialogue no longer floats over the play area. Whoever is talking (closest first) and the rock's
    // own thought are shown in one strip at the TOP of the screen; a small marker over the speaker's head
    // shows who it is.
    // v12: in the climb, ClimbGame draws the dialogue as part of its top-right column (dialogue, thoughts,
    // death notes all stack there, nothing overlaps). Elsewhere a bubble draws the column itself.
    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || drawnFrame == Time.frameCount) return;
        if (ClimbGame.Instance != null) return;
        drawnFrame = Time.frameCount;
        GUI.depth = 10;
        float s = Mathf.Clamp(Screen.height / 1080f, 0.8f, 2f);
        float w = Mathf.Round(Mathf.Min(560f * s, Screen.width * 0.36f));
        DrawColumn(Mathf.Round(Screen.width - w - 10f * s), Mathf.Round(8f * s), w, s);
    }

    // draws the closest speaker + the rock's thought at (x, y), w wide; returns the y below them
    public static float DrawColumn(float x, float y, float w, float s)
    {
        Camera cam = Camera.main;
        Vector3 focus = ClimbGame.PlayerTransform != null ? ClimbGame.PlayerTransform.position : (cam != null ? cam.transform.position : Vector3.zero);
        var list = new List<DialogueBubble>();
        foreach (var b in All) if (b != null && b.visible) list.Add(b);
        if (list.Count == 0) return y;
        list.Sort((p1, p2) =>
        {
            if (p1.thought != p2.thought) return p1.thought ? 1 : -1;
            return Vector2.Distance(p1.transform.position, focus).CompareTo(Vector2.Distance(p2.transform.position, focus));
        });
        var show = new List<DialogueBubble>();
        foreach (var b in list)
        {
            if (!b.thought && show.Exists(o => !o.thought)) continue;
            if (b.thought && show.Exists(o => o.thought)) continue;
            show.Add(b);
        }
        if (textStyle == null)
        {
            textStyle = new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.UpperLeft, richText = false };
            nameStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
        }
        textStyle.font = GtsFonts.Ui;
        nameStyle.font = GtsFonts.Ui;
        textStyle.fontSize = Mathf.RoundToInt(20f * s);
        nameStyle.fontSize = Mathf.RoundToInt(16f * s);
        textStyle.fontStyle = FontStyle.Normal;
        float pad = Mathf.Round(10f * s);

        foreach (var b in show)
        {
            string who = b.thought ? "(thinking)" : (string.IsNullOrEmpty(b.speaker) ? "" : b.speaker);
            var content = new GUIContent(b.message);
            float tw = Mathf.Round(w - pad * 2.4f);
            float th = Mathf.Ceil(textStyle.CalcHeight(content, tw));
            float nh = who.Length > 0 ? Mathf.Round(nameStyle.fontSize * 1.35f) : 0f;
            float h = Mathf.Round(th + nh + pad * 1.4f);
            float k = Mathf.Lerp(0.6f, 1f, b.pop);
            Rect r = new Rect(x, y, w, h);
            Box(r, new Color(0.05f, 0.04f, 0.09f, 0.66f * k));
            Box(new Rect(r.x, r.y, Mathf.Round(3f * s), r.height), b.thought ? new Color(0.55f, 0.75f, 1f, 0.9f * k) : new Color(1f, 0.8f, 0.35f, 0.9f * k));
            if (who.Length > 0)
            {
                nameStyle.normal.textColor = b.thought ? new Color(0.6f, 0.8f, 1f, k) : new Color(1f, 0.85f, 0.4f, k);
                GUI.Label(new Rect(Mathf.Round(r.x + pad * 1.4f), Mathf.Round(r.y + pad * 0.5f), w, nh), who, nameStyle);
            }
            int n = Mathf.Clamp(Mathf.FloorToInt(b.shown), 0, b.message.Length);
            textStyle.normal.textColor = b.thought ? new Color(0.82f, 0.9f, 1f, k) : new Color(0.97f, 0.95f, 0.9f, k);
            GUI.Label(new Rect(Mathf.Round(r.x + pad * 1.4f), Mathf.Round(r.y + pad * 0.5f + nh), tw, th + 4f), b.message.Substring(0, n), textStyle);
            y += h + Mathf.Round(6f * s);

            // who's talking: a small marker over their head
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(b.transform.position);
                if (sp.z > 0f && sp.x > 0f && sp.x < Screen.width && sp.y > 0f && sp.y < Screen.height)
                {
                    float m = Mathf.Round(8f * s);
                    float bob = Mathf.Round(Mathf.Sin(Time.time * 6f) * 2f * s);
                    Color mc = b.thought ? new Color(0.6f, 0.8f, 1f, 0.95f) : new Color(1f, 0.85f, 0.4f, 0.95f);
                    float mx = Mathf.Round(sp.x - m / 2f), my = Mathf.Round(Screen.height - sp.y - m - bob);
                    Box(new Rect(mx - 1f, my - 1f, m + 2f, m + 2f), new Color(0f, 0f, 0f, 0.5f));
                    Box(new Rect(mx, my, m, m), mc);
                }
            }
        }
        return y;
    }

    private static void Box(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
