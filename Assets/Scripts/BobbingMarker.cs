using UnityEngine;

/// <summary>
/// Gently bobs a marker up and down (e.g. the gold arrow above building entrances).
/// Movement snaps to the 32 PPU pixel grid so the sprite stays crisp.
/// </summary>
public class BobbingMarker : MonoBehaviour
{
    [SerializeField] private float amplitude = 0.12f;
    [SerializeField] private float speed = 3f;
    [SerializeField] private float pixelsPerUnit = 32f;

    private Vector3 basePosition;
    private float phase;

    private void Awake()
    {
        basePosition = transform.localPosition;
        // Offset each marker a bit so they don't all bob in sync
        phase = (basePosition.x * 0.37f + basePosition.y * 0.21f) % (Mathf.PI * 2f);
    }

    private void Update()
    {
        float offset = Mathf.Sin(Time.time * speed + phase) * amplitude;
        offset = Mathf.Round(offset * pixelsPerUnit) / pixelsPerUnit;
        transform.localPosition = basePosition + new Vector3(0f, offset, 0f);
    }
}
