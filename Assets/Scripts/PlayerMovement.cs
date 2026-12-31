using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private Rigidbody2D rigidbody2d;
    private Collider2D playerCollider;
    private SpriteRenderer spriteRenderer;
    private Animator animator;

    [SerializeField] private LayerMask jumpableGround;
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float jumpForce = 14f;
    [SerializeField] private AudioSource jumpSoundEffect;

    [Header("Retro Controls Polish")]
    [SerializeField] private float coyoteTime = 0.15f;
    [SerializeField] private float jumpBufferTime = 0.15f;

    private float dirX = 0f;
    private float coyoteTimeCounter;
    private float jumpBufferCounter;

    // Optional wall-bounce state (active only when touching a WallBounceSurface collider; Level 7+)
    private float wallCoyoteTimer;
    private int lastWallDir;
    private float wallJumpLockTimer;
    private float wallJumpLockVx;
    private WallBounceSurface activeWallSurface;

    private enum MovementState { idle, running, jumping, falling };

    private void Start()
    {
        rigidbody2d = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        if (rigidbody2d == null || rigidbody2d.bodyType == RigidbodyType2D.Static) return;

        dirX = Input.GetAxisRaw("Horizontal");

        // Ground check & coyote time (+ optional slippery ice surface detection for Level 6+)
        Collider2D groundCollider = GetGroundCollider();
        SlipperyIce iceSurface = groundCollider != null ? groundCollider.GetComponent<SlipperyIce>() : null;

        int touchingWallDir = 0;
        WallBounceSurface touchingWall = groundCollider == null ? GetWallBounceSurface(out touchingWallDir) : null;

        if (groundCollider != null)
        {
            coyoteTimeCounter = coyoteTime;
            wallCoyoteTimer = 0f;
            wallJumpLockTimer = 0f;
            activeWallSurface = null;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
            if (touchingWall != null)
            {
                activeWallSurface = touchingWall;
                lastWallDir = touchingWallDir;
                wallCoyoteTimer = touchingWall.WallCoyoteTime;
            }
            else
            {
                wallCoyoteTimer -= Time.deltaTime;
            }
        }

        float nextVx;
        if (wallJumpLockTimer > 0f)
        {
            wallJumpLockTimer -= Time.deltaTime;
            nextVx = wallJumpLockVx;
        }
        else if (iceSurface != null)
        {
            float targetVx = dirX * moveSpeed;
            float currentVx = rigidbody2d.velocity.x;
            float rate = dirX == 0f
                ? iceSurface.SlideDeceleration
                : (Mathf.Abs(currentVx) < 0.5f || Mathf.Sign(dirX) == Mathf.Sign(currentVx)
                    ? iceSurface.Acceleration
                    : iceSurface.TurnDeceleration);
            nextVx = Mathf.MoveTowards(currentVx, targetVx, rate * Time.deltaTime);
        }
        else
        {
            nextVx = dirX * moveSpeed + GetCarrierVelocityX(groundCollider);
        }

        float nextVy = rigidbody2d.velocity.y;
        if (touchingWall != null && nextVy < -touchingWall.WallSlideSpeed && (dirX == touchingWallDir || dirX == 0f))
        {
            nextVy = -touchingWall.WallSlideSpeed;
        }

        rigidbody2d.velocity = new Vector2(nextVx, nextVy);

        // Jump buffer
        if (Input.GetButtonDown("Jump"))
        {
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        // Execute Ground Jump or Wall-Bounce Jump
        if (jumpBufferCounter > 0f && coyoteTimeCounter > 0f)
        {
            if (jumpSoundEffect != null)
            {
                jumpSoundEffect.Play();
            }
            rigidbody2d.velocity = new Vector2(rigidbody2d.velocity.x, jumpForce);
            jumpBufferCounter = 0f;
            coyoteTimeCounter = 0f;
        }
        else if (jumpBufferCounter > 0f && wallCoyoteTimer > 0f && activeWallSurface != null)
        {
            if (jumpSoundEffect != null)
            {
                jumpSoundEffect.Play();
            }
            int pushDir = -lastWallDir;
            wallJumpLockVx = pushDir * activeWallSurface.WallJumpHorizontalSpeed;
            wallJumpLockTimer = activeWallSurface.WallJumpLockDuration;
            rigidbody2d.velocity = new Vector2(wallJumpLockVx, activeWallSurface.WallJumpVerticalForce);
            jumpBufferCounter = 0f;
            wallCoyoteTimer = 0f;
        }

        // Variable Jump Height: releasing jump button cuts upwards velocity in half
        if (Input.GetButtonUp("Jump") && rigidbody2d.velocity.y > 0f)
        {
            rigidbody2d.velocity = new Vector2(rigidbody2d.velocity.x, rigidbody2d.velocity.y * 0.5f);
            coyoteTimeCounter = 0f;
        }

        UpdateAnimationState();
    }

    public void Bounce(float force = 12f)
    {
        if (rigidbody2d != null && rigidbody2d.bodyType != RigidbodyType2D.Static)
        {
            rigidbody2d.velocity = new Vector2(rigidbody2d.velocity.x, force);
        }
    }

    private void UpdateAnimationState()
    {
        MovementState state;
        if (dirX > 0f)
        {
            state = MovementState.running;
            spriteRenderer.flipX = false;
        }
        else if (dirX < 0f)
        {
            state = MovementState.running;
            spriteRenderer.flipX = true;
        }
        else
        {
            state = MovementState.idle;
        }

        if (rigidbody2d.velocity.y > .1f)
        {
            state = MovementState.jumping;
        }
        else if (rigidbody2d.velocity.y < -.1f)
        {
            state = MovementState.falling;
        }
        animator.SetInteger("state", (int)state);
    }

    private bool IsGrounded()
    {
        return GetGroundCollider() != null;
    }

    private Collider2D GetGroundCollider()
    {
        if (playerCollider == null) return null;
        RaycastHit2D hit = Physics2D.BoxCast(playerCollider.bounds.center, playerCollider.bounds.size, 0f, Vector2.down, .1f, jumpableGround);
        return hit.collider;
    }

    // Horizontal speed of the platform the player is standing on, so the player
    // is carried along instead of the platform sliding out from under them.
    private float GetCarrierVelocityX(Collider2D groundCollider)
    {
        if (groundCollider == null) return 0f;
        WaypointFollower carrier = groundCollider.GetComponentInParent<WaypointFollower>();
        return carrier != null ? carrier.VelocityX : 0f;
    }

    private WallBounceSurface GetWallBounceSurface(out int wallDir)
    {
        wallDir = 0;
        if (playerCollider == null) return null;
        Vector2 boxSize = new Vector2(playerCollider.bounds.size.x, playerCollider.bounds.size.y * 0.78f);
        RaycastHit2D rightHit = Physics2D.BoxCast(playerCollider.bounds.center, boxSize, 0f, Vector2.right, 0.14f, jumpableGround);
        if (rightHit.collider != null)
        {
            WallBounceSurface surface = rightHit.collider.GetComponent<WallBounceSurface>();
            if (surface != null)
            {
                wallDir = 1;
                return surface;
            }
        }
        RaycastHit2D leftHit = Physics2D.BoxCast(playerCollider.bounds.center, boxSize, 0f, Vector2.left, 0.14f, jumpableGround);
        if (leftHit.collider != null)
        {
            WallBounceSurface surface = leftHit.collider.GetComponent<WallBounceSurface>();
            if (surface != null)
            {
                wallDir = -1;
                return surface;
            }
        }
        return null;
    }
}
