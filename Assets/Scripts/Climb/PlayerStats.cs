using System.Collections.Generic;
using System.IO;
using UnityEngine;

// v12: the player's own little database - every run, with its time, falls, deaths, memories and so on.
// Saved as JSON on this computer (Application.persistentDataPath/gts_runs.json) and, if a Supabase project
// is configured (Resources/SupabaseConfig.json), every finished or abandoned run is also sent there
// (RunUploader). The player is identified only by a random id made on first launch - no names, no emails.
public static class PlayerStats
{
    [System.Serializable]
    public class Run
    {
        public string id;
        public string startedUtc;
        public float seconds;
        public int falls;
        public int deaths;
        public int memories;
        public bool foundLab;
        public bool finished;
        public float bestHeightMeters;
        public float biggestFallMeters;
        public bool firstRunRules;      // played with the locked first-run settings
        public string gameVersion;
    }

    [System.Serializable]
    public class Db
    {
        public string playerId;
        public int runsStarted;
        public int runsFinished;
        public float bestSeconds;        // fastest finished run (0 = none yet)
        public float totalSeconds;
        public int totalFalls;
        public int totalDeaths;
        public List<Run> runs = new List<Run>();
    }

    private static Db db;
    private static Run current;
    private static string PathOnDisk => Path.Combine(Application.persistentDataPath, "gts_runs.json");

    public static Db Data { get { Load(); return db; } }
    public static Run Current => current;

    private static void Load()
    {
        if (db != null) return;
        try
        {
            if (File.Exists(PathOnDisk)) db = JsonUtility.FromJson<Db>(File.ReadAllText(PathOnDisk));
        }
        catch (System.Exception e) { Debug.LogWarning("GTS: couldn't read run history, starting fresh. " + e.Message); }
        if (db == null) db = new Db();
        if (db.runs == null) db.runs = new List<Run>();
        if (string.IsNullOrEmpty(db.playerId)) { db.playerId = System.Guid.NewGuid().ToString("N"); Save(); }
    }

    public static void Save()
    {
        if (db == null) return;
        try { File.WriteAllText(PathOnDisk, JsonUtility.ToJson(db, true)); }
        catch (System.Exception e) { Debug.LogWarning("GTS: couldn't save run history. " + e.Message); }
    }

    public static void BeginRun()
    {
        Load();
        RunUploader.Init();
        EndRun(false);   // anything left open (quit mid-run) counts as abandoned
        current = new Run
        {
            id = System.Guid.NewGuid().ToString("N"),
            startedUtc = System.DateTime.UtcNow.ToString("o"),
            firstRunRules = !GtsSettings.Unlocked,
            gameVersion = Application.version,
        };
        db.runsStarted++;
        db.runs.Add(current);
        if (db.runs.Count > 200) db.runs.RemoveAt(0);   // keep the file small
        Save();
    }

    // called every few seconds and when the run ends, so a crash or Alt-F4 loses very little
    public static void UpdateRun(float seconds, int falls, int deaths, int memories, bool lab, float bestHeight, float biggestFall)
    {
        if (current == null) return;
        current.seconds = seconds;
        current.falls = falls;
        current.deaths = deaths;
        current.memories = memories;
        current.foundLab = lab;
        current.bestHeightMeters = Mathf.Max(current.bestHeightMeters, bestHeight);
        current.biggestFallMeters = Mathf.Max(current.biggestFallMeters, biggestFall);
    }

    public static void EndRun(bool finished)
    {
        if (current == null) return;
        current.finished = finished;
        db.totalSeconds += current.seconds;
        db.totalFalls += current.falls;
        db.totalDeaths += current.deaths;
        if (finished)
        {
            db.runsFinished++;
            if (db.bestSeconds <= 0f || current.seconds < db.bestSeconds) db.bestSeconds = current.seconds;
        }
        Save();
        RunUploader.Send(db.playerId, current);
        current = null;
    }

    public static string Format(float seconds)
    {
        if (seconds <= 0f) return "--";
        int m = Mathf.FloorToInt(seconds / 60f);
        return m >= 60 ? $"{m / 60}:{m % 60:00}:{Mathf.FloorToInt(seconds % 60f):00}" : $"{m}:{Mathf.FloorToInt(seconds % 60f):00}";
    }
}
