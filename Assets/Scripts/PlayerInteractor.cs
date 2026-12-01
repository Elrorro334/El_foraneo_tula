using UnityEngine;

/// <summary>
/// Detects the closest IInteractable near the player and triggers interaction on key press.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    [SerializeField] private float interactRadius = 1.25f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private LayerMask interactableLayers = ~0;

    private IInteractable currentTarget;
    private readonly Collider2D[] overlapBuffer = new Collider2D[16];

    public bool HasTarget => currentTarget != null;
    public string CurrentPrompt => currentTarget != null ? currentTarget.GetInteractionPrompt() : string.Empty;

    private void Update()
    {
        if (GameManager.Instance.IsPlayerLocked)
        {
            currentTarget = null;
            return;
        }

        currentTarget = FindClosestInteractable();

        if (currentTarget != null && Input.GetKeyDown(interactKey))
        {
            currentTarget.Interact(gameObject);
        }
    }

    private IInteractable FindClosestInteractable()
    {
        ContactFilter2D filter = new ContactFilter2D
        {
            useTriggers = true,
            useLayerMask = true,
            layerMask = interactableLayers
        };

        int count = Physics2D.OverlapCircle(transform.position, interactRadius, filter, overlapBuffer);
        IInteractable best = null;
        float bestDistSq = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider2D col = overlapBuffer[i];
            if (col == null || col.gameObject == gameObject) continue;

            MonoBehaviour[] behaviours = col.GetComponents<MonoBehaviour>();
            foreach (MonoBehaviour mb in behaviours)
            {
                if (mb is IInteractable interactable && interactable.CanInteract(gameObject))
                {
                    float distSq = ((Vector2)col.transform.position - (Vector2)transform.position).sqrMagnitude;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        best = interactable;
                    }
                }
            }
        }

        return best;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
