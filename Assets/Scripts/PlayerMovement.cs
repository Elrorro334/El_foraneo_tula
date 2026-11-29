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

    public Vector2 FacingDirection => facingDirection;
    public bool IsInvulnerable => isInvulnerable;
    /// <summary>True while the player is walking under their own control (used by PlayerWalkAnimator).</summary>
    public bool IsMoving => !isKnockedBack && input.sqrMagnitude > 0.01f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (!CompareTag("Player"))
        {
            tag = "Player";
        }
    }

    private void Update()
    {
        if (GameManager.Instance.IsInputBlocked)
        {
            input = Vector2.zero;
            return;
        }

        ProcessInput();
    }

    private void FixedUpdate()
    {
        if (isKnockedBack) return;

        if (GameManager.Instance.IsInputBlocked)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = input * speed;
    }

    public void ApplyHit(float damage, Vector2 knockbackVelocity, float knockbackDuration = 0.2f)
    {
        if (isInvulnerable) return;

        GameManager.Instance.TakeDamage(damage);
        if (GameManager.Instance.CurrentHealth <= 0f) return;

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

    private IEnumerator KnockbackRoutine(Vector2 knockbackVelocity, float duration)
    {
        isKnockedBack = true;
        rb.linearVelocity = knockbackVelocity;
        yield return new WaitForSeconds(duration);
        isKnockedBack = false;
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
