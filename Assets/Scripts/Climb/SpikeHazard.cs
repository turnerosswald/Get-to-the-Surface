using UnityEngine;

// The spikes under the stalactite ledges in the Magma Caves. Touching them is deadly - you can't
// jump up through a spiked ledge, you have to go around it.
[RequireComponent(typeof(Collider2D))]
public class SpikeHazard : MonoBehaviour
{
    public string message = "Spiked!";

    private void OnTriggerEnter2D(Collider2D other) => Hit(other);
    private void OnTriggerStay2D(Collider2D other) => Hit(other);

    private void Hit(Collider2D other)
    {
        if (!ClimbHelpers.IsPlayer(other) || ClimbGame.Instance == null) return;
        ClimbGame.Instance.Kill(message);
    }
}
