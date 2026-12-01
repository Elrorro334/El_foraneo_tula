using System.Collections;
using UnityEngine;

/// <summary>
/// Screen shown when entering a building: what happened there, what to do, and the reward.
/// Every building uses the same window (a prefab) with its own texts.
/// Blocks the player (and so the game clock) until it is closed. Not shown if the level is already completed.
/// Goes on the same object as the BuildingMissionManager, which provides the mission and its reward.
/// </summary>
[RequireComponent(typeof(BuildingMissionManager))]
public class LevelIntroUI : MonoBehaviour
{
    [Header("Textos")]
    [SerializeField] private string title = "EDIFICIO";
    [SerializeField] private string levelLabel = "NIVEL";
    [SerializeField, TextArea(2, 4)] private string story = "";
    [SerializeField, TextArea(2, 4)] private string objective = "";

    [Header("Imagenes")]
    [Tooltip("Lo que el jugador tiene que buscar.")]
    [SerializeField] private Sprite objectiveIcon;
    [SerializeField] private LevelIntroWindow windowPrefab;

    // Ignore keys for a moment so a key already being pressed doesn't skip the screen.
    private const float MinReadTime = 0.3f;

    private BuildingMissionManager mission;
    private LevelIntroWindow window;
    private float openedAt;
    private bool isClosing;

    private void Start()
    {
        mission = GetComponent<BuildingMissionManager>();
        if (GameManager.Instance.IsMissionCompleted(mission.MissionId)) return;

        UIHelper.EnsureEventSystem();
        window = Instantiate(windowPrefab);
        window.name = windowPrefab.name;
        window.Show(title, levelLabel, story, objective, mission.CoinReward, objectiveIcon, Close);
        openedAt = Time.unscaledTime;
        GameManager.Instance.SetInputBlocked(true);
    }

    private void Update()
    {
        if (window == null || isClosing || Time.unscaledTime - openedAt < MinReadTime) return;

        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
        {
            Close();
        }
    }

    public void Close()
    {
        if (window == null || isClosing) return;
        isClosing = true;
        StartCoroutine(CloseRoutine());
    }

    private IEnumerator CloseRoutine()
    {
        Destroy(window.gameObject);
        // Unblock on the next frame, so the key that closes the screen doesn't also swing the stick.
        yield return null;
        GameManager.Instance.SetInputBlocked(false);
        mission.ShowMissionStatus(); // its first message was hidden behind this screen
    }
}
