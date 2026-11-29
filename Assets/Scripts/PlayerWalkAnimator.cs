using UnityEngine;

/// <summary>
/// 4-direction walk cycle for the player using the frames from walk_sheet_1x.
/// Plays the row that matches the facing direction while walking; shows that row's first frame when idle.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerWalkAnimator : MonoBehaviour
{
    [Header("Cuadros por direccion (walk_sheet_1x)")]
    [SerializeField] private Sprite[] downFrames;
    [SerializeField] private Sprite[] rightFrames;
    [SerializeField] private Sprite[] leftFrames;
    [SerializeField] private Sprite[] upFrames;

    [Header("Velocidad")]
    [Tooltip("Cuadros por segundo al caminar.")]
    [SerializeField] private float framesPerSecond = 12f;
    [Tooltip("Cuadro que se muestra al estar quieto (indice dentro de la fila).")]
    [SerializeField] private int idleFrame = 0;

    private SpriteRenderer spriteRenderer;
    private PlayerMovement movement;
    private Sprite[] currentRow;
    private float frameTimer;
    private int frameIndex;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        movement = GetComponent<PlayerMovement>();
        currentRow = downFrames;
        spriteRenderer.flipX = false;
    }

    private void LateUpdate()
    {
        Vector2 facing = movement != null ? movement.FacingDirection : Vector2.down;
        Sprite[] row = RowFor(facing);
        if (row == null || row.Length == 0) return;

        if (row != currentRow)
        {
            currentRow = row;
            frameIndex = 0;
            frameTimer = 0f;
        }

        bool walking = movement != null && movement.IsMoving && !GameManager.Instance.IsInputBlocked;
        if (walking)
        {
            frameTimer += Time.deltaTime * Mathf.Max(0.01f, framesPerSecond);
            while (frameTimer >= 1f)
            {
                frameTimer -= 1f;
                frameIndex = (frameIndex + 1) % row.Length;
            }
        }
        else
        {
            frameIndex = Mathf.Clamp(idleFrame, 0, row.Length - 1);
            frameTimer = 0f;
        }

        Sprite next = row[frameIndex];
        if (next != null && spriteRenderer.sprite != next)
        {
            spriteRenderer.sprite = next;
        }
    }

    private Sprite[] RowFor(Vector2 facing)
    {
        // Horizontal wins on diagonals so strafing left/right shows the side view.
        if (Mathf.Abs(facing.x) >= Mathf.Abs(facing.y) && Mathf.Abs(facing.x) > 0.01f)
        {
            return facing.x > 0f ? rightFrames : leftFrames;
        }
        return facing.y > 0f ? upFrames : downFrames;
    }
}
