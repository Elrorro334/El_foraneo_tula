using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controls button actions and dynamic summary text for MenuPrincipal, Victoria, and GameOver scenes.
/// </summary>
public class SceneMenuController : MonoBehaviour
{
    public enum MenuScreenType
    {
        MainMenu,
        Victory,
        GameOver
    }

    [SerializeField] private MenuScreenType screenType = MenuScreenType.MainMenu;
    [SerializeField] private PixelText summaryText;

    private void Awake()
    {
        UIHelper.EnsureEventSystem();
        GameManager.Instance.SetInputBlocked(false);

        Font defaultFont = UIHelper.GetDefaultFont();
        foreach (Text t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.font == null)
            {
                t.font = defaultFont;
            }
        }

        WireNamedButton("Btn_Jugar", PlayGame);
        WireNamedButton("Btn_JugarDeNuevo", PlayGame);
        WireNamedButton("Btn_Reintentar", RetryRemedial);
        WireNamedButton("Btn_Menu", GoToMainMenu);
        WireNamedButton("Btn_Salir", QuitGame);
    }

    private void Start()
    {
        GameManager gm = GameManager.Instance;

        if (screenType == MenuScreenType.GameOver)
        {
            ShowGameOverReason(gm);
        }

        if (screenType == MenuScreenType.Victory && summaryText != null)
        {
            summaryText.text =
                $"¡Reinscripción completada antes de las 6:00 PM!\n" +
                $"Pagaste a las {gm.Clock.TimeText}.\n\n" +
                $"Colegiatura pagada: {GameManager.TargetCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} UTcoins\n" +
                $"Te sobraron: {gm.UtCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} UTcoins\n" +
                $"Salud restante: {gm.CurrentHealth:0.0} / {GameManager.MaxHealth:0.0} termos";
        }
    }

    private void ShowGameOverReason(GameManager gm)
    {
        if (gm.LastGameOverReason == GameOverReason.ExamFailed)
        {
            // Without a detail (scene opened directly) the text saved in the scene stays.
            if (summaryText != null && !string.IsNullOrEmpty(gm.LastGameOverDetail))
            {
                summaryText.text = $"{gm.LastGameOverDetail}\n\n¡Inténtalo de nuevo para recuperar tus 3 termos de café!";
            }
            return;
        }

        GameObject title = GameObject.Find("Txt_Titulo");
        PixelText titleText = title != null ? title.GetComponent<PixelText>() : null;
        if (titleText != null) titleText.text = "GAME OVER\nSE ACABÓ EL TIEMPO";

        if (summaryText != null)
        {
            int missing = GameManager.TargetCoins - gm.UtCoins;
            summaryText.text = "Dieron las 6:00 PM y el sistema de reinscripción cerró.\n\n" + (missing > 0
                ? $"Te faltaron {missing.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} UTcoins."
                : "Ya tenías las monedas, ¡solo faltaba pagarle a la Rectora!");
        }

        // No retry: the exam leads back to the campus, where it is already 6:00 PM.
        GameObject retry = GameObject.Find("Btn_Reintentar");
        if (retry != null) retry.SetActive(false);
        MoveButton("Btn_JugarDeNuevo", -110f);
        MoveButton("Btn_Menu", 110f);
    }

    private static void MoveButton(string objectName, float x)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null) return;
        RectTransform rect = (RectTransform)go.transform;
        rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
    }

    private void WireNamedButton(string objectName, UnityEngine.Events.UnityAction action)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null) return;

        Button btn = go.GetComponent<Button>();
        if (btn == null) return;

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    public void PlayGame()
    {
        GameManager.Instance.ResetGame();
        SceneManager.LoadScene(GameManager.ExteriorSceneName);
    }

    public void RetryRemedial()
    {
        GameManager.Instance.SetInputBlocked(false);
        SceneManager.LoadScene(GameManager.RemedialSceneName);
    }

    public void GoToMainMenu()
    {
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
