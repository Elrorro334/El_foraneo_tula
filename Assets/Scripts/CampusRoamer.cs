using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Decides where an NPC wanders: picks spots all over the campus (away from the other roamers and from
/// the places it visited recently) and gives the next point of the route. The NPC's own script moves it.
/// </summary>
[DefaultExecutionOrder(50)] // Start runs after gates and portals have set their colliders
public class CampusRoamer : MonoBehaviour
{
    public enum StartPlace
    {
        ScenePosition = 0,
        RandomPlace = 1,
        /// <summary>Scene position at first; a random place when coming back from a building.</summary>
        RandomAfterFirstVisit = 2
    }

    [Tooltip("RandomAfterFirstVisit: primera vez en su lugar de la escena; al volver de un edificio, al azar.")]
    [SerializeField] private StartPlace startPlace = StartPlace.RandomPlace;
    [Tooltip("Si empieza en un lugar al azar, distancia minima al jugador.")]
    [SerializeField] private float minStartDistanceToPlayer = 8f;
    [Tooltip("Segundos (min, max) que se queda parado al llegar a un destino.")]
    [SerializeField] private Vector2 pauseTime = new Vector2(1f, 2.5f);

    private const float ArriveDistance = 0.06f;
    private const float StuckTime = 1f;
    private const int Candidates = 12;
    private const int RememberedPlaces = 4;

    private static readonly List<CampusRoamer> Roamers = new List<CampusRoamer>();

    private readonly List<Vector2> path = new List<Vector2>();
    private readonly Queue<Vector2> visited = new Queue<Vector2>();
    private CampusNavigator navigator;
    private Vector2 destination;
    private int pathIndex;
    private float pauseTimer;
    private float stuckTimer;
    private float closestDistance;

    public CampusNavigator Navigator => navigator;

    /// <summary>False if the scene has no usable CampusNavigator; the NPC should use its fixed route.</summary>
    public bool IsAvailable => navigator != null && navigator.Destinations.Count > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Roamers.Clear();
    }

    private void Awake()
    {
        navigator = FindFirstObjectByType<CampusNavigator>();
        destination = transform.position;
        ResetStuckCheck();
    }

    private void OnEnable()
    {
        // Roamers walk past each other; otherwise two that meet head-on can block each other forever.
        foreach (CampusRoamer other in Roamers)
        {
            IgnoreCollisionsWith(other);
        }
        Roamers.Add(this);
    }

    private void IgnoreCollisionsWith(CampusRoamer other)
    {
        Collider2D[] otherColliders = other.GetComponents<Collider2D>();
        foreach (Collider2D mine in GetComponents<Collider2D>())
        {
            foreach (Collider2D theirs in otherColliders)
            {
                Physics2D.IgnoreCollision(mine, theirs);
            }
        }
    }

    private void OnDisable()
    {
        Roamers.Remove(this);
    }

    private void Start()
    {
        if (!IsAvailable || !ShouldStartAtRandomPlace()) return;

        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
        Vector2 best = transform.position;
        float bestScore = float.MinValue;
        for (int i = 0; i < Candidates * 2; i++)
        {
            Vector2 candidate = RandomDestination();
            float score = DistanceToOtherRoamers(candidate);
            if (player != null && Vector2.Distance(candidate, player.transform.position) < minStartDistanceToPlayer)
            {
                score -= 1000f; // only if there is nothing else
            }
            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        transform.position = new Vector3(best.x, best.y, transform.position.z);
        destination = best;
    }

    /// <summary>
    /// Advances the walk. Returns true with the point to move to, or false when the NPC should stand still.
    /// Call it only while the NPC is free to walk.
    /// </summary>
    public bool TryGetMoveTarget(float deltaTime, out Vector2 target)
    {
        Vector2 position = transform.position;
        target = position;

        if (pauseTimer > 0f)
        {
            pauseTimer -= deltaTime;
            return false;
        }

        if (pathIndex >= path.Count && !PlanNewPath(position))
        {
            pauseTimer = 1f;
            return false;
        }

        while (pathIndex < path.Count && Vector2.Distance(position, path[pathIndex]) <= ArriveDistance)
        {
            pathIndex++;
            ResetStuckCheck();
        }

        if (pathIndex >= path.Count)
        {
            pauseTimer = Random.Range(pauseTime.x, Mathf.Max(pauseTime.x, pauseTime.y));
            return false;
        }

        // Blocked by someone (the player, another officer): go somewhere else.
        float distance = Vector2.Distance(position, path[pathIndex]);
        if (distance < closestDistance - 0.02f)
        {
            closestDistance = distance;
            stuckTimer = 0f;
        }
        else
        {
            stuckTimer += deltaTime;
            if (stuckTimer >= StuckTime)
            {
                CancelPath();
                return false;
            }
        }

        target = path[pathIndex];
        return true;
    }

    /// <summary>Forgets the current route. Call it when something else moves the NPC (e.g. a chase).</summary>
    public void CancelPath()
    {
        path.Clear();
        pathIndex = 0;
        destination = transform.position;
        ResetStuckCheck();
    }

    private bool PlanNewPath(Vector2 position)
    {
        pathIndex = 0;
        ResetStuckCheck();

        Vector2 best = position;
        float bestScore = float.MinValue;
        for (int i = 0; i < Candidates; i++)
        {
            Vector2 candidate = RandomDestination();
            float score = Mathf.Min(DistanceToOtherRoamers(candidate), Vector2.Distance(candidate, position));
            foreach (Vector2 place in visited)
            {
                score = Mathf.Min(score, Vector2.Distance(candidate, place));
            }
            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        if (!navigator.TryFindPath(position, best, path)) return false;

        destination = best;
        visited.Enqueue(best);
        if (visited.Count > RememberedPlaces) visited.Dequeue();
        return true;
    }

    private float DistanceToOtherRoamers(Vector2 point)
    {
        float distance = 1000f;
        foreach (CampusRoamer other in Roamers)
        {
            if (other == this) continue;
            distance = Mathf.Min(distance, Vector2.Distance(point, other.transform.position));
            distance = Mathf.Min(distance, Vector2.Distance(point, other.destination));
        }
        return distance;
    }

    private bool ShouldStartAtRandomPlace()
    {
        return startPlace == StartPlace.RandomPlace
            || (startPlace == StartPlace.RandomAfterFirstVisit && GameManager.Instance.HasEnteredBuilding);
    }

    private Vector2 RandomDestination()
    {
        IReadOnlyList<Vector2> all = navigator.Destinations;
        return all[Random.Range(0, all.Count)];
    }

    private void ResetStuckCheck()
    {
        stuckTimer = 0f;
        closestDistance = float.MaxValue;
    }
}
