using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Examen remedial (segunda oportunidad) en AulaRemedial.
/// Tres fases que el jugador tiene que pasar con un tiempo total y un limite de faltas:
///   1) Memoria: secuencias de 5 y 7 direcciones, cada vez mas rapidas, se muestran una sola vez.
///   2) Calculo rapido: preguntas aleatorias con 4 opciones (una por direccion) y pocos segundos por pregunta.
///   3) Al reves: una secuencia que hay que teclear en orden inverso.
/// Cada error o pregunta sin responder es una falta; con maxFaltas faltas o sin tiempo, reprueba (Game Over).
/// </summary>
public class RemedialMinigame : MonoBehaviour
{
    [Header("Examen")]
    [Tooltip("Tiempo total del examen. Se pausa mientras se muestra una secuencia o un mensaje.")]
    [SerializeField] private float examTimeSeconds = 75f;
    [SerializeField] private int maxFaltas = 3;

    [Header("Fase 1: Memoria")]
    [SerializeField] private int[] memoryLengths = { 5, 7 };
    [Tooltip("Segundos que se ilumina cada boton en la primera ronda.")]
    [SerializeField] private float memoryFlashSeconds = 0.45f;
    [Tooltip("Cuanto mas rapido se ilumina en cada ronda siguiente.")]
    [SerializeField] private float memoryFlashSpeedup = 0.1f;

    [Header("Fase 2: Calculo rapido")]
    [SerializeField] private int questionsToPass = 4;
    [SerializeField] private float secondsPerQuestion = 6f;

    [Header("Fase 3: Al reves")]
    [SerializeField] private int reverseLength = 5;
    [SerializeField] private float reverseFlashSeconds = 0.4f;

    private enum Mode { Locked, Memory, Question }

    private readonly string[] dirLabels = { "ARRIBA [W / ↑]", "ABAJO [S / ↓]", "IZQUIERDA [A / ←]", "DERECHA [D / →]" };
    private readonly string[] dirKeys = { "↑", "↓", "←", "→" };
    private readonly Color[] dirColors =
    {
        new Color(0.22f, 0.55f, 0.9f),
        new Color(0.85f, 0.45f, 0.18f),
        new Color(0.2f, 0.72f, 0.42f),
        new Color(0.75f, 0.25f, 0.65f)
    };
    private static readonly Color GoodColor = new Color(0.3f, 0.9f, 0.4f);
    private static readonly Color BadColor = new Color(0.95f, 0.25f, 0.25f);

    private Canvas remedialCanvas;
    private Text phaseText;
    private Text timerText;
    private Text faltasText;
    private Text statusText;
    private Text progressText;
    private readonly Button[] dirButtons = new Button[4];
    private readonly Image[] dirImages = new Image[4];
    private readonly Text[] dirTexts = new Text[4];

    private Mode mode = Mode.Locked;
    private int faltas;
    private float timeRemaining;
    private bool timerRunning;
    private bool finished;

    // Memory round state
    private int[] sequence;
    private bool reverseInput;
    private int inputIndex;
    private bool roundDone;
    private bool roundPassed;

    // Question state
    private int[] options;
    private int correctSlot;
    private float questionTimeLeft;
    private bool questionAnswered;

    private void Start()
    {
        UIHelper.EnsureEventSystem();
        BuildUI();
        GameManager.Instance.SetInputBlocked(true);
        timeRemaining = examTimeSeconds;
        UpdateFaltas();
        UpdateTimerText();
        StartCoroutine(ExamRoutine());
    }

    private void Update()
    {
        if (finished) return;

        if (timerRunning)
        {
            timeRemaining -= Time.deltaTime;
            if (mode == Mode.Question) questionTimeLeft -= Time.deltaTime;
            UpdateTimerText();

            if (timeRemaining <= 0f)
            {
                Fail("¡Se acabó el tiempo del examen!");
                return;
            }
        }

        if (mode == Mode.Locked) return;

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) PressDirection(0);
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) PressDirection(1);
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) PressDirection(2);
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) PressDirection(3);
    }

    // ------------------------------------------------------------------ flow

    private IEnumerator ExamRoutine()
    {
        SetMode(Mode.Locked);
        phaseText.text = "EXAMEN REMEDIAL";
        statusText.text = $"¡Los guardias te atraparon! Demuestra que mereces otra oportunidad.\n3 fases, {examTimeSeconds:0} segundos, {maxFaltas} faltas y repruebas.";
        progressText.text = "";
        yield return new WaitForSeconds(3f);

        // Fase 1: memoria, cada ronda mas larga y mas rapida. Un error = falta y nueva secuencia.
        for (int r = 0; r < memoryLengths.Length; r++)
        {
            float flash = Mathf.Max(0.18f, memoryFlashSeconds - memoryFlashSpeedup * r);
            do
            {
                phaseText.text = $"FASE 1 / 3 · MEMORIA (ronda {r + 1} de {memoryLengths.Length})";
                yield return MemoryRound(memoryLengths[r], flash, false);
                if (finished) yield break;
            } while (!roundPassed);
        }

        // Fase 2: calculo rapido.
        phaseText.text = "FASE 2 / 3 · CÁLCULO RÁPIDO";
        statusText.text = $"Responde {questionsToPass} preguntas. Tienes {secondsPerQuestion:0} segundos por pregunta.\nUsa las flechas o WASD para elegir.";
        progressText.text = "";
        yield return new WaitForSeconds(2f);

        int correct = 0;
        while (correct < questionsToPass)
        {
            progressText.text = $"Correctas: {correct} / {questionsToPass}";
            yield return QuestionRound();
            if (finished) yield break;
            if (questionAnswered && roundPassed) correct++;
        }

        // Fase 3: secuencia al reves.
        do
        {
            phaseText.text = "FASE 3 / 3 · AL REVÉS";
            yield return MemoryRound(reverseLength, reverseFlashSeconds, true);
            if (finished) yield break;
        } while (!roundPassed);

        Win();
    }

    private IEnumerator MemoryRound(int length, float flashSeconds, bool reverse)
    {
        SetMode(Mode.Locked);
        timerRunning = false;
        SetMemoryLabels();
        reverseInput = reverse;
        sequence = BuildSequence(length);
        inputIndex = 0;
        roundDone = false;
        roundPassed = false;
        progressText.text = $"Paso: 0 / {length}";

        statusText.text = reverse
            ? $"Memoriza {length} botones... ¡y tecléalos AL REVÉS (del último al primero)!"
            : $"Memoriza la secuencia de {length} botones. Solo se muestra una vez.";
        yield return new WaitForSeconds(reverse ? 1.6f : 1f);

        for (int i = 0; i < sequence.Length; i++)
        {
            int idx = sequence[i];
            statusText.text = $"Memoriza... ({i + 1} / {length})";
            dirImages[idx].color = Color.white;
            yield return new WaitForSeconds(flashSeconds);
            dirImages[idx].color = dirColors[idx];
            yield return new WaitForSeconds(flashSeconds * 0.4f);
        }

        statusText.text = reverse
            ? "¡Tu turno! Teclea la secuencia AL REVÉS."
            : "¡Tu turno! Teclea la secuencia en orden.";
        timerRunning = true;
        SetMode(Mode.Memory);

        while (!roundDone && !finished) yield return null;

        SetMode(Mode.Locked);
        timerRunning = false;
        if (finished) yield break;

        yield return new WaitForSeconds(roundPassed ? 0.6f : 1.4f);
    }

    private IEnumerator QuestionRound()
    {
        SetMode(Mode.Locked);
        string prompt = MakeQuestion();
        for (int i = 0; i < 4; i++)
        {
            dirTexts[i].text = $"{dirKeys[i]}   {options[i]}";
            dirImages[i].color = dirColors[i];
        }

        statusText.text = prompt;
        questionTimeLeft = secondsPerQuestion;
        questionAnswered = false;
        roundPassed = false;
        timerRunning = true;
        SetMode(Mode.Question);

        while (!questionAnswered && questionTimeLeft > 0f && !finished) yield return null;

        SetMode(Mode.Locked);
        timerRunning = false;
        if (finished) yield break;

        if (!questionAnswered)
        {
            dirImages[correctSlot].color = GoodColor;
            statusText.text = $"¡Muy lento! La respuesta era {options[correctSlot]}.";
            AddFalta();
            if (finished) yield break;
            yield return new WaitForSeconds(1.4f);
        }
        else
        {
            yield return new WaitForSeconds(roundPassed ? 0.5f : 1.4f);
        }
        for (int i = 0; i < 4; i++) dirImages[i].color = dirColors[i];
    }

    private void PressDirection(int index)
    {
        if (finished) return;

        if (mode == Mode.Memory)
        {
            int expected = reverseInput ? sequence[sequence.Length - 1 - inputIndex] : sequence[inputIndex];
            if (index == expected)
            {
                StartCoroutine(FlashButton(index, Color.white));
                inputIndex++;
                progressText.text = $"Paso: {inputIndex} / {sequence.Length}";
                if (inputIndex >= sequence.Length)
                {
                    roundPassed = true;
                    roundDone = true;
                    statusText.text = "¡Correcto!";
                }
            }
            else
            {
                StartCoroutine(FlashButton(index, BadColor));
                roundPassed = false;
                roundDone = true;
                statusText.text = "¡Incorrecto! Falta. Viene una secuencia nueva...";
                AddFalta();
            }
            if (roundDone) SetMode(Mode.Locked);
        }
        else if (mode == Mode.Question)
        {
            questionAnswered = true;
            roundPassed = index == correctSlot;
            dirImages[correctSlot].color = GoodColor;
            if (roundPassed)
            {
                statusText.text = "¡Correcto!";
            }
            else
            {
                dirImages[index].color = BadColor;
                statusText.text = $"¡Incorrecto! Era {options[correctSlot]}. Falta.";
                AddFalta();
            }
            SetMode(Mode.Locked);
        }
    }

    private void AddFalta()
    {
        faltas++;
        UpdateFaltas();
        if (faltas >= maxFaltas)
        {
            Fail($"Acumulaste {maxFaltas} faltas.");
        }
    }

    private void Win()
    {
        finished = true;
        SetMode(Mode.Locked);
        GameManager.Instance.RestoreFullHealth();

        int grade = faltas == 0 ? 10 : faltas == 1 ? 8 : 6;
        remedialCanvas.gameObject.SetActive(false);

        DialogueSystem.Instance.ShowDialogue(
            "Aula del Remedial",
            new[]
            {
                $"¡Examen aprobado con {grade}! ({faltas} {(faltas == 1 ? "falta" : "faltas")})",
                "Te ganaste la segunda oportunidad: tus 3 termos de café han sido restablecidos y regresas al campus con tus UTcoins."
            },
            () => GameManager.Instance.LoadSceneWithSpawn(GameManager.ExteriorSceneName, ""));
    }

    private void Fail(string reason)
    {
        if (finished) return;
        finished = true;
        timerRunning = false;
        SetMode(Mode.Locked);
        StartCoroutine(FailRoutine(reason));
    }

    private IEnumerator FailRoutine(string reason)
    {
        phaseText.text = "REPROBADO";
        phaseText.color = BadColor;
        statusText.text = $"{reason}\nNo mereces otra oportunidad... esta vez.";
        yield return new WaitForSeconds(2.2f);

        remedialCanvas.gameObject.SetActive(false);
        GameManager.Instance.SetInputBlocked(false);
        UnityEngine.SceneManagement.SceneManager.LoadScene(GameManager.GameOverSceneName);
    }

    // ------------------------------------------------------------------ helpers

    private int[] BuildSequence(int length)
    {
        // Random, but never the same direction three times in a row (too easy to remember).
        int[] seq = new int[length];
        for (int i = 0; i < length; i++)
        {
            int v;
            do { v = Random.Range(0, 4); }
            while (i >= 2 && v == seq[i - 1] && v == seq[i - 2]);
            seq[i] = v;
        }
        return seq;
    }

    private string MakeQuestion()
    {
        int answer;
        string prompt;
        switch (Random.Range(0, 4))
        {
            case 0:
            {
                int a = Random.Range(2, 7), x = Random.Range(2, 10), b = Random.Range(1, 16);
                prompt = $"Resuelve:  {a}X + {b} = {a * x + b}    X = ?";
                answer = x;
                break;
            }
            case 1:
            {
                int p = Random.Range(6, 13), q = Random.Range(6, 13);
                prompt = $"{p} × {q} = ?";
                answer = p * q;
                break;
            }
            case 2:
            {
                int[] percents = { 10, 20, 25, 50 };
                int pct = percents[Random.Range(0, percents.Length)];
                int value = Random.Range(2, 13) * 20;
                prompt = $"El {pct}% de {value} UTcoins = ?";
                answer = value * pct / 100;
                break;
            }
            default:
            {
                int m = Random.Range(3, 10), n = Random.Range(3, 9), r = Random.Range(5, 20);
                prompt = $"{m} × {n} - {r} = ?";
                answer = m * n - r;
                break;
            }
        }

        // Distractors close to the real answer, so guessing by "looks right" doesn't work.
        List<int> opts = new List<int> { answer };
        List<int> deltas = new List<int> { 1, -1, 2, -2, 3, -3, 5, -5, 10, -10 };
        Shuffle(deltas);
        foreach (int d in deltas)
        {
            int v = answer + d;
            if (v >= 0 && !opts.Contains(v)) opts.Add(v);
            if (opts.Count == 4) break;
        }
        Shuffle(opts);
        options = opts.ToArray();
        correctSlot = opts.IndexOf(answer);
        return prompt;
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private IEnumerator FlashButton(int index, Color color)
    {
        dirImages[index].color = color;
        yield return new WaitForSeconds(0.15f);
        if (dirImages[index] != null) dirImages[index].color = dirColors[index];
    }

    private void SetMode(Mode newMode)
    {
        mode = newMode;
        bool interactable = newMode != Mode.Locked;
        foreach (Button btn in dirButtons)
        {
            if (btn != null) btn.interactable = interactable;
        }
    }

    private void SetMemoryLabels()
    {
        for (int i = 0; i < 4; i++)
        {
            dirTexts[i].text = dirLabels[i];
            dirImages[i].color = dirColors[i];
        }
    }

    private void UpdateTimerText()
    {
        if (timerText == null) return;
        string text = $"Tiempo: {Mathf.Max(0f, timeRemaining):0.0} s";
        if (mode == Mode.Question) text += $"   ·   Pregunta: {Mathf.Max(0f, questionTimeLeft):0.0} s";
        timerText.text = text;
        bool hurry = timeRemaining <= 15f || (mode == Mode.Question && questionTimeLeft <= 2f);
        timerText.color = hurry ? new Color(1f, 0.35f, 0.35f) : new Color(1f, 0.9f, 0.3f);
    }

    private void UpdateFaltas()
    {
        if (faltasText == null) return;
        string marks = "";
        for (int i = 0; i < maxFaltas; i++) marks += i < faltas ? "X " : "_ ";
        faltasText.text = $"Faltas: {marks.TrimEnd()}";
        faltasText.color = faltas >= maxFaltas - 1 ? BadColor : new Color(0.75f, 0.95f, 1f);
    }

    private void BuildUI()
    {
        remedialCanvas = UIHelper.CreateCanvas("Remedial_Canvas", 40, dontDestroyOnLoad: false);

        RectTransform backdrop = UIHelper.CreatePanel(
            remedialCanvas.transform,
            "Backdrop",
            new Color(0.05f, 0.06f, 0.1f, 0.55f), // translucent so the classroom stays visible behind the exam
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
            new Vector2(720f, 480f));

        UIHelper.CreateText(
            window, "Title", "AULA DEL REMEDIAL — SEGUNDA OPORTUNIDAD", 22,
            TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.28f),
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(20f, -46f), new Vector2(-20f, -12f), FontStyle.Bold);

        phaseText = UIHelper.CreateText(
            window, "Phase", "", 18,
            TextAnchor.MiddleCenter, new Color(0.75f, 0.95f, 1f),
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(20f, -74f), new Vector2(-20f, -46f), FontStyle.Bold);

        timerText = UIHelper.CreateText(
            window, "Timer", "", 18,
            TextAnchor.MiddleLeft, new Color(1f, 0.9f, 0.3f),
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(28f, -104f), new Vector2(-200f, -76f), FontStyle.Bold);

        faltasText = UIHelper.CreateText(
            window, "Faltas", "", 18,
            TextAnchor.MiddleRight, new Color(0.75f, 0.95f, 1f),
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(200f, -104f), new Vector2(-28f, -76f), FontStyle.Bold);

        statusText = UIHelper.CreateText(
            window, "Status", "", 19,
            TextAnchor.MiddleCenter, Color.white,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(24f, -180f), new Vector2(-24f, -106f));

        progressText = UIHelper.CreateText(
            window, "Progress", "", 18,
            TextAnchor.MiddleCenter, new Color(0.75f, 0.95f, 1f),
            new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(20f, 14f), new Vector2(-20f, 46f), FontStyle.Bold);

        Vector2[] positions =
        {
            new Vector2(0f, 4f),       // Up
            new Vector2(0f, -128f),    // Down
            new Vector2(-200f, -62f),  // Left
            new Vector2(200f, -62f)    // Right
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
                17,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                positions[i],
                new Vector2(180f, 56f),
                () => PressDirection(idx));

            dirButtons[i] = btn;
            dirImages[i] = btn.GetComponent<Image>();
            dirTexts[i] = btn.GetComponentInChildren<Text>();
        }
    }
}
