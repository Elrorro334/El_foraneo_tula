using UnityEngine;

/// <summary>
/// Simple sprite-swap animation for NPCs (Duni, police, Rectora):
/// walk cycle while moving, a slow breathing loop while idle, and an occasional blink.
/// Movement is read from the Rigidbody2D velocity if there is one, otherwise from the position change.
/// Only swaps the sprite, so flipX and color tints set by other scripts keep working.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class NPCSpriteAnimator : MonoBehaviour
{
    [Header("Cuadros")]
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite blinkFrame;

    [Header("Velocidad")]
    [SerializeField] private float walkFramesPerSecond = 8f;
    [SerializeField] private float idleFramesPerSecond = 1.5f;
    [Tooltip("Velocidad minima (unidades/s) para considerar que esta caminando.")]
    [SerializeField] private float moveThreshold = 0.1f;

    [Header("Parpadeo")]
    [SerializeField] private Vector2 blinkInterval = new Vector2(2.5f, 5f);
    [SerializeField] private float blinkDuration = 0.12f;

    private const float MovingHoldTime = 0.12f;

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D body;
    private Vector3 lastPosition;
    private float movingHold;
    private float walkTimer;
    private float idleTimer;
    private float nextBlinkTime;
    private float blinkEndTime;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        lastPosition = transform.position;
        // Desync NPCs so they don't all breathe/blink at the same time
        idleTimer = Random.value * 10f;
        ScheduleBlink();
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        float speed = body != null && body.bodyType == RigidbodyType2D.Dynamic
            ? body.linearVelocity.magnitude
            : (transform.position - lastPosition).magnitude / dt;
        lastPosition = transform.position;

        if (speed > moveThreshold) movingHold = MovingHoldTime;
        else movingHold -= dt;
        bool moving = movingHold > 0f && walkFrames != null && walkFrames.Length > 0;

        Sprite next;
        if (moving)
        {
            walkTimer += dt * walkFramesPerSecond;
            next = walkFrames[(int)walkTimer % walkFrames.Length];
        }
        else
        {
            walkTimer = 0f;
            idleTimer += dt * idleFramesPerSecond;
            next = idleFrames != null && idleFrames.Length > 0
                ? idleFrames[(int)idleTimer % idleFrames.Length]
                : spriteRenderer.sprite;

            if (blinkFrame != null)
            {
                if (Time.time >= nextBlinkTime)
                {
                    blinkEndTime = Time.time + blinkDuration;
                    ScheduleBlink();
                }
                if (Time.time < blinkEndTime) next = blinkFrame;
            }
        }

        if (next != null && spriteRenderer.sprite != next)
        {
            spriteRenderer.sprite = next;
        }
    }

    private void ScheduleBlink()
    {
        nextBlinkTime = Time.time + Random.Range(blinkInterval.x, Mathf.Max(blinkInterval.x, blinkInterval.y));
    }
}
