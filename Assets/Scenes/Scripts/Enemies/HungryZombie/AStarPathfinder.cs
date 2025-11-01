using System.Collections.Generic;
using UnityEngine;

public static class AStarPathfinder
{
    static float Heuristic(Vector2 a, Vector2 b)
    {
        return Vector2.Distance(a, b); // Euclidiana
    }

    public static bool FindPath(GridGraph graph, Vector2 startWorld, Vector2 goalWorld, List<Vector2> outPath)
    {
        outPath.Clear();

        var start = graph.GetNode(startWorld);
        var goal = graph.GetNode(goalWorld);
        if (start == null || goal == null || !start.walkable || !goal.walkable) return false;

        var open = new List<GraphNode>();
        var closed = new HashSet<GraphNode>();

        // reset temporal de nodos (G/H/CameFrom)
        for (int x = 0; x < graph.width; x++)
            for (int y = 0; y < graph.height; y++)
            {
                var n = graph.GetNode(x, y);
                n.GValue = float.PositiveInfinity;
                n.HValue = 0f;
                n.CameFrom = null;
            }

        start.GValue = 0f;
        start.HValue = Heuristic(start.worldPos, goal.worldPos);
        open.Add(start);

        while (open.Count > 0)
        {
            // pick con F más bajo
            GraphNode current = open[0];
            for (int i = 1; i < open.Count; i++)
                if (open[i].F < current.F) current = open[i];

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
                float tentativeG = current.GValue + Vector2.Distance(current.worldPos, nb.worldPos);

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
