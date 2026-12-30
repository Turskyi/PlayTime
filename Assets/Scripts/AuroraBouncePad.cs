using System.Collections;
using UnityEngine;

// Starlight resonance spring pad (Level 8: Cosmic Aurora Citadel).
// Launches Dim skyward with configurable bounceForce and squash-stretch chime feedback.
// Self-contained opt-in component; Levels 1-7 are unaffected.
public class AuroraBouncePad : MonoBehaviour
{
    [SerializeField] private float bounceForce = 19.5f;
    [SerializeField] private float cooldown = 0.18f;
    [SerializeField] private AudioSource bounceAudio;

    private float lastBounceTime = -10f;
    private Vector3 baseScale;
    private SpriteRenderer spriteRenderer;
    private Color baseColor = Color.white;

    public float BounceForce => bounceForce;

    private void Awake()
    {
        baseScale = transform.localScale;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryBounce(collision.gameObject, collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryBounce(collision.gameObject, collision);
    }

    private void TryBounce(GameObject obj, Collision2D collision)
    {
        if (Time.time - lastBounceTime < cooldown) return;
        if (!obj.CompareTag("Player") && obj.name != "Player") return;

        // Ensure the player landed on top of the pad rather than bumping its underside.
        if (obj.transform.position.y < transform.position.y - 0.1f) return;

        Rigidbody2D rb = obj.GetComponent<Rigidbody2D>();
        if (rb == null || rb.bodyType == RigidbodyType2D.Static) return;
        if (rb.velocity.y > 2.5f) return;

        lastBounceTime = Time.time;

        PlayerMovement movement = obj.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.Bounce(bounceForce);
        }
        else
        {
            rb.velocity = new Vector2(rb.velocity.x, bounceForce);
        }

        if (bounceAudio != null)
        {
            bounceAudio.Play();
        }

        StopAllCoroutines();
        StartCoroutine(PulseRoutine());
    }

    private IEnumerator PulseRoutine()
    {
        // Brief spring compression then tall energetic stretch
        transform.localScale = new Vector3(baseScale.x * 1.18f, baseScale.y * 0.72f, baseScale.z);
        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(0.75f, 1.0f, 1.0f, 1f);
        }
        yield return new WaitForSeconds(0.07f);

        transform.localScale = new Vector3(baseScale.x * 0.90f, baseScale.y * 1.32f, baseScale.z);
        yield return new WaitForSeconds(0.09f);

        transform.localScale = baseScale;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = baseColor;
        }
    }
}
