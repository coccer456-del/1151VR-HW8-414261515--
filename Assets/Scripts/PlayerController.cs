using UnityEngine;

// Physics-based character controller. Unity 6 uses Rigidbody2D.linearVelocity.
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(Animator))]
public sealed class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6.8f;
    public float acceleration = 48f;
    public float jumpImpulse = 14.6f;
    public float coyoteTime = 0.10f;
    public float jumpBuffer = 0.12f;
    public float horizontalLimit = 6.7f;
    public GameDirector director;
    Rigidbody2D body;
    Animator animator;
    float axis, groundedAt = -100f, jumpUntil = -100f;
    bool jumping;
    public float HighestLanding { get; private set; }
    public bool IsGrounded => Time.time - groundedAt <= coyoteTime;
    public bool IsMoving => Mathf.Abs(axis) > 0.01f;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        HighestLanding = transform.position.y;
    }

    void Update()
    {
        if (director == null || !director.CanPlay) { axis = 0; return; }
        axis = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : 0)
             - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1 : 0);
        if (Input.GetKeyDown(KeyCode.Space)) jumpUntil = Time.time + jumpBuffer;
        if (axis != 0)
        {
            Vector3 scale = transform.localScale;
            scale.x = axis > 0 ? 1f : -1f;
            transform.localScale = scale;
        }
        animator.SetBool("Walking", IsGrounded && IsMoving);
        animator.SetBool("Airborne", !IsGrounded);
    }

    void FixedUpdate()
    {
        if (director == null || !director.CanPlay) return;
        Vector2 v = body.linearVelocity;
        v.x = Mathf.MoveTowards(v.x, axis * moveSpeed, acceleration * Time.fixedDeltaTime);
        if ((body.position.x <= -horizontalLimit && v.x < 0) ||
            (body.position.x >= horizontalLimit && v.x > 0)) v.x = 0;
        body.linearVelocity = v;
        if (Mathf.Abs(body.position.x) > horizontalLimit)
            body.position = new Vector2(Mathf.Clamp(body.position.x, -horizontalLimit, horizontalLimit), body.position.y);

        if (jumpUntil >= Time.time && IsGrounded && !jumping)
        {
            // The assignment specifically requires Space -> AddForce.
            body.linearVelocity = new Vector2(body.linearVelocity.x, 0);
            body.AddForce(Vector2.up * jumpImpulse, ForceMode2D.Impulse);
            jumping = true;
            jumpUntil = groundedAt = -100f;
            director.PlayJump(transform.position + Vector3.down * .43f);
        }
    }

    void OnCollisionEnter2D(Collision2D hit) => CheckLanding(hit);
    void OnCollisionStay2D(Collision2D hit) => CheckLanding(hit);

    void CheckLanding(Collision2D hit)
    {
        CloudPlatform platform = hit.collider.GetComponent<CloudPlatform>();
        if (platform == null || body.linearVelocity.y > .3f) return;
        for (int i = 0; i < hit.contactCount; i++)
        {
            if (hit.GetContact(i).normal.y < .55f) continue;
            bool wasAirborne = !IsGrounded;
            groundedAt = Time.time;
            jumping = false;
            HighestLanding = Mathf.Max(HighestLanding, body.position.y);
            if (wasAirborne) director.Landed(transform.position + Vector3.down * .43f);
            if (platform.checkpoint) director.ReachCheckpoint(platform);
            break;
        }
    }

    // Collectibles and the flag use Trigger colliders, not a solid obstacle.
    void OnTriggerEnter2D(Collider2D other)
    {
        if (director == null || !director.CanPlay) return;
        if (other.TryGetComponent(out StarCollectible star))
            director.Collect(star);
        else if (other.TryGetComponent(out GoalFlag flag))
            director.Finish();
    }

    public void Respawn(Vector3 location)
    {
        body.position = location;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0;
        groundedAt = jumpUntil = -100f;
        HighestLanding = location.y;
        jumping = false;
    }
}
