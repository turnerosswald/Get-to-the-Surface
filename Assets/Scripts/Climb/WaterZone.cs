using UnityEngine;

// Underwater area: lighter gravity, drag, and launches always allowed (handled by RockBody).
[RequireComponent(typeof(Collider2D))]
public class WaterZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!ClimbHelpers.IsPlayer(other)) return;
        other.attachedRigidbody.GetComponent<RockBody>().EnterWater();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!ClimbHelpers.IsPlayer(other)) return;
        other.attachedRigidbody.GetComponent<RockBody>().ExitWater();
    }
}
