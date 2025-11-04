using System;
using UnityEngine;

[RequireComponent(typeof(CowardRatController))]
[RequireComponent(typeof(RatPerception))]
public class CowardRatAI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private string playerTag = "Player";
    private Transform player;
    private RatPerception perc;
    private CowardRatController controller;
    private Rigidbody2D rb;

    [Header("Speeds")]
    [SerializeField] private float wanderSpeed = 1.6f;
    [SerializeField] private float fleeSpeed = 3.2f;
    [SerializeField] private float approachSpeed = 2.4f; // de noche se acerca

    [Header("Hysteresis (player cerca/lejos)")]
    [SerializeField] private float nearEnterRadius = 5f;   // para entrar a “player cerca”
    [SerializeField] private float nearExitRadius = 6.5f; // para salir de “player cerca”
    private bool playerIsNear = false;

    [Header("Wander Area")]
    [SerializeField] private Vector2 areaHalfSize = new Vector2(3f, 2f);
    [SerializeField] private float waypointReach = 0.25f;
    [SerializeField] private float pickNewEvery = 2.5f;

    [Header("Obstacle Avoidance")]
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float whiskerLength = 1.2f;
    [SerializeField] private float whiskerSideBias = 0.5f;  // cuánto se abren los whiskers
    [SerializeField] private float steerStrength = 0.8f;

    [Header("Anti-Stuck")]
    [SerializeField] private float stuckSpeedThreshold = 0.05f;  // si va más lento que esto…
    [SerializeField] private float stuckTimeToRepath = 0.45f;  // …por este tiempo => escapar
    [SerializeField] private float forcedEscapeTime = 0.6f;   // cuánto dura el escape forzado
    private float stuckTimer = 0f;
    private float escapeTimer = 0f;
    private Vector2 forcedEscapeDir = Vector2.zero;

    // --- Wander ---
    private Vector2 homeCenter;
    private Vector2 currentTarget;
    private float pickTimer = 0f;

    // ---------- Decision Tree básico ----------
    private abstract class Node { public abstract Node Decide(CowardRatAI self); }
    private abstract class DecisionNode : Node
    {
        protected abstract Node GetBranch(CowardRatAI self);
        public override Node Decide(CowardRatAI self) => GetBranch(self).Decide(self);
    }
    private class ActionNode : Node
    {
        public enum Kind { Idle, Flee, Approach }
        public Kind ActionKind;
        public ActionNode(Kind k) { ActionKind = k; }
        public override Node Decide(CowardRatAI self) => this;
    }
    private class BinaryDecisionNode : DecisionNode
    {
        public Func<CowardRatAI, bool> Eval;
        public Node Yes, No;
        protected override Node GetBranch(CowardRatAI self) => (Eval != null && Eval(self)) ? Yes : No;
    }
    private Node root;

    void Awake()
    {
        controller = GetComponent<CowardRatController>();
        perc = GetComponent<RatPerception>();
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        var go = GameObject.FindGameObjectWithTag(playerTag);
        if (go) player = go.transform;

        homeCenter = transform.position;
        PickNewWanderTarget();
        BuildTree();
    }

    void Update()
    {
        if (!perc.HasPlayer)
        {
            var go = GameObject.FindGameObjectWithTag(playerTag);
            if (go) player = go.transform;
        }

        UpdateNearFlag();

        // Árbol: decide
        var leaf = root.Decide(this) as ActionNode;

        // Ejecuta
        switch (leaf.ActionKind)
        {
            case ActionNode.Kind.Flee: DoFlee(); break;
            case ActionNode.Kind.Approach: DoApproach(); break;
            default: DoIdle(); break;
        }
    }

    // ---------- Árbol ----------
    private void BuildTree()
    {
        var Idle = new ActionNode(ActionNode.Kind.Idle);
        var Flee = new ActionNode(ActionNode.Kind.Flee);
        var Approach = new ActionNode(ActionNode.Kind.Approach);

        var D1_PlayerNear = new BinaryDecisionNode
        {
            Eval = self => self.playerIsNear
        };
        var D2_IsNight = new BinaryDecisionNode
        {
            Eval = self => DayNightManager.IsNight
        };

        // Si está cerca:
        //    Noche  -> Approach
        //    Día    -> Flee
        // Si no, Idle
        D1_PlayerNear.Yes = D2_IsNight;
        D1_PlayerNear.No = Idle;

        D2_IsNight.Yes = Approach;
        D2_IsNight.No = Flee;

        root = D1_PlayerNear;
    }

    private void UpdateNearFlag()
    {
        float d = perc.DistanceToPlayer();
        if (!playerIsNear && d <= nearEnterRadius) playerIsNear = true;
        else if (playerIsNear && d >= nearExitRadius) playerIsNear = false;
    }

    // ---------- Acciones ----------
    private void DoIdle()
    {
        // wander con evitación + anti-stuck suave
        WanderUpdate(wanderSpeed);
    }

    private void DoFlee()
    {
        Vector2 away = perc.DirAwayFromPlayer();
        MoveWithAvoidanceOrEscape(away, fleeSpeed);
    }

    private void DoApproach()
    {
        Vector2 toPlayer = perc.DirToPlayer();
        MoveWithAvoidanceOrEscape(toPlayer, approachSpeed);
    }

    // ---------- Movimiento con evitación + anti-stuck ----------
    private void MoveWithAvoidanceOrEscape(Vector2 desiredDir, float speed)
    {
        desiredDir = desiredDir.sqrMagnitude > 0.0001f ? desiredDir.normalized : Vector2.zero;

        // Si estamos en “escape forzado”, lo respetamos
        if (escapeTimer > 0f)
        {
            escapeTimer -= Time.deltaTime;
            desiredDir = forcedEscapeDir;
        }

        // Evitación de obstáculos
        desiredDir = ApplyObstacleAvoidance(desiredDir);

        // Anti-stuck: si casi no avanzamos, prepara escape
        float currSpeed = rb ? rb.linearVelocity.magnitude : 0f; // usa velocity si tu versión no tiene linearVelocity
        if (desiredDir.sqrMagnitude > 0.0001f)
        {
            if (currSpeed < stuckSpeedThreshold) stuckTimer += Time.deltaTime;
            else stuckTimer = 0f;

            if (stuckTimer >= stuckTimeToRepath)
            {
                // Elegir una dirección aleatoria, pero con preferencia de alejarse del jugador
                forcedEscapeDir = PickEscapeDirection();
                escapeTimer = forcedEscapeTime;
                stuckTimer = 0f;
            }
        }
        else
        {
            stuckTimer = 0f;
        }

        controller.SetDesiredVelocity(desiredDir * speed);
    }

    private Vector2 PickEscapeDirection()
    {
        // Tomamos varias muestras alrededor. Elegimos la que:
        // 1) no choque inmediatamente y
        // 2) tenga mayor dot con “alejarse del player”.
        Vector2 best = UnityEngine.Random.insideUnitCircle.normalized;
        float bestScore = -999f;

        Vector2 away = perc.DirAwayFromPlayer().normalized;
        Vector2 origin = transform.position;

        for (int i = 0; i < 10; i++)
        {
            Vector2 cand = UnityEngine.Random.insideUnitCircle.normalized;
            bool hit = Physics2D.Raycast(origin, cand, 0.8f, obstacleMask);
            float score = Vector2.Dot(cand, away) - (hit ? 0.5f : 0f);
            if (score > bestScore)
            {
                bestScore = score;
                best = cand;
            }
        }
        return best;
    }

    private Vector2 ApplyObstacleAvoidance(Vector2 desired)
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
        if (outDir.sqrMagnitude < 1e-4f) outDir = fwd; // por si quedara cero
        return outDir.normalized;
    }

    // ---------- Wander ----------
    private void WanderUpdate(float speed)
    {
        pickTimer -= Time.deltaTime;

        Vector2 toTarget = currentTarget - (Vector2)transform.position;
        if (toTarget.magnitude <= waypointReach || pickTimer <= 0f)
        {
            PickNewWanderTarget();
            toTarget = currentTarget - (Vector2)transform.position;
        }

        MoveWithAvoidanceOrEscape(toTarget, speed);
    }

    private void PickNewWanderTarget()
    {
        float tx = UnityEngine.Random.Range(-areaHalfSize.x, areaHalfSize.x);
        float ty = UnityEngine.Random.Range(-areaHalfSize.y, areaHalfSize.y);
        currentTarget = homeCenter + new Vector2(tx, ty);
        pickTimer = pickNewEvery;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector2 c = Application.isPlaying ? homeCenter : (Vector2)transform.position;
        Gizmos.DrawWireCube(c, areaHalfSize * 2f);

        Gizmos.color = DayNightManager.IsNight ? Color.magenta : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, nearEnterRadius);
        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(transform.position, nearExitRadius);
    }
#endif
}
