using System.Collections;
using UnityEngine;

// Grand Finale Boss: Astral Knyaz / Aurora Sentinel (Level 8: Cosmic Aurora Citadel).
// 3-HP multi-phase flying boss patrolling the Cosmic Pysanka Throne Arena.
//   Phase 1 (3 HP): Hover telegraph -> sweeping aurora dive -> brief low recovery stomp window.
//   Phase 2 (2 HP): Faster speed + fires 1 aimed comet orb before diving.
//   Phase 3 (1 HP): Fastest speed + fires 2 fanned comet orbs before diving.
// Stomp its golden halo-crown (use the arena's flank Aurora Bounce Pads!) 3 times to shatter
// the Aurora Gate Barrier protecting the Final Hero Crown and Victory Flagpole.
public class AuroraSentinelBoss : MonoBehaviour
{
    [Header("Arena Bounds")]
    [SerializeField] private float arenaMinX = 315f;
    [SerializeField] private float arenaMaxX = 359f;
    [SerializeField] private float hoverY = 23.0f;
    [SerializeField] private float diveY = 17.6f;

    [Header("Boss Stats & References")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private GameObject gateBarrier;
    [SerializeField] private Sprite orbSprite;
    [SerializeField] private AudioSource hitSound;
    [SerializeField] private AudioSource defeatSound;

    private enum BossState { Dormant, PatrolHover, Telegraph, SwoopDive, Recover, HurtStun, Defeated }

    private BossState state = BossState.Dormant;
    private int currentHealth;
    private float stateTimer = 0f;
    private int patrolDir = -1;
    private float diveStartX;
    private float diveEndX;
    private Transform playerTransform;
    private SpriteRenderer spriteRenderer;
    private Collider2D bossCollider;
    private Color baseColor = Color.white;
    private Vector3 baseScale;

    private void Awake()
    {
        currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
        bossCollider = GetComponent<Collider2D>();
        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
        }
        baseScale = transform.localScale;
    }

    private void Update()
    {
        if (state == BossState.Defeated) return;

        if (playerTransform == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p == null) p = GameObject.Find("Player");
            if (p != null) playerTransform = p.transform;
        }

        if (state == BossState.Dormant)
        {
            // Gentle idle hover waiting for Dim to enter the Throne Arena
            float bob = Mathf.Sin(Time.time * 2.4f) * 0.4f;
            transform.position = new Vector3(transform.position.x, hoverY + bob, 0f);
            if (playerTransform != null &&
                playerTransform.position.x >= arenaMinX - 1.5f &&
                playerTransform.position.x <= arenaMaxX + 3.0f &&
                Mathf.Abs(playerTransform.position.y - diveY) < 13f)
            {
                state = BossState.PatrolHover;
                stateTimer = 0f;
                if (RetroHUD.Instance != null)
                {
                    RetroHUD.Instance.TriggerCatchphrase("ASTRAL KNYAZ!", transform.position + Vector3.up * 2f);
                }
            }
            return;
        }

        float dt = Time.deltaTime;
        stateTimer += dt;
        int phase = maxHealth - currentHealth + 1; // 1, 2, or 3
        float patrolSpeed = phase == 1 ? 5.2f : (phase == 2 ? 6.5f : 7.8f);

        if (state == BossState.PatrolHover)
        {
            Vector3 pos = transform.position;
            pos.x += patrolDir * patrolSpeed * dt;
            pos.y = hoverY + Mathf.Sin(Time.time * 3.4f) * 0.45f;
            if (pos.x <= arenaMinX + 3f) patrolDir = 1;
            if (pos.x >= arenaMaxX - 3f) patrolDir = -1;
            transform.position = pos;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = baseColor;
                spriteRenderer.flipX = patrolDir < 0;
            }

            float hoverDuration = phase == 1 ? 2.1f : (phase == 2 ? 1.7f : 1.35f);
            if (stateTimer >= hoverDuration)
            {
                state = BossState.Telegraph;
                stateTimer = 0f;
            }
        }
        else if (state == BossState.Telegraph)
        {
            float pulse = Mathf.Sin(stateTimer * 30f) * 0.5f + 0.5f;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.Lerp(baseColor, new Color(1.0f, 0.86f, 0.35f, 1f), pulse);
            }
            transform.position += Vector3.up * (Mathf.Sin(stateTimer * 22f) * 0.015f);

            float telegraphDur = phase == 1 ? 0.65f : 0.55f;
            if (stateTimer >= telegraphDur)
            {
                // Fire telegraphed comet orbs in Phases 2 and 3 before swooping
                if (phase >= 2 && orbSprite != null && playerTransform != null)
                {
                    Vector2 toPlayer = ((Vector2)playerTransform.position - (Vector2)transform.position).normalized;
                    if (phase == 2)
                    {
                        SpawnOrb(toPlayer * 7.2f);
                    }
                    else
                    {
                        SpawnOrb(Rotate2D(toPlayer, -14f) * 7.6f);
                        SpawnOrb(Rotate2D(toPlayer, 14f) * 7.6f);
                    }
                }

                diveStartX = transform.position.x;
                float targetX = playerTransform != null
                    ? Mathf.Clamp(playerTransform.position.x + (playerTransform.position.x > transform.position.x ? 5f : -5f), arenaMinX + 4f, arenaMaxX - 4f)
                    : (diveStartX > (arenaMinX + arenaMaxX) * 0.5f ? arenaMinX + 5f : arenaMaxX - 5f);
                diveEndX = targetX;
                if (Mathf.Abs(diveEndX - diveStartX) < 10f)
                {
                    diveEndX = diveStartX > (arenaMinX + arenaMaxX) * 0.5f ? arenaMinX + 6f : arenaMaxX - 6f;
                }
                state = BossState.SwoopDive;
                stateTimer = 0f;
            }
        }
        else if (state == BossState.SwoopDive)
        {
            float diveDur = phase == 1 ? 1.55f : (phase == 2 ? 1.32f : 1.15f);
            float u = Mathf.Clamp01(stateTimer / diveDur);
            float x = Mathf.Lerp(diveStartX, diveEndX, u);
            float y = Mathf.Lerp(hoverY, diveY, Mathf.Sin(u * Mathf.PI));
            transform.position = new Vector3(x, y, 0f);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.Lerp(baseColor, new Color(1.0f, 0.52f, 0.90f, 1f), 0.35f);
                spriteRenderer.flipX = diveEndX < diveStartX;
            }

            if (u >= 1f)
            {
                state = BossState.Recover;
                stateTimer = 0f;
            }
        }
        else if (state == BossState.Recover)
        {
            // Brief lower-height hover — rewarding stomp window after dodging the swoop!
            float recoverY = diveY + 2.4f + Mathf.Sin(stateTimer * 6f) * 0.25f;
            Vector3 p = transform.position;
            p.y = Mathf.MoveTowards(p.y, recoverY, 6f * dt);
            transform.position = p;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.Lerp(baseColor, new Color(0.55f, 1.0f, 0.96f, 1f), 0.25f);
            }

            float recoverDur = phase == 1 ? 1.1f : 0.85f;
            if (stateTimer >= recoverDur)
            {
                state = BossState.PatrolHover;
                stateTimer = 0f;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        HandlePlayerContact(collision.gameObject);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        HandlePlayerContact(collision.gameObject);
    }

    private void HandlePlayerContact(GameObject obj)
    {
        if (state == BossState.Defeated || state == BossState.HurtStun) return;
        if (!obj.CompareTag("Player") && obj.name != "Player") return;

        Rigidbody2D playerRb = obj.GetComponent<Rigidbody2D>();
        PlayerMovement playerMove = obj.GetComponent<PlayerMovement>();
        PlayerLife playerLife = obj.GetComponent<PlayerLife>();

        bool isStomp = playerRb != null && playerRb.velocity.y <= 0.6f && obj.transform.position.y > transform.position.y + 0.15f;
        if (isStomp)
        {
            if (playerMove != null)
            {
                playerMove.Bounce(14.5f);
            }
            TakeBossDamage();
        }
        else if (playerLife != null)
        {
            Vector2 knockDir = (obj.transform.position - transform.position).normalized;
            if (Mathf.Abs(knockDir.x) < 0.2f) knockDir.x = knockDir.x < 0f ? -1f : 1f;
            playerLife.TakeDamage(1, knockDir.normalized);
        }
    }

    private void TakeBossDamage()
    {
        currentHealth--;
        if (hitSound != null) hitSound.Play();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(500);
        }

        if (currentHealth <= 0)
        {
            state = BossState.Defeated;
            if (bossCollider != null) bossCollider.enabled = false;
            StartCoroutine(DefeatRoutine());
        }
        else
        {
            state = BossState.HurtStun;
            if (RetroHUD.Instance != null)
            {
                RetroHUD.Instance.TriggerCatchphrase(currentHealth == 2 ? "MATHEMATICAL!" : "ALGEBRAIC!", transform.position + Vector3.up * 1.6f);
            }
            StartCoroutine(HurtRoutine());
        }
    }

    private IEnumerator HurtRoutine()
    {
        float elapsed = 0f;
        while (elapsed < 0.85f)
        {
            elapsed += 0.08f;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = (Mathf.FloorToInt(elapsed / 0.08f) % 2 == 0) ? Color.white : new Color(1f, 0.35f, 0.65f, 0.7f);
            }
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(transform.position.x, hoverY, 0f), 0.75f);
            yield return new WaitForSeconds(0.08f);
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = baseColor;
        }
        state = BossState.PatrolHover;
        stateTimer = 0f;
    }

    private IEnumerator DefeatRoutine()
    {
        if (defeatSound != null) defeatSound.Play();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(2000);
        }
        if (RetroHUD.Instance != null)
        {
            RetroHUD.Instance.TriggerCatchphrase("BOSS DEFEATED!", transform.position + Vector3.up * 2f);
        }

        Vector3 startPos = transform.position;
        float t = 0f;
        while (t < 0.75f)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / 0.75f);
            transform.position = startPos + Vector3.up * (u * 3.0f);
            transform.localScale = baseScale * (1f - u * 0.85f);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.92f, 0.45f, 1f - u);
            }
            yield return null;
        }

        if (gateBarrier != null)
        {
            gateBarrier.SetActive(false);
        }
        Destroy(gameObject);
    }

    private void SpawnOrb(Vector2 vel)
    {
        var orb = new GameObject("Aurora Boss Comet Orb", typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(AuroraBossOrb));
        orb.tag = "Trap";
        orb.transform.position = transform.position;
        SpriteRenderer r = orb.GetComponent<SpriteRenderer>();
        r.sprite = orbSprite;
        r.sortingOrder = 4;
        CircleCollider2D c = orb.GetComponent<CircleCollider2D>();
        c.isTrigger = true;
        c.radius = 0.28f;
        orb.GetComponent<AuroraBossOrb>().Initialize(vel);
    }

    private static Vector2 Rotate2D(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cs = Mathf.Cos(rad);
        float sn = Mathf.Sin(rad);
        return new Vector2(v.x * cs - v.y * sn, v.x * sn + v.y * cs);
    }
}
