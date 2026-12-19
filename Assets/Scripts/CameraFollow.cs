using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class CameraFollow : MonoBehaviour
{
    public Transform player;
    public float yOffset = 2.05f;
    public float minY = 3.6f;
    public float verticalSize = 5.85f;
    public SpriteRenderer backdrop;
    Camera cam;
    void Awake() => cam = GetComponent<Camera>();
    void LateUpdate()
    {
        if (player != null)
            transform.position = new Vector3(0, Mathf.Max(minY, player.position.y + yOffset), -10);
        cam.orthographicSize = Mathf.Max(verticalSize, 7.7f / Mathf.Max(.5f, cam.aspect));
        if (backdrop != null)
        {
            backdrop.transform.position = new Vector3(transform.position.x, transform.position.y, 8);
            Vector2 spriteSize = backdrop.sprite.bounds.size;
            float factor = Mathf.Max(cam.orthographicSize * 2f * cam.aspect / spriteSize.x,
                                     cam.orthographicSize * 2f / spriteSize.y);
            backdrop.transform.localScale = Vector3.one * factor;
        }
    }
}
