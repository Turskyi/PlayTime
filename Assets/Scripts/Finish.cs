using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Finish : MonoBehaviour
{
    private AudioSource finishSound;
    private bool levelCompleted = false;

    private void Start()
    {
        finishSound = GetComponent<AudioSource>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if ((collision.gameObject.CompareTag("Player") || collision.gameObject.name == "Player") && !levelCompleted)
        {
            levelCompleted = true;

            // Unparent player from moving platform immediately to prevent scene graph corruption
            collision.gameObject.transform.SetParent(null);

            if (finishSound != null)
            {
                finishSound.Play();
            }

            if (GameManager.Instance != null)
            {
                int timeBonus = Mathf.CeilToInt(GameManager.Instance.levelTimer) * 10;
                GameManager.Instance.AddScore(timeBonus);
                GameManager.Instance.UnlockNextLevel(SceneManager.GetActiveScene().buildIndex);
                GameManager.Instance.ResetCheckpoint();
            }

            if (RetroHUD.Instance != null)
            {
                RetroHUD.Instance.TriggerCatchphrase("VICTORY!", transform.position + Vector3.up * 1.5f);
            }

            StartCoroutine(CompleteLevelRoutine());
        }
    }

    private IEnumerator CompleteLevelRoutine()
    {
        yield return new WaitForSeconds(2f);

        string currentSceneName = SceneManager.GetActiveScene().name;

        if (currentSceneName == "Level 1")
        {
            SceneManager.LoadScene("Level 2");
        }
        else if (currentSceneName == "Level 2")
        {
            SceneManager.LoadScene("Level 3");
        }
        else if (currentSceneName == "Level 3")
        {
            SceneManager.LoadScene("Level 4");
        }
        else if (currentSceneName == "Level 4")
        {
            SceneManager.LoadScene("Level 5");
        }
        else if (currentSceneName == "Level 5")
        {
            SceneManager.LoadScene("Level 6");
        }
        else if (currentSceneName == "Level 6")
        {
            SceneManager.LoadScene("Level 7");
        }
        else if (currentSceneName == "Level 7")
        {
            SceneManager.LoadScene("Level 8");
        }
        else if (currentSceneName == "Level 8")
        {
            SceneManager.LoadScene("End Screen");
        }
        else
        {
            int nextSceneIndex = SceneManager.GetActiveScene().buildIndex + 1;
            if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(nextSceneIndex);
            }
            else
            {
                SceneManager.LoadScene("End Screen");
            }
        }
    }
}
