using UnityEngine;

public class RatPerception : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";
    private Transform player;

    public bool HasPlayer => player != null;

    void Start()
    {
        GameObject go = GameObject.FindGameObjectWithTag(playerTag);
        if (go != null) player = go.transform;
    }

    public float DistanceToPlayer()
    {
        if (!HasPlayer) return float.MaxValue;
        return Vector2.Distance(transform.position, player.position);
    }

    public Vector2 DirToPlayer()
    {
        if (!HasPlayer) return Vector2.zero;
        return ((Vector2)player.position - (Vector2)transform.position);
    }

    public Vector2 DirAwayFromPlayer()
    {
        if (!HasPlayer) return Vector2.zero;
        return -DirToPlayer();
    }
}
