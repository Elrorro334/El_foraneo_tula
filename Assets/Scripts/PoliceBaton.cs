using System.Collections;
using UnityEngine;

/// <summary>
/// The officer's baton: carried at the side, raised while chasing, and swung at the player after the scolding.
/// PoliceAI decides when to raise it and when to strike.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PoliceBaton : MonoBehaviour
{
    [SerializeField] private Sprite batonSprite;
    [SerializeField] private Sprite impactSprite;
    [Tooltip("Posicion de la mano cuando el policia mira a la derecha.")]
    [SerializeField] private Vector2 handOffset = new Vector2(0.38f, -0.12f);

    [Header("Golpe")]
    [SerializeField] private float windUpTime = 0.25f;
    [SerializeField] private float swingTime = 0.1f;
    [SerializeField] private float recoverTime = 0.2f;

    private const float GripToCenter = 0.3f; // the hand holds one end, not the middle
    private const float CarriedAngle = -65f;
    private const float RaisedAngle = 70f;
    private const float WindUpAngle = 95f;
    private const float FollowThroughAngle = -30f;
    private const float ImpactTime = 0.2f;

    private SpriteRenderer officer;
    private Transform hand;
    private bool isStriking;
    private float lastAngle;
    private Coroutine recovering;

    /// <summary>Held up as a threat (while chasing).</summary>
    public bool IsRaised { get; set; }

    private float Side => officer.flipX ? -1f : 1f;

    private void Awake()
    {
        officer = GetComponent<SpriteRenderer>();

        hand = new GameObject("Mano").transform;
        hand.SetParent(transform, false);

        GameObject baton = new GameObject("Macana");
        baton.transform.SetParent(hand, false);
        baton.transform.localPosition = new Vector3(GripToCenter, 0f, 0f);
        SpriteRenderer batonRenderer = baton.AddComponent<SpriteRenderer>();
        batonRenderer.sprite = batonSprite;
        batonRenderer.sortingLayerID = officer.sortingLayerID;
        batonRenderer.sortingOrder = officer.sortingOrder + 1;
    }

    private void OnDisable()
    {
        isStriking = false;
    }

    private void LateUpdate()
    {
        hand.localPosition = new Vector3(handOffset.x * Side, handOffset.y, 0f);
        if (isStriking) return;

        float angle = IsRaised ? RaisedAngle : CarriedAngle;
        SetAngle(Side > 0f ? angle : 180f - angle);
    }

    /// <summary>
    /// Swings at a point. The coroutine ends at the moment of impact, so another swing can follow right away.
    /// </summary>
    /// <param name="backhand">Swings from the opposite side.</param>
    /// <param name="impactScale">Size of the impact effect.</param>
    public IEnumerator Strike(Vector2 target, bool backhand = false, float impactScale = 1f)
    {
        if (recovering != null) StopCoroutine(recovering);
        bool continuesCombo = isStriking;
        isStriking = true;
        Vector2 direction = target - (Vector2)transform.position;
        float aim = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float side = backhand ? -Side : Side;
        float from = aim + WindUpAngle * side;
        float to = aim + FollowThroughAngle * side;

        // A combo continues from where the previous swing ended
        yield return Rotate(continuesCombo ? lastAngle : aim, from, windUpTime);
        yield return Rotate(from, to, swingTime);

        StartCoroutine(ShowImpact(target, impactScale));
        recovering = StartCoroutine(Recover());
    }

    private IEnumerator Rotate(float from, float to, float duration)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            SetAngle(Mathf.Lerp(from, to, elapsed / duration));
            yield return null;
        }
        SetAngle(to);
    }

    private IEnumerator Recover()
    {
        yield return new WaitForSeconds(recoverTime);
        isStriking = false;
        recovering = null;
    }

    private IEnumerator ShowImpact(Vector2 position, float scale)
    {
        GameObject fx = new GameObject("ImpactoMacana");
        fx.transform.position = position;
        Destroy(fx, ImpactTime); // also cleans up if this officer is disabled

        SpriteRenderer fxRenderer = fx.AddComponent<SpriteRenderer>();
        fxRenderer.sprite = impactSprite;
        fxRenderer.sortingLayerID = officer.sortingLayerID;
        fxRenderer.sortingOrder = officer.sortingOrder + 5;

        for (float elapsed = 0f; elapsed < ImpactTime && fx != null; elapsed += Time.deltaTime)
        {
            fx.transform.localScale = Vector3.one * (scale * Mathf.Lerp(0.6f, 1.3f, elapsed / ImpactTime));
            yield return null;
        }
    }

    private void SetAngle(float degrees)
    {
        lastAngle = degrees;
        hand.localRotation = Quaternion.Euler(0f, 0f, degrees);
    }
}
