using System;
using System.Collections.Generic;
using UnityEngine;

// 가구 하나의 상태(들림/놓임)를 관리
public class Furniture : MonoBehaviour
{
    public static event Action OnAnyFurniturePlaced;  // 놓일 때마다 → NavMesh 다시 굽기
    public static event Action OnFurnitureMoved;      // 자리가 실제로 바뀌었을 때만 → 이동 횟수 차감
    public static readonly List<Furniture> All = new List<Furniture>(); // 씬의 모든 가구 (리셋용)

    [Tooltip("체크하면 고정 가구: 집을 수 없음")]
    public bool isFixed = false;

    public bool IsCarried { get; private set; }

    Collider col;
    Renderer rend;
    float groundY;
    int originalLayer;
    int carriedLayer;
    Vector3 startPos; Quaternion startRot;  // 스테이지 처음 배치 (리셋용)
    Vector3 pickPos; Quaternion pickRot;   // 집기 직전 배치 (이동했는지 판정용)

    void Awake()
    {
        col = GetComponent<Collider>();
        rend = GetComponentInChildren<Renderer>();
        groundY = transform.position.y;
        originalLayer = gameObject.layer;
        carriedLayer = LayerMask.NameToLayer("Actor");
        startPos = transform.position;
        startRot = transform.rotation;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void PickUp()
    {
        pickPos = transform.position;
        pickRot = transform.rotation;
        IsCarried = true;
        col.enabled = false;
        SetLayerRecursive(carriedLayer);
    }

    public void SetCarriedPose(Vector3 groundPos, Quaternion rot, float lift)
    {
        transform.SetPositionAndRotation(
            new Vector3(groundPos.x, groundY + lift, groundPos.z), rot);
    }

    // 지금 떠 있는 자리 바로 아래에 놓을 수 있는지 검사 (충돌체 크기 기준)
    public bool CanPlace(float lift)
    {
        col.enabled = true;              // 들고 있는 동안 꺼둔 충돌체를 잠깐 켜서 크기 측정
        Physics.SyncTransforms();
        Bounds b = col.bounds;
        col.enabled = false;

        Vector3 center = b.center - Vector3.up * lift;
        Vector3 half = b.extents * 0.9f;

        Collider[] hits = Physics.OverlapBox(center, half, Quaternion.identity,
                                             ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider h in hits)
        {
            if (h == col) continue;                  // 자기 자신은 무시
            if (h.bounds.size.y < 0.01f) continue;   // 납작한 바닥은 무시
            Debug.Log($"Can't place: blocked by {h.name}");
            return false;
        }
        return true;
    }

    public void Place()
    {
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, groundY, p.z);
        col.enabled = true;
        SetLayerRecursive(originalLayer);
        IsCarried = false;

        // 위치나 회전이 바뀌었는지 확인
        bool moved = (transform.position - pickPos).sqrMagnitude > 0.01f
                     || Quaternion.Angle(transform.rotation, pickRot) > 1f;

        OnAnyFurniturePlaced?.Invoke();
        if (moved) OnFurnitureMoved?.Invoke();
    }

    // 처음 배치로 되돌리기
    public void ResetToStart()
    {
        transform.SetPositionAndRotation(startPos, startRot);
        col.enabled = true;
        SetLayerRecursive(originalLayer);
        IsCarried = false;
    }

    void SetLayerRecursive(int layer)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = layer;
    }
}