using System.Collections;
using UnityEngine;

// Hanging glacial icicle trap (Level 6: Dnipro Glacial Abysses).
// Triggers when Dim enters the forward proximity window, shivers briefly as a clear
// telegraph, plummets under gravity (tagged "Trap" so PlayerLife kills on impact),
// shatters against Ground or maxDropDistance, then reforms at its anchor so retries stay fair.
public class FallingIcicle : MonoBehaviour
{
    [SerializeField] private float triggerAhead = 5.6f;
    [SerializeField] private float triggerBehind = 2.0f;
    [SerializeField] private float verticalTriggerRange = 7.5f;
    [SerializeField] private float telegraphDuration = 0.38f;
    [SerializeField] private float fallGravity = 28f;
    [SerializeField] private float maxFallSpeed = 20f;
    [SerializeField] private float maxDropDistance = 12f;
    [SerializeField] private float respawnDelay = 2.6f;

    private enum State { Hanging, Shaking, Falling, Respawning }

    private State state = State.Hanging;
    private Vector3 anchorPosition;
    private Color originalColor;
    private SpriteRenderer spriteRenderer;
    private Collider2D hazardCollider;
    private Transform playerTransform;
    private float fallVelocity = 0f;
    private int groundLayerMask;

    private void Awake()
    {
        anchorPosition = transform.position;
        spriteRenderer = GetComponent<SpriteRenderer>();
        hazardCollider = GetComponent<Collider2D>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
        groundLayerMask = LayerMask.GetMask("Ground");
    }

    private void Update()
    {
        if (state == State.Hanging)
        {
            if (playerTransform == null)
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj == null) playerObj = GameObject.Find("Player");
                if (playerObj != null) playerTransform = playerObj.transform;
            }

            if (playerTransform != null)
            {
                float dx = anchorPosition.x - playerTransform.position.x;
                float dy = anchorPosition.y - playerTransform.position.y;
                if (dx <= triggerAhead && dx >= -triggerBehind && dy >= -1f && dy <= verticalTriggerRange)
                {
                    state = State.Shaking;
                    StartCoroutine(TelegraphThenDrop());
                }
            }
        }
        else if (state == State.Falling)
        {
            float dt = Time.deltaTime;
            fallVelocity = Mathf.Min(maxFallSpeed, fallVelocity + fallGravity * dt);
            float step = fallVelocity * dt;

            // Check ground impact along the downward sweep so fast drops don't tunnel through thin ledges.
            Vector2 origin = hazardCollider != null ? (Vector2)hazardCollider.bounds.center : (Vector2)transform.position;
            float halfH = hazardCollider != null ? hazardCollider.bounds.extents.y : 0.6f;
            RaycastHit2D hit = Physics2D.Raycast(origin + Vector2.down * halfH, Vector2.down, step + 0.08f, groundLayerMask);
            if (hit.collider != null)
            {
                transform.position = new Vector3(anchorPosition.x, hit.point.y + halfH, anchorPosition.z);
                Shatter();
                return;
            }

            transform.position += Vector3.down * step;
            if (anchorPosition.y - transform.position.y >= maxDropDistance)
            {
                Shatter();
            }
        }
    }

    private IEnumerator TelegraphThenDrop()
    {
        float elapsed = 0f;
        while (elapsed < telegraphDuration)
        {
            elapsed += Time.deltaTime;
            float wobble = Mathf.Sin(elapsed * 85f) * 0.07f;
            transform.position = anchorPosition + new Vector3(wobble, 0f, 0f);
            if (spriteRenderer != null)
            {
                float t = Mathf.Clamp01(elapsed / telegraphDuration);
                spriteRenderer.color = Color.Lerp(originalColor, Color.white, 0.5f + 0.5f * Mathf.Sin(t * 24f));
            }
            yield return null;
        }

        transform.position = anchorPosition;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalColor;
        }
        fallVelocity = 0f;
        state = State.Falling;
    }

    private void Shatter()
    {
        state = State.Respawning;
        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        if (hazardCollider != null) hazardCollider.enabled = false;
        if (spriteRenderer != null) spriteRenderer.enabled = false;

        yield return new WaitForSeconds(respawnDelay);

        transform.position = anchorPosition;
        fallVelocity = 0f;
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
            Color c = originalColor;
            c.a = 0.2f;
            spriteRenderer.color = c;
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.deltaTime;
                c.a = Mathf.Lerp(0.2f, originalColor.a, t / 0.25f);
                spriteRenderer.color = c;
                yield return null;
            }
            spriteRenderer.color = originalColor;
        }
        if (hazardCollider != null) hazardCollider.enabled = true;
        state = State.Hanging;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // If a ground trigger doesn't catch it, still shatter on solid ground layers.
        if (state == State.Falling && ((1 << collision.gameObject.layer) & groundLayerMask) != 0)
        {
            Shatter();
        }
    }
}
