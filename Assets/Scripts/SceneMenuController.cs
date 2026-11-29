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
        if (screenType == MenuScreenType.Victory && summaryText != null)
        {
            GameManager gm = GameManager.Instance;
            summaryText.text =
                $"¡Reinscripción completada antes de las 6:00 PM!\n\n" +
                $"UTcoins reunidas: {gm.UtCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} / " +
                $"{GameManager.TargetCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)}\n" +
                $"Salud restante: {gm.CurrentHealth:0.0} / {GameManager.MaxHealth:0.0} termos";
        }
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
