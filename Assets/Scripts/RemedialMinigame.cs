using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Second-chance quick memory minigame in AulaRemedial: 4-button sequence in under 30 seconds.
/// </summary>
public class RemedialMinigame : MonoBehaviour
{
    [SerializeField] private float timeLimitSeconds = 30f;
    [SerializeField] private int sequenceLength = 4;

    private readonly string[] dirLabels = { "ARRIBA [W / ↑]", "ABAJO [S / ↓]", "IZQUIERDA [A / ←]", "DERECHA [D / →]" };
    private readonly Color[] dirColors =
    {
        new Color(0.22f, 0.55f, 0.9f),
        new Color(0.85f, 0.45f, 0.18f),
        new Color(0.2f, 0.72f, 0.42f),
        new Color(0.75f, 0.25f, 0.65f)
    };

    private Canvas remedialCanvas;
    private Text timerText;
    private Text statusText;
    private Text progressText;
    private readonly Button[] dirButtons = new Button[4];
    private readonly Image[] dirImages = new Image[4];

    private int[] sequence;
    private int inputIndex;
    private float timeRemaining;
    private bool isShowingSequence;
    private bool isActive;
    private bool finished;

    private void Start()
    {
        UIHelper.EnsureEventSystem();
        BuildUI();
        StartMinigame();
    }

    private void Update()
    {
        if (!isActive || finished) return;

        timeRemaining -= Time.deltaTime;
        if (timerText != null)
        {
            timerText.text = $"Tiempo restante: {Mathf.Max(0f, timeRemaining):0.0} s";
            timerText.color = timeRemaining <= 8f ? new Color(1f, 0.35f, 0.35f) : new Color(1f, 0.9f, 0.3f);
        }

        if (timeRemaining <= 0f)
        {
            FailMinigame();
            return;
        }

        if (isShowingSequence) return;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) PressDirection(0);
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) PressDirection(1);
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) PressDirection(2);
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) PressDirection(3);
    }

    private void StartMinigame()
    {
        finished = false;
        isActive = true;
        timeRemaining = timeLimitSeconds;
        GameManager.Instance.SetInputBlocked(true);

        sequence = new int[sequenceLength];
        for (int i = 0; i < sequenceLength; i++)
        {
            sequence[i] = Random.Range(0, 4);
        }

        StartCoroutine(PlaySequenceRoutine());
    }

    private IEnumerator PlaySequenceRoutine()
    {
        isShowingSequence = true;
        inputIndex = 0;
        SetButtonsInteractable(false);
        progressText.text = $"Paso: 0 / {sequenceLength}";
        statusText.text = "¡Los guardias te atraparon! Memoriza la combinacion de 4 botones...";

        yield return new WaitForSeconds(0.6f);

        for (int i = 0; i < sequence.Length; i++)
        {
            int idx = sequence[i];
            dirImages[idx].color = Color.white;
            statusText.text = $"Memoriza ({i + 1}/{sequenceLength}): {dirLabels[idx]}";
            yield return new WaitForSeconds(0.55f);

            dirImages[idx].color = dirColors[idx];
            yield return new WaitForSeconds(0.22f);
        }

        isShowingSequence = false;
        SetButtonsInteractable(true);
        statusText.text = "¡Tu turno! Ingresa los 4 botones en orden.";
    }

    private void PressDirection(int index)
    {
        if (isShowingSequence || finished || !isActive) return;

        StartCoroutine(FlashButton(index));

        if (sequence[inputIndex] == index)
        {
            inputIndex++;
            progressText.text = $"Paso: {inputIndex} / {sequenceLength}";

            if (inputIndex >= sequenceLength)
            {
                WinMinigame();
            }
        }
        else
        {
            statusText.text = "¡Incorrecto! Observa la secuencia de nuevo...";
            StartCoroutine(PlaySequenceRoutine());
        }
    }

    private IEnumerator FlashButton(int index)
    {
        dirImages[index].color = Color.white;
        yield return new WaitForSeconds(0.15f);
        if (dirImages[index] != null)
        {
            dirImages[index].color = dirColors[index];
        }
    }

    private void WinMinigame()
    {
        finished = true;
        isActive = false;
        SetButtonsInteractable(false);
        GameManager.Instance.RestoreFullHealth();

        remedialCanvas.gameObject.SetActive(false);

        DialogueSystem.Instance.ShowDialogue(
            "Aula del Remedial",
            new[]
            {
                "¡Prueba superada a tiempo!",
                "Tus 3 termos de cafe han sido restablecidos. Regresas al campus conservando tus UTcoins."
            },
            () => GameManager.Instance.LoadSceneWithSpawn(GameManager.ExteriorSceneName, ""));
    }

    private void FailMinigame()
    {
        finished = true;
        isActive = false;
        SetButtonsInteractable(false);
        remedialCanvas.gameObject.SetActive(false);
        GameManager.Instance.SetInputBlocked(false);
        UnityEngine.SceneManagement.SceneManager.LoadScene(GameManager.GameOverSceneName);
    }

    private void SetButtonsInteractable(bool interactable)
    {
        foreach (Button btn in dirButtons)
        {
            if (btn != null) btn.interactable = interactable;
        }
    }

    private void BuildUI()
    {
        remedialCanvas = UIHelper.CreateCanvas("Remedial_Canvas", 40, dontDestroyOnLoad: false);

        RectTransform backdrop = UIHelper.CreatePanel(
            remedialCanvas.transform,
            "Backdrop",
            new Color(0.05f, 0.06f, 0.1f, 0.86f),
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);

        RectTransform window = UIHelper.CreatePanel(
            backdrop,
            "RemedialWindow",
            new Color(0.11f, 0.14f, 0.2f, 0.98f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(680f, 440f));

        UIHelper.CreateText(
            window,
            "Title",
            "AULA DEL REMEDIAL — SEGUNDA OPORTUNIDAD",
            23,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.82f, 0.28f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(20f, -54f),
            new Vector2(-20f, -14f),
            FontStyle.Bold);

        timerText = UIHelper.CreateText(
            window,
            "Timer",
            "Tiempo restante: 30.0 s",
            22,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.9f, 0.3f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(20f, -92f),
            new Vector2(-20f, -58f),
            FontStyle.Bold);

        statusText = UIHelper.CreateText(
            window,
            "Status",
            "",
            18,
            TextAnchor.MiddleCenter,
            Color.white,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(24f, -142f),
            new Vector2(-24f, -96f));

        progressText = UIHelper.CreateText(
            window,
            "Progress",
            "Paso: 0 / 4",
            18,
            TextAnchor.MiddleCenter,
            new Color(0.75f, 0.95f, 1f),
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(20f, 18f),
            new Vector2(-20f, 50f),
            FontStyle.Bold);

        Vector2[] positions =
        {
            new Vector2(0f, 36f),    // Up
            new Vector2(0f, -96f),   // Down
            new Vector2(-190f, -30f),// Left
            new Vector2(190f, -30f)  // Right
        };

        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            Button btn = UIHelper.CreateButton(
                window,
                $"DirBtn_{i}",
                dirLabels[i],
                dirColors[i],
                Color.white,
                16,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                positions[i],
                new Vector2(170f, 56f),
                () => PressDirection(idx));

            dirButtons[i] = btn;
            dirImages[i] = btn.GetComponent<Image>();
        }
    }
}
