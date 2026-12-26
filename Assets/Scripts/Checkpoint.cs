using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    private bool isActivated = false;
    [SerializeField] private AudioSource checkpointAudio;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color activatedColor = Color.yellow;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player") || collision.gameObject.name == "Player")
        {
            if (!isActivated)
            {
                ActivateCheckpoint();
            }
        }
    }

    private void ActivateCheckpoint()
    {
        isActivated = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetCheckpoint(transform.position);
        }

        if (checkpointAudio != null)
        {
            checkpointAudio.Play();
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = activatedColor;
        }

        if (RetroHUD.Instance != null)
        {
            RetroHUD.Instance.TriggerCatchphrase("CHECKPOINT!", transform.position + Vector3.up * 1.5f);
        }
    }
}
