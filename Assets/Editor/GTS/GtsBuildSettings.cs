using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Scene order for the presentation build: Title -> Full Climb -> Rocket Escape, then the team's
// other scenes. Also: GTS > Build Everything (all three scenes in one click).
public static class GtsBuildSettings
{
    public static readonly string[] Order =
    {
        TitleScreenBuilder.ScenePath,
        ClimbLevelBuilder.ScenePath,
        RocketEscapeBuilder.ScenePath,
    };

    public static void Ensure()
    {
        var current = EditorBuildSettings.scenes.ToList();
        var result = new List<EditorBuildSettingsScene>();
        foreach (string path in Order)
            if (System.IO.File.Exists(path)) result.Add(new EditorBuildSettingsScene(path, true));
        foreach (var s in current)
            if (!Order.Contains(s.path)) result.Add(s);
        EditorBuildSettings.scenes = result.ToArray();

        // v12: production display settings - run at the monitor's real resolution (no stretching = crisp
        // text), fullscreen window by default, and a resizable window if the player switches to windowed.
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
    }

    [MenuItem("GTS/Build Everything (Title + Climb + Rocket)", priority = 0)]
    public static void BuildEverything()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        RocketEscapeBuilder.Build();
        ClimbLevelBuilder.Build();
        TitleScreenBuilder.Build();
        Ensure();
        GtsAutoBuild.Stamp();
        EditorSceneManager.OpenScene(TitleScreenBuilder.ScenePath);
        Debug.Log("GTS: built TitleScreen, FullClimb and RocketEscape. Press Play on the title screen.");
    }
}
