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

        float nextVx;
        if (iceSurface != null)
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
            nextVx = dirX * moveSpeed;
        }

        rigidbody2d.velocity = new Vector2(nextVx, rigidbody2d.velocity.y);

        if (groundCollider != null)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

        // Jump buffer
        if (Input.GetButtonDown("Jump"))
        {
            jumpBufferCounter = jumpBufferTime;
        }
        else
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        // Execute Jump
        if (jumpBufferCounter > 0f && coyoteTimeCounter > 0f)
        {
            if (jumpSoundEffect != null)
            {
                jumpSoundEffect.Play();
            }
            rigidbody2d.velocity = new Vector2(rigidbody2d.velocity.x, jumpForce);
            jumpBufferCounter = 0f;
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
}
