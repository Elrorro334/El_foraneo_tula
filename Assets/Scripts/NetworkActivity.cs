using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// TICs: rotate the cables to connect the server (left) with the PC (right) before running out of turns.
/// Each network is random and always has a solution.
/// </summary>
public class NetworkActivity : MissionActivity
{
    [Header("Red")]
    [Tooltip("Donde se acomodan los cables. Su tamaño y separacion se cambian en el Grid Layout Group.")]
    [SerializeField] private GridLayoutGroup grid;
    [SerializeField] private NetworkCable cablePrefab;
    [SerializeField] private RectTransform server;
    [SerializeField] private RectTransform pc;
    [SerializeField] private Image pcCable;
    [SerializeField] private PixelText turnsText;

    [Header("Colores")]
    [SerializeField] private Color cellColor = new Color(0.13f, 0.16f, 0.24f);
    [SerializeField] private Color cursorColor = new Color(0.3f, 0.38f, 0.58f);
    [SerializeField] private Color cableOffColor = new Color(0.55f, 0.6f, 0.7f);
    [SerializeField] private Color cableOnColor = new Color(0.35f, 0.95f, 0.5f);

    // Openings of a cable, as bits in clockwise order, so rotating it is a bit rotation
    private const int Up = 1, Right = 2, Down = 4, Left = 8;
    private const int Straight = Up | Down;
    private const int Corner = Up | Right;
    private const int Tee = Up | Right | Down;

    private const int ExtraTurns = 6;
    private const float DeviceMargin = 70f;

    private static readonly int[] Directions = { Up, Right, Down, Left };

    private int columns;
    private int rows;
    private int startRow;
    private int endRow;
    private int[] cables;
    private int turnsLeft;
    private int cursor;

    private NetworkCable[] cells;

    protected override void StartGame()
    {
        columns = Level == 1 ? 4 : 5;
        rows = Level == 3 ? 4 : 3;
        GenerateNetwork();
        cursor = startRow * columns;

        if (cells == null) CreateCables();
        PlaceDevice(server, -1f, startRow);
        PlaceDevice(pc, 1f, endRow);
        Refresh();
    }

    protected override void UpdateGame()
    {
        int x = cursor % columns;
        int y = cursor / columns;
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) y--;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) y++;
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) x--;
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) x++;

        int next = Mathf.Clamp(y, 0, rows - 1) * columns + Mathf.Clamp(x, 0, columns - 1);
        if (next != cursor)
        {
            cursor = next;
            Refresh();
        }

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E)) Turn(cursor);
    }

    private void Turn(int cell)
    {
        if (!IsPlaying) return;

        cursor = cell;
        cables[cell] = Rotate(cables[cell]);
        turnsLeft--;
        Refresh();

        if (IsConnected(FindPowered()))
        {
            Solve("¡Conexión restablecida!");
        }
        else if (turnsLeft <= 0 && Mistake("Se acabaron los giros. Intenta con otra red."))
        {
            StartGame();
        }
    }

    // ------------------------------------------------------------------ network

    private void GenerateNetwork()
    {
        do
        {
            startRow = Random.Range(0, rows);
            endRow = Random.Range(0, rows);
            List<int> route = FindRandomRoute();

            cables = new int[columns * rows];
            for (int i = 0; i < cables.Length; i++)
            {
                cables[i] = RandomTurn(Random.value < 0.4f ? Straight : Random.value < 0.75f ? Corner : Tee);
            }

            int turnsNeeded = 0;
            for (int i = 0; i < route.Count; i++)
            {
                int from = i == 0 ? Left : DirectionTo(route[i], route[i - 1]);
                int to = i == route.Count - 1 ? Right : DirectionTo(route[i], route[i + 1]);
                int solution = from | to;
                int cable = RandomTurn(solution);
                cables[route[i]] = cable;
                for (; cable != solution; cable = Rotate(cable)) turnsNeeded++;
            }
            turnsLeft = turnsNeeded + ExtraTurns;

            // At least one turn per two cells of the route, so it never comes almost solved
            if (turnsNeeded * 2 >= route.Count && !IsConnected(FindPowered())) return;
        }
        while (true);
    }

    /// <summary>A random route without crossings from the first to the last column, with at least one detour.</summary>
    private List<int> FindRandomRoute()
    {
        List<int> route = new List<int>();
        do
        {
            route.Clear();
            Extend(startRow * columns, route, new bool[columns * rows]);
        }
        while (route.Count <= columns || route.Count > columns * 2);
        return route;
    }

    private bool Extend(int cell, List<int> route, bool[] used)
    {
        used[cell] = true;
        route.Add(cell);
        if (cell == endRow * columns + columns - 1) return true;

        int first = Random.Range(0, 4);
        for (int i = 0; i < 4; i++)
        {
            int next = Neighbor(cell, Directions[(first + i) % 4]);
            if (next >= 0 && !used[next] && Extend(next, route, used)) return true;
        }

        route.RemoveAt(route.Count - 1);
        return false;
    }

    private bool[] FindPowered()
    {
        bool[] powered = new bool[cables.Length];
        int start = startRow * columns;
        if ((cables[start] & Left) == 0) return powered;

        Queue<int> pending = new Queue<int>();
        powered[start] = true;
        pending.Enqueue(start);
        while (pending.Count > 0)
        {
            int cell = pending.Dequeue();
            foreach (int direction in Directions)
            {
                int next = Neighbor(cell, direction);
                if (next < 0 || powered[next]) continue;
                if ((cables[cell] & direction) == 0 || (cables[next] & Opposite(direction)) == 0) continue;
                powered[next] = true;
                pending.Enqueue(next);
            }
        }
        return powered;
    }

    private bool IsConnected(bool[] powered)
    {
        int end = endRow * columns + columns - 1;
        return powered[end] && (cables[end] & Right) != 0;
    }

    private int Neighbor(int cell, int direction)
    {
        int x = cell % columns + (direction == Right ? 1 : direction == Left ? -1 : 0);
        int y = cell / columns + (direction == Down ? 1 : direction == Up ? -1 : 0);
        return x >= 0 && y >= 0 && x < columns && y < rows ? y * columns + x : -1;
    }

    private int DirectionTo(int from, int to)
    {
        foreach (int direction in Directions)
        {
            if (Neighbor(from, direction) == to) return direction;
        }
        return 0;
    }

    private static int Rotate(int cable) => ((cable << 1) | (cable >> 3)) & 15;

    private static int Opposite(int direction) => Rotate(Rotate(direction));

    private static int RandomTurn(int cable)
    {
        for (int i = Random.Range(0, 4); i > 0; i--) cable = Rotate(cable);
        return cable;
    }

    // ------------------------------------------------------------------ window

    /// <summary>The cables depend on the random network, so they are the only part that isn't already in the prefab.</summary>
    private void CreateCables()
    {
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;

        cells = new NetworkCable[cables.Length];
        for (int i = 0; i < cells.Length; i++)
        {
            int cell = i;
            cells[i] = Instantiate(cablePrefab, grid.transform);
            cells[i].name = $"Cable_{i}";
            cells[i].Setup(() => Turn(cell));
        }
    }

    /// <summary>Puts the server or the PC next to its row (side: -1 = left, 1 = right).</summary>
    private void PlaceDevice(RectTransform device, float side, int row)
    {
        Vector2 step = grid.cellSize + grid.spacing;
        Vector2 center = ((RectTransform)grid.transform).anchoredPosition;
        device.anchoredPosition = center + new Vector2(
            side * (columns * step.x / 2f + DeviceMargin),
            ((rows - 1) / 2f - row) * step.y);
    }

    private void Refresh()
    {
        bool[] powered = FindPowered();
        for (int i = 0; i < cables.Length; i++)
        {
            cells[i].Show(cables[i], powered[i] ? cableOnColor : cableOffColor, i == cursor ? cursorColor : cellColor);
        }
        pcCable.color = IsConnected(powered) ? cableOnColor : cableOffColor;
        turnsText.text = $"Giros: {turnsLeft}";
    }
}
