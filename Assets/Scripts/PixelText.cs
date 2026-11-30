using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI text drawn with the game's 5x7 pixel font. Replaces UnityEngine.UI.Text in the menu scenes.
/// Bakes the text (plus a 1px drop shadow) into a point-filtered texture and draws it at an
/// integer scale inside the RectTransform, so the pixels stay crisp. Works in edit mode too.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
[AddComponentMenu("UI/Pixel Text")]
public class PixelText : MaskableGraphic
{
    [TextArea(2, 8)]
    [SerializeField] private string m_Text = "TEXTO";
    [Tooltip("Screen units per font pixel (canvas reference units). 2-3 for body, 4-5 for titles.")]
    [SerializeField, Min(1)] private int m_PixelScale = 2;
    [SerializeField] private TextAnchor m_Alignment = TextAnchor.MiddleCenter;
    [SerializeField, Min(0)] private int m_LineSpacing = 2;
    [SerializeField] private bool m_WordWrap = true;
    [SerializeField, Range(0f, 1f)] private float m_ShadowAlpha = 0.65f;

    private Texture2D bakedTexture;
    private string bakedKey;

    public string text
    {
        get => m_Text;
        set
        {
            if (m_Text == value) return;
            m_Text = value;
            SetVerticesDirty();
        }
    }

    public int pixelScale
    {
        get => m_PixelScale;
        set { m_PixelScale = Mathf.Max(1, value); SetVerticesDirty(); }
    }

    public override Texture mainTexture => bakedTexture != null ? bakedTexture : s_WhiteTexture;

    protected override void OnEnable()
    {
        EnsureTexture();
        base.OnEnable();
    }

    protected override void OnDestroy()
    {
        if (bakedTexture != null)
        {
            if (Application.isPlaying) Destroy(bakedTexture);
            else DestroyImmediate(bakedTexture);
        }
        base.OnDestroy();
    }

    private void EnsureTexture()
    {
        if (bakedTexture != null) return;
        bakedTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave,
            name = "PixelText"
        };
    }

    /// <summary>Rebuilds the baked texture if text/size changed. Keeps the same Texture2D instance.</summary>
    private void Bake(List<string> lines, int texW, int texH)
    {
        string key = $"{m_Text}|{texW}|{texH}|{(int)m_Alignment}|{m_LineSpacing}|{m_ShadowAlpha}|{string.Join("\n", lines)}";
        if (key == bakedKey && bakedTexture.width == texW && bakedTexture.height == texH) return;
        bakedKey = key;

        if (bakedTexture.width != texW || bakedTexture.height != texH)
        {
            bakedTexture.Reinitialize(texW, texH);
        }

        var pixels = new Color32[texW * texH];
        var shadow = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(m_ShadowAlpha * 255f));
        var ink = new Color32(255, 255, 255, 255);
        int lineHeight = PixelFont.CellHeight + m_LineSpacing;

        for (int pass = 0; pass < 2; pass++)
        {
            int shadowOffset = pass == 0 ? 1 : 0;
            if (pass == 0 && shadow.a == 0) continue;
            Color32 col = pass == 0 ? shadow : ink;

            for (int li = 0; li < lines.Count; li++)
            {
                string line = lines[li];
                int lineW = PixelFont.MeasureWidth(line);
                int x = HorizontalOffset(texW - 1, lineW);
                int top = li * lineHeight + shadowOffset;

                foreach (char c in line)
                {
                    string[] rows = PixelFont.GetRows(c);
                    int gw = rows[0].Length;
                    for (int ry = 0; ry < rows.Length; ry++)
                    {
                        for (int rx = 0; rx < gw; rx++)
                        {
                            if (rows[ry][rx] != '1') continue;
                            int px = x + rx;
                            int py = top + ry;
                            if (px < 0 || px >= texW || py < 0 || py >= texH) continue;
                            // texture rows go bottom-up
                            pixels[(texH - 1 - py) * texW + px] = col;
                        }
                    }
                    x += gw + 1;
                }
            }
        }

        bakedTexture.SetPixels32(pixels);
        bakedTexture.Apply(false);
    }

    private int HorizontalOffset(int available, int lineWidth)
    {
        switch (m_Alignment)
        {
            case TextAnchor.UpperLeft:
            case TextAnchor.MiddleLeft:
            case TextAnchor.LowerLeft:
                return 0;
            case TextAnchor.UpperRight:
            case TextAnchor.MiddleRight:
            case TextAnchor.LowerRight:
                return available - lineWidth;
            default:
                return (available - lineWidth) / 2;
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        EnsureTexture();

        Rect r = GetPixelAdjustedRect();
        int scale = Mathf.Max(1, m_PixelScale);
        int maxArtWidth = m_WordWrap ? Mathf.Max(1, Mathf.FloorToInt(r.width / scale)) : 0;
        List<string> lines = PixelFont.Layout(m_Text ?? string.Empty, maxArtWidth);

        int texW = 1;
        foreach (string l in lines) texW = Mathf.Max(texW, PixelFont.MeasureWidth(l));
        texW += 1; // room for shadow
        int lineHeight = PixelFont.CellHeight + m_LineSpacing;
        int texH = Mathf.Max(1, lines.Count * lineHeight - m_LineSpacing + 1);

        Bake(lines, texW, texH);

        float w = texW * scale;
        float h = texH * scale;
        float x, y;
        switch (m_Alignment)
        {
            case TextAnchor.UpperLeft: case TextAnchor.MiddleLeft: case TextAnchor.LowerLeft:
                x = r.xMin; break;
            case TextAnchor.UpperRight: case TextAnchor.MiddleRight: case TextAnchor.LowerRight:
                x = r.xMax - w; break;
            default:
                x = r.center.x - w * 0.5f; break;
        }
        switch (m_Alignment)
        {
            case TextAnchor.UpperLeft: case TextAnchor.UpperCenter: case TextAnchor.UpperRight:
                y = r.yMax - h; break;
            case TextAnchor.LowerLeft: case TextAnchor.LowerCenter: case TextAnchor.LowerRight:
                y = r.yMin; break;
            default:
                y = r.center.y - h * 0.5f; break;
        }
        x = Mathf.Round(x);
        y = Mathf.Round(y);

        Color32 c = color;
        vh.AddVert(new Vector3(x, y), c, new Vector2(0, 0));
        vh.AddVert(new Vector3(x, y + h), c, new Vector2(0, 1));
        vh.AddVert(new Vector3(x + w, y + h), c, new Vector2(1, 1));
        vh.AddVert(new Vector3(x + w, y), c, new Vector2(1, 0));
        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(2, 3, 0);
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        bakedKey = null;
        SetVerticesDirty();
    }
#endif
}
