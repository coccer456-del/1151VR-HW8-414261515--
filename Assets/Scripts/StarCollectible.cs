using UnityEngine;

public sealed class StarCollectible : MonoBehaviour
{
    Vector3 origin;
    float phase;
    void Start()
    {
        origin = transform.position;
        phase = origin.y * .68f;
    }
    void Update()
    {
        float t = Time.time;
        transform.position = origin + Vector3.up * (Mathf.Sin(t * 2.6f + phase) * .13f);
        transform.rotation = Quaternion.Euler(0, 0, 8f * Mathf.Sin(t * 1.9f + phase));
    }
}
