using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StickyPlatform : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player") || collision.gameObject.name == "Player")
        {
            collision.gameObject.transform.SetParent(transform);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player") || collision.gameObject.name == "Player")
        {
            if (collision.gameObject.transform.parent == transform)
            {
                collision.gameObject.transform.SetParent(null);
            }
        }
    }

    private void OnDisable()
    {
        transform.DetachChildren();
    }

    private void OnDestroy()
    {
        transform.DetachChildren();
    }
}
