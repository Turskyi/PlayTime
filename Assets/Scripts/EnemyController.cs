using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyController : MonoBehaviour
{
    [Header("Patrol Settings")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float speed = 2.5f;
    [SerializeField] private bool isFlying = false;

    [Header("Audio & Effects")]
    [SerializeField] private AudioSource defeatSound;

    private int currentWaypointIndex = 0;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        Patrol();
    }

    private void Patrol()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        Transform targetWaypoint = waypoints[currentWaypointIndex];
        Vector3 targetPos = targetWaypoint.position;

        if (!isFlying)
        {
            targetPos.y = transform.position.y; // Keep ground enemy on same y level
        }

        transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * Time.deltaTime);

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = targetPos.x < transform.position.x;
        }

        if (Vector2.Distance(transform.position, targetPos) < 0.1f)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player") || collision.gameObject.name == "Player")
        {
            PlayerMovement playerMovement = collision.gameObject.GetComponent<PlayerMovement>();
            PlayerLife playerLife = collision.gameObject.GetComponent<PlayerLife>();

            Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();

            // Check if player stomped on top of the enemy
            float topThreshold = transform.position.y + 0.3f;
            if (playerRb != null && playerRb.velocity.y <= 0.1f && collision.transform.position.y > topThreshold)
            {
                // Stomp success!
                if (playerMovement != null)
                {
                    playerMovement.Bounce(10f);
                }

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.AddScore(200);
                }

                if (RetroHUD.Instance != null)
                {
                    RetroHUD.Instance.TriggerCatchphrase("RHOMBUS!", transform.position + Vector3.up);
                }

                DefeatEnemy();
            }
            else
            {
                // Player damaged by enemy
                if (playerLife != null)
                {
                    Vector2 knockbackDir = (collision.transform.position - transform.position).normalized;
                    playerLife.TakeDamage(1, knockbackDir);
                }
            }
        }
    }

    private void DefeatEnemy()
    {
        if (defeatSound != null)
        {
            defeatSound.Play();
        }
        Destroy(gameObject, 0.1f);
    }
}
