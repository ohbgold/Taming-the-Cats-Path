using System.Collections.Generic;
using UnityEngine;

// 옮길 수 있는 가구 위에 아이콘을 띄움 (배치 중에만)
public class FurnitureMarkers : MonoBehaviour
{
    public Sprite icon;               // icon_move
    public float size = 0.2f;         // 아이콘 크기
    public float gap = 0.35f;         // 가구 윗면에서 띄우는 높이
    public float bob = 0.08f;         // 위아래 흔들림

    class Marker { public Furniture f; public Collider col; public Transform t; public float offset; }
    readonly List<Marker> markers = new List<Marker>();

    StageManager stage;
    PlayerInteractor player;
    Camera cam;

    void Start()
    {
        stage = FindFirstObjectByType<StageManager>();
        player = FindFirstObjectByType<PlayerInteractor>();
        cam = Camera.main;
        if (stage == null) { enabled = false; return; }   // 복도 등 스테이지가 아닌 씬

        foreach (var f in FindObjectsByType<Furniture>(FindObjectsSortMode.None))
        {
            if (f.isFixed) continue;

            var go = new GameObject(f.name + "_Marker");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = icon;
            sr.sortingOrder = 5;

            markers.Add(new Marker
            {
                f = f,
                col = f.GetComponent<Collider>(),
                t = go.transform,
                offset = Random.value * 6f      // 아이콘마다 흔들림 타이밍을 다르게
            });
        }
    }

    void LateUpdate()
    {
        bool show = stage.CurrentPhase == StageManager.Phase.Planning
                    && stage.CanMove
                    && (player == null || !player.IsCarrying);

        foreach (var m in markers)
        {
            if (m.t.gameObject.activeSelf != show) m.t.gameObject.SetActive(show);
            if (!show || m.col == null) continue;

            Bounds b = m.col.bounds;
            float y = b.max.y + gap + Mathf.Sin(Time.time * 3f + m.offset) * bob;
            m.t.position = new Vector3(b.center.x, y, b.center.z);
            m.t.rotation = cam.transform.rotation;           // 카메라를 바라보게
            m.t.localScale = Vector3.one * size;
        }
    }

    void OnDestroy()
    {
        foreach (var m in markers) if (m.t != null) Destroy(m.t.gameObject);
    }
}