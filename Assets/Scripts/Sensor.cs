using System.Collections.Generic;
using UnityEngine;

// 캐릭터의 눈: 범위 안 + 가려지지 않은 관심 대상 중 가장 가까운 것을 찾음
public class Sensor : MonoBehaviour
{
    [Header("감지")]
    public float radius = 3f;
    public float eyeHeight = 0.3f;
    public List<Interest.Kind> likes = new List<Interest.Kind>();
    public LayerMask obstacleMask;
    public float sightRadius = 0.15f;   // 시선 굵기: 이보다 좁은 틈으로는 못 봄

    [Header("표시")]
    public Material ringMaterial;
    public Color ringColor = Color.white;
    public Color seeColor = Color.yellow;

    public Interest Seen { get; private set; }

    LineRenderer ring;
    float timer;
    const int RingPoints = 48;

    void Awake() { CreateRing(); }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = 0.2f;

        Seen = FindBest();
        ring.material.color = Seen != null ? seeColor : ringColor;
        if (Seen != null)
            Debug.DrawLine(EyeAt(transform.position), Seen.transform.position, seeColor, 0.2f);
    }

    void LateUpdate() { UpdateRing(); }

    // ---------- 감지 ----------
    public Interest FindBest() => FindBestFrom(transform.position, null);

    // 아무 위치(pos)에서 감지 (예측용). ignore에 든 대상은 이미 들른 것으로 보고 제외
    public Interest FindBestFrom(Vector3 pos, ICollection<Interest> ignore)
    {
        Interest best = null;
        float bestDist = float.MaxValue;

        foreach (Interest it in Interest.All)
        {
            if (it == null || !it.gameObject.activeInHierarchy || it.Used) continue;
            if (ignore != null && ignore.Contains(it)) continue;
            if (!likes.Contains(it.kind)) continue;

            Vector3 d = it.transform.position - pos;
            d.y = 0f;
            float dist = Mathf.Max(0f, d.magnitude - it.Extent);   // 가장자리까지의 거리
            if (dist > radius || dist >= bestDist) continue;

            if (!CanSee(it, pos)) continue;
            best = it;
            bestDist = dist;
        }
        return best;
    }

    Vector3 EyeAt(Vector3 pos) => new Vector3(pos.x, eyeHeight, pos.z);

    bool CanSee(Interest it, Vector3 pos)
    {
        Vector3 eye = EyeAt(pos);
        Vector3 target = new Vector3(it.transform.position.x, eye.y, it.transform.position.z);
        Vector3 dir = target - eye;
        if (dir.sqrMagnitude < 0.0001f) return true;

        if (Physics.SphereCast(eye, sightRadius, dir.normalized, out RaycastHit hit, dir.magnitude,
                       obstacleMask, QueryTriggerInteraction.Ignore))
        {
            return hit.collider.GetComponentInParent<Interest>() == it;
        }
        return true;
    }

    // ---------- 범위 원 ----------
    void CreateRing()
    {
        GameObject go = new GameObject(name + "_SensorRing");
        ring = go.AddComponent<LineRenderer>();
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = RingPoints;
        ring.widthMultiplier = 0.04f;
        ring.material = ringMaterial;
    }

    void UpdateRing()
    {
        Vector3 c = transform.position;
        for (int i = 0; i < RingPoints; i++)
        {
            float a = i * Mathf.PI * 2f / RingPoints;
            ring.SetPosition(i, new Vector3(c.x + Mathf.Cos(a) * radius, 0.03f, c.z + Mathf.Sin(a) * radius));
        }
    }

    public void SetRingVisible(bool visible) { ring.enabled = visible; }
}