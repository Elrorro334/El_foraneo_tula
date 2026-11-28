using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Transitions the player to another scene, optionally gating access by UTcoin count.
/// </summary>
public class ScenePortal : MonoBehaviour, IInteractable
{
    [Header("Destino")]
    [SerializeField] private string targetSceneName = "MundoExterior";
    [SerializeField] private string targetSpawnId = "Entrada";
    [SerializeField] private bool requireInteractKey = false;
    [SerializeField] private string promptLabel = "Entrar";

    [Header("Retorno al Exterior")]
    [SerializeField] private bool saveExteriorReturnPosition = false;
    [SerializeField] private Vector2 exteriorReturnOffset = new Vector2(0f, -1.2f);

    [Header("Bloqueo por UTcoins (ej. Rectoria = 2000)")]
    [SerializeField] private int requiredCoins = 0;
    [SerializeField] private Collider2D solidBlockerCollider;
    [SerializeField] private string lockedMessage = "Necesitas 2,000 UTcoins para entrar a Rectoria.";

    private void Start()
    {
        RefreshBlocker();
        GameManager.Instance.OnStatsChanged += RefreshBlocker;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStatsChanged -= RefreshBlocker;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (requireInteractKey || !other.CompareTag("Player")) return;
        TryEnter(other.gameObject);
    }

    public bool CanInteract(GameObject player)
    {
        return requireInteractKey;
    }

    public string GetInteractionPrompt()
    {
        return $"[E] {promptLabel}";
    }

    public void Interact(GameObject player)
    {
        TryEnter(player);
    }

    private void TryEnter(GameObject player)
    {
        if (requiredCoins > 0 && GameManager.Instance.UtCoins < requiredCoins)
        {
            GameManager.Instance.ShowStatusMessage(lockedMessage);
            return;
        }

        Vector3? returnPos = null;
        if (saveExteriorReturnPosition && SceneManager.GetActiveScene().name == GameManager.ExteriorSceneName)
        {
            returnPos = transform.position + (Vector3)exteriorReturnOffset;
        }

        GameManager.Instance.LoadSceneWithSpawn(targetSceneName, targetSpawnId, returnPos);
    }

    private void RefreshBlocker()
    {
        if (solidBlockerCollider == null) return;
        bool unlocked = requiredCoins <= 0 || GameManager.Instance.UtCoins >= requiredCoins;
        solidBlockerCollider.enabled = !unlocked;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = requiredCoins > 0 ? new Color(1f, 0.4f, 0.1f, 0.6f) : new Color(0.2f, 1f, 0.4f, 0.6f);
        Gizmos.DrawCube(transform.position, new Vector3(1f, 1f, 0.1f));
    }
}
