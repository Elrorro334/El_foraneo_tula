using UnityEngine;

/// <summary>
/// Ground collectible (bottle, rock, or stick) picked up via proximity or touch trigger.
/// </summary>
public class CollectibleItem : MonoBehaviour, IInteractable
{
    [SerializeField] private CollectibleType itemType = CollectibleType.Botella;
    [SerializeField] private int amount = 1;
    [SerializeField] private bool pickupOnTouch = false;

    private bool collected;

    public CollectibleType ItemType => itemType;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!pickupOnTouch || collected || !other.CompareTag("Player")) return;
        Collect();
    }

    public bool CanInteract(GameObject player)
    {
        return !collected && !pickupOnTouch;
    }

    public string GetInteractionPrompt()
    {
        return $"[E] Recoger {GetDisplayName()}";
    }

    public void Interact(GameObject player)
    {
        if (collected) return;
        Collect();
    }

    private void Collect()
    {
        collected = true;
        GameManager.Instance.AddItem(itemType, amount);
        GameManager.Instance.ShowStatusMessage($"+{amount} {GetDisplayName()}");
        gameObject.SetActive(false);
    }

    private string GetDisplayName()
    {
        switch (itemType)
        {
            case CollectibleType.Botella: return "Botella";
            case CollectibleType.Piedra: return "Piedra";
            case CollectibleType.Palo: return "Palo";
            default: return "Objeto";
        }
    }
}
