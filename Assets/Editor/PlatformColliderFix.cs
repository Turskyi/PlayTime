using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Replaces the terrain TilemapCollider2D with one BoxCollider2D per platform.
// Box colliders are flat rectangles: no per-tile seams (fixes the "invisible wall"
// snagging) and they behave identically in the editor and in builds.
// Run with: Unity -batchmode -quit -projectPath <project> -executeMethod PlatformColliderFix.FixLevel3
public static class PlatformColliderFix
{
    // (startX, width, topTileY) exactly as passed to CreatePlatform in Level3Builder.
    private static readonly (int x, int w, int topY)[] Level3Platforms =
    {
        (-16, 11, -3), (-5, 5, -1), (0, 14, 0), (17, 6, 2), (26, 11, 3),
        (40, 6, 5), (49, 5, 7), (58, 6, 9), (70, 7, 15), (81, 9, 17), (93, 4, 19)
    };

    public static void FixLevel3()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Level 3.unity", OpenSceneMode.Single);
        Tilemap terrain = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Tilemap map in root.GetComponentsInChildren<Tilemap>(true))
            {
                if (map.name == "Cyan Stone") { terrain = map; break; }
            }
        }
        if (terrain == null) { Debug.LogError("FIX: Cyan Stone tilemap not found"); return; }

        // Disable the tilemap collider (source of the per-tile seams)
        TilemapCollider2D tileCol = terrain.GetComponent<TilemapCollider2D>();
        if (tileCol != null) tileCol.enabled = false;

        // Add one box collider per platform. Platform cells span world
        // x[startX, startX+width], y[topTileY-3, topTileY+1] (tilemap is at origin, unit scale).
        foreach (var (x, w, topY) in Level3Platforms)
        {
            var box = terrain.gameObject.AddComponent<BoxCollider2D>();
            box.offset = new Vector2(x + w * 0.5f, topY - 1f);
            box.size = new Vector2(w, 4f);
        }
        Debug.Log("FIX: added " + Level3Platforms.Length + " box colliders, tilemap collider disabled");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("FIX: Level 3 scene saved");

        // Verify: settle the player on the Floor platform and check ground detection
        GameObject player = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == "Player") { player = root; break; }
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        Collider2D col = player.GetComponent<Collider2D>();

        SimulationMode2D prev = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        try
        {
            rb.velocity = Vector2.zero;
            for (int i = 0; i < 120; i++) Physics2D.Simulate(1f / 60f);
            Debug.Log("FIX: player settledY=" + rb.position.y.ToString("F3") + " (expect ~1.977 on Floor top y=1)");

            RaycastHit2D hit = Physics2D.BoxCast(col.bounds.center, col.bounds.size, 0f, Vector2.down, .1f, 1 << 6);
            Debug.Log("FIX: groundBoxCastHit=" + (hit.collider != null)
                + (hit.collider != null ? " hitName=" + hit.collider.name + " hitPointY=" + hit.point.y.ToString("F3") : ""));

            // Run test with velocity maintained each step (like the script does)
            Vector2 start = rb.position;
            for (int i = 0; i < 60; i++)
            {
                rb.velocity = new Vector2(7f, rb.velocity.y);
                Physics2D.Simulate(1f / 60f);
            }
            float dx = rb.position.x - start.x;
            Debug.Log("FIX: run dx=" + dx.ToString("F3") + " over 1s at speed 7 (expect ~7 if no catching)");
        }
        finally
        {
            Physics2D.simulationMode = prev;
        }
        Debug.Log("FIX: done");
    }
}
