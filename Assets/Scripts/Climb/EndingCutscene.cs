using System.Collections;
using UnityEngine;

// v8 ending: when the rock lands on the launch pad it stops taking orders and walks - past his frozen
// family, one by one, with a thought for each - hears Flint out, then climbs into the rocket and it
// launches (EndingRocket.LaunchAfterBoarding), handing over to the rocket game.
[RequireComponent(typeof(Collider2D))]
public class EndingCutscene : MonoBehaviour
{
    public EndingRocket rocket;
    public Transform[] family;              // in walking order
    [TextArea] public string[] familyThoughts;
    public NpcActor flint;
    [TextArea] public string[] flintLines =
    {
        "The doctor locked it after what they did. They waited for it to open. The air ran out first.",
        "The lock still knows your magnet. Go. The sky's going dark.",
    };
    public float walkSpeed = 1.5f;

    private bool started;

    private void OnTriggerStay2D(Collider2D other)
    {
        if (started || !ClimbHelpers.IsPlayer(other)) return;
        var rock = other.attachedRigidbody.GetComponent<RockBody>();
        if (rock != null && !rock.IsGrounded) return;
        if (ClimbGame.Instance != null && ClimbGame.Instance.Dying) return;
        started = true;
        StartCoroutine(Play(other.attachedRigidbody));
    }

    private IEnumerator Play(Rigidbody2D player)
    {
        GtsMusic.PlayOutro();    // the theme fades out, the outro carries through the launch and the end screen
        var move = player.GetComponent<Movement>();
        if (move != null) { move.RecallAllInstant(); move.enabled = false; }
        var rock = player.GetComponent<RockBody>();
        if (rock != null) rock.Frozen = true;
        var anim = player.GetComponent<PlayerAnimator>();
        var thoughts = player.GetComponent<PlayerThoughts>();
        if (thoughts != null) thoughts.waitForNpcs = false;   // the ending controls who speaks when
        player.linearVelocity = Vector2.zero;
        player.angularVelocity = 0f;
        player.simulated = false;
        player.transform.rotation = Quaternion.identity;
        if (ClimbGame.Instance != null) ClimbGame.Instance.InCutscene = true;
        yield return new WaitForSeconds(0.6f);

        for (int i = 0; i < family.Length; i++)
        {
            if (family[i] == null) continue;
            float side = family[i].position.x < player.position.x ? 0.55f : -0.55f;
            yield return Walk(player, anim, family[i].position.x + side);
            yield return new WaitForSeconds(0.4f);
            if (thoughts != null && familyThoughts != null && i < familyThoughts.Length)
                yield return thoughts.ThinkAndWait(familyThoughts[i]);
        }

        if (flint != null)
        {
            yield return Walk(player, anim, flint.transform.position.x - 0.8f);
            foreach (string line in flintLines)
            {
                flint.Say(line);
                yield return new WaitForSeconds(0.3f);
                while (flint.Talking) yield return null;
                yield return new WaitForSeconds(1.6f);
            }
        }

        bool all = ClimbGame.MemoriesFound >= ClimbGame.MemoriesTotal;
        if (thoughts != null)
        {
            if (all)
            {
                yield return thoughts.ThinkAndWait("I remember all of it now. Every word.");
                yield return thoughts.ThinkAndWait("I forgive you. Not for you. For me.");
                yield return thoughts.ThinkAndWait("Flint... come with me. The seat's mine. I'll hold you.");
            }
            else
            {
                yield return thoughts.ThinkAndWait("You traded me for a seat. And you still didn't get one.");
                yield return thoughts.ThinkAndWait("...Goodbye.");
            }
        }

        // into the rocket
        if (rocket != null) yield return Walk(player, anim, rocket.transform.position.x);
        if (anim != null) anim.walking = false;
        var srs = player.GetComponentsInChildren<SpriteRenderer>();
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            foreach (var sr in srs) if (sr != null) { Color c = sr.color; c.a = 1f - t / 0.5f; sr.color = c; }
            player.transform.position += new Vector3(0f, Time.deltaTime * 0.6f, 0f);
            yield return null;
        }
        foreach (var sr in srs) if (sr != null) sr.enabled = false;
        GtsSfx.Crumble();   // the hatch clunks shut
        yield return new WaitForSeconds(0.8f);
        if (rocket != null) yield return rocket.LaunchAfterBoarding();
    }

    private IEnumerator Walk(Rigidbody2D player, PlayerAnimator anim, float x)
    {
        if (anim != null) anim.walking = true;
        Transform tr = player.transform;
        float step = 0f;
        while (Mathf.Abs(tr.position.x - x) > 0.04f)
        {
            float nx = Mathf.MoveTowards(tr.position.x, x, walkSpeed * Time.deltaTime);
            tr.position = new Vector3(nx, tr.position.y, tr.position.z);
            player.position = tr.position;
            step += Time.deltaTime;
            if (step > 0.39f) { step = 0f; GtsSfx.Land(0.15f); }
            yield return null;
        }
        if (anim != null) anim.walking = false;
    }
}
