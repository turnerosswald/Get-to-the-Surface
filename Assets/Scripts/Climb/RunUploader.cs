using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// v12: optional online run tracking with Supabase (see GTS Climb/SUPABASE_SETUP.md).
// Put a file at Assets/Resources/SupabaseConfig.json:
//   { "enabled": true, "url": "https://YOUR-PROJECT.supabase.co", "anonKey": "YOUR-ANON-KEY", "table": "runs" }
// Without that file (or with "enabled": false) nothing is ever sent. Failures are ignored quietly - the run is
// always saved locally first.
public class RunUploader : MonoBehaviour
{
    [System.Serializable]
    private class Config { public bool enabled; public string url; public string anonKey; public string table = "runs"; }

    [System.Serializable]
    private class Row
    {
        public string player_id, run_id, started_at, game_version;
        public float seconds, best_height_m, biggest_fall_m;
        public int falls, deaths, memories;
        public bool found_lab, finished, first_run_rules;
    }

    private static Config config;
    private static bool loaded;
    private static RunUploader runner;

    private static Config Cfg
    {
        get
        {
            if (loaded) return config;
            loaded = true;
            Application.quitting += () => quitting = true;
            var ta = Resources.Load<TextAsset>("SupabaseConfig");
            if (ta != null)
            {
                try { config = JsonUtility.FromJson<Config>(ta.text); } catch { config = null; }
            }
            return config;
        }
    }

    private static bool quitting;
    public static void Init() { var _ = Cfg; }   // reads the config and starts listening for the game closing

    public static void Send(string playerId, PlayerStats.Run run)
    {
        if (quitting) return;
        var c = Cfg;
        if (c == null || !c.enabled || string.IsNullOrEmpty(c.url) || string.IsNullOrEmpty(c.anonKey) || run == null) return;
        var row = new Row
        {
            player_id = playerId, run_id = run.id, started_at = run.startedUtc, game_version = run.gameVersion,
            seconds = run.seconds, best_height_m = run.bestHeightMeters, biggest_fall_m = run.biggestFallMeters,
            falls = run.falls, deaths = run.deaths, memories = run.memories,
            found_lab = run.foundLab, finished = run.finished, first_run_rules = run.firstRunRules,
        };
        if (runner == null)
        {
            var go = new GameObject("Run Uploader");
            DontDestroyOnLoad(go);
            runner = go.AddComponent<RunUploader>();
        }
        runner.StartCoroutine(Post(c, JsonUtility.ToJson(row)));
    }

    private static IEnumerator Post(Config c, string json)
    {
        string endpoint = c.url.TrimEnd('/') + "/rest/v1/" + (string.IsNullOrEmpty(c.table) ? "runs" : c.table);
        using (var req = new UnityWebRequest(endpoint, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("apikey", c.anonKey);
            req.SetRequestHeader("Authorization", "Bearer " + c.anonKey);
            req.SetRequestHeader("Prefer", "return=minimal");
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
                Debug.Log("GTS: run upload skipped (" + req.responseCode + " " + req.error + ")");
        }
    }
}
