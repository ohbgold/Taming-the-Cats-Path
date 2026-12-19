using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// 캐릭터의 행동을 미리 따라가 보며(습성 포함) 예상 경로, 도착 시간, 들르기 계획을 계산
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(LineRenderer))]
public class PathChecker : MonoBehaviour
{
    public enum GoalType { MustReach, MustBeBlocked }

    // 예측한 들르기 계획
    public struct PlannedStop
    {
        public Interest interest;
        public Vector3 trigger;    // 들르기를 시작하는 지점
        public float remaining;    // 그 지점에서 목표까지 남은 거리
        public Vector3 approach;   // 실제로 가서 머물 지점
    }
    public readonly List<PlannedStop> Plan = new List<PlannedStop>();

    [Header("목표")]
    public Transform target;
    public GoalType goalType = GoalType.MustReach;

    [Header("표시")]
    public Color okColor = Color.green;
    public Color badColor = Color.red;
    public float refreshInterval = 0.2f;

    [Header("예측")]
    public float sampleStep = 0.25f;   // 경로를 따라 감지 검사하는 간격 (m)
    public int maxDetours = 5;

    public bool CanReach { get; private set; }
    public float ETA { get; private set; } = Mathf.Infinity;
    public int PredictedDetours { get; private set; }

    [HideInInspector] public bool raceWinning = true;
    [HideInInspector] public bool frozen = false;   // 실행 중에는 예측 고정

    NavMeshAgent agent;
    LineRenderer line;
    Sensor sensor;
    NavMeshPath path, detourPath;
    float timer;
    readonly List<Vector3> points = new List<Vector3>();
    readonly HashSet<Interest> used = new HashSet<Interest>();

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        line = GetComponent<LineRenderer>();
        sensor = GetComponent<Sensor>();
        path = new NavMeshPath();
        detourPath = new NavMeshPath();
    }

    void Update()
    {
        if (frozen) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = refreshInterval;
        Recalculate();
    }

    NavMeshQueryFilter Filter() => new NavMeshQueryFilter
    { agentTypeID = agent.agentTypeID, areaMask = NavMesh.AllAreas };

    public void Recalculate()
    {
        if (path == null) path = new NavMeshPath();
        if (detourPath == null) detourPath = new NavMeshPath();

        points.Clear();
        Plan.Clear();
        used.Clear();
        PredictedDetours = 0;
        CanReach = false;
        ETA = Mathf.Infinity;

        NavMeshQueryFilter f = Filter();
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit s, 1f, f) ||
            !NavMesh.SamplePosition(target.position, out NavMeshHit g, 1f, f))
        { DrawPath(); return; }

        float speed = Mathf.Max(agent.speed, 0.01f);
        float step = sampleStep;
        Vector3 pos = s.position;
        float time = 0f;
        points.Add(pos);

        for (int round = 0; round <= maxDetours; round++)
        {
            NavMesh.CalculatePath(pos, g.position, f, path);
            Vector3[] c = path.corners;
            bool complete = path.status == NavMeshPathStatus.PathComplete;
            bool detoured = false;

            if (sensor != null && c.Length > 1)
            {
                float walked = 0f;
                for (int i = 1; i < c.Length && !detoured; i++)
                {
                    Vector3 a = c[i - 1], b = c[i];
                    float segLen = Vector3.Distance(a, b);
                    for (float t = 0f; t < segLen; t += step)
                    {
                        Vector3 p = Vector3.Lerp(a, b, t / segLen);
                        Interest it = sensor.FindBestFrom(p, used);
                        if (it == null) continue;
                        if (!it.TryGetApproach(p, f, detourPath, out Vector3 ip, out float detourLen))
                        {
                            if (i == 1 && t == 0f) Debug.Log($"{name}: sees {it.name} but can't reach it");
                            continue;
                        }

                        for (int k = 1; k < i; k++) points.Add(c[k]);
                        points.Add(p);
                        Vector3[] dc = detourPath.corners;
                        for (int k = 1; k < dc.Length; k++) points.Add(dc[k]);

                        time += (walked + t) / speed + detourLen / speed + it.stayTime;

                        Plan.Add(new PlannedStop
                        {
                            interest = it,
                            trigger = p,
                            remaining = Length(c) - (walked + t),
                            approach = ip
                        });
                        used.Add(it);
                        PredictedDetours++;
                        pos = ip;
                        detoured = true;
                        break;
                    }
                    walked += segLen;
                }
            }

            if (!detoured)
            {
                for (int k = 1; k < c.Length; k++) points.Add(c[k]);
                if (complete)
                {
                    time += Length(c) / speed;
                    CanReach = true;
                    ETA = time;
                }
                break;
            }
        }

        DrawPath();
    }

    static float Length(Vector3[] c)
    {
        float len = 0f;
        for (int i = 1; i < c.Length; i++) len += Vector3.Distance(c[i - 1], c[i]);
        return len;
    }

    void DrawPath()
    {
        line.positionCount = points.Count;
        for (int i = 0; i < points.Count; i++)
            line.SetPosition(i, points[i] + Vector3.up * 0.05f);
        line.material.color = raceWinning ? okColor : badColor;
    }
}