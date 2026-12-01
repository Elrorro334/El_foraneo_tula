using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages the in-game Pause menu (Esc) during playable scenes (prefab Resources/UI/GameMenusUI).
/// Its buttons call the public methods of this script (On Click).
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

    [SerializeField] private GameObject pausePanel;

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

        instance = UIHelper.SpawnPrefab<GameMenusUI>("UI/GameMenusUI");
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
        else if (!GameManager.Instance.IsPlayerLocked)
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

    public void RestartFullGame()
    {
        pausePanel.SetActive(false);
        GameManager.Instance.ResetGame();
        SceneManager.LoadScene(GameManager.ExteriorSceneName);
    }

    public void GoToMainMenu()
    {
        pausePanel.SetActive(false);
        GameManager.Instance.SetInputBlocked(false);
        SceneManager.LoadScene(GameManager.MenuSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
