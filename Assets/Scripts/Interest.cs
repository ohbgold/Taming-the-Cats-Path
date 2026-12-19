using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// 캐릭터가 관심을 갖는 대상 (상자, 선반, 먼지)
public class Interest : MonoBehaviour
{
    public enum Kind { DarkSpot, HighSpot, Dirt }   // 어두운 곳, 높은 곳, 먼지

    // 씬의 모든 관심 대상 (꺼진 것도 포함 → 리셋할 때 다시 켜기 위해)
    public static readonly List<Interest> All = new List<Interest>();

    public Kind kind = Kind.DarkSpot;
    public float stayTime = 3f;          // 머무는 시간 (낮잠, 올라가 있기, 청소)
    public float useRange = 1.0f;        // 대상 둘레 이 거리쯤에서 머묾
    public bool removeWhenUsed = false;  // 먼지: 청소하면 사라짐
    public GameObject plannedMarker;     // 들를 예정일 때 켜지는 표시 (노란 구슬)

    public bool Used { get; private set; }

    void Awake() { All.Add(this); }
    void OnDestroy() { All.Remove(this); }

    public void MarkUsed()
    {
        SetPlanned(false);
        Used = true;
        if (removeWhenUsed) gameObject.SetActive(false);
    }

    public void ResetState()
    {
        Used = false;
        gameObject.SetActive(true);
    }

    public void SetPlanned(bool on)
    {
        if (plannedMarker != null) plannedMarker.SetActive(on);
    }

    // 대상의 반지름 (상자는 약 0.5) → 가장자리 기준 감지에 사용
    public float Extent
    {
        get
        {
            Collider c = GetComponent<Collider>();
            return (c != null && c.enabled) ? Mathf.Max(c.bounds.extents.x, c.bounds.extents.z) : 0f;
        }
    }

    // 둘레 후보 방향 (8방향)
    static readonly Vector3[] Dirs =
    {
        Vector3.forward, Vector3.back, Vector3.left, Vector3.right,
        new Vector3( 1, 0,  1).normalized, new Vector3(-1, 0,  1).normalized,
        new Vector3( 1, 0, -1).normalized, new Vector3(-1, 0, -1).normalized
    };

    // from에서 가장 짧게 갈 수 있는 접근 지점 찾기 (못 찾으면 false)
    public bool TryGetApproach(Vector3 from, NavMeshQueryFilter f, NavMeshPath tmp,
                               out Vector3 best, out float bestLen)
    {
        best = Vector3.zero;
        bestLen = float.MaxValue;
        Vector3 c = transform.position;
        float maxDist = useRange + 0.5f;   // 대상 중심에서 이 거리 안의 바닥까지 도착으로 인정

        for (int ring = 0; ring < 2; ring++)          // 가까운 원, 조금 먼 원 두 겹
        {
            float r = ring == 0 ? useRange : useRange + 0.5f;
            for (int i = -1; i < Dirs.Length; i++)    // -1 = 중심
            {
                Vector3 probe = i < 0 ? c : c + Dirs[i] * r;
                if (!NavMesh.SamplePosition(probe, out NavMeshHit h, 0.8f, f)) continue;

                Vector3 d = h.position - c; d.y = 0f;
                if (d.magnitude > maxDist) continue;

                NavMesh.CalculatePath(from, h.position, f, tmp);
                if (tmp.status != NavMeshPathStatus.PathComplete) continue;

                float len = 0f;
                Vector3[] pc = tmp.corners;
                for (int k = 1; k < pc.Length; k++) len += Vector3.Distance(pc[k - 1], pc[k]);
                if (len < bestLen) { bestLen = len; best = h.position; }
            }
        }

        if (bestLen == float.MaxValue) return false;
        NavMesh.CalculatePath(from, best, f, tmp);   // 가장 짧은 경로를 남겨둠 (선 그리기용)
        return true;
    }
}