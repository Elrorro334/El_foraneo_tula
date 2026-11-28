using UnityEngine;

/// <summary>
/// Ally NPC Duni (the merchant): roams gently or waits in the plaza and opens the barter shop.
/// </summary>
public class DuniMerchant : MonoBehaviour, IInteractable
{
    [SerializeField] private float moveSpeed = 1.2f;
    [SerializeField] private float stopForPlayerRadius = 2.6f;
    [SerializeField] private Vector2[] roamOffsets = new Vector2[]
    {
        new Vector2(0f, 0f),
        new Vector2(3f, 0f)
    };

    private Vector2 originPos;
    private int roamIndex;
    private SpriteRenderer spriteRenderer;
    private Transform playerTransform;
    private bool hasGreeted;

    private void Awake()
    {
        originPos = transform.position;
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (GameManager.Instance.IsInputBlocked || roamOffsets == null || roamOffsets.Length <= 1) return;

        if (playerTransform == null)
        {
            PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
            if (pm != null) playerTransform = pm.transform;
        }

        if (playerTransform != null && Vector2.Distance(transform.position, playerTransform.position) <= stopForPlayerRadius)
        {
            return;
        }

        Vector2 target = originPos + roamOffsets[roamIndex];
        Vector2 delta = target - (Vector2)transform.position;
        if (delta.magnitude <= 0.1f)
        {
            roamIndex = (roamIndex + 1) % roamOffsets.Length;
            return;
        }

        Vector2 step = delta.normalized * (moveSpeed * Time.deltaTime);
        transform.position = (Vector2)transform.position + step;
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
