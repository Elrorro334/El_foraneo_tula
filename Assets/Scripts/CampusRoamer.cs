using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Decides where an NPC wanders: picks spots all over the campus (away from the other roamers and from
/// the places it visited recently) and gives the next point of the route. The NPC's own script moves it.
/// Roamers with KeepsApart (the officers) also avoid each other's routes, and turn around if they get too close;
/// the one closest to the player sometimes patrols the player's area.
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

    [Tooltip("Distancia que tratan de mantener entre si los que deben andar separados (policias).")]
    [SerializeField] private float keepApartDistance = 14f;

    [Tooltip("Solo policias: que tan seguido el mas cercano al jugador patrulla por su zona (0 = nunca, 1 = siempre).")]
    [SerializeField, Range(0f, 1f)] private float patrolNearPlayerChance = 0.5f;

    private const float ArriveDistance = 0.06f;
    private const float StuckTime = 1f;
    private const int Candidates = 12;
    private const int RememberedPlaces = 4;

    private const int ApartCandidates = 40;
    private const int ApartRouteTries = 4;
    private const float ApartCheckInterval = 1f;
    private const float ApartSampleStep = 1f;
    private const int MaxApartWaits = 3;

    private static readonly List<CampusRoamer> Roamers = new List<CampusRoamer>();

    private readonly List<Vector2> path = new List<Vector2>();
    private readonly Queue<Vector2> visited = new Queue<Vector2>();
    private CampusNavigator navigator;
    private Transform player;
    private Vector2 destination;
    private int pathIndex;
    private float pauseTimer;
    private float stuckTimer;
    private float closestDistance;

    private readonly List<Vector2> candidatePath = new List<Vector2>();
    private readonly List<Vector2> bestPath = new List<Vector2>();
    private readonly List<(float score, Vector2 place)> rankedPlaces = new List<(float score, Vector2 place)>();
    private float apartCheckTimer;
    private float lastApartDistance = float.MaxValue;
    private int apartWaits;

    /// <summary>Stays away from the other roamers that also have this on.</summary>
    public bool KeepsApart { get; set; }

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
        bool apart = HasOthersToAvoid();
        for (int i = 0; i < (apart ? ApartCandidates : Candidates * 2); i++)
        {
            Vector2 candidate = RandomDestination();
            float score = apart ? DistanceToAvoided(candidate, false) : DistanceToOtherRoamers(candidate);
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

        if (IsGettingTooClose(position, deltaTime))
        {
            CancelPath();
            pauseTimer = 0f;
        }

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
        if (HasOthersToAvoid()) return PlanApartPath(position);

        Vector2 best = position;
        float bestScore = float.MinValue;
        for (int i = 0; i < Candidates; i++)
        {
            Vector2 candidate = RandomDestination();
            float score = Mathf.Min(DistanceToOtherRoamers(candidate), DistanceToVisited(candidate, position));
            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        if (!navigator.TryFindPath(position, best, path)) return false;

        RememberDestination(best);
        return true;
    }

    private void RememberDestination(Vector2 place)
    {
        destination = place;
        visited.Enqueue(place);
        if (visited.Count > RememberedPlaces) visited.Dequeue();
    }

    /// <summary>
    /// Picks a route that stays away from the avoided roamers and their routes. If they are already close,
    /// it goes as far as possible without getting closer. Returns false to wait for them to move on.
    /// </summary>
    private bool PlanApartPath(Vector2 position)
    {
        path.Clear();
        destination = position;

        float current = DistanceToAvoided(position, true);
        bool escaping = current < keepApartDistance;
        float required = Mathf.Min(keepApartDistance, current - 0.5f);
        bool nearPlayer = !escaping && Random.value < patrolNearPlayerChance && IsClosestToPlayer(position);

        rankedPlaces.Clear();
        for (int i = 0; i < ApartCandidates; i++)
        {
            Vector2 place = RandomDestination();
            float apart = DistanceToAvoided(place, true);
            float score = escaping ? apart
                : nearPlayer ? -Vector2.Distance(place, player.position)
                : DistanceToVisited(place, position);
            if (apart < required) score -= 1000f; // only if there is nothing else
            rankedPlaces.Add((score, place));
        }
        rankedPlaces.Sort((a, b) => b.score.CompareTo(a.score));

        float bestClearance = float.MinValue;
        Vector2 bestPlace = position;
        for (int i = 0; i < ApartRouteTries; i++)
        {
            if (!navigator.TryFindPath(position, rankedPlaces[i].place, candidatePath)) continue;

            float clearance = RouteClearance(position, candidatePath);
            if (clearance <= bestClearance) continue;
            bestClearance = clearance;
            bestPlace = rankedPlaces[i].place;
            bestPath.Clear();
            bestPath.AddRange(candidatePath);
            if (clearance >= required) break;
        }

        if (bestPath.Count == 0 || bestClearance == float.MinValue) return false;
        if (bestClearance < required && apartWaits < MaxApartWaits)
        {
            apartWaits++;
            return false;
        }

        apartWaits = 0;
        path.AddRange(bestPath);
        RememberDestination(bestPlace);
        return true;
    }

    /// <summary>Checked once per second: too close to an avoided roamer, and the distance keeps shrinking.</summary>
    private bool IsGettingTooClose(Vector2 position, float deltaTime)
    {
        if (!HasOthersToAvoid()) return false;

        apartCheckTimer -= deltaTime;
        if (apartCheckTimer > 0f) return false;
        apartCheckTimer = ApartCheckInterval;

        float distance = DistanceToAvoided(position, false);
        bool tooClose = distance < keepApartDistance && distance < lastApartDistance - 0.1f;
        lastApartDistance = distance;
        return tooClose;
    }

    private bool IsClosestToPlayer(Vector2 position)
    {
        if (player == null)
        {
            PlayerMovement found = FindFirstObjectByType<PlayerMovement>();
            if (found == null) return false;
            player = found.transform;
        }
        if (!player.gameObject.activeInHierarchy) return false;

        float distance = Vector2.Distance(position, player.position);
        foreach (CampusRoamer other in Roamers)
        {
            if (other != this && other.KeepsApart && Vector2.Distance(other.transform.position, player.position) < distance) return false;
        }
        return true;
    }

    private bool HasOthersToAvoid()
    {
        if (!KeepsApart) return false;
        foreach (CampusRoamer other in Roamers)
        {
            if (other != this && other.KeepsApart) return true;
        }
        return false;
    }

    /// <summary>Distance to the closest avoided roamer and, optionally, to the rest of its route.</summary>
    private float DistanceToAvoided(Vector2 point, bool includeRoutes)
    {
        float distance = float.MaxValue;
        foreach (CampusRoamer other in Roamers)
        {
            if (other == this || !other.KeepsApart) continue;

            Vector2 from = other.transform.position;
            distance = Mathf.Min(distance, Vector2.Distance(point, from));
            if (!includeRoutes) continue;
            for (int i = other.pathIndex; i < other.path.Count; i++)
            {
                distance = Mathf.Min(distance, DistanceToSegment(point, from, other.path[i]));
                from = other.path[i];
            }
        }
        return distance;
    }

    private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 segment = b - a;
        float length = segment.sqrMagnitude;
        float t = length < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(point - a, segment) / length);
        return Vector2.Distance(point, a + segment * t);
    }

    /// <summary>How close a route gets to the avoided roamers and their routes.</summary>
    private float RouteClearance(Vector2 from, List<Vector2> route)
    {
        float clearance = float.MaxValue;
        foreach (Vector2 corner in route)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, corner) / ApartSampleStep));
            for (int i = 1; i <= steps; i++)
            {
                clearance = Mathf.Min(clearance, DistanceToAvoided(Vector2.Lerp(from, corner, i / (float)steps), true));
            }
            from = corner;
        }
        return clearance;
    }

    private float DistanceToVisited(Vector2 place, Vector2 position)
    {
        float distance = Vector2.Distance(place, position);
        foreach (Vector2 old in visited)
        {
            distance = Mathf.Min(distance, Vector2.Distance(place, old));
        }
        return distance;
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
