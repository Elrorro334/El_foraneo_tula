using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One cable of the TICs challenge (prefab). It only shows its openings and reports clicks;
/// NetworkActivity has the rules.
/// </summary>
public class NetworkCable : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image background;
    [SerializeField] private Image hub;
    [Tooltip("En orden: arriba, derecha, abajo e izquierda.")]
    [SerializeField] private Image[] arms;

    public void Setup(Action onClick)
    {
        button.onClick.AddListener(() => onClick());
    }

    /// <param name="openings">One bit per arm, in the same order.</param>
    public void Show(int openings, Color cableColor, Color backgroundColor)
    {
        background.color = backgroundColor;
        hub.color = cableColor;
        for (int i = 0; i < arms.Length; i++)
        {
            arms[i].gameObject.SetActive((openings & (1 << i)) != 0);
            arms[i].color = cableColor;
        }
    }
}
