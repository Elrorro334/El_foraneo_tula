using UnityEngine;

/// <summary>
/// Final boss/authority NPC in EdificioRectoria: validates 2,000 UTcoins and triggers victory.
/// </summary>
public class RectoraNPC : MonoBehaviour, IInteractable
{
    public bool CanInteract(GameObject player) => true;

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
                    $"Joven, el sistema cierra a las 6:00 PM y aun le faltan {missing} UTcoins para completar los 2,000.",
                    "Recorra el campus, venda objetos con Duni o apoye en los edificios y regrese pronto."
                });
            return;
        }

        DialogueSystem.Instance.ShowDialogue(
            "La Rectora",
            new[]
            {
                "Buenas tardes, joven. Veo que logro reunir exactamente las 2,000 UTcoins antes del cierre.",
                "Su reinscripcion en la Universidad Tecnologica de Tula-Tepeji (UTTT) ha sido validada oficialmente.",
                "¡Felicidades y mucho exito en su cuatrimestre!"
            },
            () =>
            {
                gm.Clock.Stop();
                UnityEngine.SceneManagement.SceneManager.LoadScene(GameManager.VictorySceneName);
            });
    }
}
