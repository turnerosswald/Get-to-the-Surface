using UnityEngine;
using UnityEngine.SceneManagement;

// Music: the GTTS theme loops through the title screen and the climb; the outro plays once when the
// ending starts and carries on through the launch into the end screen. Creates itself at startup and
// survives scene loads (nothing to place in a scene). Clips live in GTS Climb/Resources/Music.
public class GtsMusic : MonoBehaviour
{
    private const string ThemePath = "Music/GTTS_Theme_Loop";
    private const string OutroPath = "Music/GTTS_Outro";
    private const float ThemeLevel = 0.7f;     // the theme sits under the ambience and sound effects
    private const float OutroLevel = 0.9f;

    private static GtsMusic instance;
    private AudioSource theme, outro;
    private float themeTarget = 1f;
    private bool outroCarries;                 // the outro survives the next scene load (climb -> rocket scene)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("GTS Music");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GtsMusic>();
    }

    public static void PlayOutro()
    {
        if (instance == null) Boot();
        instance.StartOutro();
    }

    private void Awake()
    {
        theme = Make(Resources.Load<AudioClip>(ThemePath), true);
        outro = Make(Resources.Load<AudioClip>(OutroPath), false);
        if (theme.clip == null) Debug.LogWarning("GtsMusic: missing Resources/" + ThemePath);
        if (outro.clip == null) Debug.LogWarning("GtsMusic: missing Resources/" + OutroPath);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    private void Start()
    {
        if (theme.clip != null) { theme.volume = 0f; theme.Play(); }
    }

    private AudioSource Make(AudioClip clip, bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = loop;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.priority = 0;
        s.ignoreListenerPause = true;
        return s;
    }

    private void StartOutro()
    {
        if (outro.clip == null || outro.isPlaying) return;
        themeTarget = 0f;
        outro.volume = OutroLevel * GtsSettings.MusicVolume;
        outro.Play();
        outroCarries = true;
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        if (outroCarries) { outroCarries = false; return; }    // climb -> end screen: let the outro finish
        // any other load (title, a new climb, quit to title): back to the theme, from the top
        if (outro.isPlaying) outro.Stop();
        themeTarget = 1f;
        if (theme.clip != null && !theme.isPlaying) { theme.volume = 0f; theme.time = 0f; theme.Play(); }
    }

    private void Update()
    {
        float music = GtsSettings.MusicVolume;
        // fade the theme in (slowly) or out (over ~1.5 s for the ending)
        float rate = themeTarget > 0f ? 0.35f : 0.7f;
        theme.volume = Mathf.MoveTowards(theme.volume, themeTarget * ThemeLevel * music, Time.unscaledDeltaTime * rate);
        if (themeTarget <= 0f && theme.volume <= 0f && theme.isPlaying) theme.Pause();
        if (outro.isPlaying) outro.volume = OutroLevel * music;
    }
}
