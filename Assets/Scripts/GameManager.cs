using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Player Stats")]
    public int maxLives = 5;
    public int lives = 3;
    public int maxHearts = 3;
    public int currentHearts = 3;
    public int score = 0;
    public int gems = 0;

    [Header("Level Timer")]
    public float levelTimer = 300f;
    public bool isTimerRunning = false;

    [Header("Checkpoint System")]
    public Vector3 activeCheckpointPosition;
    public bool hasActiveCheckpoint = false;

    [Header("Overworld Progression")]
    public int maxUnlockedLevel = 1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (isTimerRunning && levelTimer > 0)
        {
            levelTimer -= Time.deltaTime;
            if (levelTimer <= 0)
            {
                levelTimer = 0;
                isTimerRunning = false;
                OnTimerExpired();
            }
        }

        // Mac Shortcuts & Window Management
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName == "Start Screen" || sceneName == "End Screen")
            {
                QuitGame();
            }
            else
            {
                SceneManager.LoadScene("WorldMap");
            }
        }

        // Cmd+Q or Cmd+W to Quit instantly on macOS
        if ((Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand)) && (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.W)))
        {
            QuitGame();
        }

        // Cmd+F to Toggle Fullscreen / Windowed Mode
        if ((Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand)) && Input.GetKeyDown(KeyCode.F))
        {
            Screen.fullScreen = !Screen.fullScreen;
        }
    }

    public void AddScore(int amount)
    {
        score += amount;
    }

    public void AddGems(int amount)
    {
        gems += amount;
        AddScore(amount * 10);

        if (gems >= 100)
        {
            gems -= 100;
            AddLife();
        }
    }

    public void AddLife()
    {
        if (lives < maxLives)
        {
            lives++;
        }
    }

    public void Heal(int amount)
    {
        currentHearts = Mathf.Min(currentHearts + amount, maxHearts);
    }

    public bool TakeDamage(int damage)
    {
        currentHearts -= damage;
        if (currentHearts <= 0)
        {
            currentHearts = 0;
            return true; // Fatal hit for this life
        }
        return false;
    }

    public void SetCheckpoint(Vector3 position)
    {
        activeCheckpointPosition = position;
        hasActiveCheckpoint = true;
    }

    public void ResetCheckpoint()
    {
        hasActiveCheckpoint = false;
        activeCheckpointPosition = Vector3.zero;
    }

    public void StartLevelTimer(float duration = 300f)
    {
        levelTimer = duration;
        isTimerRunning = true;
    }

    private void OnTimerExpired()
    {
        // Find player and trigger death when timer reaches 0
        PlayerLife playerLife = FindObjectOfType<PlayerLife>();
        if (playerLife != null)
        {
            playerLife.DieFromTimer();
        }
    }

    public void UnlockNextLevel(int currentLevelIndex)
    {
        if (currentLevelIndex >= maxUnlockedLevel)
        {
            maxUnlockedLevel = currentLevelIndex + 1;
        }
    }

    public void ResetFullGame()
    {
        lives = 3;
        currentHearts = maxHearts;
        score = 0;
        gems = 0;
        ResetCheckpoint();
        maxUnlockedLevel = 1;
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
