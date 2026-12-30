using UnityEngine;

// Rhythmic aurora phase bridge (Level 8: Cosmic Aurora Citadel).
// Alternates between Solid, Warning (flickering magenta-gold telegraph), and Ghost (phased out).
// Self-contained opt-in component; Levels 1-7 are unaffected.
public class StarlightPhasePlatform : MonoBehaviour
{
    [SerializeField] private float solidDuration = 2.4f;
    [SerializeField] private float warningDuration = 0.85f;
    [SerializeField] private float ghostDuration = 1.6f;
    [SerializeField] private float phaseOffset = 0f;

    private BoxCollider2D solidCollider;
    private SpriteRenderer spriteRenderer;
    private Color solidColor = Color.white;
    private static readonly Color WarningColor = new Color(1.0f, 0.56f, 0.92f, 0.88f);
    private static readonly Color GhostColor = new Color(0.55f, 0.72f, 1.0f, 0.16f);

    public float SolidDuration => solidDuration;
    public float WarningDuration => warningDuration;
    public float GhostDuration => ghostDuration;
    public float PhaseOffset => phaseOffset;

    private void Awake()
    {
        solidCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            solidColor = spriteRenderer.color;
        }
    }

    private void Update()
    {
        float cycle = solidDuration + warningDuration + ghostDuration;
        if (cycle <= 0.01f) return;

        float t = Mathf.Repeat(Time.time + phaseOffset, cycle);
        if (t < solidDuration)
        {
            SetState(solid: true, solidColor);
        }
        else if (t < solidDuration + warningDuration)
        {
            float pulse = Mathf.Sin((t - solidDuration) * 28f) * 0.5f + 0.5f;
            SetState(solid: true, Color.Lerp(solidColor, WarningColor, pulse));
        }
        else
        {
            SetState(solid: false, GhostColor);
        }
    }

    private void SetState(bool solid, Color tint)
    {
        if (solidCollider != null && solidCollider.enabled != solid)
        {
            solidCollider.enabled = solid;
        }
        if (spriteRenderer != null)
        {
            spriteRenderer.color = tint;
        }
    }
}
