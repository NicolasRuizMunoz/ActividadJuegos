using System.Collections.Generic;
using UnityEngine;

public class GridGraph : MonoBehaviour
{
    [Header("Grid")]
    public int width = 30;
    public int height = 20;
    public float cellSize = 1f;
    public Vector2 origin = Vector2.zero;

    [Header("Obstacles")]
    public LayerMask obstacleMask;
    public float obstacleCheckRadius = 0.4f;

    [Header("Neighbors")]
    public bool useDiagonals = true;          // habilita diagonales
    public bool preventCornerCutting = true;  // evita pasar por la esquina de dos muros

    private GraphNode[,] nodes;

    void Awake()
    {
        Build();
    }

    public void Build()
    {
        nodes = new GraphNode[width, height];
        for (int ix = 0; ix < width; ix++)
            for (int iy = 0; iy < height; iy++)
            {
                Vector2 wp = CellToWorld(ix, iy);
                bool walk = !Physics2D.OverlapCircle(wp, obstacleCheckRadius, obstacleMask);
                nodes[ix, iy] = new GraphNode(ix, iy, wp, walk);
            }
    }

    public Vector2 CellToWorld(int x, int y)
    {
        return origin + new Vector2((x + 0.5f) * cellSize, (y + 0.5f) * cellSize);
    }

    public bool WorldToCell(Vector2 world, out int x, out int y)
    {
        Vector2 local = world - origin;
        x = Mathf.FloorToInt(local.x / cellSize);
        y = Mathf.FloorToInt(local.y / cellSize);
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    public GraphNode GetNode(int x, int y)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return null;
        return nodes[x, y];
    }

    public GraphNode GetNode(Vector2 world)
    {
        if (WorldToCell(world, out int x, out int y)) return nodes[x, y];
        return null;
    }

    public IEnumerable<GraphNode> GetNeighbors(GraphNode n)
    {
        if (!useDiagonals)
        {
            int[,] dirs4 = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };
            for (int i = 0; i < dirs4.GetLength(0); i++)
            {
                var nb = GetNode(n.x + dirs4[i, 0], n.y + dirs4[i, 1]);
                if (nb != null && nb.walkable) yield return nb;
            }
            yield break;
        }

        // 8 direcciones (diagonales incluidas)
        int[,] dirs8 = {
            { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 },
            { 1, 1 }, { -1, 1 }, { 1, -1 }, { -1, -1 }
        };

        for (int i = 0; i < dirs8.GetLength(0); i++)
        {
            int nx = n.x + dirs8[i, 0];
            int ny = n.y + dirs8[i, 1];
            var nb = GetNode(nx, ny);
            if (nb == null || !nb.walkable) continue;

            // Evitar "corner cutting": para diagonales, ambos adyacentes deben ser walkable
            if (preventCornerCutting && dirs8[i, 0] != 0 && dirs8[i, 1] != 0)
            {
                var sideA = GetNode(n.x + dirs8[i, 0], n.y);   // horizontal
                var sideB = GetNode(n.x, n.y + dirs8[i, 1]);   // vertical
                if (sideA == null || sideB == null || !sideA.walkable || !sideB.walkable)
                    continue;
            }

            yield return nb;
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (nodes == null) return;

        for (int ix = 0; ix < width; ix++)
            for (int iy = 0; iy < height; iy++)
            {
                var n = nodes[ix, iy];
                Gizmos.color = n.walkable ? new Color(0f, 1f, 0f, 0.15f) : new Color(1f, 0f, 0f, 0.3f);
                Gizmos.DrawCube(n.worldPos, Vector3.one * (cellSize * 0.95f));
            }
    }
#endif
}
