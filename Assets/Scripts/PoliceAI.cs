using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// University police enemy: roams the campus (or a fixed route without a CampusRoamer), chases on sight, scolds and beats with the baton (0.5 life per hit), and can be stunned by the stick.
/// Can't see through buildings and goes around obstacles while chasing. Hard to lose, but slightly slower than
/// the player, and only one officer chases at a time.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PoliceAI : MonoBehaviour
{
    [Header("Patrullaje y Persecucion")]
    [SerializeField] private float patrolSpeed = 2.2f;
    [SerializeField] private float chaseSpeed = 4.4f;
    [SerializeField] private float visionRange = 6f;
    [SerializeField] private float loseSightRange = 9f;
    [Tooltip("El collider del jugador esta en sus pies: desde abajo el policia no puede acercarse a menos de 0.82.")]
    [SerializeField] private float catchDistance = 0.95f;
    [Tooltip("Ruta fija; solo se usa si no tiene CampusRoamer.")]
    [SerializeField] private Vector2[] patrolOffsets = new Vector2[]
    {
        new Vector2(0f, 0f),
        new Vector2(4f, 0f),
        new Vector2(4f, 3f),
        new Vector2(0f, 3f)
    };

    [Header("Torpeza (mas alto = mas menso)")]
    [Tooltip("Segundos que se queda parado al ver al jugador antes de empezar a correr.")]
    [SerializeField] private float reactionTime = 0.25f;
    [Tooltip("Segundos maximos de persecucion antes de rendirse.")]
    [SerializeField] private float maxChaseTime = 9f;
    [Tooltip("Segundos que se queda confundido tras rendirse.")]
    [SerializeField] private float confusedTime = 0.8f;
    [Tooltip("Segundos en los que ignora al jugador despues de rendirse o de regañarlo.")]
    [SerializeField] private float ignoreAfterGiveUp = 1.5f;
    [Tooltip("Si esta activo, solo un policia persigue al jugador a la vez (no se amontonan).")]
    [SerializeField] private bool onlyOneChaser = true;

    [Header("Ataque con Macana")]
    [Tooltip("Salud que quita cada golpe.")]
    [SerializeField] private float damage = 0.5f;
    [Tooltip("Golpes seguidos en cada ataque. El ultimo es el mas fuerte.")]
    [SerializeField, Range(1, 4)] private int hitsPerAttack = 2;
    [SerializeField] private float knockbackForce = 7.5f;
    [Tooltip("Cuantas veces mas fuerte es el empujon del ultimo golpe.")]
    [SerializeField] private float finalPushMultiplier = 1.6f;
    [SerializeField] private float attackCooldown = 4f;
    [Tooltip("Segundos entre que empieza el regaño y el policia levanta la macana.")]
    [SerializeField] private float scoldDelay = 0.35f;
    [Tooltip("Segundos que se ve el regaño. Se cierra solo y no detiene el juego.")]
    [SerializeField] private float scoldDuration = 3f;
    [SerializeField] private string[] scoldPhrases = new string[]
    {
        "¡Ey! ¿Qué andas haciendo recogiendo basura a estas horas? ¡A tu salón!",
        "¡Joven! Está prohibido rondar recogiendo cosas en la explanada. ¡Te voy a reportar!",
        "¡Alto ahí! ¿No deberías estar en clases en vez de andar en el pasillo?",
        "¡Ya me hartaste, chamaco! ¡Ahora sí vas a aprender a respetar!",
        "¿Creíste que te me ibas a escapar? ¡Ahora te toca macanazo!"
    };

    // Wider than the officer's collider (0.65): a way that looks clear must really fit, or they catch on corners
    private const float BodySize = 0.7f;
    private const float ChaseRepathInterval = 0.5f;
    // After an attack no officer notices the player for a moment, so they can't take turns hitting
    private const float SharedMercyTime = 3f;

    private enum State { Patrol, Noticing, Chase, Confused }

    // The officer currently allowed to chase (when onlyOneChaser is on).
    private static PoliceAI activeChaser;
    private static float mercyUntil;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private CampusRoamer roamer;
    private PoliceBaton baton;
    private readonly List<Vector2> chasePath = new List<Vector2>();
    private int chasePathIndex;
    private float chaseRepathTimer;
    private bool isAttacking;
    private Vector2 originPos;
    private int patrolIndex;
    private float stunTimer;
    private float cooldownTimer;
    private float stateTimer;
    private float ignoreTimer;
    private State state = State.Patrol;
    private PlayerMovement cachedPlayer;
    private Color baseColor = Color.white;

    private static readonly Color NoticeTint = new Color(1f, 0.75f, 0.55f);
    private static readonly Color ConfusedTint = new Color(0.75f, 0.85f, 1f);
    private static readonly Color StunTint = new Color(1f, 0.9f, 0.3f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        activeChaser = null;
        mercyUntil = 0f;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        roamer = GetComponent<CampusRoamer>();
        if (roamer != null) roamer.KeepsApart = true; // officers patrol far from each other
        baton = GetComponent<PoliceBaton>();
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            baseColor = spriteRenderer.color;
        }

        originPos = transform.position;
    }

    private void OnDisable()
    {
        ReleaseChase();
        if (isAttacking)
        {
            // The attack coroutine was cut short: don't leave the player frozen
            isAttacking = false;
            if (GameManager.HasInstance) GameManager.Instance.SetPlayerHeld(false);
        }
    }

    private void Update()
    {
        if (stunTimer > 0f)
        {
            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0f) RefreshTint();
        }

        if (baton != null) baton.IsRaised = stunTimer <= 0f && (state == State.Noticing || state == State.Chase);
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
        if (ignoreTimer > 0f) ignoreTimer -= Time.deltaTime;
    }

    private void FixedUpdate()
    {
        if (GameManager.Instance.IsInputBlocked || isAttacking || stunTimer > 0f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // After a hit/scolding, wait briefly before patrolling again
        if (cooldownTimer > attackCooldown - 1.2f)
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
        stateTimer += Time.fixedDeltaTime;

        switch (state)
        {
            case State.Patrol:
                if (CanNotice(distToPlayer))
                {
                    activeChaser = this;
                    SetState(State.Noticing);
                    rb.linearVelocity = Vector2.zero;
                    FacePlayer();
                    return;
                }
                Patrol();
                break;

            case State.Noticing:
                rb.linearVelocity = Vector2.zero;
                if (distToPlayer > loseSightRange)
                {
                    GiveUp(confused: false);
                }
                else if (stateTimer >= reactionTime)
                {
                    SetState(State.Chase);
                }
                break;

            case State.Chase:
                if (distToPlayer > loseSightRange || stateTimer >= maxChaseTime)
                {
                    GiveUp(confused: true);
                    return;
                }

                if (distToPlayer <= catchDistance && cooldownTimer <= 0f && !cachedPlayer.IsInvulnerable)
                {
                    StartCoroutine(AttackRoutine());
                    return;
                }

                MoveTowards(GetChaseTarget(), chaseSpeed);
                break;

            case State.Confused:
                rb.linearVelocity = Vector2.zero;
                if (stateTimer >= confusedTime)
                {
                    SetState(State.Patrol);
                }
                break;
        }
    }

    private bool CanNotice(float distToPlayer)
    {
        if (distToPlayer > visionRange || cooldownTimer > 0f || ignoreTimer > 0f || Time.time < mercyUntil) return false;
        if (onlyOneChaser && activeChaser != null && activeChaser != this && activeChaser.isActiveAndEnabled) return false;
        CampusNavigator navigator = roamer != null ? roamer.Navigator : null;
        return navigator == null || navigator.HasLineOfSight(transform.position, cachedPlayer.transform.position);
    }

    /// <summary>The player if the way is clear; otherwise the next corner of the route around the obstacle.</summary>
    private Vector2 GetChaseTarget()
    {
        Vector2 position = transform.position;
        Vector2 playerPosition = cachedPlayer.transform.position;
        CampusNavigator navigator = roamer != null ? roamer.Navigator : null;
        if (navigator == null || navigator.HasClearWay(position, playerPosition, BodySize))
        {
            ClearChasePath();
            return playerPosition;
        }

        chaseRepathTimer -= Time.fixedDeltaTime;
        if (chaseRepathTimer <= 0f || chasePathIndex >= chasePath.Count)
        {
            chaseRepathTimer = ChaseRepathInterval;
            chasePathIndex = 0;
            navigator.TryFindPath(position, playerPosition, chasePath);
            // The route starts at the nearest cell, which may be behind: skip it if possible
            if (chasePath.Count > 1 && navigator.HasClearWay(position, chasePath[1], BodySize)) chasePathIndex = 1;
        }

        while (chasePathIndex < chasePath.Count && Vector2.Distance(position, chasePath[chasePathIndex]) <= 0.1f)
        {
            chasePathIndex++;
        }
        return chasePathIndex < chasePath.Count ? chasePath[chasePathIndex] : playerPosition;
    }

    private void ClearChasePath()
    {
        chasePath.Clear();
        chasePathIndex = 0;
        chaseRepathTimer = 0f;
    }

    private void SetState(State next)
    {
        state = next;
        stateTimer = 0f;
        if (next == State.Chase) ClearChasePath();
        if (next == State.Chase && roamer != null) roamer.CancelPath(); // the chase takes the officer off the route
        RefreshTint();
    }

    private void GiveUp(bool confused)
    {
        ReleaseChase();
        ignoreTimer = ignoreAfterGiveUp;
        SetState(confused ? State.Confused : State.Patrol);
    }

    private void ReleaseChase()
    {
        if (activeChaser == this) activeChaser = null;
    }

    private void RefreshTint()
    {
        if (spriteRenderer == null) return;
        if (stunTimer > 0f) spriteRenderer.color = StunTint;
        else if (state == State.Noticing) spriteRenderer.color = NoticeTint;
        else if (state == State.Confused) spriteRenderer.color = ConfusedTint;
        else spriteRenderer.color = baseColor;
    }

    private void FacePlayer()
    {
        if (spriteRenderer == null || cachedPlayer == null) return;
        float dx = cachedPlayer.transform.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.05f) spriteRenderer.flipX = dx < 0f;
    }

    public void Stun(float duration)
    {
        stunTimer = Mathf.Max(stunTimer, duration);
        rb.linearVelocity = Vector2.zero;
        ReleaseChase();
        ignoreTimer = Mathf.Max(ignoreTimer, duration + 1f);
        state = State.Patrol;
        stateTimer = 0f;
        RefreshTint();
    }

    private void Patrol()
    {
        if (roamer != null && roamer.IsAvailable)
        {
            if (roamer.TryGetMoveTarget(Time.fixedDeltaTime, out Vector2 roamTarget))
            {
                MoveTowards(roamTarget, patrolSpeed);
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
            }
            return;
        }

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

        if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.2f)
        {
            spriteRenderer.flipX = dir.x < 0f;
        }
    }

    /// <summary>
    /// Scolds (the message closes by itself) and beats the player with the baton, without stopping the game.
    /// Each hit takes health at its impact, and only the last one pushes.
    /// </summary>
    private IEnumerator AttackRoutine()
    {
        isAttacking = true;
        rb.linearVelocity = Vector2.zero;
        GameManager.Instance.SetPlayerHeld(true);
        FacePlayer();

        string phrase = scoldPhrases != null && scoldPhrases.Length > 0
            ? scoldPhrases[Random.Range(0, scoldPhrases.Length)]
            : "¡Ey! ¿Qué andas haciendo? ¡A tu salón!";
        DialogueSystem.Instance.ShowTimed("Policía Universitario", phrase, scoldDuration);
        yield return new WaitForSeconds(scoldDelay);

        for (int hit = 1; baton != null && cachedPlayer != null && hit <= hitsPerAttack; hit++)
        {
            bool isLast = hit == hitsPerAttack;
            yield return baton.Strike(cachedPlayer.transform.position, backhand: hit % 2 == 0, impactScale: isLast ? 1.8f : 1f);
            ShakeCamera(isLast);
            if (isLast) break;

            cachedPlayer.ApplyComboHit(damage);
            if (GameManager.Instance.CurrentHealth <= 0f) break; // on the way to the exam
        }

        isAttacking = false;
        GameManager.Instance.SetPlayerHeld(false);
        mercyUntil = Time.time + SharedMercyTime;
        cooldownTimer = attackCooldown;
        ignoreTimer = Mathf.Max(ignoreTimer, attackCooldown);
        ReleaseChase();
        SetState(State.Patrol);

        if (cachedPlayer != null && GameManager.Instance.CurrentHealth > 0f)
        {
            Vector2 pushDir = ((Vector2)cachedPlayer.transform.position - (Vector2)transform.position).normalized;
            if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector2.down;
            cachedPlayer.ApplyHit(damage, pushDir * (knockbackForce * finalPushMultiplier), 0.22f);
        }
    }

    private static void ShakeCamera(bool strong)
    {
        Camera cam = Camera.main;
        CameraFollow follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.Shake(strong ? 0.3f : 0.15f, strong ? 0.18f : 0.08f);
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
