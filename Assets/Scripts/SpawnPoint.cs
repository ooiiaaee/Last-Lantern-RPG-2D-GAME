using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    public string id = "default";

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.4f, 0.4f);
    }
}
