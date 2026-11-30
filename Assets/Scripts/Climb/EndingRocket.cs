using System.Collections;
using UnityEngine;

// Dr. Marrow's rocket on the launch pad at the top of the world. Climb in and it launches,
// then the game hands over to the rocket (asteroid) scene.
[RequireComponent(typeof(Collider2D))]
public class EndingRocket : MonoBehaviour
{
    public SpriteRenderer flame;
    public float launchDelay = 1.2f;
    public float acceleration = 9f;
    public ClimbCamera climbCamera;

    [Tooltip("v8: the EndingCutscene walks the rock in and calls LaunchAfterBoarding itself.")]
    public bool waitForCutscene;
    private bool launched;

    private void Start()
    {
        if (flame != null) flame.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (launched || waitForCutscene || !ClimbHelpers.IsPlayer(other)) return;
        launched = true;
        StartCoroutine(Launch(other.attachedRigidbody));
    }

    private IEnumerator Launch(Rigidbody2D player)
    {
        // climb aboard: hide and freeze the rock
        var move = player.GetComponent<Movement>();
        if (move != null) { move.RecallAllInstant(); move.enabled = false; }
        var jump = player.GetComponent<RockBody>();
        if (jump != null) jump.enabled = false;
        player.linearVelocity = Vector2.zero;
        player.simulated = false;
        foreach (SpriteRenderer r in player.GetComponentsInChildren<SpriteRenderer>()) r.enabled = false;

        yield return LaunchAfterBoarding();
    }

    public IEnumerator LaunchAfterBoarding()
    {
        launched = true;
        if (ClimbGame.Instance != null) ClimbGame.Instance.ShowBanner("Liftoff", "Past the sky.");
        if (flame != null) flame.enabled = true;
        Vector3 home = transform.position;
        float t = 0f;
        while (t < launchDelay)
        {
            t += Time.deltaTime;
            transform.position = home + new Vector3(Mathf.Sin(Time.time * 60f) * 0.03f, 0f, 0f);
            if (climbCamera != null) climbCamera.Shake(0.05f, 0.1f);
            yield return null;
        }
        GtsSfx.Whoosh();
        if (climbCamera != null) { climbCamera.target = transform; climbCamera.targetBody = null; climbCamera.maxY += 40f; }
        if (ClimbGame.Instance != null) ClimbGame.Instance.BeginEnding(1.6f);
        float v = 0f;
        while (true)
        {
            v += acceleration * Time.deltaTime;
            transform.position += new Vector3(0f, v * Time.deltaTime, 0f);
            yield return null;
        }
    }
}
