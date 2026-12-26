using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SecretSnail : MonoBehaviour
{
    [SerializeField] private AudioSource waveSound;
    private bool isFound = false;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isFound) return;

        if (collision.gameObject.CompareTag("Player") || collision.gameObject.name == "Player")
        {
            isFound = true;
            if (waveSound != null) waveSound.Play();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(500);
            }

            if (RetroHUD.Instance != null)
            {
                RetroHUD.Instance.TriggerCatchphrase("ALGEBRAIC!", transform.position + Vector3.up * 1.2f);
            }

            Destroy(gameObject, 0.3f);
        }
    }
}
