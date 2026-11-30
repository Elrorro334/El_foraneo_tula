using UnityEngine;

/// <summary>
/// Final authority NPC in EdificioRectoria: charges the 2,000 UTcoins, plays the payment cutscene and triggers victory.
/// </summary>
[RequireComponent(typeof(PaymentCutscene))]
public class RectoraNPC : MonoBehaviour, IInteractable
{
    private PaymentCutscene cutscene;

    private void Awake()
    {
        cutscene = GetComponent<PaymentCutscene>();
    }

    public bool CanInteract(GameObject player) => !cutscene.IsPlaying;

    public string GetInteractionPrompt() => "[E] Pagar colegiatura a la Rectora";

    public void Interact(GameObject player)
    {
        GameManager gm = GameManager.Instance;

        if (!gm.HasEnoughCoinsForRectoria())
        {
            int missing = GameManager.TargetCoins - gm.UtCoins;
            DialogueSystem.Instance.ShowDialogue(
                "La Rectora",
                new[]
                {
                    $"Joven, el sistema cierra a las 6:00 PM y aún le faltan {missing} UTcoins para completar los 2,000.",
                    "Recorra el campus, venda objetos con Duni o apoye en los edificios y regrese pronto."
                });
            return;
        }

        DialogueSystem.Instance.ShowDialogue(
            "La Rectora",
            new[]
            {
                "Buenas tardes, joven. Veo que logró reunir el dinero antes del cierre.",
                "Permítame recibir sus 2,000 UTcoins para validar su reinscripción."
            },
            () => Pay(player));
    }

    private void Pay(GameObject player)
    {
        GameManager gm = GameManager.Instance;
        int coinsBefore = gm.UtCoins;
        if (!gm.TrySpendCoins(GameManager.TargetCoins)) return;

        gm.Clock.Stop();
        PlayerMovement movement = player != null ? player.GetComponent<PlayerMovement>() : null;
        cutscene.Play(movement, coinsBefore, GameManager.TargetCoins,
            () => UnityEngine.SceneManagement.SceneManager.LoadScene(GameManager.VictorySceneName));
    }
}
