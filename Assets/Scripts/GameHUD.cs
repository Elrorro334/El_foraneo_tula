using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Persistent HUD displaying coffee thermos health (3 lives with halves), UTcoins, inventory, clock, and prompts.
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

    private Canvas hudCanvas;
    private readonly Image[] thermosImages = new Image[3];
    private Sprite termoFull;
    private Sprite termoHalf;
    private Sprite termoEmpty;

    private Text coinsText;
    private Text botellasText;
    private Text piedrasText;
    private Text palosText;
    private Text objectiveText;
    private Text stickHintText;

    private static readonly Color ClockColor = new Color(0.98f, 0.94f, 0.81f);
    private static readonly Color ClockHurryColor = new Color(1f, 0.36f, 0.3f);
    private PixelText clockText;

    private GameObject promptBox;
    private Text promptText;

    private GameObject toastBox;
    private Text toastText;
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

        GameObject go = new GameObject("GameHUD");
        instance = go.AddComponent<GameHUD>();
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

        LoadSprites();
        BuildUI();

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

    private void LoadSprites()
    {
        termoFull = Resources.Load<Sprite>("GameSprites/termo_lleno");
        termoHalf = Resources.Load<Sprite>("GameSprites/termo_medio");
        termoEmpty = Resources.Load<Sprite>("GameSprites/termo_vacio");
    }

    private void BuildUI()
    {
        hudCanvas = UIHelper.CreateCanvas("GameHUD_Canvas", 10);
        hudCanvas.transform.SetParent(transform, false);

        // Top-left panel: Health (3 coffee thermoses) + UTcoins + Objective
        RectTransform topLeft = UIHelper.CreatePanel(
            hudCanvas.transform,
            "StatsPanel",
            new Color(0.08f, 0.1f, 0.14f, 0.82f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(16f, -16f),
            new Vector2(315f, 118f));

        for (int i = 0; i < 3; i++)
        {
            thermosImages[i] = UIHelper.CreateImage(
                topLeft,
                $"Termo_{i}",
                termoFull,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(14f + i * 38f, -10f),
                new Vector2(32f, 32f));
        }

        Sprite coinSprite = Resources.Load<Sprite>("GameSprites/utcoin");
        UIHelper.CreateImage(
            topLeft,
            "CoinIcon",
            coinSprite,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(14f, -48f),
            new Vector2(28f, 28f));

        coinsText = UIHelper.CreateText(
            topLeft,
            "CoinsText",
            "0 / 2000 UTcoins",
            20,
            TextAnchor.MiddleLeft,
            new Color(1f, 0.88f, 0.25f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(48f, -78f),
            new Vector2(305f, -46f),
            FontStyle.Bold);

        objectiveText = UIHelper.CreateText(
            topLeft,
            "ObjectiveText",
            "Objetivo: Reune 2,000 UTcoins",
            14,
            TextAnchor.UpperLeft,
            new Color(0.85f, 0.92f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(14f, -112f),
            new Vector2(305f, -80f));

        // Top-right panel: Simple Inventory (Botellas, Piedras, Palos)
        RectTransform topRight = UIHelper.CreatePanel(
            hudCanvas.transform,
            "InventoryPanel",
            new Color(0.08f, 0.1f, 0.14f, 0.82f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-16f, -16f),
            new Vector2(250f, 108f));

        UIHelper.CreateImage(topRight, "BotellaIcon", Resources.Load<Sprite>("GameSprites/botella"),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(24f, 24f));
        botellasText = UIHelper.CreateText(topRight, "BotellasText", "Botellas: 0", 16, TextAnchor.MiddleLeft, Color.white,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -36f), new Vector2(240f, -8f));

        UIHelper.CreateImage(topRight, "PiedraIcon", Resources.Load<Sprite>("GameSprites/piedra"),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -38f), new Vector2(24f, 24f));
        piedrasText = UIHelper.CreateText(topRight, "PiedrasText", "Piedras: 0", 16, TextAnchor.MiddleLeft, Color.white,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -64f), new Vector2(240f, -36f));

        UIHelper.CreateImage(topRight, "PaloIcon", Resources.Load<Sprite>("GameSprites/palo"),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -66f), new Vector2(24f, 24f));
        palosText = UIHelper.CreateText(topRight, "PalosText", "Palos: 0", 16, TextAnchor.MiddleLeft, Color.white,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -92f), new Vector2(240f, -64f));

        stickHintText = UIHelper.CreateText(
            hudCanvas.transform,
            "StickHint",
            "[Espacio / Clic] Aturdir con Palo",
            14,
            TextAnchor.MiddleRight,
            new Color(0.75f, 1f, 0.75f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-280f, -152f),
            new Vector2(-16f, -126f),
            FontStyle.Bold);

        // Bottom-center interaction prompt
        RectTransform promptRt = UIHelper.CreatePanel(
            hudCanvas.transform,
            "InteractionPrompt",
            new Color(0.05f, 0.07f, 0.1f, 0.88f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0f, 24f),
            new Vector2(360f, 42f));
        promptBox = promptRt.gameObject;
        promptText = UIHelper.CreateText(
            promptRt,
            "PromptText",
            "",
            18,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.94f, 0.55f),
            Vector2.zero,
            Vector2.one,
            new Vector2(10f, 4f),
            new Vector2(-10f, -4f),
            FontStyle.Bold);
        promptBox.SetActive(false);

        // Top-center clock: 64x18 pixel-art board at 3x, with the time to the right of its icon
        Image clockBoard = UIHelper.CreateImage(
            hudCanvas.transform,
            "Clock",
            Resources.Load<Sprite>("GameSprites/reloj"),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -12f),
            new Vector2(192f, 54f));

        GameObject clockTextGo = new GameObject("ClockText", typeof(RectTransform));
        clockTextGo.transform.SetParent(clockBoard.transform, false);
        RectTransform clockTextRect = (RectTransform)clockTextGo.transform;
        clockTextRect.anchorMin = Vector2.zero;
        clockTextRect.anchorMax = Vector2.one;
        clockTextRect.offsetMin = new Vector2(51f, 0f);
        clockTextRect.offsetMax = new Vector2(-6f, 0f);
        clockText = clockTextGo.AddComponent<PixelText>();
        clockText.pixelScale = 3;
        clockText.raycastTarget = false;
        UpdateClock();

        // Top-center toast notification, below the clock
        RectTransform toastRt = UIHelper.CreatePanel(
            hudCanvas.transform,
            "ToastMessage",
            new Color(0.1f, 0.15f, 0.22f, 0.92f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -74f),
            new Vector2(440f, 42f));
        toastBox = toastRt.gameObject;
        toastText = UIHelper.CreateText(
            toastRt,
            "ToastText",
            "",
            17,
            TextAnchor.MiddleCenter,
            Color.white,
            Vector2.zero,
            Vector2.one,
            new Vector2(10f, 4f),
            new Vector2(-10f, -4f),
            FontStyle.Bold);
        toastBox.SetActive(false);
    }

    private void RefreshStats()
    {
        GameManager gm = GameManager.Instance;

        for (int i = 0; i < 3; i++)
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
