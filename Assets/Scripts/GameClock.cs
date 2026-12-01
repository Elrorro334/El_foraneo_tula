using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// In-game clock: starts at 2:00 PM and ends the game at 6:00 PM, when the enrollment system closes.
/// Runs on the campus and inside buildings, also during the building challenges and the officers' attacks.
/// Stops during dialogues, the shop, the building introductions, the pause menu, the ending cutscene,
/// the remedial exam and the menu screens. Lives on the GameManager object.
/// </summary>
public class GameClock : MonoBehaviour
{
    // Change these to adjust how long a run lasts (4 hours x 180 s = 12 real minutes).
    public const int StartHour = 14;
    public const int ClosingHour = 18;
    public const float RealSecondsPerHour = 180f;

    /// <summary>The clock turns red when this many in-game minutes (or fewer) are left.</summary>
    public const int HurryMinutes = 30;

    private const float TotalSeconds = (ClosingHour - StartHour) * RealSecondsPerHour;

    private static readonly int[] WarningMinutesLeft = { 60, 30 };
    private static readonly string[] WarningMessages =
    {
        "¡Son las 5:00 PM! Queda 1 hora para pagar.",
        "¡Son las 5:30 PM! Apúrate, quedan 30 minutos."
    };

    private float elapsedSeconds;
    private int nextWarning;
    private bool isStopped;

    /// <summary>In-game minutes left before closing, rounded up (0 only when time is up).</summary>
    public int MinutesLeft => Mathf.CeilToInt((TotalSeconds - elapsedSeconds) / RealSecondsPerHour * 60f);

    public bool IsTimeUp => elapsedSeconds >= TotalSeconds;

    public bool IsHurry => MinutesLeft <= HurryMinutes;

    /// <summary>Current time, e.g. "5:07 PM".</summary>
    public string TimeText
    {
        get
        {
            int minutes = ClosingHour * 60 - MinutesLeft;
            int hour = minutes / 60;
            int hour12 = (hour + 11) % 12 + 1;
            return $"{hour12}:{minutes % 60:00} {(hour >= 12 ? "PM" : "AM")}";
        }
    }

    public void ResetClock()
    {
        elapsedSeconds = 0f;
        nextWarning = 0;
        isStopped = false;
    }

    /// <summary>
    /// Moves the time forward as a penalty. If it reaches closing time, the game ends the next time the clock runs.
    /// </summary>
    public void AdvanceMinutes(int minutes)
    {
        if (isStopped) return;
        elapsedSeconds = Mathf.Min(elapsedSeconds + minutes / 60f * RealSecondsPerHour, TotalSeconds);
    }

    /// <summary>Freezes the time for the rest of the run (the player already paid).</summary>
    public void Stop()
    {
        isStopped = true;
    }

    private void Update()
    {
        if (isStopped || GameManager.Instance.IsInputBlocked) return;

        string scene = SceneManager.GetActiveScene().name;
        if (scene == GameManager.RemedialSceneName || GameManager.IsNonGameplayScene(scene)) return;

        elapsedSeconds = Mathf.Min(elapsedSeconds + Time.deltaTime, TotalSeconds);

        if (IsTimeUp)
        {
            GameManager.Instance.EndGame(GameOverReason.TimeUp);
            return;
        }

        if (nextWarning < WarningMinutesLeft.Length && MinutesLeft <= WarningMinutesLeft[nextWarning])
        {
            GameManager.Instance.ShowStatusMessage(WarningMessages[nextWarning]);
            nextWarning++;
        }
    }
}
