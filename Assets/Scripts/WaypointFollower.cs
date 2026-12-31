using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class WaypointFollower : MonoBehaviour
{
    [SerializeField] private GameObject[] waypoints;
    private int currentWaypointIndex = 0;

    [SerializeField] private float speed = 2f;

    private Rigidbody2D rigidbody2d;

    // Horizontal speed of the platform in units per second. PlayerMovement reads
    // this to carry the player standing on the platform.
    public float VelocityX { get; private set; }

    private void Start()
    {
        rigidbody2d = GetComponent<Rigidbody2D>();
        if (rigidbody2d != null)
        {
            rigidbody2d.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    private void FixedUpdate()
    {
        VelocityX = 0f;
        if (waypoints == null || waypoints.Length == 0) return;
        if (currentWaypointIndex >= waypoints.Length) return;
        if (waypoints[currentWaypointIndex] == null) return;

        Vector2 currentPos = rigidbody2d != null ? rigidbody2d.position : transform.position;
        Vector2 targetPos = waypoints[currentWaypointIndex].transform.position;

        if (Vector2.Distance(targetPos, currentPos) < .1f)
        {
            currentWaypointIndex++;
            if (currentWaypointIndex >= waypoints.Length)
            {
                currentWaypointIndex = 0;
            }
        }

        if (currentWaypointIndex < waypoints.Length && waypoints[currentWaypointIndex] != null)
        {
            Vector2 nextPos = Vector2.MoveTowards(currentPos, waypoints[currentWaypointIndex].transform.position, Time.fixedDeltaTime * speed);
            VelocityX = (nextPos.x - currentPos.x) / Time.fixedDeltaTime;
            if (rigidbody2d != null)
            {
                rigidbody2d.MovePosition(nextPos);
            }
            else
            {
                transform.position = nextPos;
            }
        }
    }
}
