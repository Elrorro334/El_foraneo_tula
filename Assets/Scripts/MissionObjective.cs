using UnityEngine;

/// <summary>
/// Interactive station or collectible prop inside a career building mission.
/// </summary>
public class MissionObjective : MonoBehaviour, IInteractable
{
    [SerializeField] private string promptAction = "Interactuar";
    [SerializeField] private string completionToast = "Objetivo completado";
    [SerializeField] private bool isDeliveryStation = false;
    [SerializeField] private bool hideWhenDone = false;

    private BuildingMissionManager manager;
    private SpriteRenderer spriteRenderer;
    private bool completed;

    public bool IsDeliveryStation => isDeliveryStation;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void BindManager(BuildingMissionManager missionManager)
    {
        manager = missionManager;
    }

    public bool CanInteract(GameObject player)
    {
        if (manager != null && manager.IsMissionFinished) return false;
        if (isDeliveryStation) return manager == null || !manager.IsMissionFinished;
        return !completed;
    }

    public string GetInteractionPrompt()
    {
        return $"[E] {promptAction}";
    }

    public void Interact(GameObject player)
    {
        if (manager == null)
        {
            manager = FindFirstObjectByType<BuildingMissionManager>();
        }

        if (isDeliveryStation)
        {
            if (manager != null)
            {
                manager.NotifyObjectiveCompleted(this);
            }
            return;
        }

        if (completed) return;
        completed = true;

        if (!string.IsNullOrEmpty(completionToast))
        {
            GameManager.Instance.ShowStatusMessage(completionToast);
        }

        MarkCompletedVisualOnly();

        if (manager != null)
        {
            manager.NotifyObjectiveCompleted(this);
        }
    }

    public void MarkCompletedVisualOnly()
    {
        completed = true;
        if (hideWhenDone)
        {
            gameObject.SetActive(false);
            return;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(0.5f, 1f, 0.55f, 0.65f);
        }
    }
}
