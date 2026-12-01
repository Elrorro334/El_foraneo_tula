using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Quimica: pick up a flask without spilling it. Stop the needle inside the green zone three times;
/// each time it is faster and the zone is smaller. A miss also loses one of the previous hits.
/// </summary>
public class SteadyHandActivity : MissionActivity
{
    [Header("Pulso firme")]
    [SerializeField] private Image flask;
    [Tooltip("Uno por nivel.")]
    [SerializeField] private Sprite[] flaskSprites;
    [Tooltip("La aguja y la zona verde deben ser sus hijas, centradas.")]
    [SerializeField] private RectTransform bar;
    [SerializeField] private RectTransform zone;
    [SerializeField] private RectTransform needle;
    [Tooltip("Una luz por acierto.")]
    [SerializeField] private Image[] lamps;

    private static readonly float[] ZoneWidths = { 0.28f, 0.22f, 0.18f };
    private static readonly float[] Speeds = { 0.6f, 0.8f, 1f };

    private const float SpeedPerLevel = 0.08f;
    private const float PressDelay = 0.3f;
    private const float FlaskTilt = 12f;

    private static readonly Color LampOff = new Color(0.2f, 0.22f, 0.28f);

    private int hits;
    private float needlePosition; // from 0 (left) to 1 (right)
    private float direction;
    private float zoneCenter;
    private float nextPressTime;

    protected override void StartGame()
    {
        hits = 0;
        nextPressTime = 0f;
        flask.sprite = flaskSprites[Level - 1];
        foreach (Image lamp in lamps) lamp.color = LampOff;
        StartRound();
    }

    protected override void UpdateGame()
    {
        needlePosition += direction * (Speeds[hits] + SpeedPerLevel * (Level - 1)) * Time.unscaledDeltaTime;
        if (needlePosition >= 1f || needlePosition <= 0f)
        {
            needlePosition = Mathf.Clamp01(needlePosition);
            direction = needlePosition >= 1f ? -1f : 1f;
        }
        needle.anchoredPosition = new Vector2((needlePosition - 0.5f) * bar.rect.width, 0f);
        flask.rectTransform.localRotation = Quaternion.Euler(0f, 0f, (0.5f - needlePosition) * 2f * FlaskTilt);

        if (Time.unscaledTime < nextPressTime) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0))
        {
            nextPressTime = Time.unscaledTime + PressDelay;
            Press();
        }
    }

    private void Press()
    {
        if (!IsPlaying) return;

        if (Mathf.Abs(needlePosition - zoneCenter) <= ZoneWidths[hits] / 2f)
        {
            lamps[hits].color = PixelColors.Good;
            hits++;
            if (hits >= ZoneWidths.Length)
            {
                flask.rectTransform.localRotation = Quaternion.identity;
                Solve("¡Frasco seguro!");
                return;
            }
            ShowFeedback("¡Bien! Ahora va más rápido.", PixelColors.Good);
        }
        else
        {
            if (hits > 0)
            {
                hits--;
                lamps[hits].color = LampOff;
            }
            if (!Mistake("¡Casi se derrama!")) return;
        }
        StartRound();
    }

    private void StartRound()
    {
        float half = ZoneWidths[hits] / 2f;
        zoneCenter = Random.Range(0.12f + half, 0.88f - half);
        zone.anchoredPosition = new Vector2((zoneCenter - 0.5f) * bar.rect.width, 0f);
        zone.sizeDelta = new Vector2(ZoneWidths[hits] * bar.rect.width, zone.sizeDelta.y);

        // From the far end, so there is always time to react
        needlePosition = zoneCenter > 0.5f ? 0f : 1f;
        direction = zoneCenter > 0.5f ? 1f : -1f;
    }
}
