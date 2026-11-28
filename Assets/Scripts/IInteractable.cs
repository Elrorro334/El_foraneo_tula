using UnityEngine;

/// <summary>
/// Contract for proximity-based interactive objects, NPCs, doors, and mission stations.
/// </summary>
public interface IInteractable
{
    bool CanInteract(GameObject player);
    string GetInteractionPrompt();
    void Interact(GameObject player);
}
