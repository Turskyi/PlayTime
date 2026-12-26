using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WorldMapManager : MonoBehaviour
{
    [System.Serializable]
    public class MapNode
    {
        public string levelName;
        public int levelIndex;
        public Transform nodeTransform;
        public string worldTitle;
    }

    [SerializeField] private MapNode[] mapNodes;
    [SerializeField] private Transform playerIcon;
    [SerializeField] private Text levelTitleText;
    [SerializeField] private AudioSource moveSound;
    [SerializeField] private AudioSource selectSound;

    private int currentNodeIndex = 0;

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            // Clamp node index to max unlocked
            currentNodeIndex = Mathf.Clamp(GameManager.Instance.maxUnlockedLevel - 1, 0, mapNodes.Length - 1);
        }
        UpdateNodePosition();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
        {
            MoveNode(1);
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
        {
            MoveNode(-1);
        }

        if (Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.Return))
        {
            SelectLevel();
        }
    }

    private void MoveNode(int direction)
    {
        int targetIndex = currentNodeIndex + direction;
        int maxUnlocked = GameManager.Instance != null ? GameManager.Instance.maxUnlockedLevel : 1;

        if (targetIndex >= 0 && targetIndex < mapNodes.Length && targetIndex < maxUnlocked)
        {
            currentNodeIndex = targetIndex;
            if (moveSound != null) moveSound.Play();
            UpdateNodePosition();
        }
    }

    private void UpdateNodePosition()
    {
        if (mapNodes != null && mapNodes.Length > currentNodeIndex)
        {
            MapNode node = mapNodes[currentNodeIndex];
            if (playerIcon != null && node.nodeTransform != null)
            {
                playerIcon.position = node.nodeTransform.position;
            }
            if (levelTitleText != null)
            {
                levelTitleText.text = node.worldTitle + ": " + node.levelName;
            }
        }
    }

    public void SelectLevel()
    {
        if (mapNodes != null && mapNodes.Length > currentNodeIndex)
        {
            if (selectSound != null) selectSound.Play();
            SceneManager.LoadScene(mapNodes[currentNodeIndex].levelName);
        }
    }
}
