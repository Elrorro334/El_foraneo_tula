using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simple RPG text-box dialogue system for Duni, Rectora, and Police scolding.
/// </summary>
public class DialogueSystem : MonoBehaviour
{
    private static DialogueSystem instance;
    public static DialogueSystem Instance
    {
        get
        {
            EnsureInstance();
            return instance;
        }
    }

    private Canvas dialogueCanvas;
    private GameObject panelRoot;
    private Text speakerText;
    private Text bodyText;

    private readonly Queue<string> linesQueue = new Queue<string>();
    private Action onDialogueComplete;
    private float nextAdvanceAllowedTime;

    public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

    private static void EnsureInstance()
    {
        if (instance != null) return;

        instance = FindFirstObjectByType<DialogueSystem>();
        if (instance != null) return;

        GameObject go = new GameObject("DialogueSystem");
        instance = go.AddComponent<DialogueSystem>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        BuildUI();
    }

    private void Update()
    {
        if (!IsOpen || Time.unscaledTime < nextAdvanceAllowedTime) return;

        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
        {
            AdvanceLine();
        }
    }

    public void ShowDialogue(string speaker, string[] lines, Action onComplete = null)
    {
        if (lines == null || lines.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }

        UIHelper.EnsureEventSystem();
        linesQueue.Clear();
        foreach (string line in lines)
        {
            linesQueue.Enqueue(line);
        }

        onDialogueComplete = onComplete;
        speakerText.text = speaker;
        panelRoot.SetActive(true);
        GameManager.Instance.SetInputBlocked(true);

        AdvanceLine();
    }

    public void AdvanceLine()
    {
        if (linesQueue.Count == 0)
        {
            CloseDialogue();
            return;
        }

        bodyText.text = linesQueue.Dequeue();
        nextAdvanceAllowedTime = Time.unscaledTime + 0.15f;
    }

    private void CloseDialogue()
    {
        panelRoot.SetActive(false);
        GameManager.Instance.SetInputBlocked(false);

        Action callback = onDialogueComplete;
        onDialogueComplete = null;
        callback?.Invoke();
    }

    private void BuildUI()
    {
        dialogueCanvas = UIHelper.CreateCanvas("Dialogue_Canvas", 30);
        dialogueCanvas.transform.SetParent(transform, false);

        RectTransform border = UIHelper.CreatePanel(
            dialogueCanvas.transform,
            "DialogueBorder",
            new Color(0.85f, 0.78f, 0.45f, 0.96f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 24f),
            new Vector2(780f, 176f));

        panelRoot = border.gameObject;

        RectTransform inner = UIHelper.CreatePanel(
            border,
            "DialogueInner",
            new Color(0.06f, 0.08f, 0.12f, 0.96f),
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(-8f, -8f));

        speakerText = UIHelper.CreateText(
            inner,
            "SpeakerName",
            "Personaje",
            22,
            TextAnchor.UpperLeft,
            new Color(1f, 0.85f, 0.28f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(20f, -44f),
            new Vector2(-20f, -12f),
            FontStyle.Bold);

        bodyText = UIHelper.CreateText(
            inner,
            "DialogueBody",
            "",
            20,
            TextAnchor.UpperLeft,
            Color.white,
            Vector2.zero,
            Vector2.one,
            new Vector2(20f, 38f),
            new Vector2(-20f, -48f));

        UIHelper.CreateButton(
            inner,
            "NextButton",
            "[E / Enter] Siguiente",
            new Color(0.2f, 0.35f, 0.55f),
            Color.white,
            15,
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-16f, 10f),
            new Vector2(190f, 32f),
            AdvanceLine);

        panelRoot.SetActive(false);
    }
}
