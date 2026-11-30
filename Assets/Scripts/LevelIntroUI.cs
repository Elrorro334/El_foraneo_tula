using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pixel-art screen shown when entering a building: what happened there, what to do, and the reward.
/// Blocks the player (and so the game clock) until it is closed. Not shown if the level is already completed.
/// Goes on the same object as the BuildingMissionManager, which provides the mission and its reward.
/// </summary>
[RequireComponent(typeof(BuildingMissionManager))]
public class LevelIntroUI : MonoBehaviour
{
    [Header("Textos")]
    [SerializeField] private string title = "EDIFICIO";
    [SerializeField] private string levelLabel = "NIVEL";
    [SerializeField, TextArea(2, 4)] private string story = "";
    [SerializeField, TextArea(2, 4)] private string objective = "";

    [Header("Imagenes")]
    [Tooltip("Lo que el jugador tiene que buscar.")]
    [SerializeField] private Sprite objectiveIcon;
    [SerializeField] private Sprite boardSprite;
    [SerializeField] private Sprite buttonSprite;

    // Ignore keys for a moment so a key already being pressed doesn't skip the screen.
    private const float MinReadTime = 0.3f;
    private const float PixelArtMultiplier = 1f / 3f; // UI sprites are 100 PPU; this draws them at 3x

    private static readonly Color TitleColor = new Color(1f, 0.88f, 0.28f);
    private static readonly Color BodyColor = new Color(0.95f, 0.97f, 1f);

    private BuildingMissionManager mission;
    private GameObject screen;
    private float openedAt;
    private bool isClosing;

    private void Start()
    {
        mission = GetComponent<BuildingMissionManager>();
        if (GameManager.Instance.IsMissionCompleted(mission.MissionId)) return;

        UIHelper.EnsureEventSystem();
        BuildUI();
        openedAt = Time.unscaledTime;
        GameManager.Instance.SetInputBlocked(true);
    }

    private void Update()
    {
        if (screen == null || isClosing || Time.unscaledTime - openedAt < MinReadTime) return;

        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
        {
            Close();
        }
    }

    public void Close()
    {
        if (screen == null || isClosing) return;
        isClosing = true;
        StartCoroutine(CloseRoutine());
    }

    private IEnumerator CloseRoutine()
    {
        Destroy(screen);
        // Unblock on the next frame, so the key that closes the screen doesn't also swing the stick.
        yield return null;
        GameManager.Instance.SetInputBlocked(false);
        mission.ShowMissionStatus(); // its first message was hidden behind this screen
    }

    private void BuildUI()
    {
        Canvas canvas = UIHelper.CreateCanvas("LevelIntro_Canvas", 35, dontDestroyOnLoad: false);
        screen = canvas.gameObject;

        RectTransform backdrop = UIHelper.CreatePanel(
            canvas.transform, "Backdrop", new Color(0.05f, 0.06f, 0.1f, 0.7f),
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        Vector2 center = new Vector2(0.5f, 0.5f);
        Image board = UIHelper.CreateImage(backdrop, "Board", boardSprite, center, center, center, Vector2.zero, new Vector2(780f, 560f));
        SetPixelArt(board, Image.Type.Tiled);

        CreateLine(board.transform, "Title", title, 4, TitleColor, 24f, 56f);
        CreateLine(board.transform, "Level", levelLabel, 2, BodyColor, 80f, 24f);
        CreateLine(board.transform, "StoryHeader", "¿Qué pasó?", 2, TitleColor, 120f, 24f);
        CreateLine(board.transform, "Story", story, 2, BodyColor, 144f, 76f);
        CreateLine(board.transform, "ObjectiveHeader", "Tu misión", 2, TitleColor, 300f, 24f);
        CreateLine(board.transform, "Objective", objective, 2, BodyColor, 324f, 100f);
        CreateLine(board.transform, "Reward", $"Recompensa: {mission.CoinReward} UTcoins", 2, TitleColor, 434f, 24f);

        Vector2 top = new Vector2(0.5f, 1f);
        if (objectiveIcon != null)
        {
            UIHelper.CreateImage(board.transform, "Icon", objectiveIcon, top, top, top, new Vector2(0f, -230f), new Vector2(64f, 64f));
        }

        Vector2 bottom = new Vector2(0.5f, 0f);
        Image buttonImage = UIHelper.CreateImage(board.transform, "Btn_Comenzar", buttonSprite, bottom, bottom, bottom, new Vector2(0f, 30f), new Vector2(240f, 50f));
        SetPixelArt(buttonImage, Image.Type.Sliced);
        buttonImage.gameObject.AddComponent<Button>().onClick.AddListener(Close);
        CreateLine(buttonImage.transform, "Label", "[E] Comenzar", 2, Color.white, 0f, 50f);
    }

    private static void SetPixelArt(Image image, Image.Type type)
    {
        image.type = type;
        image.preserveAspect = false;
        image.pixelsPerUnitMultiplier = PixelArtMultiplier;
    }

    /// <summary>Centered text, <paramref name="fromTop"/> units below the top edge of its parent.</summary>
    private static void CreateLine(Transform parent, string name, string content, int scale, Color color, float fromTop, float height)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.offsetMin = new Vector2(48f, -fromTop - height);
        rect.offsetMax = new Vector2(-48f, -fromTop);

        PixelText text = go.AddComponent<PixelText>();
        text.text = content;
        text.pixelScale = scale;
        text.color = color;
        text.raycastTarget = false;
    }
}
