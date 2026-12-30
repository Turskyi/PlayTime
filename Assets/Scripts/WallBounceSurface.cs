using UnityEngine;

// Marker component placed on bronze-and-gold granite tower faces (Level 7: Prairie Shield Citadel).
// PlayerMovement checks horizontal contact for this component; Levels 1-6 are unaffected.
public class WallBounceSurface : MonoBehaviour
{
    [SerializeField] private float wallSlideSpeed = 2.4f;
    [SerializeField] private float wallJumpHorizontalSpeed = 8.4f;
    [SerializeField] private float wallJumpVerticalForce = 14.5f;
    [SerializeField] private float wallJumpLockDuration = 0.15f;
    [SerializeField] private float wallCoyoteTime = 0.12f;

    public float WallSlideSpeed => wallSlideSpeed;
    public float WallJumpHorizontalSpeed => wallJumpHorizontalSpeed;
    public float WallJumpVerticalForce => wallJumpVerticalForce;
    public float WallJumpLockDuration => wallJumpLockDuration;
    public float WallCoyoteTime => wallCoyoteTime;
}
