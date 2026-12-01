using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simple barter menu allowing the player to sell collected bottles, rocks, and sticks to Duni for fixed UTcoins
/// (prefab Resources/UI/DuniShopUI). Its buttons call the public methods of this script (On Click).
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

    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Text headerCoinsText;
    [SerializeField] private Text botellaRowText;
    [SerializeField] private Text piedraRowText;
    [SerializeField] private Text paloRowText;

    private static void EnsureInstance()
    {
        if (instance != null) return;

        instance = FindFirstObjectByType<DuniShopUI>();
        if (instance != null) return;

        instance = UIHelper.SpawnPrefab<DuniShopUI>("UI/DuniShopUI");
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

    // The Inspector can't pass an enum to On Click: 0 = botella, 1 = piedra, 2 = palo (same order as CollectibleType)

    public void SellOne(int type)
    {
        SellItem((CollectibleType)type, 1);
    }

    public void SellAllOf(int type)
    {
        SellItem((CollectibleType)type, GameManager.Instance.GetItemCount((CollectibleType)type));
    }

    private static int PriceOf(CollectibleType type)
    {
        switch (type)
        {
            case CollectibleType.Botella: return BotellaPrice;
            case CollectibleType.Piedra: return PiedraPrice;
            default: return PaloPrice;
        }
    }

    private void SellItem(CollectibleType type, int amount)
    {
        if (amount <= 0) return;

        if (GameManager.Instance.TryConsumeItem(type, amount))
        {
            int earned = amount * PriceOf(type);
            GameManager.Instance.AddCoins(earned);
            GameManager.Instance.ShowStatusMessage($"+{earned} UTcoins por {amount} {type}");
            RefreshUI();
        }
    }

    public void SellEverything()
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
