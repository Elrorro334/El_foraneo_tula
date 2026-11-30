using UnityEngine;

/// <summary>
/// Look of a mission object before and after it is completed: its own frames plus other objects that
/// appear or disappear (e.g. the arrow above it, or the papers on the floor around a filing cabinet).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class MissionObjectiveVisual : MonoBehaviour
{
    [SerializeField] private Sprite[] pendingFrames;
    [SerializeField] private Sprite[] completedFrames;
    [SerializeField] private float framesPerSecond = 2f;

    [Header("Otros objetos")]
    [Tooltip("Se ocultan al completar el objetivo.")]
    [SerializeField] private GameObject[] pendingObjects;
    [Tooltip("Flecha que señala el objetivo mientras este pendiente.")]
    [SerializeField] private GameObject marker;
    [Tooltip("La flecha aparece solo cuando ya se puede entregar (estante de Quimica).")]
    [SerializeField] private bool markerWaitsForDelivery = false;

    private SpriteRenderer spriteRenderer;
    private bool isCompleted;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (marker != null) marker.SetActive(!markerWaitsForDelivery);
    }

    private void Update()
    {
        Sprite[] frames = isCompleted ? completedFrames : pendingFrames;
        if (frames == null || frames.Length == 0) return;
        spriteRenderer.sprite = frames[(int)(Time.time * framesPerSecond) % frames.Length];
    }

    public void ShowReadyForDelivery()
    {
        if (!isCompleted && marker != null) marker.SetActive(true);
    }

    public void ShowCompleted()
    {
        isCompleted = true;
        if (marker != null) marker.SetActive(false);
        if (pendingObjects == null) return;
        foreach (GameObject go in pendingObjects)
        {
            if (go != null) go.SetActive(false);
        }
    }
}
