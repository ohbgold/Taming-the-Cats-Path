using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// 캐릭터의 상태머신: 대기 → 이동 ↔ 들르기 → 머물기 → … → 도착/막힘
// 출발 순간 PathChecker가 세운 계획을 받아 그대로 실행 (예측 = 실제)
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(PathChecker))]
public class CharacterBrain : MonoBehaviour
{
    public enum State { Idle, Moving, Detour, Busy, Arrived, Blocked }

    public State CurrentState { get; private set; } = State.Idle;
    public bool IsFinished => CurrentState == State.Arrived || CurrentState == State.Blocked;
    public Interest CurrentInterest { get; private set; }

    [Header("판정")]
    public float arriveDistance = 0.6f;
    public float stuckTime = 1.0f;
    public float detourTimeout = 6f;
    public float triggerRadius = 0.35f;   // 계획된 들르기 지점에 이만큼 가까워지면 들르기 시작

    [Header("연출")]
    public float bounceHeight = 0.3f;
    public float shakeAngle = 20f;
    public float napSquash = 0.5f;
    public float cleanSpinSpeed = 540f;

    NavMeshAgent agent;
    PathChecker checker;
    readonly Queue<PathChecker.PlannedStop> plan = new Queue<PathChecker.PlannedStop>();
    float stateTimer, stuckTimer, originalBaseOffset;
    Vector3 originalScale;
    Quaternion blockedRotation;
    Vector3 currentApproach;   // 지금 들르는 지점

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        checker = GetComponent<PathChecker>();
        originalBaseOffset = agent.baseOffset;
        originalScale = transform.localScale;
    }

    // ---------- 외부에서 부르는 함수 ----------
    public void StartRun()
    {
        checker.Recalculate();
        plan.Clear();
        foreach (var stop in checker.Plan) plan.Enqueue(stop);
        Debug.Log($"{name} plan: {plan.Count} stops" +
                  (plan.Count > 0 ? $", first = {plan.Peek().interest.name}, remaining {plan.Peek().remaining:0.0}m" : ""));
        ChangeState(State.Moving);
    }

    public void Halt()
    {
        if (!IsFinished) ChangeState(State.Blocked);
    }

    public void ResetTo(Vector3 pos, Quaternion rot)
    {
        agent.Warp(pos);
        transform.rotation = rot;
        plan.Clear();
        ChangeState(State.Idle);
    }

    // ---------- 상태 전환 ----------
    void ChangeState(State next)
    {
        if (next == CurrentState) return;
        ExitState(CurrentState);
        CurrentState = next;
        stateTimer = 0f;
        stuckTimer = 0f;
        EnterState(next);
        Debug.Log($"{name}: {next}" + (CurrentInterest != null ? $" ({CurrentInterest.name})" : ""));
    }

    void EnterState(State s)
    {
        switch (s)
        {
            case State.Idle:
                EnsureOnNavMesh();
                agent.isStopped = true;
                agent.ResetPath();
                CurrentInterest = null;
                break;
            case State.Moving:
                EnsureOnNavMesh();
                agent.isStopped = false;
                agent.SetDestination(checker.target.position);
                break;
            case State.Detour:
                EnsureOnNavMesh();
                agent.isStopped = false;
                agent.SetDestination(currentApproach);
                break;
            case State.Busy:
            case State.Arrived:
                agent.isStopped = true;
                break;
            case State.Blocked:
                agent.isStopped = true;
                blockedRotation = transform.rotation;
                break;
        }
    }

    void ExitState(State s)
    {
        switch (s)
        {
            case State.Busy:
                transform.localScale = originalScale;
                if (CurrentInterest != null) CurrentInterest.MarkUsed();
                CurrentInterest = null;
                break;
            case State.Arrived:
                agent.baseOffset = originalBaseOffset;
                break;
            case State.Blocked:
                transform.rotation = blockedRotation;
                break;
        }
    }

    void Update()
    {
        stateTimer += Time.deltaTime;
        switch (CurrentState)
        {
            case State.Moving: UpdateMoving(); break;
            case State.Detour: UpdateDetour(); break;
            case State.Busy: UpdateBusy(); break;
            case State.Arrived: UpdateArrived(); break;
            case State.Blocked: UpdateBlocked(); break;
        }
    }

    // ---------- 상태별 Update ----------
    void UpdateMoving()
    {
        if (FlatDistance(checker.target.position) < arriveDistance) { ChangeState(State.Arrived); return; }
        if (TryStartDetour()) return;
        if (stateTimer < 0.3f) return;

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f)
        { ChangeState(State.Blocked); return; }

        if (IsStuck()) ChangeState(State.Blocked);
    }

    void UpdateDetour()
    {
        if (CurrentInterest == null || !CurrentInterest.gameObject.activeInHierarchy)
        { ChangeState(State.Moving); return; }

        bool pathEnded = stateTimer > 0.3f && !agent.pathPending && agent.remainingDistance <= 0.15f;
        if (pathEnded) { ChangeState(State.Busy); return; }

        if (stateTimer > detourTimeout || IsStuck())
        {
            CurrentInterest.MarkUsed();
            CurrentInterest = null;
            ChangeState(State.Moving);
        }
    }

    void UpdateBusy()
    {
        if (CurrentInterest == null) { ChangeState(State.Moving); return; }

        switch (CurrentInterest.kind)
        {
            case Interest.Kind.DarkSpot:
            case Interest.Kind.HighSpot:
                transform.localScale = Vector3.Scale(originalScale, new Vector3(1.1f, napSquash, 1.1f));
                break;
            case Interest.Kind.Dirt:
                transform.Rotate(0f, cleanSpinSpeed * Time.deltaTime, 0f);
                break;
        }

        if (stateTimer >= CurrentInterest.stayTime) ChangeState(State.Moving);
    }

    void UpdateArrived()
    {
        agent.baseOffset = originalBaseOffset + Mathf.Abs(Mathf.Sin(stateTimer * 8f)) * bounceHeight;
    }

    void UpdateBlocked()
    {
        float yaw = Mathf.Sin(stateTimer * 10f) * shakeAngle;
        transform.rotation = blockedRotation * Quaternion.Euler(0, yaw, 0);
    }

    // ---------- 습성: 계획대로 들르기 ----------
    // 계획된 지점에 가까워졌거나, 이미 지나쳤으면 들르기 시작
    bool TryStartDetour()
    {
        if (plan.Count == 0) return false;

        PathChecker.PlannedStop next = plan.Peek();
        if (next.interest == null || !next.interest.gameObject.activeInHierarchy)
        {
            plan.Dequeue();
            return false;
        }

        bool near = FlatDistance(next.trigger) <= triggerRadius;
        bool passed = !agent.pathPending
                      && !float.IsInfinity(agent.remainingDistance)
                      && agent.remainingDistance <= next.remaining + 0.05f;   // 남은 거리로 지났는지 판정

        // 확인용 로그 (고양이만, 0.5초마다)
        if (name == "Cat" && Time.frameCount % 30 == 0)
            Debug.Log($"Cat: dist to trigger {FlatDistance(next.trigger):0.00}, remaining {agent.remainingDistance:0.0} / plan {next.remaining:0.0}");

        if (!near && !passed) return false;

        plan.Dequeue();
        CurrentInterest = next.interest;
        currentApproach = next.approach;
        ChangeState(State.Detour);
        return true;
    }

    NavMeshQueryFilter Filter() => new NavMeshQueryFilter
    { agentTypeID = agent.agentTypeID, areaMask = NavMesh.AllAreas };

    Vector3 InterestPoint(Interest it)
    {
        if (NavMesh.SamplePosition(it.transform.position, out NavMeshHit hit, it.useRange, Filter()))
            return hit.position;
        return it.transform.position;
    }

    // ---------- 도우미 ----------
    bool IsStuck()
    {
        if (agent.velocity.sqrMagnitude < 0.0025f) stuckTimer += Time.deltaTime;
        else stuckTimer = 0f;
        return stuckTimer > stuckTime;
    }

    float FlatDistance(Vector3 p)
    {
        Vector3 d = p - transform.position; d.y = 0f;
        return d.magnitude;
    }

    void EnsureOnNavMesh()
    {
        if (!agent.isOnNavMesh) agent.Warp(transform.position);
    }
}