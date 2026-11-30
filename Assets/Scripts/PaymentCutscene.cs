using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ending cutscene in Rectoria: the camera closes in, the student walks to the desk, the coins fly to the
/// Rectora, she stamps the enrollment and hands over the receipt. Lives on the Rectora (seated at her desk).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PaymentCutscene : MonoBehaviour
{
    [Header("Cuadros de la Rectora")]
    [SerializeField] private Sprite receiveFrame;
    [SerializeField] private Sprite stampUpFrame;
    [SerializeField] private Sprite stampDownFrame;

    [Header("Objetos")]
    [SerializeField] private Sprite coinSprite;
    [SerializeField] private Sprite receiptSprite;
    [SerializeField] private Sprite enrolledStampSprite;

    [Header("Lugares (relativos a la Rectora)")]
    [SerializeField] private Vector2 playerSpot = new Vector2(0f, -1.7f);
    [SerializeField] private Vector2 coinPile = new Vector2(-0.8f, -0.26f);
    [SerializeField] private Vector2 stampedPaper = new Vector2(0.55f, -0.2f);
    [SerializeField] private Vector2 cameraCenter = new Vector2(0f, 0.1f);

    [Header("Camara y ritmo")]
    [SerializeField] private float cameraSize = 3.8f;
    [SerializeField] private float walkSpeed = 2.5f;
    [SerializeField] private int coinCount = 20;

    private const string FxSortingLayer = "edificios";
    private const int FxSortingOrder = 20;
    private const float BarHeight = 84f;
    private const int CoinsPerStack = 4;

    private SpriteRenderer spriteRenderer;
    private Canvas canvas;
    private RectTransform topBar;
    private RectTransform bottomBar;
    private PixelText coinsText;
    private GameObject skipHint;
    private Action onFinished;
    private bool canSkip;

    public bool IsPlaying { get; private set; }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (canSkip && Input.GetKeyDown(KeyCode.Escape)) Skip();
    }

    /// <summary>Plays the payment. The coins must already be charged; the texts only show the count going down.</summary>
    public void Play(PlayerMovement player, int coinsBefore, int price, Action finished)
    {
        if (IsPlaying) return;
        IsPlaying = true;
        onFinished = finished;

        GameManager.Instance.SetInputBlocked(true);
        GameHUD.Instance.SetVisible(false);
        NPCSpriteAnimator idleAnimator = GetComponent<NPCSpriteAnimator>();
        if (idleAnimator != null) idleAnimator.enabled = false;

        BuildUI(coinsBefore);
        canSkip = true;
        StartCoroutine(PlayRoutine(player, coinsBefore, price));
    }

    /// <summary>Jumps to the end. Only possible before the closing dialogue.</summary>
    public void Skip()
    {
        if (!canSkip) return;
        canSkip = false;
        StopAllCoroutines();
        onFinished?.Invoke();
    }

    private IEnumerator PlayRoutine(PlayerMovement player, int coinsBefore, int price)
    {
        Vector2 here = transform.position;
        Vector2 spot = here + playerSpot;

        StartCoroutine(SlideBars());
        StartCoroutine(MoveCamera(here + cameraCenter));

        if (player != null)
        {
            player.BeginScripted();
            // Down first and then sideways, to go around the desk.
            Vector2 start = player.transform.position;
            yield return player.WalkTo(new Vector2(start.x, spot.y), walkSpeed);
            yield return player.WalkTo(spot, walkSpeed);
            player.FaceScripted(Vector2.up);
        }
        yield return new WaitForSeconds(0.7f);

        // The coins
        spriteRenderer.sprite = receiveFrame;
        yield return new WaitForSeconds(0.4f);
        int landed = 0;
        for (int i = 0; i < coinCount; i++)
        {
            int stack = i / CoinsPerStack;
            int level = i % CoinsPerStack;
            Vector2 landing = here + coinPile + new Vector2(stack * 0.13f, level * 0.06f);
            StartCoroutine(FlyCoin(spot + new Vector2(0f, 0.3f), landing, i, () =>
            {
                landed++;
                coinsText.text = FormatCoins(coinsBefore - price * landed / coinCount);
            }));
            yield return new WaitForSeconds(0.1f);
        }
        while (landed < coinCount) yield return null;
        yield return new WaitForSeconds(0.6f);

        // The stamp
        for (int i = 0; i < 2; i++)
        {
            spriteRenderer.sprite = stampUpFrame;
            yield return new WaitForSeconds(0.45f);
            spriteRenderer.sprite = stampDownFrame;
            yield return ShakeCamera(0.18f, 0.06f);
        }
        yield return new WaitForSeconds(0.2f);
        spriteRenderer.sprite = receiveFrame;

        // The receipt
        SpriteRenderer receipt = CreateFx("Comprobante", receiptSprite, here + stampedPaper, 30);
        yield return Fly(receipt.transform, here + stampedPaper, spot + new Vector2(0f, 0.95f), 0.8f, 0.8f);
        if (player != null) player.FaceScripted(Vector2.down);
        StartCoroutine(Confetti(here + cameraCenter));
        yield return PopEnrolledStamp();
        yield return Hop(player, receipt.transform);
        yield return new WaitForSeconds(0.8f);

        canSkip = false;
        skipHint.SetActive(false);
        // Move down so the dialogue box doesn't cover the student
        yield return MoveCamera(here + cameraCenter + Vector2.down);
        DialogueSystem.Instance.ShowDialogue(
            "La Rectora",
            new[]
            {
                "¡Pago recibido! Su reinscripción en la Universidad Tecnológica de Tula-Tepeji (UTTT) ha sido validada oficialmente.",
                "¡Felicidades y mucho éxito en su cuatrimestre!"
            },
            () => StartCoroutine(FadeOut()));
    }

    // ------------------------------------------------------------------ steps

    private IEnumerator SlideBars()
    {
        yield return Animate(0.6f, t =>
        {
            float height = BarHeight * t;
            topBar.sizeDelta = new Vector2(0f, height);
            bottomBar.sizeDelta = new Vector2(0f, height);
        });
    }

    private IEnumerator MoveCamera(Vector2 center)
    {
        Camera cam = Camera.main;
        if (cam == null) yield break;

        CameraFollow follow = cam.GetComponent<CameraFollow>();
        if (follow != null) follow.enabled = false;

        Vector3 from = cam.transform.position;
        Vector3 to = new Vector3(center.x, center.y, from.z);
        float fromSize = cam.orthographicSize;
        yield return Animate(1.2f, t =>
        {
            cam.transform.position = Vector3.Lerp(from, to, t);
            cam.orthographicSize = Mathf.Lerp(fromSize, cameraSize, t);
        });
    }

    private IEnumerator ShakeCamera(float duration, float strength)
    {
        Camera cam = Camera.main;
        if (cam == null) yield break;

        Vector3 rest = cam.transform.position;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            cam.transform.position = rest + (Vector3)(UnityEngine.Random.insideUnitCircle * strength);
            yield return null;
        }
        cam.transform.position = rest;
    }

    private IEnumerator FlyCoin(Vector2 from, Vector2 to, int index, Action onLanded)
    {
        SpriteRenderer coin = CreateFx("Moneda", coinSprite, from, index);
        coin.transform.localScale = Vector3.one * 0.25f;
        yield return Fly(coin.transform, from, to, 0.9f, 0.55f);
        onLanded();
    }

    private IEnumerator PopEnrolledStamp()
    {
        Image stamp = UIHelper.CreateImage(
            canvas.transform, "SelloInscrito", enrolledStampSprite,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 205f), enrolledStampSprite.rect.size * 5f);
        stamp.raycastTarget = false;
        stamp.transform.localRotation = Quaternion.Euler(0f, 0f, 6f);
        yield return Animate(0.22f, t =>
        {
            stamp.transform.localScale = Vector3.one * Mathf.Lerp(3f, 1f, t);
            stamp.color = new Color(1f, 1f, 1f, t);
        });
        yield return ShakeCamera(0.2f, 0.08f);
    }

    private IEnumerator Hop(PlayerMovement player, Transform carried)
    {
        if (player == null) yield break;

        Vector3 playerBase = player.transform.position;
        Vector3 carriedBase = carried.position;
        for (int i = 0; i < 3; i++)
        {
            yield return Animate(0.35f, t =>
            {
                Vector3 up = Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.35f);
                player.transform.position = playerBase + up;
                carried.position = carriedBase + up;
            });
        }
    }

    private IEnumerator Confetti(Vector2 center)
    {
        const int count = 70;
        Color[] colors =
        {
            new Color(1f, 0.82f, 0.25f), new Color(0.9f, 0.3f, 0.35f), new Color(0.35f, 0.75f, 0.45f),
            new Color(0.35f, 0.6f, 0.95f), new Color(0.75f, 0.45f, 0.9f)
        };
        Sprite square = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 32f);
        Transform[] pieces = new Transform[count];
        Vector2[] velocities = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            Vector2 start = center + new Vector2(UnityEngine.Random.Range(-5f, 5f), UnityEngine.Random.Range(2.5f, 6f));
            SpriteRenderer piece = CreateFx("Confeti", square, start, 40);
            piece.color = colors[i % colors.Length];
            pieces[i] = piece.transform;
            velocities[i] = new Vector2(UnityEngine.Random.Range(-0.4f, 0.4f), UnityEngine.Random.Range(-2.4f, -1.2f));
        }

        // Falls until the scene changes
        while (true)
        {
            for (int i = 0; i < count; i++)
            {
                pieces[i].position += (Vector3)(velocities[i] * Time.deltaTime);
                if (pieces[i].position.y < center.y - 5f) pieces[i].position += Vector3.up * 9f;
            }
            yield return null;
        }
    }

    private IEnumerator FadeOut()
    {
        GameManager.Instance.SetInputBlocked(true); // closing the dialogue unblocked it
        Image fade = UIHelper.CreatePanel(
            canvas.transform, "Fundido", Color.clear,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).GetComponent<Image>();
        yield return Animate(0.8f, t => fade.color = new Color(0f, 0f, 0f, t));
        onFinished?.Invoke();
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Moves something along an arc.</summary>
    private static IEnumerator Fly(Transform target, Vector2 from, Vector2 to, float arcHeight, float duration)
    {
        yield return Animate(duration, t =>
        {
            Vector2 point = Vector2.Lerp(from, to, t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * arcHeight);
            target.position = new Vector3(point.x, point.y, target.position.z);
        });
    }

    /// <summary>Calls <paramref name="step"/> with an eased 0-1 value, always ending in exactly 1.</summary>
    private static IEnumerator Animate(float duration, Action<float> step)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            step(Mathf.SmoothStep(0f, 1f, elapsed / duration));
            yield return null;
        }
        step(1f);
    }

    private static SpriteRenderer CreateFx(string name, Sprite sprite, Vector2 position, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.position = position;
        SpriteRenderer fx = go.AddComponent<SpriteRenderer>();
        fx.sprite = sprite;
        fx.sortingLayerName = FxSortingLayer;
        fx.sortingOrder = FxSortingOrder + order;
        return fx;
    }

    private static string FormatCoins(int coins)
    {
        return $"{coins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} UTcoins";
    }

    private void BuildUI(int coinsBefore)
    {
        canvas = UIHelper.CreateCanvas("PaymentCutscene_Canvas", 25, dontDestroyOnLoad: false);

        topBar = UIHelper.CreatePanel(
            canvas.transform, "BarraSuperior", Color.black,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        bottomBar = UIHelper.CreatePanel(
            canvas.transform, "BarraInferior", Color.black,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);

        Vector2 topCenter = new Vector2(0.5f, 1f);
        UIHelper.CreateImage(
            canvas.transform, "IconoMoneda", coinSprite, topCenter, topCenter, topCenter,
            new Vector2(-150f, -18f), new Vector2(48f, 48f));
        coinsText = CreateText("TextoMonedas", FormatCoins(coinsBefore), 3, new Color(1f, 0.88f, 0.28f),
            topCenter, new Vector2(30f, -16f), new Vector2(320f, 52f));

        PixelText hint = CreateText("TextoSaltar", "[Esc] Saltar", 2, new Color(0.75f, 0.78f, 0.85f),
            new Vector2(1f, 0f), new Vector2(-20f, 26f), new Vector2(190f, 32f));
        skipHint = hint.gameObject;
    }

    private PixelText CreateText(string name, string content, int scale, Color color, Vector2 corner, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        PixelText text = go.AddComponent<PixelText>();
        text.text = content;
        text.pixelScale = scale;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }
}
