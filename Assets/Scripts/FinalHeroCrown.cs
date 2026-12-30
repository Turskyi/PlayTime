using UnityEngine;

// Grand Finale Victory Relic: Final Hero Crown (Level 8: Cosmic Aurora Citadel).
// Claims the crown right before the final Victory Flagpole transition to End Screen.
public class FinalHeroCrown : MonoBehaviour
{
    [SerializeField] private AudioSource claimSound;
    private bool claimed = false;
    private Vector3 startPos;

    private void Start()
    {
        startPos = transform.position;
    }

    private void Update()
    {
        if (!claimed)
        {
            transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * 2.8f) * 0.22f);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (claimed) return;
        if (!collision.gameObject.CompareTag("Player") && collision.gameObject.name != "Player") return;

        claimed = true;
        if (claimSound != null)
        {
            claimSound.Play();
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(2500);
        }
        if (RetroHUD.Instance != null)
        {
            RetroHUD.Instance.TriggerCatchphrase("HERO CROWNED!", transform.position + Vector3.up * 1.4f);
        }
        Destroy(gameObject, 0.2f);
    }
}
