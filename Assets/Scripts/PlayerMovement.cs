using System.Collections;
using UnityEngine;

/// <summary>
/// Top-down 8-directional player movement with facing tracking, knockback, and invulnerability frames.
/// </summary>
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private float invulnerabilityDuration = 1.2f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector2 input;
    private Vector2 facingDirection = Vector2.down;
    private bool isKnockedBack;
    private bool isInvulnerable;
    private float facingLockTimer;
    private bool isScripted;
    private bool isScriptedWalking;
    private Color baseColor = Color.white;

    private static readonly Color HurtColor = new Color(1f, 0.35f, 0.35f);
    private const float HurtFlashTime = 0.15f;

    public Vector2 FacingDirection => facingDirection;
    public bool IsInvulnerable => isInvulnerable;
    /// <summary>True while the player is walking, by input or in a cutscene (used by PlayerWalkAnimator).</summary>
    public bool IsMoving => isScriptedWalking || (!isKnockedBack && input.sqrMagnitude > 0.01f);

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) baseColor = spriteRenderer.color;
        if (!CompareTag("Player"))
        {
            tag = "Player";
        }
    }

    private void Update()
    {
        if (GameManager.Instance.IsPlayerLocked)
        {
            input = Vector2.zero;
            return;
        }

        ProcessInput();
    }

    private void FixedUpdate()
    {
        if (isKnockedBack || isScripted) return;

        if (GameManager.Instance.IsPlayerLocked)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = input * speed;
    }

    /// <summary>
    /// A hit in the middle of a combo: hurts, but doesn't push or make the player invulnerable,
    /// so the next one also lands. Finish the combo with <see cref="ApplyHit"/>.
    /// </summary>
    public void ApplyComboHit(float damage)
    {
        if (isInvulnerable) return;

        GameManager.Instance.TakeDamage(damage);
        if (GameManager.Instance.CurrentHealth > 0f) StartCoroutine(FlashRoutine());
    }

    public void ApplyHit(float damage, Vector2 knockbackVelocity, float knockbackDuration = 0.2f)
    {
        if (isInvulnerable) return;

        GameManager.Instance.TakeDamage(damage);
        if (GameManager.Instance.CurrentHealth <= 0f) return;

        StartCoroutine(FlashRoutine());
        StartCoroutine(KnockbackRoutine(knockbackVelocity, knockbackDuration));
        StartCoroutine(InvulnerabilityRoutine());
    }

    private void ProcessInput()
    {
        float xInput = Input.GetAxisRaw("Horizontal");
        float yInput = Input.GetAxisRaw("Vertical");
        input = new Vector2(xInput, yInput).normalized;

        if (facingLockTimer > 0f)
        {
            facingLockTimer -= Time.deltaTime;
            return;
        }

        if (input.sqrMagnitude > 0.01f)
        {
            facingDirection = input;
        }
    }

    /// <summary>Turns the player toward a direction (e.g. a stick swing) and keeps it for a moment.</summary>
    public void FaceTowards(Vector2 direction, float holdSeconds)
    {
        if (direction.sqrMagnitude < 0.0001f) return;
        facingDirection = direction.normalized;
        facingLockTimer = Mathf.Max(0f, holdSeconds);
    }

    /// <summary>Hands control to a cutscene: no physics or input until the scene changes.</summary>
    public void BeginScripted()
    {
        isScripted = true;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
    }

    /// <summary>Walks in a straight line. Only during a cutscene (see <see cref="BeginScripted"/>).</summary>
    public IEnumerator WalkTo(Vector2 target, float walkSpeed)
    {
        Vector2 path = target - (Vector2)transform.position;
        if (path.sqrMagnitude < 0.0001f) yield break;

        facingDirection = path.normalized;
        isScriptedWalking = true;
        while ((Vector2)transform.position != target)
        {
            Vector2 next = Vector2.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);
            transform.position = new Vector3(next.x, next.y, transform.position.z);
            yield return null;
        }
        isScriptedWalking = false;
    }

    public void FaceScripted(Vector2 direction)
    {
        facingDirection = direction;
    }

    private IEnumerator KnockbackRoutine(Vector2 knockbackVelocity, float duration)
    {
        isKnockedBack = true;
        rb.linearVelocity = knockbackVelocity;
        yield return new WaitForSeconds(duration);
        isKnockedBack = false;
    }

    private IEnumerator FlashRoutine()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = HurtColor;
        yield return new WaitForSeconds(HurtFlashTime);
        spriteRenderer.color = baseColor;
    }

    private IEnumerator InvulnerabilityRoutine()
    {
        isInvulnerable = true;
        float elapsed = 0f;
        const float blinkStep = 0.12f;

        while (elapsed < invulnerabilityDuration)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = !spriteRenderer.enabled;
            }

            yield return new WaitForSeconds(blinkStep);
            elapsed += blinkStep;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }

        isInvulnerable = false;
    }
}
