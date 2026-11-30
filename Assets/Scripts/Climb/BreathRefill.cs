using UnityEngine;

// Put on a trigger (the bubble vents in the Sunken City): swimming through the bubbles refills your air.
[RequireComponent(typeof(Collider2D))]
public class BreathRefill : MonoBehaviour
{
    public float refillPerSecond = 6f;

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!ClimbHelpers.IsPlayer(other)) return;
        var breath = other.attachedRigidbody.GetComponent<Breath>();
        if (breath != null) breath.Refill(refillPerSecond * Time.deltaTime);
    }
}
