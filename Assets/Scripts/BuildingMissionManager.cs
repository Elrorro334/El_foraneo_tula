using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages a 3-step building mission (TICs, Quimica, Contabilidad, Negocios) and grants UTcoins.
/// </summary>
public class BuildingMissionManager : MonoBehaviour
{
    [SerializeField] private string missionId = "EdificioTics";
    [SerializeField] private string missionTitle = "Restablecer red en TICs";
    [SerializeField] private int coinReward = 400;
    [SerializeField] private bool requiresDeliveryStation = false;
    [SerializeField] private string objectiveNoun = "terminales";

    private readonly List<MissionObjective> objectives = new List<MissionObjective>();
    private int completedObjectives;
    private int totalObjectives;
    private bool missionFinished;

    public string MissionId => missionId;
    public int CoinReward => coinReward;
    public bool IsMissionFinished => missionFinished;
    public bool ReadyForDelivery => requiresDeliveryStation && completedObjectives >= totalObjectives && !missionFinished;

    private void Start()
    {
        missionFinished = GameManager.Instance.IsMissionCompleted(missionId);

        MissionObjective[] found = FindObjectsByType<MissionObjective>(FindObjectsSortMode.None);
        objectives.Clear();
        totalObjectives = 0;

        foreach (MissionObjective obj in found)
        {
            obj.BindManager(this);
            objectives.Add(obj);
            if (!obj.IsDeliveryStation)
            {
                totalObjectives++;
            }

            if (missionFinished)
            {
                obj.MarkCompletedVisualOnly();
            }
        }

        if (missionFinished)
        {
            completedObjectives = totalObjectives;
        }

        ShowMissionStatus();
    }

    public void ShowMissionStatus()
    {
        GameManager.Instance.ShowStatusMessage(missionFinished
            ? $"{missionTitle}: ya completada."
            : $"Mision: {missionTitle} ({completedObjectives}/{totalObjectives} {objectiveNoun})");
    }

    public void NotifyObjectiveCompleted(MissionObjective obj)
    {
        if (missionFinished) return;

        if (obj.IsDeliveryStation)
        {
            if (ReadyForDelivery)
            {
                FinishMission();
            }
            else
            {
                GameManager.Instance.ShowStatusMessage($"Primero recoge los {totalObjectives} {objectiveNoun} ({completedObjectives}/{totalObjectives}).");
            }
            return;
        }

        completedObjectives++;
        if (completedObjectives < totalObjectives)
        {
            GameManager.Instance.ShowStatusMessage($"Progreso: {completedObjectives}/{totalObjectives} {objectiveNoun}");
            return;
        }

        if (requiresDeliveryStation)
        {
            foreach (MissionObjective station in objectives)
            {
                if (station.IsDeliveryStation) station.ShowReadyForDelivery();
            }
            GameManager.Instance.ShowStatusMessage($"¡{totalObjectives}/{totalObjectives} {objectiveNoun} listos! Acomodalos en el estante.");
        }
        else
        {
            FinishMission();
        }
    }

    private void FinishMission()
    {
        missionFinished = true;
        foreach (MissionObjective obj in objectives)
        {
            obj.MarkCompletedVisualOnly();
        }

        GameManager.Instance.CompleteMission(missionId, coinReward);
    }
}
