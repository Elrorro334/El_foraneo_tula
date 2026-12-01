using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Contabilidad: sort random documents into income, expenses or inventory.
/// A document in the wrong folder goes back to the end of the pile.
/// </summary>
public class DocumentsActivity : MissionActivity
{
    private struct Document
    {
        public string Text;
        public int Folder;
    }

    [Header("Documentos")]
    [Tooltip("Ingresos, Gastos e Inventario. Deben tener el mismo padre que el documento.")]
    [SerializeField] private RectTransform[] folders;
    [SerializeField] private DragItem document;
    [SerializeField] private PixelText documentText;
    [SerializeField] private PixelText countText;

    // Extra space around a folder where a document can also be dropped
    private static readonly Vector2 DropMargin = new Vector2(12f, 30f);

    private static readonly string[] FolderNames = { "Ingresos", "Gastos", "Inventario" };

    // One list per folder
    private static readonly string[][] Texts =
    {
        new[]
        {
            "Venta de 20 libros", "Cobro de colegiaturas", "Donativo recibido", "Renta cobrada del auditorio",
            "Venta de uniformes", "Cobro de credenciales", "Boletos vendidos del evento", "Cobro de cursos de inglés"
        },
        new[]
        {
            "Recibo de luz pagado", "Sueldos del personal", "Servicio de limpieza pagado", "Publicidad en redes pagada",
            "Gasolina del autobús", "Internet del mes pagado", "Reparación de ventanas", "Compra de agua para oficinas"
        },
        new[]
        {
            "Lista de 15 computadoras", "Conteo de sillas y mesas", "30 frascos guardados", "Lista de libros en biblioteca",
            "Conteo de hojas en almacén", "8 proyectores registrados", "Lista de batas disponibles", "Conteo de cables guardados"
        }
    };

    private readonly List<Document> pending = new List<Document>();
    private RectTransform card;
    private Vector2 cardPosition;

    protected override void StartGame()
    {
        if (card == null)
        {
            card = (RectTransform)document.transform;
            cardPosition = card.anchoredPosition;
            document.CanUse = () => IsPlaying;
            document.Dropped = Drop;
        }

        ChooseDocuments(4 + Level);
        ShowNext();
    }

    protected override void UpdateGame()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) FileIn(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) FileIn(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) FileIn(2);
    }

    /// <summary>Random documents, as evenly split between the folders as possible.</summary>
    private void ChooseDocuments(int count)
    {
        pending.Clear();
        List<string>[] available = new List<string>[Texts.Length];
        for (int i = 0; i < Texts.Length; i++) available[i] = new List<string>(Texts[i]);

        int firstFolder = Random.Range(0, Texts.Length);
        for (int i = 0; i < count; i++)
        {
            int folder = (firstFolder + i) % Texts.Length;
            int index = Random.Range(0, available[folder].Count);
            Document chosen = new Document { Text = available[folder][index], Folder = folder };
            available[folder].RemoveAt(index);
            pending.Insert(Random.Range(0, pending.Count + 1), chosen);
        }
    }

    private void Drop(Vector2 position)
    {
        for (int i = 0; i < FolderNames.Length; i++)
        {
            // The center of the document decides, because it is bigger than the gap between folders
            Vector2 offset = position - folders[i].anchoredPosition;
            Vector2 reach = folders[i].rect.size / 2f + DropMargin;
            if (Mathf.Abs(offset.x) <= reach.x && Mathf.Abs(offset.y) <= reach.y)
            {
                FileIn(i);
                return;
            }
        }
        card.anchoredPosition = cardPosition;
    }

    /// <summary>Called by the folders (On Click, 0 to 2).</summary>
    public void FileIn(int folder)
    {
        if (!IsPlaying) return;

        Document current = pending[0];
        pending.RemoveAt(0);

        if (current.Folder != folder)
        {
            pending.Add(current);
            ShowNext();
            Mistake($"\"{current.Text}\" no va en {FolderNames[folder]}.");
            return;
        }

        if (pending.Count == 0)
        {
            card.gameObject.SetActive(false);
            countText.text = "";
            Solve("¡Documentos archivados!");
            return;
        }

        ShowFeedback("¡Correcto!", PixelColors.Good);
        ShowNext();
    }

    private void ShowNext()
    {
        card.anchoredPosition = cardPosition;
        card.SetAsLastSibling();
        documentText.text = pending[0].Text;
        countText.text = $"Faltan:\n{pending.Count}";
    }
}
