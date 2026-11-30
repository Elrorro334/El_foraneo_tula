using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Walkable map of the campus for roaming NPCs. Built at runtime from the scene's solid colliders,
/// so it follows any change made to the map. Only the largest connected area is used, which leaves out
/// closed zones (e.g. the Rectoria yard while its gate is closed).
/// </summary>
public class CampusNavigator : MonoBehaviour
{
    [Tooltip("Solo se puede caminar donde este tilemap tenga piso.")]
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private float cellSize = 0.5f;
    [Tooltip("Espacio libre que necesita un NPC. Debe ser mayor que su collider y que Cell Size.")]
    [SerializeField] private float clearance = 0.75f;
    [Tooltip("Los NPCs no eligen como destino puntos tan cercanos a una entrada.")]
    [SerializeField] private float keepAwayFromPortals = 2.5f;

    private static readonly int[] StepX = { 1, -1, 0, 0, 1, 1, -1, -1 };
    private static readonly int[] StepY = { 0, 0, 1, -1, 1, -1, 1, -1 };
    private const int StraightCost = 10;
    private const int DiagonalCost = 14;

    private readonly Collider2D[] overlapBuffer = new Collider2D[32];
    private readonly RaycastHit2D[] castBuffer = new RaycastHit2D[32];
    private readonly List<Vector2> destinations = new List<Vector2>();
    private ContactFilter2D solidFilter;
    private Vector2 origin;
    private int width;
    private int height;
    private bool[] walkable;
    private bool isBuilt;

    /// <summary>Points NPCs may choose as a destination.</summary>
    public IReadOnlyList<Vector2> Destinations
    {
        get
        {
            EnsureBuilt();
            return destinations;
        }
    }

    /// <summary>Fills <paramref name="path"/> with the corners of the shortest route. Returns false if there is none.</summary>
    public bool TryFindPath(Vector2 from, Vector2 to, List<Vector2> path)
    {
        EnsureBuilt();
        path.Clear();

        int start = FindNearestCell(from, true);
        int goal = FindNearestCell(to, false);
        if (start < 0 || goal < 0) return false;

        int[] cost = new int[walkable.Length];
        int[] parent = new int[walkable.Length];
        for (int i = 0; i < cost.Length; i++)
        {
            cost[i] = int.MaxValue;
            parent[i] = -1;
        }

        // A*: ordered by estimated total cost, then by cell so that every entry is unique.
        SortedSet<(int total, int cell)> open = new SortedSet<(int total, int cell)>();
        cost[start] = 0;
        open.Add((Heuristic(start, goal), start));

        while (open.Count > 0)
        {
            (int total, int cell) current = open.Min;
            open.Remove(current);
            if (current.cell == goal) break;

            for (int s = 0; s < StepX.Length; s++)
            {
                int next = Neighbor(current.cell, s);
                if (next < 0) continue;

                int newCost = cost[current.cell] + (s < 4 ? StraightCost : DiagonalCost);
                if (newCost >= cost[next]) continue;

                int estimate = Heuristic(next, goal);
                if (cost[next] != int.MaxValue) open.Remove((cost[next] + estimate, next));
                cost[next] = newCost;
                parent[next] = current.cell;
                open.Add((newCost + estimate, next));
            }
        }

        if (cost[goal] == int.MaxValue) return false;

        // Walk back from the goal, keeping only the points where the direction changes.
        path.Add(CellToWorld(goal));
        int previousStep = 0;
        for (int cell = goal; parent[cell] >= 0; cell = parent[cell])
        {
            int step = cell - parent[cell];
            if (cell != goal && step != previousStep) path.Add(CellToWorld(cell));
            previousStep = step;
        }
        if (start != goal) path.Add(CellToWorld(start));
        path.Reverse();
        return true;
    }

    /// <summary>True if no building or wall is in between. Trees, benches and other objects don't block the view.</summary>
    public bool HasLineOfSight(Vector2 from, Vector2 to)
    {
        EnsureBuilt();
        int count = Physics2D.Linecast(from, to, solidFilter, castBuffer);
        for (int i = 0; i < count; i++)
        {
            if (castBuffer[i].collider is TilemapCollider2D) return false;
        }
        return true;
    }

    /// <summary>True if something <paramref name="bodySize"/> wide can go straight from one point to the other.</summary>
    public bool HasClearWay(Vector2 from, Vector2 to, float bodySize)
    {
        EnsureBuilt();
        Vector2 delta = to - from;
        int count = Physics2D.BoxCast(from, Vector2.one * bodySize, 0f, delta.normalized, solidFilter, castBuffer, delta.magnitude);
        for (int i = 0; i < count; i++)
        {
            if (IsStaticSolid(castBuffer[i].collider)) return false;
        }
        return true;
    }

    private void EnsureBuilt()
    {
        if (isBuilt) return;
        isBuilt = true;
        Build();
    }

    private void Build()
    {
        solidFilter = new ContactFilter2D { useTriggers = false };
        foreach (TilemapCollider2D tilemapCollider in FindObjectsByType<TilemapCollider2D>(FindObjectsSortMode.None))
        {
            tilemapCollider.ProcessTilemapChanges();
        }
        Physics2D.SyncTransforms();

        Bounds bounds = default;
        bool hasBounds = false;
        foreach (Collider2D col in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (!IsStaticSolid(col)) continue;
            if (hasBounds) bounds.Encapsulate(col.bounds);
            else bounds = col.bounds;
            hasBounds = true;
        }

        if (!hasBounds)
        {
            walkable = new bool[0];
            Debug.LogWarning("CampusNavigator: no solid colliders found, NPCs will not roam.", this);
            return;
        }

        origin = bounds.min;
        width = Mathf.CeilToInt(bounds.size.x / cellSize) + 1;
        height = Mathf.CeilToInt(bounds.size.y / cellSize) + 1;
        walkable = new bool[width * height];
        for (int i = 0; i < walkable.Length; i++)
        {
            walkable[i] = IsFree(CellToWorld(i));
        }

        KeepLargestArea();

        ScenePortal[] portals = FindObjectsByType<ScenePortal>(FindObjectsSortMode.None);
        for (int i = 0; i < walkable.Length; i++)
        {
            if (!walkable[i]) continue;
            Vector2 point = CellToWorld(i);
            bool nearPortal = false;
            foreach (ScenePortal portal in portals)
            {
                if (Vector2.Distance(point, portal.transform.position) < keepAwayFromPortals)
                {
                    nearPortal = true;
                    break;
                }
            }
            if (!nearPortal) destinations.Add(point);
        }
    }

    private bool IsFree(Vector2 point)
    {
        if (groundTilemap != null && !groundTilemap.HasTile(groundTilemap.WorldToCell(point))) return false;

        int count = Physics2D.OverlapBox(point, Vector2.one * clearance, 0f, solidFilter, overlapBuffer);
        for (int i = 0; i < count; i++)
        {
            if (IsStaticSolid(overlapBuffer[i])) return false;
        }
        return true;
    }

    /// <summary>True for walls, buildings and furniture; false for triggers and moving characters.</summary>
    private static bool IsStaticSolid(Collider2D col)
    {
        if (col.isTrigger || !col.enabled) return false;
        Rigidbody2D body = col.attachedRigidbody;
        return body == null || body.bodyType == RigidbodyType2D.Static;
    }

    private void KeepLargestArea()
    {
        int[] area = new int[walkable.Length];
        Queue<int> pending = new Queue<int>();
        int areaCount = 0;
        int bestArea = 0;
        int bestSize = 0;

        for (int i = 0; i < walkable.Length; i++)
        {
            if (!walkable[i] || area[i] != 0) continue;

            areaCount++;
            int size = 0;
            area[i] = areaCount;
            pending.Enqueue(i);
            while (pending.Count > 0)
            {
                int cell = pending.Dequeue();
                size++;
                for (int s = 0; s < 4; s++)
                {
                    int next = Neighbor(cell, s);
                    if (next < 0 || area[next] != 0) continue;
                    area[next] = areaCount;
                    pending.Enqueue(next);
                }
            }

            if (size > bestSize)
            {
                bestSize = size;
                bestArea = areaCount;
            }
        }

        for (int i = 0; i < walkable.Length; i++)
        {
            walkable[i] = walkable[i] && area[i] == bestArea;
        }
    }

    /// <summary>Walkable cell in that direction, or -1. Diagonals never cut corners.</summary>
    private int Neighbor(int cell, int step)
    {
        int x = cell % width;
        int y = cell / width;
        int nx = x + StepX[step];
        int ny = y + StepY[step];
        if (!IsWalkable(nx, ny)) return -1;
        if (step >= 4 && (!IsWalkable(nx, y) || !IsWalkable(x, ny))) return -1;
        return ny * width + nx;
    }

    private bool IsWalkable(int x, int y)
    {
        return x >= 0 && y >= 0 && x < width && y < height && walkable[y * width + x];
    }

    private int Heuristic(int from, int to)
    {
        int dx = Mathf.Abs(from % width - to % width);
        int dy = Mathf.Abs(from / width - to / width);
        return StraightCost * Mathf.Max(dx, dy) + (DiagonalCost - StraightCost) * Mathf.Min(dx, dy);
    }

    /// <summary>
    /// Closest walkable cell. With <paramref name="needsClearWay"/>, prefers one that can be reached in a
    /// straight line, so an NPC pressed against a wall doesn't pick a cell on the other side.
    /// </summary>
    private int FindNearestCell(Vector2 point, bool needsClearWay)
    {
        int nearest = -1;
        int nearestClear = -1;
        float nearestDistance = float.MaxValue;
        float nearestClearDistance = float.MaxValue;

        for (int i = 0; i < walkable.Length; i++)
        {
            if (!walkable[i]) continue;
            Vector2 cellPoint = CellToWorld(i);
            float distance = (cellPoint - point).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = i;
            }
            if (needsClearWay && distance < 9f && distance < nearestClearDistance
                // Narrower than the NPC, so touching a wall at the start doesn't count as blocked.
                && HasClearWay(point, cellPoint, clearance * 0.5f))
            {
                nearestClearDistance = distance;
                nearestClear = i;
            }
        }

        return nearestClear >= 0 ? nearestClear : nearest;
    }

    private Vector2 CellToWorld(int cell)
    {
        return origin + new Vector2(cell % width, cell / width) * cellSize;
    }

    private void OnDrawGizmosSelected()
    {
        if (!isBuilt) return;
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.4f);
        for (int i = 0; i < walkable.Length; i++)
        {
            if (walkable[i]) Gizmos.DrawCube(CellToWorld(i), Vector3.one * (cellSize * 0.4f));
        }
    }
}
