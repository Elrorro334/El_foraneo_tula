using UnityEngine;

/// <summary>
/// Solid gate that stays closed until the player has enough UTcoins, then opens automatically.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CoinGate : MonoBehaviour
{
    [SerializeField] private int requiredCoins = GameManager.TargetCoins;
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;
    [SerializeField] private Collider2D solidCollider;
    [SerializeField] private string lockedMessage = "Porton cerrado: necesitas 2,000 UTcoins para entrar a Rectoria.";
    [SerializeField] private string openedMessage = "¡Tienes 2,000 UTcoins! El porton de Rectoria se abrio.";
    [SerializeField] private float messageCooldown = 2f;

    private SpriteRenderer spriteRenderer;
    private bool isOpen;
    private float nextMessageTime;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        GameManager.Instance.OnStatsChanged += Refresh;
        ApplyState(IsUnlocked(), announce: false);
    }

    private void OnDestroy()
    {
        if (GameManager.HasInstance)
        {
            GameManager.Instance.OnStatsChanged -= Refresh;
        }
    }

    private bool IsUnlocked()
    {
        return requiredCoins <= 0 || GameManager.Instance.UtCoins >= requiredCoins;
    }

    private void Refresh()
    {
        bool unlocked = IsUnlocked();
        if (unlocked != isOpen)
        {
            ApplyState(unlocked, announce: unlocked);
        }
    }

    private void ApplyState(bool open, bool announce)
    {
        isOpen = open;
        if (solidCollider != null) solidCollider.enabled = !open;
        Sprite target = open ? openSprite : closedSprite;
        if (target != null) spriteRenderer.sprite = target;
        if (announce && !string.IsNullOrEmpty(openedMessage))
        {
            GameManager.Instance.ShowStatusMessage(openedMessage);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isOpen || !collision.collider.CompareTag("Player")) return;
        if (Time.time < nextMessageTime) return;

        nextMessageTime = Time.time + messageCooldown;
        int missing = Mathf.Max(0, requiredCoins - GameManager.Instance.UtCoins);
        GameManager.Instance.ShowStatusMessage($"{lockedMessage} (te faltan {missing})");
    }
}
