using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(HungryZombieController))]
public class HungryZombieAI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private GridGraph graph;  

    [Header("Pathfinding")]
    [SerializeField] private float repathInterval = 0.6f;     
    [SerializeField] private float waypointTolerance = 0.7f; 
    [SerializeField] private bool allowDirectChaseIfNoPath = true;

    private Transform player;
    private HungryZombieController controller;

    private readonly List<Vector2> path = new List<Vector2>();
    private int pathIndex = 0;
    private float repathTimer = 0f;

    private Vector2Int lastStartCell = new Vector2Int(int.MinValue, int.MinValue);
    private Vector2Int lastGoalCell  = new Vector2Int(int.MinValue, int.MinValue);

    void Start()
    {
        controller = GetComponent<HungryZombieController>();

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
        var goalCell  = WorldToCellSafe(player.position);

        bool startChanged = startCell != lastStartCell;
        bool goalChanged  = goalCell  != lastGoalCell;

        repathTimer -= Time.deltaTime;

        if (repathTimer <= 0f || startChanged || goalChanged || path.Count == 0 || pathIndex >= path.Count)
        {
            Repath();
            repathTimer   = repathInterval;
            lastStartCell = startCell;
            lastGoalCell  = goalCell;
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
        if (pathIndex < path.Count)
        {
            Vector2 target   = path[pathIndex];
            Vector2 toTarget = target - (Vector2)transform.position;

            if (toTarget.magnitude <= waypointTolerance)
            {
                pathIndex++;
                if (pathIndex >= path.Count)
                {
                    DirectChase();
                    return;
                }
                target   = path[pathIndex];
                toTarget = target - (Vector2)transform.position;
            }
            Vector2 dir = toTarget.normalized;
            controller.SetDesiredDirection(dir);
        }
        else
        {
            if (allowDirectChaseIfNoPath) DirectChase();
            else controller.SetDesiredDirection(Vector2.zero);
        }
    }

    private void DirectChase()
    {
        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        controller.SetDesiredDirection(toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.zero);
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
