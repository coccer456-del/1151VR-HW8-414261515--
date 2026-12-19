using UnityEngine;

public sealed class CloudPlatform : MonoBehaviour
{
    public bool checkpoint;
    public int number;
    public Vector3 SpawnPoint => transform.position + Vector3.up * .73f;
}
