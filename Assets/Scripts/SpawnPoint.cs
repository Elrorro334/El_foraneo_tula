using UnityEngine;

/// <summary>
/// Marks a named spawn location inside a scene for portal transitions.
/// </summary>
public class SpawnPoint : MonoBehaviour
{
    [SerializeField] private string spawnId = "Entrada";

    public string SpawnId => spawnId;

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.35f);
    }
}
