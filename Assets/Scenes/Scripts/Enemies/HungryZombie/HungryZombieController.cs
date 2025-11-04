using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class HungryZombieController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2.0f;
    [SerializeField] private float accel = 12f;      
    private bool rotateBody = false;  

    private Rigidbody2D rb;
    private Vector2 desiredVel;
    private Vector2 lastFacing = Vector2.right;
    private SpriteRenderer sr; 

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>(); 
    }
    public void SetDesiredDirection(Vector2 dir)
    {
        if (dir.sqrMagnitude > 0.0001f)
        {
            dir.Normalize();
            desiredVel = dir * moveSpeed;
            lastFacing = dir;
        }
        else
        {
            desiredVel = Vector2.zero;
        }
    }

    void FixedUpdate()
    {
  
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, desiredVel, accel * Time.fixedDeltaTime);

        if (rotateBody && lastFacing.sqrMagnitude > 0.0001f)
        {
            float angle = Mathf.Atan2(lastFacing.y, lastFacing.x) * Mathf.Rad2Deg;
            rb.MoveRotation(angle);
        }
        else if (sr && lastFacing.sqrMagnitude > 0.0001f)
        {
            if (Mathf.Abs(lastFacing.x) >= Mathf.Abs(lastFacing.y))
                sr.flipX = (lastFacing.x < 0f);
        }
    }
}
