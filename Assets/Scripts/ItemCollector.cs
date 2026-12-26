using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

public class ItemCollector : MonoBehaviour
{
    [FormerlySerializedAs("bananasText")]
    [SerializeField] private Text gemsText;

    [SerializeField] private AudioSource collectionSoundEffect;

    private int localGems = 0;

    private void Start()
    {
        UpdateGemsUI();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        string tag = collision.gameObject.tag;
        string objName = collision.gameObject.name;

        // Crystal Gems
        if (tag == "Gem" || tag == "Banana" || objName.Contains("Gem") || objName.Contains("Banana"))
        {
            PlayCollectionSound();
            Destroy(collision.gameObject);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddGems(1);
            }
            else
            {
                localGems++;
            }

            UpdateGemsUI();
        }
        else if (tag == "Pancake" || objName.Contains("Pancake"))
        {
            PlayCollectionSound();
            Destroy(collision.gameObject);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.Heal(1);
            }
            if (RetroHUD.Instance != null)
            {
                RetroHUD.Instance.TriggerCatchphrase("+1 HEART!", collision.transform.position + Vector3.up);
            }
        }
        else if (tag == "SecretTome" || objName.Contains("SecretTome"))
        {
            PlayCollectionSound();
            Destroy(collision.gameObject);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(1000);
            }
            if (RetroHUD.Instance != null)
            {
                RetroHUD.Instance.TriggerCatchphrase("MATHEMATICAL!", collision.transform.position + Vector3.up);
            }
        }
        else if (tag == "SecretSnail" || objName.Contains("SecretSnail"))
        {
            PlayCollectionSound();
            Destroy(collision.gameObject);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(500);
            }
            if (RetroHUD.Instance != null)
            {
                RetroHUD.Instance.TriggerCatchphrase("ALGEBRAIC!", collision.transform.position + Vector3.up);
            }
        }
    }

    public void UpdateGemsUI()
    {
        if (gemsText != null)
        {
            string label = "GEMS";
            if (LocalizationManager.Instance != null)
            {
                label = LocalizationManager.Instance.GetText("GEMS");
            }
            int total = GameManager.Instance != null ? GameManager.Instance.gems : localGems;
            gemsText.text = label + " x " + total.ToString("D2");
        }
    }

    private void PlayCollectionSound()
    {
        if (collectionSoundEffect != null)
        {
            collectionSoundEffect.Play();
        }
    }
}
