using UnityEngine;

// Swinging cosmic star-mace pendulum (Level 8: Cosmic Aurora Citadel).
// Swings a spiked starlight orb on a dynamic pixel chain about its pivot anchor.
// Tagged "Trap" on the orb collider so PlayerLife kills cleanly on impact.
public class CometPendulum : MonoBehaviour
{
    [SerializeField] private Transform orbTransform;
    [SerializeField] private Transform[] chainLinks;
    [SerializeField] private float armLength = 4.2f;
    [SerializeField] private float maxAngleDegrees = 52f;
    [SerializeField] private float angularFrequency = 1.7f;
    [SerializeField] private float phaseOffset = 0f;
    [SerializeField] private float orbSpinSpeed = 140f;

    private void Update()
    {
        float angleRad = Mathf.Sin(Time.time * angularFrequency + phaseOffset) * maxAngleDegrees * Mathf.Deg2Rad;
        Vector3 localOrb = new Vector3(Mathf.Sin(angleRad) * armLength, -Mathf.Cos(angleRad) * armLength, 0f);

        if (orbTransform != null)
        {
            orbTransform.localPosition = localOrb;
            orbTransform.Rotate(0f, 0f, orbSpinSpeed * Time.deltaTime);
        }

        if (chainLinks != null && chainLinks.Length > 0)
        {
            for (int i = 0; i < chainLinks.Length; i++)
            {
                if (chainLinks[i] == null) continue;
                float frac = (i + 1f) / (chainLinks.Length + 1f);
                chainLinks[i].localPosition = localOrb * frac;
            }
        }
    }
}
