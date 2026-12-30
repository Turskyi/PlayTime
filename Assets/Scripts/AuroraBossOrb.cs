using UnityEngine;

// Comet energy orb projectile fired by AuroraSentinelBoss in Phases 2-3 (Level 8).
public class AuroraBossOrb : MonoBehaviour
{
    private Vector2 velocity;
    private float lifetime = 4.5f;
    private float age = 0f;
    private int groundLayer;

    public void Initialize(Vector2 moveVelocity, float maxLifetime = 4.5f)
    {
        velocity = moveVelocity;
        lifetime = maxLifetime;
        groundLayer = LayerMask.NameToLayer("Ground");
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(velocity * Time.deltaTime);
        transform.Rotate(0f, 0f, 260f * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.layer == groundLayer)
        {
            Destroy(gameObject);
        }
    }
}
