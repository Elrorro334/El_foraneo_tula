using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Transitions the player to another scene, optionally gating access by UTcoin count
/// and closing once its mission is completed.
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

    [Header("Cierre al completar el nivel")]
    [Tooltip("Si esta mision ya se completo, el edificio queda cerrado. Vacio = nunca se cierra.")]
    [SerializeField] private string closeWhenMissionCompleted = "";
    [SerializeField] private string completedMessage = "Este edificio ya está completado.";
    [Tooltip("Objetos visibles solo mientras esta abierto (tapete, flecha).")]
    [SerializeField] private GameObject[] openVisuals;
    [Tooltip("Objetos visibles solo cuando ya esta cerrado (tablas, sello).")]
    [SerializeField] private GameObject[] closedVisuals;

    private const float MessageCooldown = 2f;

    private Collider2D doorCollider;
    private float nextMessageTime;

    private bool IsClosed => GameManager.Instance.IsMissionCompleted(closeWhenMissionCompleted);

    private void Awake()
    {
        doorCollider = GetComponent<Collider2D>();
    }

    private void Start()
    {
        Refresh();
        GameManager.Instance.OnStatsChanged += Refresh;
    }

    private void OnDestroy()
    {
        if (GameManager.HasInstance)
        {
            GameManager.Instance.OnStatsChanged -= Refresh;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (requireInteractKey || !other.CompareTag("Player")) return;
        TryEnter(other.gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // The door is only solid when the building is closed
        if (!IsClosed || !collision.collider.CompareTag("Player") || Time.time < nextMessageTime) return;
        nextMessageTime = Time.time + MessageCooldown;
        GameManager.Instance.ShowStatusMessage(completedMessage);
    }

    public bool CanInteract(GameObject player)
    {
        return requireInteractKey && !IsClosed;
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
        if (IsClosed)
        {
            GameManager.Instance.ShowStatusMessage(completedMessage);
            return;
        }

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

    private void Refresh()
    {
        RefreshBlocker();
        if (string.IsNullOrEmpty(closeWhenMissionCompleted)) return;

        bool closed = IsClosed;
        if (doorCollider != null) doorCollider.isTrigger = !closed;
        SetAllActive(openVisuals, !closed);
        SetAllActive(closedVisuals, closed);
    }

    private static void SetAllActive(GameObject[] objects, bool active)
    {
        if (objects == null) return;
        foreach (GameObject go in objects)
        {
            if (go != null) go.SetActive(active);
        }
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
