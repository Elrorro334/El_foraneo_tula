using UnityEngine;

/// <summary>
/// Smoothly follows the player in 2D with optional map boundary clamping.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.15f;
    [SerializeField] private bool useBounds = false;
    [SerializeField] private Vector2 minBounds = new Vector2(-40f, -20f);
    [SerializeField] private Vector2 maxBounds = new Vector2(40f, 20f);

    private Vector3 velocity = Vector3.zero;
    private Vector3 shakeOffset;
    private float shakeTimer;
    private float shakeStrength;
    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Start()
    {
        FindPlayerIfNeeded();
        SnapToTarget();
    }

    private void LateUpdate()
    {
        // Follow from the real position, without last frame's shake, so it doesn't drift
        transform.position -= shakeOffset;
        shakeOffset = Vector3.zero;

        if (target == null)
        {
            FindPlayerIfNeeded();
            if (target == null) return;
        }

        Vector3 desired = new Vector3(target.position.x, target.position.y, transform.position.z);
        desired = ClampToBounds(desired);
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            shakeOffset = Random.insideUnitCircle * shakeStrength;
            transform.position += shakeOffset;
        }
    }

    public void Shake(float duration, float strength)
    {
        shakeTimer = duration;
        shakeStrength = strength;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        SnapToTarget();
    }

    private void SnapToTarget()
    {
        if (target == null) return;
        Vector3 snapped = new Vector3(target.position.x, target.position.y, transform.position.z);
        transform.position = ClampToBounds(snapped);
        velocity = Vector3.zero;
        shakeOffset = Vector3.zero;
        shakeTimer = 0f;
    }

    private void FindPlayerIfNeeded()
    {
        PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
        if (player != null)
        {
            target = player.transform;
            return;
        }

        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null)
        {
            target = tagged.transform;
        }
    }

    private Vector3 ClampToBounds(Vector3 position)
    {
        if (!useBounds || cam == null || !cam.orthographic) return position;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        float minX = minBounds.x + halfWidth;
        float maxX = maxBounds.x - halfWidth;
        float minY = minBounds.y + halfHeight;
        float maxY = maxBounds.y - halfHeight;

        if (minX <= maxX)
        {
            position.x = Mathf.Clamp(position.x, minX, maxX);
        }

        if (minY <= maxY)
        {
            position.y = Mathf.Clamp(position.y, minY, maxY);
        }

        return position;
    }
}
