using System.Collections;
using UnityEngine;

/// <summary>
/// Short frontal stick attack that stuns university police for 1.5 seconds without removing them.
/// </summary>
public class PlayerStickAttack : MonoBehaviour
{
    [SerializeField] private float attackRange = 0.9f;
    [SerializeField] private float attackRadius = 0.75f;
    [SerializeField] private float stunDuration = 1.5f;
    [SerializeField] private float attackCooldown = 0.55f;
    [SerializeField] private KeyCode attackKey = KeyCode.Space;
    [Tooltip("Si esta activo, el golpe va hacia donde apunta el mouse; si no, hacia donde mira el jugador.")]
    [SerializeField] private bool aimWithMouse = true;
    [Tooltip("Segundos que el personaje se queda mirando hacia el golpe.")]
    [SerializeField] private float faceSwingDuration = 0.25f;

    private PlayerMovement playerMovement;
    private Camera cachedCamera;
    private float nextAttackTime;
    private Sprite stickSprite;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        stickSprite = Resources.Load<Sprite>("GameSprites/palo");
    }

    private void Update()
    {
        if (GameManager.Instance.IsInputBlocked) return;
        if (Time.time < nextAttackTime) return;

        bool pressed = Input.GetKeyDown(attackKey) || Input.GetMouseButtonDown(0);
        if (!pressed) return;

        if (GameManager.Instance.Palos <= 0)
        {
            nextAttackTime = Time.time + attackCooldown; // avoid spamming the message
            GameManager.Instance.ShowStatusMessage("Necesitas recoger un palo para golpear.");
            return;
        }

        PerformStickSwing();
    }

    private void PerformStickSwing()
    {
        nextAttackTime = Time.time + attackCooldown;
        Vector2 dir = GetAimDirection();
        if (playerMovement != null)
        {
            playerMovement.FaceTowards(dir, faceSwingDuration);
        }

        Vector2 hitCenter = (Vector2)transform.position + dir * attackRange;
        Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, attackRadius);

        bool stunnedSomeone = false;
        foreach (Collider2D col in hits)
        {
            if (col == null || col.gameObject == gameObject) continue;

            PoliceAI police = col.GetComponent<PoliceAI>();
            if (police != null)
            {
                police.Stun(stunDuration);
                stunnedSomeone = true;
            }
        }

        if (stunnedSomeone)
        {
            GameManager.Instance.ShowStatusMessage("¡Policia aturdido 1.5s! ¡Corre!");
        }

        StartCoroutine(ShowSwingVisual(hitCenter, dir));
    }

    /// <summary>Direction from the player to the mouse cursor (falls back to facing direction).</summary>
    private Vector2 GetAimDirection()
    {
        Vector2 fallback = playerMovement != null ? playerMovement.FacingDirection.normalized : Vector2.down;
        if (fallback.sqrMagnitude < 0.01f) fallback = Vector2.down;
        if (!aimWithMouse) return fallback;

        if (cachedCamera == null) cachedCamera = Camera.main;
        if (cachedCamera == null) return fallback;

        Vector3 mouse = Input.mousePosition;
        mouse.z = Mathf.Abs(cachedCamera.transform.position.z - transform.position.z);
        Vector2 toMouse = (Vector2)cachedCamera.ScreenToWorldPoint(mouse) - (Vector2)transform.position;
        return toMouse.sqrMagnitude < 0.0001f ? fallback : toMouse.normalized;
    }

    private IEnumerator ShowSwingVisual(Vector2 center, Vector2 dir)
    {
        if (stickSprite == null) yield break;

        GameObject fx = new GameObject("StickSwingFX");
        fx.transform.position = center;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 45f;
        fx.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        SpriteRenderer sr = fx.AddComponent<SpriteRenderer>();
        sr.sprite = stickSprite;
        sr.sortingLayerName = "edificios";
        sr.sortingOrder = 10;

        yield return new WaitForSeconds(0.18f);
        if (fx != null) Destroy(fx);
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 dir = Application.isPlaying ? GetAimDirection() : Vector2.down;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere((Vector2)transform.position + dir * attackRange, attackRadius);
    }
}
