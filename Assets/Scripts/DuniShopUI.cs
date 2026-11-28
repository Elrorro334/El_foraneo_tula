using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simple barter menu allowing the player to sell collected bottles, rocks, and sticks to Duni for fixed UTcoins.
/// </summary>
public class DuniShopUI : MonoBehaviour
{
    public const int BotellaPrice = 25;
    public const int PiedraPrice = 20;
    public const int PaloPrice = 35;

    private static DuniShopUI instance;
    public static DuniShopUI Instance
    {
        get
        {
            EnsureInstance();
            return instance;
        }
    }

    private Canvas shopCanvas;
    private GameObject panelRoot;
    private Text headerCoinsText;
    private Text botellaRowText;
    private Text piedraRowText;
    private Text paloRowText;

    private static void EnsureInstance()
    {
        if (instance != null) return;

        instance = FindFirstObjectByType<DuniShopUI>();
        if (instance != null) return;

        GameObject go = new GameObject("DuniShopUI");
        instance = go.AddComponent<DuniShopUI>();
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
        if (panelRoot != null && panelRoot.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseShop();
        }
    }

    public void OpenShop()
    {
        UIHelper.EnsureEventSystem();
        panelRoot.SetActive(true);
        GameManager.Instance.SetInputBlocked(true);
        RefreshUI();
    }

    public void CloseShop()
    {
        panelRoot.SetActive(false);
        GameManager.Instance.SetInputBlocked(false);
    }

    private void BuildUI()
    {
        shopCanvas = UIHelper.CreateCanvas("DuniShop_Canvas", 35);
        shopCanvas.transform.SetParent(transform, false);

        RectTransform backdrop = UIHelper.CreatePanel(
            shopCanvas.transform,
            "ShopBackdrop",
            new Color(0f, 0f, 0f, 0.55f),
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);
        panelRoot = backdrop.gameObject;

        RectTransform window = UIHelper.CreatePanel(
            backdrop,
            "ShopWindow",
            new Color(0.09f, 0.12f, 0.18f, 0.98f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(620f, 380f));

        UIHelper.CreateText(
            window,
            "Title",
            "Puesto de Trueque de Duni",
            26,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.86f, 0.3f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(20f, -52f),
            new Vector2(-20f, -12f),
            FontStyle.Bold);

        headerCoinsText = UIHelper.CreateText(
            window,
            "HeaderCoins",
            "Tus UTcoins: 0 / 2000",
            18,
            TextAnchor.MiddleCenter,
            Color.white,
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
            new Vector2(20f, -84f),
            new Vector2(-20f, -52f));

        botellaRowText = CreateShopRow(window, -110f, "GameSprites/botella", CollectibleType.Botella, BotellaPrice);
        piedraRowText = CreateShopRow(window, -172f, "GameSprites/piedra", CollectibleType.Piedra, PiedraPrice);
        paloRowText = CreateShopRow(window, -234f, "GameSprites/palo", CollectibleType.Palo, PaloPrice);

        UIHelper.CreateButton(
            window,
            "SellAllBtn",
            "Vender Todo",
            new Color(0.18f, 0.6f, 0.32f),
            Color.white,
            18,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(-115f, 22f),
            new Vector2(190f, 44f),
            SellEverything);

        UIHelper.CreateButton(
            window,
            "CloseBtn",
            "Cerrar [Esc]",
            new Color(0.55f, 0.22f, 0.22f),
            Color.white,
            18,
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(115f, 22f),
            new Vector2(190f, 44f),
            CloseShop);

        panelRoot.SetActive(false);
    }

    private Text CreateShopRow(Transform parent, float yPos, string spritePath, CollectibleType type, int price)
    {
        RectTransform row = UIHelper.CreatePanel(
            parent,
            $"Row_{type}",
            new Color(0.14f, 0.18f, 0.25f, 0.95f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, yPos),
            new Vector2(560f, 52f));

        UIHelper.CreateImage(
            row,
            "Icon",
            Resources.Load<Sprite>(spritePath),
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(12f, 0f),
            new Vector2(34f, 34f));

        Text info = UIHelper.CreateText(
            row,
            "Info",
            "",
            17,
            TextAnchor.MiddleLeft,
            Color.white,
            new Vector2(0f, 0f),
            new Vector2(1f, 1f),
            new Vector2(56f, 4f),
            new Vector2(-210f, -4f));

        UIHelper.CreateButton(
            row,
            "SellOne",
            "Vender 1",
            new Color(0.24f, 0.45f, 0.7f),
            Color.white,
            14,
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(-110f, 0f),
            new Vector2(92f, 36f),
            () => SellItem(type, 1, price));

        UIHelper.CreateButton(
            row,
            "SellTypeAll",
            "Todas",
            new Color(0.72f, 0.52f, 0.16f),
            Color.white,
            14,
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(-12f, 0f),
            new Vector2(90f, 36f),
            () => SellItem(type, GameManager.Instance.GetItemCount(type), price));

        return info;
    }

    private void SellItem(CollectibleType type, int amount, int unitPrice)
    {
        if (amount <= 0) return;

        if (GameManager.Instance.TryConsumeItem(type, amount))
        {
            int earned = amount * unitPrice;
            GameManager.Instance.AddCoins(earned);
            GameManager.Instance.ShowStatusMessage($"+{earned} UTcoins por {amount} {type}");
            RefreshUI();
        }
    }

    private void SellEverything()
    {
        GameManager gm = GameManager.Instance;
        int b = gm.Botellas;
        int p = gm.Piedras;
        int s = gm.Palos;
        int totalEarned = b * BotellaPrice + p * PiedraPrice + s * PaloPrice;

        if (totalEarned <= 0)
        {
            gm.ShowStatusMessage("No tienes objetos para vender.");
            return;
        }

        if (b > 0) gm.TryConsumeItem(CollectibleType.Botella, b);
        if (p > 0) gm.TryConsumeItem(CollectibleType.Piedra, p);
        if (s > 0) gm.TryConsumeItem(CollectibleType.Palo, s);

        gm.AddCoins(totalEarned);
        gm.ShowStatusMessage($"¡Vendiste todo por +{totalEarned} UTcoins!");
        RefreshUI();
    }

    private void RefreshUI()
    {
        GameManager gm = GameManager.Instance;
        headerCoinsText.text = $"Tus UTcoins: {gm.UtCoins} / {GameManager.TargetCoins}";
        botellaRowText.text = $"Botellas ({gm.Botellas})  —  {BotellaPrice} UTcoins c/u";
        piedraRowText.text = $"Piedras ({gm.Piedras})  —  {PiedraPrice} UTcoins c/u";
        paloRowText.text = $"Palos ({gm.Palos})  —  {PaloPrice} UTcoins c/u";
    }
}
