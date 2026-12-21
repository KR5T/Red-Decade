using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class Skeleton : Enemy
{
    Animator animator;
    public float attackRange = 2f;
    public float detectRange = 10f;
    public bool doesItKnowPlayer = false;

    [Header("Line of Sight")]
    public float eyeHeight = 1.15f;
    public float playerTargetHeight = 1.2f;

    [Header("Patrol")]
    public float patrolRadius = 10f;
    public float agentWalkSpeed = 1f, agentRunSpeed = 3.5f;
    private Vector3 spawnPosition;
    private readonly RaycastHit[] losHits = new RaycastHit[16];
    private float defaultStoppingDistance = 0.5f;
    private float patrolRepathTimer = 0f;

    protected override void Start()
    {
        base.Start();
        animator = GetComponent<Animator>();
        spawnPosition = transform.position;
        defaultStoppingDistance = agent != null ? agent.stoppingDistance : 0.5f;
    }

    protected override void Update()
    {
        DetectPlayer();

        if (isStunned)
        {
            if (animator != null)
            {
                animator.ResetTrigger("TriggerAttack");
            }
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }
            return;
        }

        if (!isAggro && !doesItKnowPlayer)
        {
            Patrol();
            return;
        }

        if (player)
        {
            bool canSee = HasLineOfSight();
            float distance = Vector3.Distance(transform.position, player.transform.position);
            float combatStoppingDist = Mathf.Max(0.5f, Mathf.Min(defaultStoppingDistance, attackRange * 0.9f));

            if (distance <= attackRange && canSee)
            {
                if (agent != null && agent.isOnNavMesh)
                {
                    agent.stoppingDistance = combatStoppingDist;
                    agent.isStopped = true;
                }
                OnAttack();
            }
            else
            {
                if (animator != null)
                {
                    animator.ResetTrigger("TriggerAttack");
                }
                if (agent != null && agent.isOnNavMesh)
                {
                    agent.stoppingDistance = canSee ? combatStoppingDist : 0.5f;
                    agent.isStopped = false;
                }
                base.Update();
                OnMove();
            }
        }
        else
        {
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }
            OnIdle();
        }
    }

    public Vector3 GetPlayerAimPoint()
    {
        if (player == null) return Vector3.zero;
        return player.transform.position + Vector3.up * playerTargetHeight;
    }

    public bool HasLineOfSight(Vector3? customOrigin = null)
    {
        if (player == null) return false;

        Vector3 origin = customOrigin ?? (transform.position + Vector3.up * eyeHeight);
        Vector3 target = GetPlayerAimPoint();
        Vector3 dir = target - origin;
        float dist = dir.magnitude;
        if (dist < 0.05f) return true;

        int mask = ~((1 << 2) | (1 << 7)); // Ignore Raycast & Weapon layers
        Vector3 rayDir = dir / dist;

        int hitCount = Physics.RaycastNonAlloc(origin, rayDir, losHits, dist, mask, QueryTriggerInteraction.Ignore);
        RaycastHit[] hits = losHits;
        if (hitCount == losHits.Length)
        {
            hits = Physics.RaycastAll(origin, rayDir, dist, mask, QueryTriggerInteraction.Ignore);
            hitCount = hits.Length;
        }

        float closestDist = float.MaxValue;
        Collider closestCollider = null;
        Transform selfRoot = transform.root;

        for (int i = 0; i < hitCount; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;
            if (col.transform.root == selfRoot) continue;

            if (hits[i].distance < closestDist)
            {
                closestDist = hits[i].distance;
                closestCollider = col;
            }
        }

        if (closestCollider == null) return true;

        return closestCollider.transform.root == player.transform.root ||
               closestCollider.GetComponentInParent<PlayerHealth>() != null;
    }

    void DetectPlayer()
    {
        if (!player || isAggro) return;

        float distance = Vector3.Distance(transform.position, player.transform.position);
        if (distance <= detectRange && HasLineOfSight())
        {
            isAggro = true;
        }
    }

    //https://github.com/JonDevTutorial/RandomNavMeshMovement
    void Patrol()
    {
        if (agent != null && agent.isOnNavMesh)
        {
            agent.stoppingDistance = 0.5f;
            agent.isStopped = false;
            patrolRepathTimer -= Time.deltaTime;

            bool needNewPoint = (!agent.pathPending && agent.remainingDistance <= 0.75f) || patrolRepathTimer <= 0f;
            if (needNewPoint)
            {
                Vector3 point;
                if (RandomPoint(spawnPosition, patrolRadius, out point))
                {
                    agent.SetDestination(point);
                }
                patrolRepathTimer = Random.Range(3f, 5f);
            }
        }

        OnMove();
    }

    bool RandomPoint(Vector3 center, float range, out Vector3 result)
    {
        Vector3 randomPoint = center + Random.insideUnitSphere * range;
        NavMeshHit hit;

        if (NavMesh.SamplePosition(randomPoint, out hit, 2f, NavMesh.AllAreas))
        {
            result = hit.position;
            return true;
        }

        result = Vector3.zero;
        return false;
    }

    protected override void OnAttack()
    {
        Vector3 lookPos = player.transform.position;
        lookPos.y = transform.position.y;
        transform.LookAt(lookPos);

        animator.SetBool("isRunning", false);
        animator.SetBool("isIdle", false);
        animator.SetTrigger("TriggerAttack");
    }

    protected override void OnIdle()
    {
        animator.SetBool("isRunning", false);
        animator.SetBool("isIdle", true);
    }

    protected override void OnMove()
    {
        animator.SetBool("isIdle", false);

        if (isAggro)
        {
            animator.SetBool("isWalking", false);
            animator.SetBool("isRunning", true);
            if (agent != null && agent.speed < agentRunSpeed)
                agent.speed = agentRunSpeed;
        }
        else
        {
            animator.SetBool("isRunning", false);
            animator.SetBool("isWalking", true);
            if (agent != null && agent.speed > agentWalkSpeed)
                agent.speed = agentWalkSpeed;
        }
    }
}
