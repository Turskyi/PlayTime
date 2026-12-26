using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class RetroHUD : MonoBehaviour
{
    public static RetroHUD Instance { get; private set; }

    [Header("UI Text Components")]
    [SerializeField] private Text scoreText;
    [SerializeField] private Text gemsText;
    [SerializeField] private Text livesText;
    [SerializeField] private Text timeText;
    [SerializeField] private Text worldText;
    [SerializeField] private Text heartsText;

    [Header("Catchphrase Popups")]
    [SerializeField] private GameObject catchphrasePrefab;
    [SerializeField] private Canvas worldCanvas;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Update()
    {
        if (GameManager.Instance == null) return;

        string scoreLbl = GetLoc("SCORE");
        string gemsLbl = GetLoc("GEMS");
        string livesLbl = GetLoc("LIVES");
        string timeLbl = GetLoc("TIME");
        string healthLbl = GetLoc("HEALTH");

        if (scoreText != null)
            scoreText.text = scoreLbl + ": " + GameManager.Instance.score.ToString("D6");

        if (gemsText != null)
            gemsText.text = gemsLbl + " x " + GameManager.Instance.gems.ToString("D2");

        if (livesText != null)
            livesText.text = livesLbl + " x " + GameManager.Instance.lives;

        if (timeText != null)
            timeText.text = timeLbl + ": " + Mathf.CeilToInt(GameManager.Instance.levelTimer).ToString("D3");

        if (heartsText != null)
        {
            string heartDisplay = "";
            for (int i = 0; i < GameManager.Instance.currentHearts; i++)
            {
                heartDisplay += "♥ ";
            }
            heartsText.text = healthLbl + ": " + heartDisplay.TrimEnd();
        }
    }

    private string GetLoc(string key)
    {
        return LocalizationManager.Instance != null ? LocalizationManager.Instance.GetText(key) : key;
    }

    public void SetWorldName(string worldName)
    {
        if (worldText != null)
        {
            worldText.text = worldName;
        }
    }

    public void TriggerCatchphrase(string catchphrase, Vector3 position)
    {
        if (catchphrasePrefab != null && worldCanvas != null)
        {
            GameObject popup = Instantiate(catchphrasePrefab, position, Quaternion.identity, worldCanvas.transform);
            Text popupText = popup.GetComponentInChildren<Text>();
            if (popupText != null)
            {
                popupText.text = catchphrase;
            }
            StartCoroutine(AnimateCatchphrase(popup));
        }
    }

    private IEnumerator AnimateCatchphrase(GameObject popup)
    {
        if (popup == null) yield break;

        float duration = 1.0f;
        float elapsed = 0f;
        Vector3 startPos = popup.transform.position;

        while (elapsed < duration)
        {
            if (popup == null) yield break; // Safety check if scene reloads or popup destroyed
            elapsed += Time.deltaTime;
            popup.transform.position = startPos + new Vector3(0, elapsed * 1.5f, 0);
            yield return null;
        }

        if (popup != null)
        {
            Destroy(popup);
        }
    }
}
