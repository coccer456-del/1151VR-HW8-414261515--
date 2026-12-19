using UnityEngine;

public sealed class FloatDecoration : MonoBehaviour
{
    public float amplitude = .2f;
    public float driftSpeed = .4f;
    Vector3 origin;
    float phase;
    void Awake() { origin = transform.position; phase = origin.x + origin.y * .7f; }
    void Update()
    {
        float t = Time.time * driftSpeed + phase;
        transform.position = origin + new Vector3(Mathf.Sin(t) * amplitude, Mathf.Cos(t * .7f) * amplitude * .3f);
    }
}
