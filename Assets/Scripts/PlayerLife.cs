using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerLife : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    [SerializeField] private AudioSource deathSoundEffect;
    [SerializeField] private AudioSource hurtSoundEffect;
    [SerializeField] private float knockbackForce = 6f;
    [SerializeField] private float invulnerabilityDuration = 1.5f;

    private bool isInvulnerable = false;
    private bool isDead = false;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (GameManager.Instance != null && GameManager.Instance.hasActiveCheckpoint)
        {
            transform.position = GameManager.Instance.activeCheckpointPosition;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        CheckHazardCollision(collision.gameObject, collision.transform.position);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        CheckHazardCollision(collision.gameObject, collision.transform.position);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        CheckHazardCollision(collision.gameObject, collision.transform.position);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        CheckHazardCollision(collision.gameObject, collision.transform.position);
    }

    private void CheckHazardCollision(GameObject obj, Vector3 objPos)
    {
        if (isDead) return;

        if (obj.CompareTag("Trap") || obj.name.Contains("Spike") || obj.name.Contains("Saw") || obj.name.Contains("Trap"))
        {
            Die();
        }
    }

    public void TakeDamage(int damageAmount, Vector2 hitDirection)
    {
        if (isInvulnerable || isDead) return;

        if (hurtSoundEffect != null)
        {
            hurtSoundEffect.Play();
        }

        bool fatal = false;
        if (GameManager.Instance != null)
        {
            fatal = GameManager.Instance.TakeDamage(damageAmount);
        }

        if (fatal)
        {
            Die();
        }
        else
        {
            // Apply knockback safely
            if (rb != null && rb.bodyType != RigidbodyType2D.Static)
            {
                rb.velocity = new Vector2(hitDirection.x * knockbackForce, knockbackForce * 0.5f);
            }
            StartCoroutine(InvulnerabilityRoutine());
        }
    }

    private IEnumerator InvulnerabilityRoutine()
    {
        isInvulnerable = true;
        float elapsed = 0f;
        while (elapsed < invulnerabilityDuration)
        {
            if (this == null || spriteRenderer == null) yield break;
            elapsed += 0.1f;
            spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(0.1f);
        }

        if (this != null && spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }
        isInvulnerable = false;
    }

    public void DieFromTimer()
    {
        Die();
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;

        if (deathSoundEffect != null)
        {
            deathSoundEffect.Play();
        }

        rb.bodyType = RigidbodyType2D.Static;
        animator.SetTrigger("death");
    }

    private void RestartLevel()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.lives--;
            if (GameManager.Instance.lives > 0)
            {
                GameManager.Instance.currentHearts = GameManager.Instance.maxHearts;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            else
            {
                GameManager.Instance.ResetFullGame();
                SceneManager.LoadScene("End Screen");
            }
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
