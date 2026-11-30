using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Esc menu: audio, assist options and a "how to play" page. Pauses the game while open.
// One per scene (the builders add it); settings persist between runs via GtsSettings.
public class SettingsMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    public string titleScene = "TitleScreen";
    public bool inClimb = true;

    private int tab;
    private GUIStyle h1, label, button, sel, box, body;
    private static readonly string[] AimNames = { "Off", "Aim line", "Full arc", "Auto" };
    private static readonly string[] ChargeNames = { "Slow", "Normal", "Fast" };
    private static readonly string[] SpeedNames = { "100%", "85%", "70%" };

    private void Start()
    {
        IsOpen = false;
        GtsSettings.Apply();
    }

    private void OnDestroy()
    {
        if (IsOpen) { IsOpen = false; Time.timeScale = GtsSettings.GameSpeedScale; }
    }

    private void Update()
    {
        var kb = Keyboard.current;
        bool busy = !IsOpen && ClimbGame.Instance != null && (ClimbGame.Instance.InStory || ClimbGame.Instance.Reading);
        if (kb != null && kb.escapeKey.wasPressedThisFrame && !busy) Toggle();   // Esc closes story cards / readers first
    }

    public void Toggle()
    {
        IsOpen = !IsOpen;
        Time.timeScale = IsOpen ? 0f : GtsSettings.GameSpeedScale;
        GtsSfx.Snap();
    }

    // v11: no GUI.matrix scaling any more (it stretched the text bitmaps and made them blurry) - the fonts
    // and the layout are sized for the screen instead, so text is rendered at its real pixel size.
    private float k = 1f;
    private Vector2 scroll;

    private void Styles()
    {
        k = Mathf.Max(0.8f, Screen.height / 720f);
        if (h1 != null)
        {
            GtsFonts.Apply(h1, label, body, button, sel);
            h1.fontSize = Mathf.RoundToInt(30 * k);
            label.fontSize = Mathf.RoundToInt(18 * k);
            body.fontSize = Mathf.RoundToInt(17 * k);
            button.fontSize = Mathf.RoundToInt(16 * k);
            sel.fontSize = button.fontSize;
            return;
        }
        h1 = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        h1.normal.textColor = new Color(1f, 0.85f, 0.4f);
        label = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
        label.normal.textColor = Color.white;
        body = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
        body.normal.textColor = new Color(0.92f, 0.95f, 1f);
        button = new GUIStyle(GUI.skin.button) { fontSize = 16 };
        sel = new GUIStyle(button) { fontStyle = FontStyle.Bold };
        sel.normal.textColor = new Color(0.25f, 0.95f, 1f);
        sel.hover.textColor = sel.normal.textColor;
        box = new GUIStyle(GUI.skin.box);
    }

    private void OnGUI()
    {
        if (!IsOpen)
        {
            if (!inClimb)
            {
                Styles();
                var rs = new GUIStyle(label) { alignment = TextAnchor.UpperRight, fontSize = Mathf.RoundToInt(13 * Mathf.Clamp(Screen.height / 1080f, 0.7f, 1.6f)) };
                ClimbGame.Outlined(new Rect(Screen.width - 216, 10, 200, 24), "Esc = settings", rs, new Color(1f, 1f, 1f, 0.55f));
            }
            return;
        }
        Styles();
        Styles();
        float w = Screen.width, hgt = Screen.height;

        Color c = GUI.color;
        GUI.color = new Color(0f, 0f, 0.05f, 0.75f);
        GUI.DrawTexture(new Rect(0, 0, w, hgt), Texture2D.whiteTexture);
        GUI.color = c;

        Rect panel = new Rect(Mathf.Round(w / 2 - 330 * k), Mathf.Round(60 * k), Mathf.Round(660 * k), Mathf.Round(600 * k));
        GUI.Box(panel, GUIContent.none, box);
        GUILayout.BeginArea(new Rect(panel.x + 24 * k, panel.y + 12 * k, panel.width - 48 * k, panel.height - 24 * k));
        GUILayout.Label("PAUSED", h1);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Settings", tab == 0 ? sel : button, GUILayout.Height(30f * k))) tab = 0;
        if (GUILayout.Button("How to play", tab == 1 ? sel : button, GUILayout.Height(30f * k))) tab = 1;
        if (GUILayout.Button("Your runs", tab == 2 ? sel : button, GUILayout.Height(30f * k))) tab = 2;
        GUILayout.EndHorizontal();
        GUILayout.Space(10f * k);

        scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
        if (tab == 0) SettingsTab();
        else if (tab == 1) HelpTab();
        else RunsTab();
        GUILayout.EndScrollView();

        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Resume (Esc)", button, GUILayout.Height(34f * k))) Toggle();
        if (inClimb && GUILayout.Button("Quit to title", button, GUILayout.Height(34f * k)))
        {
            Toggle();
            if (Application.CanStreamedLevelBeLoaded(titleScene)) SceneManager.LoadScene(titleScene);
        }
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    private static readonly string[] ArmNames = { "1", "2", "3", "Unlimited" };
    private static readonly string[] RespawnNames = { "Bottom of the Core", "Last ledge", "Start of layer" };

    private void SettingsTab()
    {
        GtsSettings.MasterVolume = Slider("Master volume", GtsSettings.MasterVolume);
        GtsSettings.SfxVolume = Slider("Sound effects", GtsSettings.SfxVolume);
        GtsSettings.MusicVolume = Slider("Music", GtsSettings.MusicVolume);
        GtsSettings.AmbienceVolume = Slider("Ambience", GtsSettings.AmbienceVolume);
        GUILayout.Space(8f * k);
        GUILayout.Label("COMFORT", label);
        GtsSettings.Trajectory = Choice("Aim help", AimNames, GtsSettings.Trajectory);
        GtsSettings.ScreenShake = Toggle("Screen shake", GtsSettings.ScreenShake);
        GtsSettings.ShowHints = Toggle("Show control hints", GtsSettings.ShowHints);
        GUILayout.Space(8f * k);
        // v12: the first run is played as intended - these unlock once you've beaten the game
        bool open = GtsSettings.Unlocked;
        GUILayout.Label(open ? "ASSISTS & CHECKPOINTS" : "ASSISTS & CHECKPOINTS  -  beat the game once to unlock", label);
        bool was = GUI.enabled;
        GUI.enabled = open;
        int armThrows = Choice("Arm throws per jump", ArmNames, GtsSettings.ArmThrows);
        int charge = Choice("Charge speed", ChargeNames, GtsSettings.ChargeSpeed);
        int speed = Choice("Game speed", SpeedNames, GtsSettings.GameSpeed);
        int respawn = Choice("After a death", RespawnNames, GtsSettings.Respawn);
        bool cling = Toggle("Sticky limbs (easier)", GtsSettings.LimbsCling);
        GUI.enabled = was;
        if (open)
        {
            GtsSettings.ArmThrows = armThrows;
            GtsSettings.ChargeSpeed = charge;
            GtsSettings.GameSpeed = speed;
            GtsSettings.Respawn = respawn;
            GtsSettings.LimbsCling = cling;
        }
        GUILayout.Space(6f * k);
        if (GUILayout.Button("Reset to defaults", button, GUILayout.Width(200f * k), GUILayout.Height(28f * k))) GtsSettings.ResetAll();
    }

    private void RunsTab()
    {
        var d = PlayerStats.Data;
        string Row(string a, string b) => a + ":   " + b;
        GUILayout.Label("YOUR RUNS (saved on this computer)", label);
        GUILayout.Label(
            Row("Climbs started", d.runsStarted.ToString()) + "\n" +
            Row("Climbs finished", d.runsFinished.ToString()) + "\n" +
            Row("Best time", PlayerStats.Format(d.bestSeconds)) + "\n" +
            Row("Time played", PlayerStats.Format(d.totalSeconds)) + "\n" +
            Row("Falls (all runs)", d.totalFalls.ToString()) + "\n" +
            Row("Deaths (all runs)", d.totalDeaths.ToString()), body);
        GUILayout.Space(8f * k);
        GUILayout.Label("RECENT", label);
        int shown = 0;
        for (int i = d.runs.Count - 1; i >= 0 && shown < 6; i--, shown++)
        {
            var r = d.runs[i];
            string when = r.startedUtc != null && r.startedUtc.Length >= 10 ? r.startedUtc.Substring(0, 10) : "";
            GUILayout.Label($"{when}   {(r.finished ? "FINISHED" : "unfinished")}   {PlayerStats.Format(r.seconds)}   " +
                            $"{r.falls} falls   {r.deaths} deaths   {r.bestHeightMeters:0} m   memories {r.memories}/7", body);
        }
        if (d.runs.Count == 0) GUILayout.Label("No runs yet.", body);
    }

    private void HelpTab()
    {
        GUILayout.Label(
            "Your rock can't walk. It throws its limbs, then pulls itself after them with its magnet.\n\n" +
            "1. Press 1 to throw both ARMS, or 2 to throw ALL FOUR limbs.\n" +
            "   All four pulls 1.5x harder - but with no legs your round underside ROLLS, so don't wait too long.\n" +
            "2. Hold SPACE to charge and point the MOUSE. Let go to throw. A longer charge throws further.\n" +
            "3. The limbs fly, land on ledges and slide down walls. YOU pick the moment:\n" +
            "     SPACE again  = magnet: you get yanked toward where the limbs are right now.\n" +
            "     R / right-click = take the limbs back with no yank.\n" +
            "   The further away they are, the harder the yank. Limbs out of range come back on their own.\n\n" +
            "Each jump you get 2 ARM throws: charge the first one; in the air just TAP Space and the second one has the same power. " +
            "Or ONE all-four throw: its charge swings up and down, so let go at the top. They refill when you land. " +
            "Underwater you can throw as much as you like - but you can't breathe. Watch the bubbles.\n\n" +
            "Spiked ledges, falling icicles and running out of air are deadly. Everything else is just a fall.\n" +
            "ENTER talks to whoever you're next to (again and again - they always have more to say), pulls levers and reads things.\n" +
            "Lava kills: the Core's walls, the pools, the drips, the lake. Down there your rock slowly heats up and starts to melt.\n" +
            "S looks down.  E skips dialogue.  H hides the HUD.  Gravity grows as you climb away from the core.\n\n" +
            "Your first climb is the real thing: every death sends you back to the bottom of the Core, and the assists are locked. " +
            "Beat the game once to unlock checkpoints and the rest.",
            body);
    }

    private float Slider(string name, float v)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(name, label, GUILayout.Width(200f * k));
        float nv = GUILayout.HorizontalSlider(v, 0f, 1f, GUILayout.Width(300f * k));
        GUILayout.Label(Mathf.RoundToInt(nv * 100) + "%", label, GUILayout.Width(60f * k));
        GUILayout.EndHorizontal();
        return Mathf.Approximately(nv, v) ? v : nv;
    }

    private int Choice(string name, string[] options, int v)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(name, label, GUILayout.Width(200f * k));
        for (int i = 0; i < options.Length; i++)
            if (GUILayout.Button(options[i], i == v ? sel : button, GUILayout.Height(26f * k))) v = i;
        GUILayout.EndHorizontal();
        return v;
    }

    // v7: shown as Off / On buttons (the old checkbox had no visible box in this skin)
    private static readonly string[] OffOn = { "Off", "On" };
    private bool Toggle(string name, bool v) => Choice(name, OffOn, v ? 1 : 0) == 1;
}
