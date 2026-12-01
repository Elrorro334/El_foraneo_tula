using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Window of the building introductions (prefab). Shows the texts that LevelIntroUI gives it.
/// </summary>
public class LevelIntroWindow : MonoBehaviour
{
    [SerializeField] private PixelText titleText;
    [SerializeField] private PixelText levelText;
    [SerializeField] private PixelText storyText;
    [SerializeField] private PixelText objectiveText;
    [SerializeField] private PixelText rewardText;
    [SerializeField] private Image icon;
    [SerializeField] private Button startButton;

    public void Show(string title, string level, string story, string objective, int reward, Sprite objectiveIcon, UnityAction onStart)
    {
        titleText.text = title;
        levelText.text = level;
        storyText.text = story;
        objectiveText.text = objective;
        rewardText.text = $"Recompensa: {reward} UTcoins";
        icon.sprite = objectiveIcon;
        icon.enabled = objectiveIcon != null;
        startButton.onClick.AddListener(onStart);
    }
}
