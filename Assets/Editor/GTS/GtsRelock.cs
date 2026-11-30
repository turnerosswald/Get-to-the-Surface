using UnityEditor;
using UnityEngine;

public static class GtsRelock
{
    [MenuItem("GTS/Relock First Run (testing)")]
    static void Relock() { PlayerPrefs.DeleteKey("gts_beaten"); PlayerPrefs.Save(); Debug.Log("GTS: first-run rules are back on."); }

    [MenuItem("GTS/Unlock Assists (testing)")]
    static void Unlock() { PlayerPrefs.SetInt("gts_beaten", 1); PlayerPrefs.Save(); Debug.Log("GTS: assists unlocked."); }
}
