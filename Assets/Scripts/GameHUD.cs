using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Persistent HUD (prefab Resources/UI/GameHUD) displaying coffee thermos health (3 lives with halves), UTcoins, inventory, clock, and prompts.
/// </summary>
public class GameHUD : MonoBehaviour
{
    private static GameHUD instance;
    public static GameHUD Instance
    {
        get
        {
            EnsureInstance();
            return instance;
        }
    }

    [SerializeField] private Canvas hudCanvas;

    [Header("Salud")]
    [SerializeField] private Image[] thermosImages;
    [SerializeField] private Sprite termoFull;
    [SerializeField] private Sprite termoHalf;
    [SerializeField] private Sprite termoEmpty;

    [Header("Textos")]
    [SerializeField] private Text coinsText;
    [SerializeField] private Text botellasText;
    [SerializeField] private Text piedrasText;
    [SerializeField] private Text palosText;
    [SerializeField] private Text objectiveText;
    [SerializeField] private Text stickHintText;
    [SerializeField] private PixelText clockText;

    [Header("Mensajes")]
    [SerializeField] private GameObject promptBox;
    [SerializeField] private Text promptText;
    [SerializeField] private GameObject toastBox;
    [SerializeField] private Text toastText;

    private static readonly Color ClockColor = new Color(0.98f, 0.94f, 0.81f);
    private static readonly Color ClockHurryColor = new Color(1f, 0.36f, 0.3f);

    private float toastTimer;

    private PlayerInteractor cachedInteractor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static void EnsureInstance()
    {
        if (instance != null) return;

        instance = FindFirstObjectByType<GameHUD>();
        if (instance != null) return;

        instance = UIHelper.SpawnPrefab<GameHUD>("UI/GameHUD");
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

        GameManager.Instance.OnStatsChanged += RefreshStats;
        GameManager.Instance.OnStatusMessage += ShowToast;
        SceneManager.sceneLoaded += OnSceneLoaded;

        RefreshStats();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            if (GameManager.HasInstance)
            {
                GameManager.Instance.OnStatsChanged -= RefreshStats;
                GameManager.Instance.OnStatusMessage -= ShowToast;
            }
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void Update()
    {
        if (toastTimer > 0f)
        {
            toastTimer -= Time.deltaTime;
            if (toastTimer <= 0f && toastBox != null)
            {
                toastBox.SetActive(false);
            }
        }

        UpdateClock();
        UpdateInteractionPrompt();
    }

    private void UpdateClock()
    {
        if (clockText == null) return;
        GameClock clock = GameManager.Instance.Clock;
        clockText.text = clock.TimeText;
        clockText.color = clock.IsHurry ? ClockHurryColor : ClockColor;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        cachedInteractor = FindFirstObjectByType<PlayerInteractor>();
        bool hideHud = scene.name == GameManager.RemedialSceneName || GameManager.IsNonGameplayScene(scene.name);
        if (hudCanvas != null)
        {
            hudCanvas.enabled = !hideHud;
        }
        RefreshStats();
    }

    private void RefreshStats()
    {
        GameManager gm = GameManager.Instance;

        for (int i = 0; i < thermosImages.Length; i++)
        {
            if (thermosImages[i] == null) continue;
            float unitHealth = gm.CurrentHealth - i;
            if (unitHealth >= 1f)
            {
                thermosImages[i].sprite = termoFull;
            }
            else if (unitHealth >= 0.5f)
            {
                thermosImages[i].sprite = termoHalf;
            }
            else
            {
                thermosImages[i].sprite = termoEmpty;
            }
        }

        if (coinsText != null)
        {
            coinsText.text = $"{gm.UtCoins} / {GameManager.TargetCoins} UTcoins";
        }

        if (botellasText != null) botellasText.text = $"Botellas: {gm.Botellas}";
        if (piedrasText != null) piedrasText.text = $"Piedras: {gm.Piedras}";
        if (palosText != null) palosText.text = $"Palos: {gm.Palos}";

        if (stickHintText != null)
        {
            stickHintText.gameObject.SetActive(gm.Palos > 0);
        }

        if (objectiveText != null)
        {
            objectiveText.text = gm.HasEnoughCoinsForRectoria()
                ? "¡Tienes 2,000+! Ve a Rectoria con la Rectora"
                : "Reune 2,000 UTcoins (Misiones + Duni)";
        }
    }

    private void UpdateInteractionPrompt()
    {
        if (promptBox == null) return;

        if (GameManager.Instance.IsInputBlocked)
        {
            promptBox.SetActive(false);
            return;
        }

        if (cachedInteractor == null)
        {
            cachedInteractor = FindFirstObjectByType<PlayerInteractor>();
        }

        bool show = cachedInteractor != null && cachedInteractor.HasTarget;
        promptBox.SetActive(show);
        if (show && promptText != null)
        {
            promptText.text = cachedInteractor.CurrentPrompt;
        }
    }

    /// <summary>Hides the HUD during a cutscene. Loading a scene restores it.</summary>
    public void SetVisible(bool visible)
    {
        if (hudCanvas != null) hudCanvas.enabled = visible;
    }

    public void ShowToast(string message)
    {
        if (toastBox == null || toastText == null) return;
        toastText.text = message;
        toastBox.SetActive(true);
        toastTimer = 2.6f;
    }
}
