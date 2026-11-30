using UnityEngine;

// Player settings and assist options, saved in PlayerPrefs. Edited in-game through SettingsMenu (Esc).
public static class GtsSettings
{
    public static event System.Action Changed;

    // ---- audio
    public static float MasterVolume { get => Get("gts_master", 0.8f); set => Set("gts_master", value); }
    public static float SfxVolume { get => Get("gts_sfx", 1f); set => Set("gts_sfx", value); }
    public static float AmbienceVolume { get => Get("gts_amb", 0.6f); set => Set("gts_amb", value); }
    public static float MusicVolume { get => Get("gts_music", 0.6f); set => Set("gts_music", value); }

    // ---- v12: the FIRST run is the real thing. Until you beat the game once, the gameplay assists are locked
    // to their defaults and every death sends you back to the bottom of the Core. Comfort options (volume, aim
    // help, screen shake, hints) are always yours. Beating the game unlocks everything, including checkpoints.
    public static bool Unlocked
    {
        get => GetI("gts_beaten", 0) == 1;
        set { PlayerPrefs.SetInt("gts_beaten", value ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
    }

    // ---- assists
    // 0 = off, 1 = aim line, 2 = full predicted arc, 3 = auto (full arc in the first two layers, then aim line)
    public static int Trajectory { get => GetI("gts_traj", 3); set => SetI("gts_traj", value); }
    // v7: throws per jump with the ARMS (index 0..3 = 1, 2, 3, unlimited; default 2). All four limbs is always
    // one big throw per jump - and only as the first throw. Refills on landing; unlimited underwater.
    public static int ArmThrows { get => Unlocked ? GetI("gts_armshots", 1) : 1; set => SetI("gts_armshots", value); }
    public static int ArmThrowCount => ArmThrows >= 3 ? 99 : ArmThrows + 1;
    // kept so older code still compiles
    public static int AirLaunches { get => ArmThrows; set => ArmThrows = value; }
    public static int AirLaunchCount => ArmThrowCount;
    // 0 = slow (more precise), 1 = normal, 2 = fast
    public static int ChargeSpeed { get => Unlocked ? GetI("gts_charge", 1) : 1; set => SetI("gts_charge", value); }
    public static float ChargeSpeedMultiplier => ChargeSpeed == 0 ? 0.7f : ChargeSpeed == 2 ? 1.45f : 1f;
    // 0 = 100%, 1 = 85%, 2 = 70%
    public static int GameSpeed { get => Unlocked ? GetI("gts_speed", 0) : 0; set => SetI("gts_speed", value); }
    public static float GameSpeedScale => GameSpeed == 1 ? 0.85f : GameSpeed == 2 ? 0.7f : 1f;
    public static bool ScreenShake { get => GetI("gts_shake", 1) == 1; set => SetI("gts_shake", value ? 1 : 0); }
    public static bool ShowHints { get => GetI("gts_hints", 1) == 1; set => SetI("gts_hints", value ? 1 : 0); }
    // thrown limbs stick to the first rock they touch (off = they bounce and slide, like the original)
    public static bool LimbsCling { get => Unlocked && GetI("gts_cling", 0) == 1; set => SetI("gts_cling", value ? 1 : 0); }
    // after a death: 0 = the bottom of the Core (the real game), 1 = last ledge (checkpoint), 2 = start of the layer
    public static int Respawn { get => Unlocked ? GetI("gts_respawn2", 0) : 0; set => SetI("gts_respawn2", value); }

    public static void ResetAll()
    {
        foreach (string k in new[] { "gts_master", "gts_sfx", "gts_amb", "gts_music", "gts_traj", "gts_air", "gts_armshots", "gts_charge", "gts_speed", "gts_net", "gts_shake", "gts_hints", "gts_cling", "gts_respawn", "gts_respawn2" })
            PlayerPrefs.DeleteKey(k);
        Apply();
    }

    public static void Apply()
    {
        AudioListener.volume = MasterVolume;
        GtsSfx.Volume = 0.55f * SfxVolume;
        if (!SettingsMenu.IsOpen) Time.timeScale = GameSpeedScale;
        Changed?.Invoke();
    }

    private static float Get(string k, float d) => PlayerPrefs.GetFloat(k, d);
    private static int GetI(string k, int d) => PlayerPrefs.GetInt(k, d);
    private static void Set(string k, float v)
    {
        if (PlayerPrefs.HasKey(k) && Mathf.Approximately(PlayerPrefs.GetFloat(k), v)) return;
        PlayerPrefs.SetFloat(k, v);
        Apply();
    }

    private static void SetI(string k, int v)
    {
        if (PlayerPrefs.HasKey(k) && PlayerPrefs.GetInt(k) == v) return;
        PlayerPrefs.SetInt(k, v);
        Apply();
    }
}
