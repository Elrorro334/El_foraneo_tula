using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays a crisp world-space label badge above campus buildings.
/// </summary>
public class WorldSign : MonoBehaviour
{
    [SerializeField] private string labelText = "Edificio";
    [SerializeField] private Color backgroundColor = new Color(0.08f, 0.14f, 0.28f, 0.92f);
    [SerializeField] private Color textColor = Color.white;

    private void Start()
    {
        GameObject canvasGo = new GameObject("SignCanvas");
        canvasGo.transform.SetParent(transform, false);
        canvasGo.transform.localPosition = Vector3.zero;
        canvasGo.transform.localScale = new Vector3(0.025f, 0.025f, 1f);

        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingLayerName = "edificios";
        canvas.sortingOrder = 12;

        RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
        canvasRt.sizeDelta = new Vector2(220f, 44f);

        RectTransform bg = UIHelper.CreatePanel(
            canvasGo.transform,
            "Badge",
            backgroundColor,
            Vector2.zero,
            Vector2.one,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero);

        UIHelper.CreateText(
            bg,
            "Text",
            labelText,
            22,
            TextAnchor.MiddleCenter,
            textColor,
            Vector2.zero,
            Vector2.one,
            new Vector2(6f, 2f),
            new Vector2(-6f, -2f),
            FontStyle.Bold);
    }
}
