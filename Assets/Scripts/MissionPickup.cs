using UnityEngine;

/// <summary>
/// Something the player picks up by walking over it before using a mission objective
/// (e.g. the papers on the floor that go in a filing cabinet).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class MissionPickup : MonoBehaviour
{
    [SerializeField] private string pickedUpMessage = "Papeles recogidos. Llévalos al clasificador.";

    public bool IsCollected { get; private set; }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsCollected || !other.CompareTag("Player")) return;

        IsCollected = true;
        GameManager.Instance.ShowStatusMessage(pickedUpMessage);
        gameObject.SetActive(false);
    }
}
