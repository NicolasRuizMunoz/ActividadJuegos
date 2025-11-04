using System.Collections.Generic;
using UnityEngine;

public static class AStarPathfinder
{
    // Heurística octile (mejor cuando hay diagonales con coste sqrt(2))
    static float Heuristic(Vector2 a, Vector2 b)
    {
        float dx = Mathf.Abs(a.x - b.x);
        float dy = Mathf.Abs(a.y - b.y);
        float D = 1f;
        float D2 = 1.41421356f; // sqrt(2)
        return D * (dx + dy) + (D2 - 2f * D) * Mathf.Min(dx, dy);
    }

    public static bool FindPath(GridGraph graph, Vector2 startWorld, Vector2 goalWorld, List<Vector2> outPath)
    {
        outPath.Clear();
        if (!graph) return false;

        // Usar el nodo walkable más cercano para start/goal
        var start = graph.GetNearestWalkable(startWorld, 6);
        var goal = graph.GetNearestWalkable(goalWorld, 6);
        if (start == null || goal == null) return false;

        var open = new List<GraphNode>();
        var closed = new HashSet<GraphNode>();

        // reset temporal de nodos (G/H/CameFrom)
        for (int x = 0; x < graph.width; x++)
        {
            for (int y = 0; y < graph.height; y++)
            {
                var n = graph.GetNode(x, y);
                n.GValue = float.PositiveInfinity;
                n.HValue = 0f;
                n.CameFrom = null;
            }
        }

        start.GValue = 0f;
        start.HValue = Heuristic(start.worldPos, goal.worldPos);
        open.Add(start);

        while (open.Count > 0)
        {
            // pick con F más bajo (tie-break por H más bajo)
            GraphNode current = open[0];
            for (int i = 1; i < open.Count; i++)
            {
                var c = open[i];
                if (c.F < current.F || (Mathf.Approximately(c.F, current.F) && c.HValue < current.HValue))
                    current = c;
            }

            if (current == goal)
            {
                ReconstructPath(goal, outPath);
                return true;
            }

            open.Remove(current);
            closed.Add(current);

            foreach (var nb in graph.GetNeighbors(current))
            {
                if (closed.Contains(nb)) continue;

                float stepCost = Vector2.Distance(current.worldPos, nb.worldPos);
                float tentativeG = current.GValue + stepCost;

                if (!open.Contains(nb))
                {
                    open.Add(nb);
                }
                else if (tentativeG >= nb.GValue)
                {
                    continue;
                }

                nb.CameFrom = current;
                nb.GValue = tentativeG;
                nb.HValue = Heuristic(nb.worldPos, goal.worldPos);
            }
        }

        return false;
    }

    static void ReconstructPath(GraphNode goal, List<Vector2> outPath)
    {
        var path = new List<Vector2>();
        var cur = goal;
        while (cur != null)
        {
            path.Add(cur.worldPos);
            cur = cur.CameFrom;
        }
        path.Reverse();
        outPath.AddRange(path);
    }
}
