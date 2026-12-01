using System;
using UnityEngine;

/// <summary>
/// Interactive station or collectible prop inside a career building mission.
/// If it has a challenge (a MissionActivity prefab), the player must solve it to complete the objective.
/// </summary>
public class MissionObjective : MonoBehaviour, IInteractable
{
    [SerializeField] private string promptAction = "Interactuar";
    [SerializeField] private string completionToast = "Objetivo completado";
    [SerializeField] private bool isDeliveryStation = false;
    [SerializeField] private bool hideWhenDone = false;
    [Tooltip("Opcional: prefab del reto que hay que resolver.")]
    [SerializeField] private MissionActivity challengePrefab;
    [Tooltip("1 = facil, 3 = dificil. En las entrevistas elige a la persona.")]
    [SerializeField, Range(1, 3)] private int challengeLevel = 1;
    [Tooltip("Opcional: lo que hay que recoger antes de usar este objetivo.")]
    [SerializeField] private MissionPickup requiredPickup;
    [SerializeField] private string missingPickupMessage = "Primero pasa sobre los papeles del suelo para recogerlos.";

    private BuildingMissionManager manager;
    private SpriteRenderer spriteRenderer;
    private MissionObjectiveVisual visual;
    private MissionActivity openChallenge;
    private bool completed;

    public bool IsDeliveryStation => isDeliveryStation;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        visual = GetComponent<MissionObjectiveVisual>();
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
            if (manager == null) return;
            // If something is still missing, the manager says what
            if (challengePrefab != null && manager.ReadyForDelivery) OpenChallenge(() => manager.NotifyObjectiveCompleted(this));
            else manager.NotifyObjectiveCompleted(this);
            return;
        }

        if (completed) return;
        if (requiredPickup != null && !requiredPickup.IsCollected)
        {
            GameManager.Instance.ShowStatusMessage(missingPickupMessage);
            return;
        }

        if (challengePrefab != null) OpenChallenge(Complete);
        else Complete();
    }

    private void OpenChallenge(Action onSolved)
    {
        if (openChallenge != null) return;
        openChallenge = Instantiate(challengePrefab);
        openChallenge.name = challengePrefab.name;
        openChallenge.Open(challengeLevel, onSolved);
    }

    private void Complete()
    {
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

    /// <summary>For the delivery station: everything has been collected.</summary>
    public void ShowReadyForDelivery()
    {
        if (visual != null) visual.ShowReadyForDelivery();
    }

    public void MarkCompletedVisualOnly()
    {
        completed = true;
        if (visual != null) visual.ShowCompleted();
        if (hideWhenDone)
        {
            gameObject.SetActive(false);
            return;
        }

        if (visual == null && spriteRenderer != null)
        {
            spriteRenderer.color = new Color(0.5f, 1f, 0.55f, 0.65f);
        }
    }
}
