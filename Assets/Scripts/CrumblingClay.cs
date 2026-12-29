using UnityEngine;

// Crumbling clay platform: the first time the player stands on it, the platform
// gives way after a 1 second warning shake, collapses, and restores itself a few
// seconds later so the player can retry.
public class CrumblingClay : MonoBehaviour
{
    [SerializeField] private float collapseDelay = 1f;
    [SerializeField] private float respawnDelay = 3f;

    private bool triggered = false;
    private Collider2D solidCollider;
    private SpriteRenderer spriteRenderer;
    private Vector3 originalPosition;
    private Color originalColor;

    private void Awake()
    {
        solidCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalPosition = transform.position;
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryTrigger(collision.gameObject);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        TryTrigger(collision.gameObject);
    }

    private void TryTrigger(GameObject other)
    {
        if (triggered) return;
        if (!other.CompareTag("Player") && other.name != "Player") return;
        triggered = true;
        StartCoroutine(CollapseRoutine());
    }

    private System.Collections.IEnumerator CollapseRoutine()
    {
        float elapsed = 0f;
        while (elapsed < collapseDelay)
        {
            elapsed += Time.deltaTime;
            float wobble = Mathf.Sin(elapsed * 60f) * 0.05f;
            transform.position = originalPosition + new Vector3(wobble, 0f, 0f);
            if (spriteRenderer != null)
            {
                float t = Mathf.Clamp01(elapsed / collapseDelay);
                spriteRenderer.color = Color.Lerp(originalColor, new Color(0.85f, 0.45f, 0.3f, 1f), t);
            }
            yield return null;
        }

        // Collapse: disable collision and visuals, then restore.
        SetSolid(false);
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
        }

        yield return new WaitForSeconds(respawnDelay);

        transform.position = originalPosition;
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            spriteRenderer.color = originalColor;
        }
        SetSolid(true);
        triggered = false;
    }

    private void SetSolid(bool solid)
    {
        if (solidCollider != null)
        {
            solidCollider.enabled = solid;
        }
    }
}