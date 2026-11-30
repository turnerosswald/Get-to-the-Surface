using UnityEngine;

// v12: one crisp UI font for all on-screen text (HUD, dialogue, menus). Uses the computer's own UI font
// (Segoe UI on Windows, Helvetica on macOS, ...) which is hinted for the screen, at exactly the pixel size
// each style asks for - no scaling, so it stays sharp at any resolution and in fullscreen.
public static class GtsFonts
{
    private static Font ui;
    private static bool tried;

    public static Font Ui
    {
        get
        {
            if (!tried)
            {
                tried = true;
                try
                {
                    ui = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Helvetica Neue", "Helvetica", "Tahoma", "Arial", "Liberation Sans", "DejaVu Sans" }, 20);
                }
                catch { ui = null; }
            }
            return ui;   // null = Unity's built-in font
        }
    }

    public static void Apply(params GUIStyle[] styles)
    {
        Font f = Ui;
        if (f == null) return;
        foreach (var s in styles) if (s != null) s.font = f;
    }
}
