using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Base for the challenges of the buildings. Each challenge is a prefab with its whole window: a MissionObjective
/// creates it when the player uses it, and is completed only when the challenge is solved.
/// The player can't move meanwhile, but the game clock keeps running, and every mistake moves it forward.
/// </summary>
public abstract class MissionActivity : MonoBehaviour
{
    [Header("Ventana")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private PixelText feedback;
    [SerializeField] private PixelText clockText;

    /// <summary>In-game minutes that each mistake costs.</summary>
    public const int PenaltyMinutes = 2;

    private const float SuccessTime = 1.1f;
    // Ignore keys for a moment, so the E that opens the challenge doesn't also play it.
    private const float InputDelay = 0.25f;

    private Action onSolved;
    private float openedAt;

    public bool IsOpen { get; private set; }

    /// <summary>The player can play: the challenge is open and hasn't ended.</summary>
    protected bool IsPlaying { get; private set; }

    /// <summary>From 1 (easy) to 3 (hard). In the interviews it chooses the person.</summary>
    protected int Level { get; private set; }

    /// <summary>Prepares a new game in the window.</summary>
    protected abstract void StartGame();

    /// <summary>Called every frame while the player can play.</summary>
    protected abstract void UpdateGame();

    /// <param name="solved">Called after closing, only if the player solved it.</param>
    public void Open(int level, Action solved)
    {
        if (IsOpen) return;

        IsOpen = true;
        IsPlaying = true;
        Level = Mathf.Clamp(level, 1, 3);
        onSolved = solved;
        openedAt = Time.unscaledTime;
        GameManager.Instance.SetPlayerHeld(true); // unlike SetInputBlocked, it doesn't stop the clock
        UIHelper.EnsureEventSystem();
        RefreshClock();
        ShowFeedback($"Cada error adelanta el reloj {PenaltyMinutes} minutos.", PixelColors.Body);
        StartGame();
    }

    /// <summary>Leaves without solving it. The player can try again.</summary>
    public void Cancel()
    {
        if (IsPlaying) End(false, 0f);
    }

    private void Update()
    {
        RefreshClock();
        if (!IsPlaying) return;

        if (Input.GetKeyDown(KeyCode.Escape)) Cancel();
        else if (Time.unscaledTime - openedAt >= InputDelay) UpdateGame();
    }

    private void RefreshClock()
    {
        GameClock clock = GameManager.Instance.Clock;
        clockText.text = clock.TimeText;
        clockText.color = clock.IsHurry ? PixelColors.Bad : PixelColors.Gold;
    }

    private void LateUpdate()
    {
        // A clicked button stays selected, and then Space or Enter would click it again
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void OnDisable()
    {
        if (!IsOpen) return;
        // Closed from outside (e.g. the scene changed): don't leave the player blocked
        IsOpen = false;
        IsPlaying = false;
        if (GameManager.HasInstance) GameManager.Instance.SetPlayerHeld(false);
    }

    protected void ShowFeedback(string message, Color color)
    {
        feedback.text = message;
        feedback.color = color;
    }

    protected void Solve(string message)
    {
        if (!IsPlaying) return;
        ShowFeedback(message, PixelColors.Good);
        End(true, SuccessTime);
    }

    /// <summary>Moves the clock forward. Returns false if that used up the time, which ends the challenge.</summary>
    protected bool Mistake(string message)
    {
        if (!IsPlaying) return false;

        GameClock clock = GameManager.Instance.Clock;
        clock.AdvanceMinutes(PenaltyMinutes);
        ShowFeedback($"{message}\n-{PenaltyMinutes} minutos. Ahora son las {clock.TimeText}.", PixelColors.Bad);
        if (!clock.IsTimeUp) return true;

        End(false, SuccessTime); // the clock is about to end the game
        return false;
    }

    private void End(bool solved, float delay)
    {
        IsPlaying = false;
        StartCoroutine(EndRoutine(solved, delay));
    }

    private IEnumerator EndRoutine(bool solved, float delay)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

        canvas.enabled = false;
        // Unblock on the next frame, so the key or click that closed it doesn't do anything else
        yield return null;
        IsOpen = false;
        GameManager.Instance.SetPlayerHeld(false);
        Destroy(gameObject);
        if (solved) onSolved?.Invoke();
    }
}
