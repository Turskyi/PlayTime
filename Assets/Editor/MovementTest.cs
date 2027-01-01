using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Batch-mode physics verification for the player. Run with:
// Unity -batchmode -quit -projectPath <project> -executeMethod MovementTest.RunTests
public static class MovementTest
{
    public static void RunTests()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Level 1.unity", OpenSceneMode.Single);
        GameObject player = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Player") { player = root; break; }
        }
        if (player == null) { Debug.LogError("TEST: Player not found"); return; }

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        Collider2D col = player.GetComponent<Collider2D>();
        if (rb == null || col == null) { Debug.LogError("TEST: Player missing Rigidbody2D/Collider2D"); return; }

        SimulationMode2D prev = Physics2D.simulationMode;
        Physics2D.simulationMode = SimulationMode2D.Script;
        int groundLayer = 1 << 6; // "Ground" layer, matches jumpableGround mask
        try
        {
            foreach (float edgeRadius in new[] { 0f, 0.1f })
            {
                if (col is BoxCollider2D box) box.edgeRadius = edgeRadius;
                rb.velocity = Vector2.zero;
                for (int i = 0; i < 120; i++) Physics2D.Simulate(1f / 60f);
                Vector2 settled = rb.position;

                // Replicate PlayerMovement.GetGroundCollider() exactly
                RaycastHit2D hit = Physics2D.BoxCast(col.bounds.center, col.bounds.size, 0f, Vector2.down, .1f, groundLayer);
                Debug.Log("TEST: edgeRadius=" + edgeRadius
                    + " settledY=" + settled.y.ToString("F3")
                    + " colliderBottomY=" + (col.bounds.min.y).ToString("F3")
                    + " groundBoxCastHit=" + (hit.collider != null)
                    + (hit.collider != null ? " hitName=" + hit.collider.name : ""));
            }
        }
        finally
        {
            Physics2D.simulationMode = prev;
        }
        Debug.Log("TEST: done");
    }
}
