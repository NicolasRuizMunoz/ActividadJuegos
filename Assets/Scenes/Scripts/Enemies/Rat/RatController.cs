using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class CowardRatController : MonoBehaviour
{
    [SerializeField] private float accel = 16f;
    [SerializeField] private bool flipSprite = true;

    private Rigidbody2D rb;
    private Vector2 desiredVel;
    private Vector2 lastFacing = Vector2.right;
    private SpriteRenderer sr;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    public void SetDesiredVelocity(Vector2 vel)
    {
        desiredVel = vel;
        if (vel.sqrMagnitude > 0.0001f) lastFacing = vel.normalized;
    }

    public Vector2 CurrentVelocity => rb ? rb.linearVelocity : Vector2.zero;

    void FixedUpdate()
    {
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, desiredVel, accel * Time.fixedDeltaTime);

        if (flipSprite && sr && lastFacing.sqrMagnitude > 0.0001f)
        {
            if (Mathf.Abs(lastFacing.x) >= Mathf.Abs(lastFacing.y))
                sr.flipX = (lastFacing.x < 0f);
        }
    }
}
