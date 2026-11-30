using System.Collections.Generic;
using UnityEngine;

// World-space pixel text built from the PixelFont atlas (16 x 6 grid of 6x12 monospace glyphs,
// ASCII 32..126). One SpriteRenderer per visible character, pooled.
public class PixelText : MonoBehaviour
{
    public Texture2D atlas;
    [Tooltip("Pixels per unit for the glyphs. 32 matches the Rock Elemental's pixel size.")]
    public float pixelsPerUnit = 32f;
    public Color color = Color.white;
    public int sortingOrder = 210;

    public const int CellW = 6, CellH = 12, Cols = 16;

    private static readonly Dictionary<Texture2D, Sprite[]> glyphCache = new Dictionary<Texture2D, Sprite[]>();
    private readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
    private int used;

    public float LineHeight => (CellH + 1) / pixelsPerUnit;
    public float CharWidth => CellW / pixelsPerUnit;

    private Sprite[] Glyphs()
    {
        if (atlas == null) return null;
        if (glyphCache.TryGetValue(atlas, out Sprite[] g) && g != null && g.Length == 95 && g[0] != null) return g;
        g = new Sprite[95];
        int rows = atlas.height / CellH;
        for (int i = 0; i < 95; i++)
        {
            int cx = i % Cols;
            int cy = i / Cols;
            if (cy >= rows) break;
            var rect = new Rect(cx * CellW, atlas.height - (cy + 1) * CellH, CellW, CellH);
            g[i] = Sprite.Create(atlas, rect, new Vector2(0f, 1f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
            g[i].name = "glyph_" + (char)(32 + i);
        }
        glyphCache[atlas] = g;
        return g;
    }

    // Lays out pre-wrapped lines. Top-left of the first line sits at this transform's position.
    // visibleChars < 0 shows everything (used for the typewriter effect).
    public void SetLines(IList<string> lines, int visibleChars = -1)
    {
        Sprite[] g = Glyphs();
        used = 0;
        if (g != null)
        {
            int shown = 0;
            for (int l = 0; l < lines.Count; l++)
            {
                string s = lines[l];
                for (int c = 0; c < s.Length; c++)
                {
                    if (visibleChars >= 0 && shown >= visibleChars) break;
                    shown++;
                    int code = s[c] - 32;
                    if (code <= 0 || code >= 95) continue;
                    SpriteRenderer sr = Next();
                    sr.sprite = g[code];
                    sr.color = color;
                    sr.sortingOrder = sortingOrder;
                    sr.transform.localPosition = new Vector3(c * CharWidth, -l * LineHeight, 0f);
                }
            }
        }
        for (int i = used; i < pool.Count; i++) pool[i].enabled = false;
    }

    private SpriteRenderer Next()
    {
        if (used < pool.Count)
        {
            SpriteRenderer r = pool[used++];
            r.enabled = true;
            return r;
        }
        var go = new GameObject("g");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        pool.Add(sr);
        used++;
        return sr;
    }

    // Greedy word wrap to a fixed number of characters per line.
    public static List<string> Wrap(string text, int maxChars)
    {
        var lines = new List<string>();
        foreach (string para in text.Split('\n'))
        {
            string line = "";
            foreach (string word in para.Split(' '))
            {
                if (line.Length == 0) line = word;
                else if (line.Length + 1 + word.Length <= maxChars) line += " " + word;
                else { lines.Add(line); line = word; }
                while (line.Length > maxChars)
                {
                    lines.Add(line.Substring(0, maxChars));
                    line = line.Substring(maxChars);
                }
            }
            lines.Add(line);
        }
        return lines;
    }
}
