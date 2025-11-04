using UnityEngine;

public class GraphNode
{
    public int x, y;
    public Vector2 worldPos;

    public float GValue;         
    public float HValue;         
    public float F => GValue + HValue;
    public GraphNode CameFrom;

    public bool walkable = true;

    public GraphNode(int x, int y, Vector2 worldPos, bool walkable = true)
    {
        this.x = x; this.y = y; this.worldPos = worldPos; this.walkable = walkable;
    }
}
