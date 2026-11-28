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
    private bool isFacingRight = true;
    private bool isKnockedBack;
    private bool isInvulnerable;

    public Vector2 FacingDirection => facingDirection;
    public bool IsInvulnerable => isInvulnerable;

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
        Flip();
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

        if (input.sqrMagnitude > 0.01f)
        {
            facingDirection = input;
        }
    }

    private void Flip()
    {
        if ((isFacingRight && input.x < 0f) || (!isFacingRight && input.x > 0f))
        {
            Vector3 scale = transform.localScale;
            scale.x *= -1f;
            transform.localScale = scale;
            isFacingRight = !isFacingRight;
        }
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
