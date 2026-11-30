using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Title screen: the Rock Elemental waves from the crater, "PLAY GAME!" bobs, press Space / Enter /
// click to start. The rock leaps at the camera (like the v6 template), then "Loading level..." and
// the Full Climb scene loads.
public class TitleScreen : MonoBehaviour
{
    public string firstScene = "FullClimb";
    public Transform rock;
    public Transform playBubble;
    public SpriteRenderer pressSpace;
    public SpriteRenderer loading;
    public Transform logo;

    private bool starting;
    private Vector3 bubbleHome, logoHome, rockHome;
    private float fade;

    private void Start()
    {
        if (playBubble != null) bubbleHome = playBubble.localPosition;
        if (logo != null) logoHome = logo.localPosition;
        if (rock != null) rockHome = rock.localPosition;
        if (loading != null) loading.enabled = false;
    }

    private void Update()
    {
        float t = Time.time;
        if (playBubble != null) playBubble.localPosition = bubbleHome + new Vector3(0f, Mathf.Round(Mathf.Sin(t * 3f) * 1.5f) / 32f, 0f);
        if (logo != null) logo.localPosition = logoHome + new Vector3(0f, Mathf.Sin(t * 1.3f) * 0.05f, 0f);
        if (pressSpace != null && !starting) pressSpace.enabled = Mathf.Repeat(t, 1.2f) < 0.8f;

        if (starting || SettingsMenu.IsOpen) return;
        bool go = false;
        if (Keyboard.current != null)
            go = Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) go = true;
        if (go) StartCoroutine(Begin());
    }

    private IEnumerator Begin()
    {
        starting = true;
        GtsSfx.Jump(1f);
        if (playBubble != null) playBubble.gameObject.SetActive(false);
        if (pressSpace != null) pressSpace.enabled = false;

        // the rock leaps toward the camera
        float t = 0f;
        Vector3 s0 = rock != null ? rock.localScale : Vector3.one;
        while (t < 0.9f)
        {
            t += Time.deltaTime;
            float k = t / 0.9f;
            if (rock != null)
            {
                rock.localScale = s0 * Mathf.Lerp(1f, 9f, k * k);
                rock.localPosition = rockHome + new Vector3(0f, Mathf.Sin(k * Mathf.PI) * 0.8f - k * k * 2f, 0f);
            }
            fade = Mathf.Clamp01((k - 0.55f) / 0.45f);
            yield return null;
        }
        fade = 1f;
        if (rock != null) rock.gameObject.SetActive(false);
        if (loading != null) loading.enabled = true;
        yield return new WaitForSeconds(0.6f);
        if (Application.CanStreamedLevelBeLoaded(firstScene)) SceneManager.LoadScene(firstScene);
        else Debug.LogWarning($"Scene '{firstScene}' isn't in Build Settings. Run GTS > Build Everything.");
    }

    private void OnGUI()
    {
        if (fade <= 0f) return;
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, fade);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
