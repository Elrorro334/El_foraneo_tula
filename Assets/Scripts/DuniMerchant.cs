using UnityEngine;

/// <summary>
/// Ally NPC Duni (the merchant): roams the campus (or a fixed route without a CampusRoamer) and opens the barter shop.
/// </summary>
public class DuniMerchant : MonoBehaviour, IInteractable
{
    [SerializeField] private float moveSpeed = 1.2f;
    [SerializeField] private float stopForPlayerRadius = 2.6f;
    [Tooltip("Ruta fija; solo se usa si no tiene CampusRoamer.")]
    [SerializeField] private Vector2[] roamOffsets = new Vector2[]
    {
        new Vector2(0f, 0f),
        new Vector2(3f, 0f)
    };

    private Vector2 originPos;
    private int roamIndex;
    private SpriteRenderer spriteRenderer;
    private CampusRoamer roamer;
    private Transform playerTransform;
    private bool hasGreeted;

    private void Awake()
    {
        originPos = transform.position;
        spriteRenderer = GetComponent<SpriteRenderer>();
        roamer = GetComponent<CampusRoamer>();
    }

    private void Update()
    {
        if (GameManager.Instance.IsInputBlocked) return;

        if (playerTransform == null)
        {
            PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
            if (pm != null) playerTransform = pm.transform;
        }

        if (playerTransform != null && Vector2.Distance(transform.position, playerTransform.position) <= stopForPlayerRadius)
        {
            return;
        }

        if (roamer != null && roamer.IsAvailable)
        {
            if (roamer.TryGetMoveTarget(Time.deltaTime, out Vector2 roamTarget)) MoveTowards(roamTarget);
            return;
        }

        if (roamOffsets == null || roamOffsets.Length <= 1) return;

        Vector2 target = originPos + roamOffsets[roamIndex];
        Vector2 delta = target - (Vector2)transform.position;
        if (delta.magnitude <= 0.1f)
        {
            roamIndex = (roamIndex + 1) % roamOffsets.Length;
            return;
        }

        MoveTowards(target);
    }

    private void MoveTowards(Vector2 target)
    {
        Vector2 delta = target - (Vector2)transform.position;
        transform.position = Vector2.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
        if (spriteRenderer != null && Mathf.Abs(delta.x) > 0.05f)
        {
            spriteRenderer.flipX = delta.x < 0f;
        }
    }

    public bool CanInteract(GameObject player) => true;

    public string GetInteractionPrompt() => "[E] Trueque con Duni";

    public void Interact(GameObject player)
    {
        if (!hasGreeted)
        {
            hasGreeted = true;
            DialogueSystem.Instance.ShowDialogue(
                "Duni (La Mercader)",
                new[]
                {
                    "¡Qué onda! ¿Todavía te falta para la colegiatura antes de las 6:00 PM?",
                    "Tráeme las botellas, piedras y palos que encuentres en el campus y te los cambio por UTcoins."
                },
                () => DuniShopUI.Instance.OpenShop());
        }
        else
        {
            DuniShopUI.Instance.OpenShop();
        }
    }
}
