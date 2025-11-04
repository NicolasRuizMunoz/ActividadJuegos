using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(HungryZombieController))]
public class HungryZombieAI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private GridGraph graph;

    [Header("Pathfinding")]
    [SerializeField] private float repathInterval = 0.5f;
    [SerializeField] private float waypointTolerance = 0.6f;
    [SerializeField] private bool allowDirectChaseIfNoPath = true;

    [Header("Fallback Avoidance (when no path)")]
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float whiskerLength = 0.9f;
    [SerializeField] private float whiskerSideBias = 0.45f;
    [SerializeField] private float steerStrength = 0.8f;

    [Header("Anti-Stuck")]
    [SerializeField] private float stuckSpeedThreshold = 0.05f;
    [SerializeField] private float stuckTimeToRepath = 0.5f;
    

    private Transform player;
    private HungryZombieController controller;

    private readonly List<Vector2> path = new List<Vector2>();
    private int pathIndex = 0;
    private float repathTimer = 0f;
    private float lowSpeedTimer = 0.1f;

    private Vector2Int lastStartCell = new Vector2Int(int.MinValue, int.MinValue);
    private Vector2Int lastGoalCell = new Vector2Int(int.MinValue, int.MinValue);

    private Rigidbody2D rb;

    void Start()
    {
        controller = GetComponent<HungryZombieController>();
        rb = GetComponent<Rigidbody2D>();

        var go = GameObject.FindGameObjectWithTag(playerTag);
        if (go) player = go.transform;

        if (!graph) graph = FindFirstObjectByType<GridGraph>();
    }

    void Update()
    {
        if (!player || !graph)
        {
            if (!player)
            {
                var go = GameObject.FindGameObjectWithTag(playerTag);
                if (go) player = go.transform;
            }
            if (!graph) graph = FindAnyObjectByType<GridGraph>();

            controller.SetDesiredDirection(Vector2.zero);
            return;
        }

        var startCell = WorldToCellSafe(transform.position);
        var goalCell = WorldToCellSafe(player.position);

        bool startChanged = startCell != lastStartCell;
        bool goalChanged = goalCell != lastGoalCell;

        repathTimer -= Time.deltaTime;

        if (repathTimer <= 0f || startChanged || goalChanged || path.Count == 0 || pathIndex >= path.Count)
        {
            Repath();
            repathTimer = repathInterval;
            lastStartCell = startCell;
            lastGoalCell = goalCell;
        }

        FollowPathOrChase();
    }

    private void Repath()
    {
        path.Clear();
        pathIndex = 0;

        if (AStarPathfinder.FindPath(graph, transform.position, player.position, path))
        {
            if (path.Count > 0 && Vector2.Distance(transform.position, path[0]) <= waypointTolerance * 1.25f)
                pathIndex = 1;
        }
    }


    private void FollowPathOrChase()
    {
        if (rb)
        {
            if (rb.linearVelocity.magnitude < stuckSpeedThreshold)
                lowSpeedTimer += Time.deltaTime;
            else
                lowSpeedTimer = 0f;

            if (lowSpeedTimer >= stuckTimeToRepath)
            {
                lowSpeedTimer = 0f;
                repathTimer = 0f; 
            }
        }

        if (pathIndex < path.Count)
        {
            Vector2 target = path[pathIndex];
            Vector2 toTarget = target - (Vector2)transform.position;

            if (toTarget.magnitude <= waypointTolerance)
            {
                pathIndex++;
                if (pathIndex >= path.Count)
                {
                    DirectChaseWithAvoidance();
                    return;
                }
                target = path[pathIndex];
                toTarget = target - (Vector2)transform.position;
            }

            Vector2 dir = toTarget.normalized;
            controller.SetDesiredDirection(dir);
        }
        else
        {
            if (allowDirectChaseIfNoPath) DirectChaseWithAvoidance();
            else controller.SetDesiredDirection(Vector2.zero);
        }
    }

    private void DirectChaseWithAvoidance()
    {
        Vector2 dir = Vector2.zero;
        if (player) dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
        dir = ApplyWhiskerAvoidance(dir);
        controller.SetDesiredDirection(dir);
    }

    private Vector2 ApplyWhiskerAvoidance(Vector2 desired)
    {
        if (desired.sqrMagnitude < 1e-4f) return desired;

        Vector2 fwd = desired.normalized;
        Vector2 left = new Vector2(-fwd.y, fwd.x);
        Vector2 right = -left;

        Vector2 dirL = (fwd + whiskerSideBias * left).normalized;
        Vector2 dirR = (fwd + whiskerSideBias * right).normalized;

        bool hitF = Physics2D.Raycast(transform.position, fwd, whiskerLength, obstacleMask);
        bool hitL = Physics2D.Raycast(transform.position, dirL, whiskerLength, obstacleMask);
        bool hitR = Physics2D.Raycast(transform.position, dirR, whiskerLength, obstacleMask);

        Vector2 steer = Vector2.zero;
        if (hitF) steer -= fwd * steerStrength;
        if (hitL && !hitR) steer += right * steerStrength;
        if (hitR && !hitL) steer += left * steerStrength;
        if (hitL && hitR) steer -= fwd * steerStrength;

        Vector2 outDir = (fwd + steer);
        if (outDir.sqrMagnitude < 1e-4f) outDir = fwd;
        return outDir.normalized;
    }

    private Vector2Int WorldToCellSafe(Vector2 world)
    {
        if (graph.WorldToCell(world, out int x, out int y))
            return new Vector2Int(x, y);
        return new Vector2Int(int.MinValue, int.MinValue);
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (path != null && path.Count > 1)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < path.Count - 1; i++)
                Gizmos.DrawLine(path[i], path[i + 1]);

            if (pathIndex >= 0 && pathIndex < path.Count)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(path[pathIndex], waypointTolerance);
            }
        }
    }
#endif
}
