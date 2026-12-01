using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Quimica: drag the three flasks to the shelf in the order given by the clues.
/// The clues are random and always have exactly one solution.
/// </summary>
public class ShelfActivity : MissionActivity
{
    [Header("Estante")]
    [SerializeField] private PixelText cluesText;
    [Tooltip("Lugares 1, 2 y 3. Deben tener el mismo padre que los frascos.")]
    [SerializeField] private Image[] places;
    [Tooltip("En orden: verde, azul y rojo. Donde esten en el prefab es su lugar en la mesa.")]
    [SerializeField] private DragItem[] flasks;

    [Header("Colores")]
    [SerializeField] private Color placeColor = new Color(0.2f, 0.27f, 0.38f);
    [SerializeField] private Color availablePlaceColor = new Color(0.35f, 0.5f, 0.75f);

    private const int Count = 3;
    private const float DropDistance = 95f;

    private static readonly string[] FlaskNames = { "verde", "azul", "rojo" };
    private static readonly string[] PlaceNames = { "en el lugar 1", "en el lugar 2", "en el lugar 3" };

    // Every order of the flasks: orders[i][place] = flask
    private static readonly int[][] Orders =
    {
        new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 },
        new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 }
    };

    /// <summary>"A flask is (not) in a place", or "a flask is somewhere to the left of another".</summary>
    private struct Clue
    {
        public int Flask;
        public int Place;
        public int LeftOf; // -1 if the clue is about a place

        public bool Matches(int[] order)
        {
            int at = System.Array.IndexOf(order, Flask);
            return LeftOf >= 0 ? at < System.Array.IndexOf(order, LeftOf) : at != Place;
        }

        public string Text => LeftOf >= 0
            ? $"El {FlaskNames[Flask]} va antes que el {FlaskNames[LeftOf]}."
            : $"El {FlaskNames[Flask]} no va {PlaceNames[Place]}.";
    }

    private int[] solution;
    private int[] placed; // placed[place] = flask, or -1
    private int selected = -1;
    private Vector2[] tablePositions;

    protected override void StartGame()
    {
        if (tablePositions == null) SetupFlasks();

        selected = -1;
        placed = new[] { -1, -1, -1 };
        solution = Orders[Random.Range(0, Orders.Length)];
        List<string> lines = new List<string>();
        foreach (Clue clue in ChooseClues()) lines.Add(clue.Text);
        cluesText.text = string.Join("\n", lines);
        Refresh();
    }

    private void SetupFlasks()
    {
        tablePositions = new Vector2[Count];
        for (int i = 0; i < Count; i++)
        {
            int flask = i;
            tablePositions[i] = RectOf(flasks[i]).anchoredPosition;
            flasks[i].CanUse = () => IsPlaying;
            flasks[i].Dropped = position => Drop(flask, position);
            flasks[i].Clicked = () => Select(flask);
        }
    }

    protected override void UpdateGame()
    {
        if (Input.GetKeyDown(KeyCode.Return)) CheckOrder();
    }

    private List<Clue> ChooseClues()
    {
        List<Clue> options = new List<Clue>();
        for (int flask = 0; flask < Count; flask++)
        {
            for (int other = 0; other < Count; other++)
            {
                options.Add(new Clue { Flask = flask, Place = other, LeftOf = -1 });
                if (other != flask) options.Add(new Clue { Flask = flask, LeftOf = other });
            }
        }
        options.RemoveAll(clue => !clue.Matches(solution));

        // Add random true clues that rule something out, until only the solution is left
        List<Clue> chosen = new List<Clue>();
        List<int[]> possible = new List<int[]>(Orders);
        while (possible.Count > 1)
        {
            Clue clue = options[Random.Range(0, options.Count)];
            options.Remove(clue);
            if (possible.RemoveAll(order => !clue.Matches(order)) > 0) chosen.Add(clue);
        }

        // Keep it short: start again if it took more than three clues
        return chosen.Count <= 3 ? chosen : ChooseClues();
    }

    private void Drop(int flask, Vector2 position)
    {
        int best = -1;
        float bestDistance = DropDistance;
        for (int i = 0; i < Count; i++)
        {
            float distance = Vector2.Distance(position, PlacePosition(i));
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            best = i;
        }
        Put(flask, best);
    }

    private void Select(int flask)
    {
        selected = selected == flask ? -1 : flask;
        Refresh();
    }

    /// <summary>Called by the buttons of the places (On Click, 0 to 2).</summary>
    public void PlaceSelected(int place)
    {
        if (IsPlaying && selected >= 0) Put(selected, place);
    }

    /// <summary>Puts a flask in a place (-1 = back on the table). Whatever was there goes back to the table.</summary>
    private void Put(int flask, int place)
    {
        for (int i = 0; i < Count; i++)
        {
            if (placed[i] == flask) placed[i] = -1;
        }
        if (place >= 0) placed[place] = flask;
        selected = -1;
        Refresh();
    }

    /// <summary>Called by the check button (On Click).</summary>
    public void CheckOrder()
    {
        if (!IsPlaying) return;

        bool isCorrect = true;
        for (int i = 0; i < Count; i++)
        {
            if (placed[i] < 0)
            {
                ShowFeedback("Todavía faltan frascos en el estante.", PixelColors.Gold);
                return;
            }
            isCorrect &= placed[i] == solution[i];
        }

        if (isCorrect)
        {
            Solve("¡Estante ordenado!");
            return;
        }

        placed = new[] { -1, -1, -1 };
        Refresh();
        Mistake("Ese orden no cumple las pistas.");
    }

    private void Refresh()
    {
        for (int i = 0; i < Count; i++)
        {
            int place = System.Array.IndexOf(placed, i);
            RectOf(flasks[i]).anchoredPosition = place >= 0 ? PlacePosition(place) : tablePositions[i];
            flasks[i].transform.localScale = Vector3.one * (selected == i ? 1.2f : 1f);
            places[i].color = selected >= 0 ? availablePlaceColor : placeColor;
        }
    }

    private Vector2 PlacePosition(int place) => places[place].rectTransform.anchoredPosition;

    private static RectTransform RectOf(DragItem flask) => (RectTransform)flask.transform;
}
