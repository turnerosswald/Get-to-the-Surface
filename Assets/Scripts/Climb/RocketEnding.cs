using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Runs the team's asteroid-dodging rocket game as the finale. Survive long enough and the Earth
// shrinks away below you: the Icarus ending (gravity stops bringing you back). Crash and retry.
public class RocketEnding : MonoBehaviour
{
    public ShipHealth ship;
    public AsteroidSpawner2D spawner;
    public Transform earth;
    public BlackHoleEnding blackHole;     // v9: the Earth is swallowed before the closing lines
    private float endStart = -1f;
    public float surviveSeconds = 40f;
    public string titleScene = "TitleScreen";

    private float startTime;
    private float earthScale0;
    private Vector3 earthPos0;
    private bool won;
    private float wonAt;
    private float fade = 1f;

    private static string[] EndLines => ClimbGame.MemoriesFound >= ClimbGame.MemoriesTotal
        ? new[] { "The dark took everything you came from.", "You forgave them anyway.", "Flint's asleep in your lap. You keep going." }
        : new[] { "The dark took everything you came from.", "Nobody down there was waiting for you.", "You keep going anyway." };

    private void Start()
    {
        startTime = Time.time;
        if (earth != null) { earthScale0 = earth.localScale.x; earthPos0 = earth.position; }
    }

    private void Update()
    {
        float t = Time.time - startTime;
        fade = Mathf.MoveTowards(fade, 0f, Time.deltaTime * 1.2f);

        if (earth != null && !won)
        {
            float k = Mathf.Clamp01(t / (surviveSeconds + 10f));
            earth.localScale = Vector3.one * earthScale0 * Mathf.Lerp(1f, 0.25f, k);
            Camera cam = Camera.main;
            if (cam != null)
                earth.position = new Vector3(earthPos0.x, cam.transform.position.y - cam.orthographicSize * Mathf.Lerp(0.9f, 1.05f, k), 0f);
        }

        if (ship != null && ship.IsDead)
        {
            if (spawner != null) spawner.enabled = false;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        if (!won && t >= surviveSeconds)
        {
            won = true;
            wonAt = Time.time;
            if (spawner != null) spawner.enabled = false;
            if (ship != null) ship.enabled = false;   // stop the fuel drain
            foreach (AsteroidCleanup2D a in FindObjectsByType<AsteroidCleanup2D>(FindObjectsInactive.Exclude))
                Destroy(a.gameObject);
            if (blackHole != null) blackHole.Play();
        }
        if (won && endStart < 0f && (blackHole == null || blackHole.Done)) endStart = Time.time;

        if (won && endStart > 0f && Time.time - endStart > 6f && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (Application.CanStreamedLevelBeLoaded(titleScene)) SceneManager.LoadScene(titleScene);
        }
    }

    private void OnGUI()
    {
        var big = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        var mid = new GUIStyle(big) { fontSize = 22 };
        var small = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
        GtsFonts.Apply(big, mid, small);
        float t = Time.time - startTime;

        if (!won && (ship == null || !ship.IsDead))
        {
            float left = Mathf.Max(0f, surviveSeconds - t);
            ClimbGame.Outlined(new Rect(16, Screen.height - 40, 600, 30), $"Escape velocity in {left:0}s   A/D to steer", small, Color.white);
            if (t < 3f) ClimbGame.Outlined(new Rect(0, Screen.height * 0.3f, Screen.width, 50), "Dodge the debris!", big, new Color(1f, 0.9f, 0.4f, 1f - t / 3f));
        }

        if (ship != null && ship.IsDead)
        {
            ClimbGame.Outlined(new Rect(0, Screen.height * 0.35f, Screen.width, 50), "The rocket broke apart.", big, Color.white);
            ClimbGame.Outlined(new Rect(0, Screen.height * 0.35f + 56, Screen.width, 30), "Press Space to try again", mid, new Color(1f, 1f, 1f, 0.85f));
        }

        if (won && endStart > 0f)
        {
            float e = Time.time - endStart;
            for (int i = 0; i < EndLines.Length; i++)
            {
                float a = Mathf.Clamp01((e - i * 1.6f) / 1.2f);
                ClimbGame.Outlined(new Rect(0, Screen.height * 0.2f + i * 44, Screen.width, 40), EndLines[i], mid, new Color(1f, 1f, 1f, a));
            }
            float s = Mathf.Clamp01((e - 5f) / 1.5f);
            if (s > 0f)
            {
                // v8: two short lines, sized to the screen, so nothing gets cut off
                string stats1 = $"Climb time  {Mathf.FloorToInt(ClimbGame.ClimbSeconds / 60f)}:{Mathf.FloorToInt(ClimbGame.ClimbSeconds % 60f):00}      " +
                                $"Falls  {ClimbGame.Falls}      Biggest fall  {ClimbGame.BiggestFallMeters:0} m";
                string stats2 = $"Deaths  {ClimbGame.Deaths}      Memories  {ClimbGame.MemoriesFound}/{ClimbGame.MemoriesTotal}      " +
                                (ClimbGame.FoundLab ? "Secret lab  found" : "Secret lab  ???");
                var statStyle = new GUIStyle(mid) { fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height / 1080f, 0.7f, 1.5f) * 20f), wordWrap = true };
                float sw = Mathf.Min(Screen.width - 40f, 1000f);
                float sx0 = (Screen.width - sw) / 2f;
                float y0 = Screen.height * 0.52f;
                float lh = statStyle.fontSize * 1.6f;
                Color oc = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.45f * s);
                GUI.DrawTexture(new Rect(sx0, y0 - 6f, sw, lh * 2f + 12f), Texture2D.whiteTexture);
                GUI.color = oc;
                ClimbGame.Outlined(new Rect(sx0, y0, sw, lh), stats1, statStyle, new Color(1f, 0.9f, 0.4f, s));
                ClimbGame.Outlined(new Rect(sx0, y0 + lh, sw, lh), stats2, statStyle, new Color(1f, 0.9f, 0.4f, s));
                ClimbGame.Outlined(new Rect(0, y0 + lh * 2f + 30f, Screen.width, 50), "GET TO THE SURFACE", big, new Color(1f, 1f, 1f, s));
                ClimbGame.Outlined(new Rect(0, y0 + lh * 2f + 80f, Screen.width, 30), "Thanks for playing  -  press Space", mid, new Color(1f, 1f, 1f, s * 0.8f));
            }
        }

        if (fade > 0.001f)
        {
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, fade);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
