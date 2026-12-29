using UnityEngine;

// Trypillian sun-blade: a spinning solar ray trap. Mechanics-wise it behaves like
// the existing rotating traps (tagged Trap, kills on contact), but it is visually a
// golden sun-blade disc rather than a saw and has its own spin speed.
public class SunBladeSpin : MonoBehaviour
{
    [SerializeField] private float spinSpeed = 1.5f;

    private void Update()
    {
        transform.Rotate(0f, 0f, 360f * spinSpeed * Time.deltaTime);
    }
}