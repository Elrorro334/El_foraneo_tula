using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Manages the in-game Pause menu (Esc) during playable scenes.
/// Title, Victory, and Game Over screens live in their own scenes with SceneMenuController.
/// </summary>
public class GameMenusUI : MonoBehaviour
{
    private static GameMenusUI instance;
    public static GameMenusUI Instance
    {
        get
        {
            EnsureInstance();
            return instance;
        }
    }

    private Canvas menuCanvas;
    private GameObject pausePanel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static void EnsureInstance()
    {
        if (instance != null) return;

        instance = FindFirstObjectByType<GameMenusUI>();
        if (instance != null) return;

        GameObject go = new GameObject("GameMenusUI");
        instance = go.AddComponent<GameMenusUI>();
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
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        string activeScene = SceneManager.GetActiveScene().name;
        if (GameManager.IsNonGameplayScene(activeScene) || activeScene == GameManager.RemedialSceneName) return;
        if (DialogueSystem.Instance.IsOpen) return;

        if (pausePanel.activeSelf)
        {
            ResumeGame();
        }
        else if (!GameManager.Instance.IsInputBlocked)
        {
            ShowPause();
        }
    }

    public void ShowPause()
    {
        UIHelper.EnsureEventSystem();
        pausePanel.SetActive(true);
        GameManager.Instance.SetInputBlocked(true);
    }

    public void ResumeGame()
    {
        pausePanel.SetActive(false);
        GameManager.Instance.SetInputBlocked(false);
    }

    private void RestartFullGame()
    {
        pausePanel.SetActive(false);
        GameManager.Instance.ResetGame();
        SceneManager.LoadScene(GameManager.ExteriorSceneName);
    }

    private void GoToMainMenu()
    {
        pausePanel.SetActive(false);
        GameManager.Instance.SetInputBlocked(false);
        SceneManager.LoadScene(GameManager.MenuSceneName);
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void BuildUI()
    {
        menuCanvas = UIHelper.CreateCanvas("PauseMenu_Canvas", 50);
        menuCanvas.transform.SetParent(transform, false);

        RectTransform bg = UIHelper.CreatePanel(
            menuCanvas.transform,
            "PausePanel",
            new Color(0f, 0f, 0f, 0.72f),
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);
        pausePanel = bg.gameObject;

        RectTransform card = UIHelper.CreatePanel(
            bg,
            "Card",
            new Color(0.1f, 0.13f, 0.19f, 0.98f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(380f, 330f));

        UIHelper.CreateText(
            card,
            "Title",
            "PAUSA",
            28,
            TextAnchor.MiddleCenter,
            Color.white,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(20f, -64f),
            new Vector2(-20f, -16f),
            FontStyle.Bold);

        UIHelper.CreateButton(card, "Resume", "Continuar", new Color(0.2f, 0.55f, 0.32f), Color.white, 18,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 54f), new Vector2(250f, 44f), ResumeGame);

        UIHelper.CreateButton(card, "Restart", "Reiniciar Partida", new Color(0.65f, 0.45f, 0.16f), Color.white, 18,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(250f, 44f), RestartFullGame);

        UIHelper.CreateButton(card, "Menu", "Menu Principal", new Color(0.22f, 0.42f, 0.68f), Color.white, 18,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -54f), new Vector2(250f, 44f), GoToMainMenu);

        UIHelper.CreateButton(card, "Quit", "Salir", new Color(0.55f, 0.2f, 0.2f), Color.white, 18,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -108f), new Vector2(250f, 44f), QuitGame);

        pausePanel.SetActive(false);
    }
}
