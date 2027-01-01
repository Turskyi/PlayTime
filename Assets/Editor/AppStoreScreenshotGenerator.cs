using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AppStoreScreenshotGenerator
{
    private const int Width = 2880;
    private const int Height = 1800;
    private const string OutputDir = "AppStoreScreenshots";

    [MenuItem("Tools/Generate App Store Screenshots")]
    public static void GenerateAllScreenshots()
    {
        string projectPath = Directory.GetCurrentDirectory();
        string outPath = Path.Combine(projectPath, OutputDir);
        if (!Directory.Exists(outPath))
        {
            Directory.CreateDirectory(outPath);
        }

        Debug.Log("Starting App Store screenshot generation...");

        CaptureScene("Assets/Scenes/Start Screen.unity", "01_StartScreen_2880x1800.png", new Vector3(0f, 0f, -10f), null);
        CaptureScene("Assets/Scenes/Level 1.unity", "02_Level1_Grasslands_2880x1800.png", new Vector3(2f, 2f, -10f), new Vector3(0f, 1.2f, 0f));
        CaptureScene("Assets/Scenes/Level 3.unity", "03_Level3_Cavern_2880x1800.png", new Vector3(31f, 3.5f, -10f), new Vector3(28.5f, 2.5f, 0f));
        CaptureScene("Assets/Scenes/Level 4.unity", "04_Level4_CarpathianPines_2880x1800.png", new Vector3(48f, 7f, -10f), new Vector3(44f, 5.5f, 0f));
        CaptureScene("Assets/Scenes/Level 5.unity", "05_Level5_SunTemple_2880x1800.png", new Vector3(175f, 27f, -10f), new Vector3(170f, 26.5f, 0f));
        CaptureScene("Assets/Scenes/Level 6.unity", "06_Level6_GlacialAbyss_2880x1800.png", new Vector3(50f, 6f, -10f), new Vector3(45f, 4.5f, 0f));
        CaptureScene("Assets/Scenes/Level 7.unity", "07_Level7_PrairieCitadel_2880x1800.png", new Vector3(120f, 10f, -10f), new Vector3(115f, 8.5f, 0f));
        CaptureScene("Assets/Scenes/Level 8.unity", "08_Level8_CosmicAurora_2880x1800.png", new Vector3(340f, 24f, -10f), new Vector3(330f, 23.5f, 0f));

        Debug.Log("Finished App Store screenshot generation. Output: " + outPath);
    }

    private static void CaptureScene(string scenePath, string fileName, Vector3 cameraPos, Vector3? playerPos)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        GameObject cameraObject = GameObject.FindWithTag("MainCamera");
        if (cameraObject == null) cameraObject = GameObject.Find("Main Camera");
        if (cameraObject == null)
        {
            Camera c = Object.FindObjectOfType<Camera>();
            if (c != null) cameraObject = c.gameObject;
        }

        if (cameraObject == null)
        {
            Debug.LogError("No camera found in " + scenePath);
            return;
        }

        Camera cam = cameraObject.GetComponent<Camera>();
        cameraObject.transform.position = cameraPos;
        cam.orthographicSize = 5f;

        if (playerPos.HasValue)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null) player = GameObject.Find("Player");
            if (player != null)
            {
                player.transform.position = playerPos.Value;
            }
        }

        Canvas[] canvases = Object.FindObjectsOfType<Canvas>();
        RenderMode[] origModes = new RenderMode[canvases.Length];
        Camera[] origCameras = new Camera[canvases.Length];

        for (int i = 0; i < canvases.Length; i++)
        {
            origModes[i] = canvases[i].renderMode;
            origCameras[i] = canvases[i].worldCamera;
            canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
            canvases[i].worldCamera = cam;
        }

        RenderTexture rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 8;
        cam.targetTexture = rt;
        RenderTexture.active = rt;

        cam.Render();

        Texture2D screenShot = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        screenShot.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        screenShot.Apply();

        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);

        for (int i = 0; i < canvases.Length; i++)
        {
            canvases[i].renderMode = origModes[i];
            canvases[i].worldCamera = origCameras[i];
        }

        byte[] bytes = screenShot.EncodeToPNG();
        Object.DestroyImmediate(screenShot);

        string savePath = Path.Combine(Directory.GetCurrentDirectory(), OutputDir, fileName);
        File.WriteAllBytes(savePath, bytes);
        Debug.Log("Saved screenshot: " + savePath + " (" + bytes.Length + " bytes)");
    }
}
