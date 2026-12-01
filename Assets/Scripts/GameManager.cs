using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum CollectibleType
{
    Botella,
    Piedra,
    Palo
}

public enum GameOverReason
{
    ExamFailed,
    TimeUp
}

/// <summary>
/// Persists player stats, inventory, mission progress, and scene spawn state across scenes.
/// </summary>
public class GameManager : MonoBehaviour
{
    public const int TargetCoins = 2000;
    public const float MaxHealth = 3f;
    public const string MenuSceneName = "MenuPrincipal";
    public const string ExteriorSceneName = "MundoExterior";
    public const string RemedialSceneName = "AulaRemedial";
    public const string VictorySceneName = "Victoria";
    public const string GameOverSceneName = "GameOver";

    public static bool IsNonGameplayScene(string sceneName)
    {
        return sceneName == MenuSceneName || sceneName == VictorySceneName || sceneName == GameOverSceneName;
    }

    private static GameManager instance;
    private static bool isQuitting;

    public static GameManager Instance
    {
        get
        {
            EnsureInstance();
            return instance;
        }
    }

    /// <summary>
    /// True if a GameManager exists. Never creates one; safe to use from OnDestroy/OnDisable.
    /// </summary>
    public static bool HasInstance => instance != null;

    [Header("Estado del Jugador")]
    [SerializeField] private int utCoins = 0;
    [SerializeField] private float currentHealth = MaxHealth;
    [SerializeField] private int botellas = 0;
    [SerializeField] private int piedras = 0;
    [SerializeField] private int palos = 0;

    [Header("Navegacion entre Escenas")]
    [SerializeField] private string nextSpawnId = "";
    [SerializeField] private string playerResourcePath = "Player";

    private readonly HashSet<string> completedMissions = new HashSet<string>();
    private Vector3 lastExteriorPosition;
    private bool hasLastExteriorPosition;
    private bool isInputBlocked;

    public int UtCoins => utCoins;
    public float CurrentHealth => currentHealth;
    public int Botellas => botellas;
    public int Piedras => piedras;
    public int Palos => palos;
    public bool IsInputBlocked => isInputBlocked;

    /// <summary>
    /// An officer is hitting the player, or the player is solving a building challenge: they can't move, attack,
    /// interact or pause, but the rest of the game (clock, NPCs) keeps going. Released when a scene loads.
    /// </summary>
    public bool IsPlayerHeld { get; private set; }

    /// <summary>The player can't act, because the game is paused or because they are being held.</summary>
    public bool IsPlayerLocked => isInputBlocked || IsPlayerHeld;

    /// <summary>True once the player has entered a building in this run.</summary>
    public bool HasEnteredBuilding => hasLastExteriorPosition;

    public GameClock Clock { get; private set; }

    /// <summary>Why the last run ended, for the GameOver screen.</summary>
    public GameOverReason LastGameOverReason { get; private set; }
    public string LastGameOverDetail { get; private set; } = "";

    public event Action OnStatsChanged;
    public event Action<string> OnStatusMessage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // Needed when Domain Reload is disabled in Enter Play Mode settings.
        instance = null;
        isQuitting = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    private static void EnsureInstance()
    {
        if (instance != null || isQuitting) return;

        instance = FindFirstObjectByType<GameManager>();
        if (instance != null) return;

        GameObject go = new GameObject("GameManager");
        instance = go.AddComponent<GameManager>();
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
        Clock = gameObject.AddComponent<GameClock>();
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            instance = null;
        }
    }

    public void SetInputBlocked(bool blocked)
    {
        isInputBlocked = blocked;
    }

    public void SetPlayerHeld(bool held)
    {
        IsPlayerHeld = held;
    }

    public void ShowStatusMessage(string message)
    {
        if (!string.IsNullOrEmpty(message))
        {
            OnStatusMessage?.Invoke(message);
        }
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        utCoins += amount;
        OnStatsChanged?.Invoke();
    }

    public bool TrySpendCoins(int amount)
    {
        if (amount <= 0 || utCoins < amount) return false;
        utCoins -= amount;
        OnStatsChanged?.Invoke();
        return true;
    }

    public bool HasEnoughCoinsForRectoria() => utCoins >= TargetCoins;

    public void AddItem(CollectibleType type, int amount = 1)
    {
        if (amount <= 0) return;

        switch (type)
        {
            case CollectibleType.Botella:
                botellas += amount;
                break;
            case CollectibleType.Piedra:
                piedras += amount;
                break;
            case CollectibleType.Palo:
                palos += amount;
                break;
        }

        OnStatsChanged?.Invoke();
    }

    public int GetItemCount(CollectibleType type)
    {
        switch (type)
        {
            case CollectibleType.Botella: return botellas;
            case CollectibleType.Piedra: return piedras;
            case CollectibleType.Palo: return palos;
            default: return 0;
        }
    }

    public bool TryConsumeItem(CollectibleType type, int amount = 1)
    {
        if (amount <= 0 || GetItemCount(type) < amount) return false;

        switch (type)
        {
            case CollectibleType.Botella:
                botellas -= amount;
                break;
            case CollectibleType.Piedra:
                piedras -= amount;
                break;
            case CollectibleType.Palo:
                palos -= amount;
                break;
        }

        OnStatsChanged?.Invoke();
        return true;
    }

    public bool IsMissionCompleted(string missionId)
    {
        return !string.IsNullOrEmpty(missionId) && completedMissions.Contains(missionId);
    }

    public bool CompleteMission(string missionId, int coinReward)
    {
        if (string.IsNullOrEmpty(missionId) || completedMissions.Contains(missionId))
        {
            return false;
        }

        completedMissions.Add(missionId);
        if (coinReward > 0)
        {
            utCoins += coinReward;
        }

        OnStatsChanged?.Invoke();
        ShowStatusMessage($"Mision completada: +{coinReward} UTcoins");
        return true;
    }

    public void TakeDamage(float amount = 0.5f)
    {
        if (amount <= 0f || currentHealth <= 0f) return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        OnStatsChanged?.Invoke();

        if (currentHealth <= 0f && SceneManager.GetActiveScene().name != RemedialSceneName)
        {
            isInputBlocked = false;
            nextSpawnId = "Entrada";
            SceneManager.LoadScene(RemedialSceneName);
        }
    }

    public void RestoreFullHealth()
    {
        currentHealth = MaxHealth;
        OnStatsChanged?.Invoke();
    }

    public void LoadSceneWithSpawn(string sceneName, string spawnId, Vector3? exteriorReturnPos = null)
    {
        if (exteriorReturnPos.HasValue)
        {
            lastExteriorPosition = exteriorReturnPos.Value;
            hasLastExteriorPosition = true;
        }

        nextSpawnId = spawnId;
        isInputBlocked = false;
        SceneManager.LoadScene(sceneName);
    }

    /// <summary>Goes to the GameOver screen, which shows the reason.</summary>
    public void EndGame(GameOverReason reason, string detail = "")
    {
        LastGameOverReason = reason;
        LastGameOverDetail = detail;
        isInputBlocked = false;
        SceneManager.LoadScene(GameOverSceneName);
    }

    public void ResetGame()
    {
        Clock.ResetClock();
        utCoins = 0;
        currentHealth = MaxHealth;
        botellas = 0;
        piedras = 0;
        palos = 0;
        completedMissions.Clear();
        nextSpawnId = "";
        hasLastExteriorPosition = false;
        isInputBlocked = false;
        OnStatsChanged?.Invoke();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        IsPlayerHeld = false;

        if (IsNonGameplayScene(scene.name))
        {
            nextSpawnId = "";
            return;
        }

        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
        Vector3 spawnPos = Vector3.zero;
        bool hasSpawnPos = false;

        if (!string.IsNullOrEmpty(nextSpawnId))
        {
            SpawnPoint[] spawns = FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None);
            foreach (SpawnPoint sp in spawns)
            {
                if (sp.SpawnId == nextSpawnId)
                {
                    spawnPos = sp.transform.position;
                    hasSpawnPos = true;
                    break;
                }
            }
        }

        if (!hasSpawnPos && scene.name == ExteriorSceneName && hasLastExteriorPosition)
        {
            spawnPos = lastExteriorPosition;
            hasSpawnPos = true;
        }

        if (player == null)
        {
            GameObject prefab = Resources.Load<GameObject>(playerResourcePath);
            if (prefab != null)
            {
                GameObject spawned = Instantiate(prefab, hasSpawnPos ? spawnPos : Vector3.zero, Quaternion.identity);
                player = spawned.GetComponent<PlayerMovement>();
            }
        }
        else if (hasSpawnPos)
        {
            player.transform.position = spawnPos;
        }

        nextSpawnId = "";

        if (player != null)
        {
            CameraFollow camFollow = FindFirstObjectByType<CameraFollow>();
            if (camFollow != null)
            {
                camFollow.SetTarget(player.transform);
            }
        }
    }
}
