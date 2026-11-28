using UnityEngine;

/// <summary>
/// University police enemy: patrols a route, chases on sight, scolds and strikes for 0.5 life, and can be stunned by the stick.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PoliceAI : MonoBehaviour
{
    [Header("Patrullaje y Persecucion")]
    [SerializeField] private float patrolSpeed = 2.0f;
    [SerializeField] private float chaseSpeed = 3.7f;
    [SerializeField] private float visionRange = 5.5f;
    [SerializeField] private float loseSightRange = 7.5f;
    [SerializeField] private float catchDistance = 0.85f;
    [SerializeField] private Vector2[] patrolOffsets = new Vector2[]
    {
        new Vector2(0f, 0f),
        new Vector2(4f, 0f),
        new Vector2(4f, 3f),
        new Vector2(0f, 3f)
    };

    [Header("Ataque con Macana")]
    [SerializeField] private float damage = 0.5f;
    [SerializeField] private float knockbackForce = 7.5f;
    [SerializeField] private float attackCooldown = 1.8f;
    [SerializeField] private string[] scoldPhrases = new string[]
    {
        "¡Ey! ¿Qué andas haciendo recogiendo basura a estas horas? ¡A tu salón!",
        "¡Joven! Está prohibido rondar recogiendo cosas en la explanada. ¡Te voy a reportar!",
        "¡Alto ahí! ¿No deberías estar en clases en vez de andar en el pasillo?"
    };

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector2 originPos;
    private int patrolIndex;
    private float stunTimer;
    private float cooldownTimer;
    private bool isChasing;
    private bool isScolding;
    private PlayerMovement cachedPlayer;
    private Color baseColor = Color.white;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
        }

        originPos = transform.position;
    }

    private void Update()
    {
        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0f && spriteRenderer != null)
            {
                spriteRenderer.color = baseColor;
            }
        }

        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
        }
    }

    private void FixedUpdate()
    {
        if (GameManager.Instance.IsInputBlocked || isScolding || stunTimer > 0f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (cachedPlayer == null)
        {
            cachedPlayer = FindFirstObjectByType<PlayerMovement>();
        }

        if (cachedPlayer == null)
        {
            Patrol();
            return;
        }

        float distToPlayer = Vector2.Distance(transform.position, cachedPlayer.transform.position);

        if (!isChasing && distToPlayer <= visionRange && cooldownTimer <= 0f)
        {
            isChasing = true;
        }
        else if (isChasing && distToPlayer > loseSightRange)
        {
            isChasing = false;
        }

        if (isChasing)
        {
            if (distToPlayer <= catchDistance && cooldownTimer <= 0f && !cachedPlayer.IsInvulnerable)
            {
                TriggerScoldAndHit();
                return;
            }

            MoveTowards(cachedPlayer.transform.position, chaseSpeed);
        }
        else
        {
            Patrol();
        }
    }

    public void Stun(float duration)
    {
        stunTimer = Mathf.Max(stunTimer, duration);
        isChasing = false;
        rb.linearVelocity = Vector2.zero;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(1f, 0.9f, 0.3f);
        }
    }

    private void Patrol()
    {
        if (patrolOffsets == null || patrolOffsets.Length == 0)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 target = originPos + patrolOffsets[patrolIndex];
        if (Vector2.Distance(transform.position, target) <= 0.15f)
        {
            patrolIndex = (patrolIndex + 1) % patrolOffsets.Length;
            target = originPos + patrolOffsets[patrolIndex];
        }

        MoveTowards(target, patrolSpeed);
    }

    private void MoveTowards(Vector2 target, float moveSpeed)
    {
        Vector2 delta = target - (Vector2)transform.position;
        if (delta.sqrMagnitude < 0.001f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 dir = delta.normalized;
        rb.linearVelocity = dir * moveSpeed;

        if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.05f)
        {
            spriteRenderer.flipX = dir.x < 0f;
        }
    }

    private void TriggerScoldAndHit()
    {
        isScolding = true;
        rb.linearVelocity = Vector2.zero;

        string phrase = scoldPhrases != null && scoldPhrases.Length > 0
            ? scoldPhrases[Random.Range(0, scoldPhrases.Length)]
            : "¡Ey! ¿Qué andas haciendo? ¡A tu salón!";

        DialogueSystem.Instance.ShowDialogue(
            "Policía Universitario",
            new[] { phrase },
            () =>
            {
                isScolding = false;
                cooldownTimer = attackCooldown;
                isChasing = false;

                if (cachedPlayer != null)
                {
                    Vector2 pushDir = ((Vector2)cachedPlayer.transform.position - (Vector2)transform.position).normalized;
                    if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector2.down;
                    cachedPlayer.ApplyHit(damage, pushDir * knockbackForce, 0.22f);
                }
            });
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.35f, 0.2f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, visionRange);

        Vector2 basePos = Application.isPlaying ? originPos : (Vector2)transform.position;
        if (patrolOffsets != null && patrolOffsets.Length > 1)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < patrolOffsets.Length; i++)
            {
                Vector2 a = basePos + patrolOffsets[i];
                Vector2 b = basePos + patrolOffsets[(i + 1) % patrolOffsets.Length];
                Gizmos.DrawLine(a, b);
            }
        }
    }
}
