using UnityEngine;

// Marker component placed on glacial ice platforms (Level 6: Dnipro Glacial Abysses).
// PlayerMovement checks the grounded collider for this component; non-ice levels are unaffected.
public class SlipperyIce : MonoBehaviour
{
    [SerializeField] private float acceleration = 11.5f;
    [SerializeField] private float slideDeceleration = 3.2f;
    [SerializeField] private float turnDeceleration = 14.5f;

    public float Acceleration => acceleration;
    public float SlideDeceleration => slideDeceleration;
    public float TurnDeceleration => turnDeceleration;
}
