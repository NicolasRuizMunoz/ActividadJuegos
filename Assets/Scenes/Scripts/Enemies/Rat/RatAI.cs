using UnityEngine;

[RequireComponent(typeof(CowardRatController))]
public class CowardRatAI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private string playerTag = "Player";

    [Header("Speeds")]
    [SerializeField] private float wanderSpeed = 1.6f;
    [SerializeField] private float fleeSpeed = 3.2f;

    [Header("Flee Hysteresis")]
    [SerializeField] private float fleeEnterRadius = 5f;  
    [SerializeField] private float fleeExitRadius = 6.5f;

    [Header("Wander Area")]
    [SerializeField] private Vector2 areaHalfSize = new Vector2(3f, 2f); 
    [SerializeField] private float waypointReach = 0.25f;               
    [SerializeField] private float pickNewEvery = 2.5f;              

    private CowardRatController controller;
    private Transform player;

    private Vector2 homeCenter;  
    private Vector2 currentTarget;
    private float pickTimer = 0f;
    private bool fleeing = false;

    void Start()
    {
        controller = GetComponent<CowardRatController>();
        var go = GameObject.FindGameObjectWithTag(playerTag);
        if (go) player = go.transform;

        homeCenter = transform.position;
        PickNewWanderTarget();
    }

    void Update()
    {
        if (!player)
        {
            var go = GameObject.FindGameObjectWithTag(playerTag);
            if (go) player = go.transform;
        }

        float dist = player ? Vector2.Distance(transform.position, player.position) : float.MaxValue;

        if (!fleeing && dist <= fleeEnterRadius) fleeing = true;
        else if (fleeing && dist >= fleeExitRadius) fleeing = false;

        if (fleeing && player)
        {
            Vector2 away = ((Vector2)transform.position - (Vector2)player.position).normalized;
            controller.SetDesiredVelocity(away * fleeSpeed);
            return;
        }

        WanderUpdate();
    }

    void WanderUpdate()
    {
        pickTimer -= Time.deltaTime;

        Vector2 toTarget = currentTarget - (Vector2)transform.position;
        if (toTarget.magnitude <= waypointReach || pickTimer <= 0f)
        {
            PickNewWanderTarget();
            toTarget = currentTarget - (Vector2)transform.position;
        }
        Vector2 dir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.zero;
        controller.SetDesiredVelocity(dir * wanderSpeed);
    }

    void PickNewWanderTarget()
    {
        float tx = Random.Range(-areaHalfSize.x, areaHalfSize.x);
        float ty = Random.Range(-areaHalfSize.y, areaHalfSize.y);
        currentTarget = homeCenter + new Vector2(tx, ty);

        pickTimer = pickNewEvery;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector2 c = Application.isPlaying ? homeCenter : (Vector2)transform.position;
        Gizmos.DrawWireCube(c, areaHalfSize * 2f);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(Application.isPlaying ? (Vector2)transform.position : (Vector2)transform.position, fleeEnterRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(Application.isPlaying ? (Vector2)transform.position : (Vector2)transform.position, fleeExitRadius);
    }
#endif
}
