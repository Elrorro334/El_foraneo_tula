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

    private PlayerMovement playerMovement;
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
            if (Input.GetKeyDown(attackKey))
            {
                GameManager.Instance.ShowStatusMessage("Necesitas recoger un palo para golpear.");
            }
            return;
        }

        PerformStickSwing();
    }

    private void PerformStickSwing()
    {
        nextAttackTime = Time.time + attackCooldown;
        Vector2 dir = playerMovement != null ? playerMovement.FacingDirection.normalized : Vector2.down;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;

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
        Vector2 dir = Application.isPlaying && playerMovement != null ? playerMovement.FacingDirection : Vector2.down;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere((Vector2)transform.position + dir * attackRange, attackRadius);
    }
}
