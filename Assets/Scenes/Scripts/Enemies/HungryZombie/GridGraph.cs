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
    [Tooltip("Con cellSize=1, valores típicos: 0.35–0.5 para muros ‘célula completa’.")]
    public float obstacleCheckRadius = 0.4f;

    [Header("Neighbors")]
    public bool useDiagonals = true;          // habilita diagonales
    public bool preventCornerCutting = true;  // evita pasar por la esquina de dos muros

    [Header("Gizmos")]
    [Tooltip("Dibuja el grid aunque el objeto no esté seleccionado.")]
    public bool drawAlways = true;
    [Range(0f, 1f)] public float gizmoFill = 0.95f;

    private GraphNode[,] nodes;

    void Awake()
    {
        Build();
    }

    [ContextMenu("Rebuild Graph")]
    public void Build()
    {
        nodes = new GraphNode[width, height];
        for (int ix = 0; ix < width; ix++)
        {
            for (int iy = 0; iy < height; iy++)
            {
                Vector2 wp = CellToWorld(ix, iy);
                bool walk = !Physics2D.OverlapCircle(wp, obstacleCheckRadius, obstacleMask);
                nodes[ix, iy] = new GraphNode(ix, iy, wp, walk);
            }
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

    /// <summary>
    /// Devuelve el nodo walkable más cercano al punto 'world'.
    /// Recorre anillos manhattan de 0..maxRadius.
    /// </summary>
    public GraphNode GetNearestWalkable(Vector2 world, int maxRadius = 4)
    {
        if (WorldToCell(world, out int cx, out int cy))
        {
            var center = GetNode(cx, cy);
            if (center != null && center.walkable) return center;

            for (int r = 1; r <= maxRadius; r++)
            {
                // borde del cuadrado manhattan de radio r
                for (int dx = -r; dx <= r; dx++)
                {
                    int x1 = cx + dx;
                    int y1 = cy + r;
                    int y2 = cy - r;

                    var n1 = GetNode(x1, y1);
                    if (n1 != null && n1.walkable) return n1;

                    var n2 = GetNode(x1, y2);
                    if (n2 != null && n2.walkable) return n2;
                }
                for (int dy = -r + 1; dy <= r - 1; dy++)
                {
                    int y1 = cy + dy;
                    int x1 = cx + r;
                    int x2 = cx - r;

                    var n1 = GetNode(x1, y1);
                    if (n1 != null && n1.walkable) return n1;

                    var n2 = GetNode(x2, y1);
                    if (n2 != null && n2.walkable) return n2;
                }
            }
        }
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

    // -------- Gizmos --------
#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (!drawAlways) return;
        DrawGridGizmos();
    }

    void OnDrawGizmosSelected()
    {
        if (drawAlways) return; // ya dibujado
        DrawGridGizmos();
    }

    private void DrawGridGizmos()
    {
        if (nodes == null)
        {
            // marco del área aunque no esté construido
            Gizmos.color = new Color(0, 0.5f, 1f, 0.35f);
            Vector3 size = new Vector3(width * cellSize, height * cellSize, 0f);
            Vector3 center = (Vector3)origin + new Vector3(size.x * 0.5f, size.y * 0.5f, 0f);
            Gizmos.DrawWireCube(center, size);
            return;
        }

        float side = cellSize * gizmoFill;
        Vector3 cube = new Vector3(side, side, 0f);
        for (int ix = 0; ix < width; ix++)
            for (int iy = 0; iy < height; iy++)
            {
                var n = nodes[ix, iy];
                Gizmos.color = n.walkable ? new Color(0f, 1f, 0f, 0.15f) : new Color(1f, 0f, 0f, 0.35f);
                Gizmos.DrawCube(n.worldPos, cube);
            }
    }
#endif
}
