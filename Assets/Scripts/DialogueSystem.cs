using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Simple RPG text-box dialogue system (prefab Resources/UI/DialogueSystem). Duni and the Rectora use dialogues that wait for the player;
/// the officers' scolding is a timed message that closes by itself and doesn't stop the game.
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

    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Text speakerText;
    [SerializeField] private Text bodyText;
    [SerializeField] private GameObject nextButton;

    private readonly Queue<string> linesQueue = new Queue<string>();
    private Action onDialogueComplete;
    private float nextAdvanceAllowedTime;
    private bool isTimed;
    private float timedHideTime;

    /// <summary>A dialogue that waits for the player is open (timed messages don't count).</summary>
    public bool IsOpen => panelRoot != null && panelRoot.activeSelf && !isTimed;

    private static void EnsureInstance()
    {
        if (instance != null) return;

        instance = FindFirstObjectByType<DialogueSystem>();
        if (instance != null) return;

        instance = UIHelper.SpawnPrefab<DialogueSystem>("UI/DialogueSystem");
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
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HideTimed();
    }

    private void Update()
    {
        // Also make room for the shop, the pause menu and other screens
        if (isTimed && (Time.time >= timedHideTime || GameManager.Instance.IsInputBlocked)) HideTimed();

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
        isTimed = false;
        nextButton.SetActive(true);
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

    /// <summary>Shows a message that closes by itself, without stopping the game or asking for a key.</summary>
    public void ShowTimed(string speaker, string line, float seconds)
    {
        if (IsOpen) return; // never replace a dialogue the player is reading

        isTimed = true;
        timedHideTime = Time.time + seconds;
        nextButton.SetActive(false);
        speakerText.text = speaker;
        bodyText.text = line;
        panelRoot.SetActive(true);
    }

    private void HideTimed()
    {
        if (!isTimed) return;
        isTimed = false;
        panelRoot.SetActive(false);
    }

    /// <summary>Also called by the next button (On Click).</summary>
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
}
