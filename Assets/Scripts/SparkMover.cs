using UnityEngine;

public sealed class SparkMover : MonoBehaviour
{
    public Vector2 velocity;
    public float life = .65f;
    SpriteRenderer sr;
    Vector3 originalScale;
    float age;
    void Awake() { sr = GetComponent<SpriteRenderer>(); originalScale = transform.localScale; }
    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { Destroy(gameObject); return; }
        transform.position += (Vector3)(velocity * Time.deltaTime);
        velocity += Vector2.down * 1.4f * Time.deltaTime;
        float f = 1 - age / life;
        Color c = sr.color; c.a = f; sr.color = c;
        transform.localScale = originalScale * Mathf.Lerp(.2f, 1f, f);
        transform.Rotate(0, 0, 100f * Time.deltaTime);
    }
}
