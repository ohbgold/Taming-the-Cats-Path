using UnityEngine;
using TMPro;

// 캐릭터 머리 위 말풍선: 지금 상태와 이유를 한글로 보여줌
[RequireComponent(typeof(CharacterBrain))]
public class StateBubble : MonoBehaviour
{
    [Header("설정")]
    public bool isCat;                 // 고양이면 체크
    public float height = 1.2f;        // 머리 위 높이
    public float scale = 0.35f;        // 말풍선 전체 크기
    public Sprite bubbleSprite;        // ui_pill

    [Header("색")]
    public Color bubbleColor = new Color(1f, 1f, 1f, 0.95f);
    public Color alertColor = new Color(1f, 0.75f, 0.35f, 0.95f);
    public Color textColor = new Color(0.23f, 0.23f, 0.23f);

    CharacterBrain brain;
    Camera cam;
    Transform root;
    SpriteRenderer bg;
    TextMeshPro tmp;
    string lastText = "";
    float popTimer;

    void Start()
    {
        brain = GetComponent<CharacterBrain>();
        cam = Camera.main;

        // 캐릭터 자식이 아니라 따로 만들어서 회전·크기 영향을 안 받게 함
        root = new GameObject(name + "_Bubble").transform;
        root.localScale = Vector3.one * scale;

        bg = new GameObject("Bg").AddComponent<SpriteRenderer>();
        bg.transform.SetParent(root, false);
        bg.sprite = bubbleSprite;
        bg.drawMode = SpriteDrawMode.Sliced;
        bg.color = bubbleColor;
        bg.sortingOrder = 10;

        tmp = new GameObject("Text").AddComponent<TextMeshPro>();
        tmp.transform.SetParent(root, false);
        tmp.transform.localPosition = new Vector3(0f, 0f, -0.05f);   // 배경보다 살짝 앞
        tmp.rectTransform.sizeDelta = new Vector2(20f, 2f);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.fontSize = 8f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = textColor;
        tmp.sortingOrder = 11;

        root.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        string text = GetText();
        bool show = !string.IsNullOrEmpty(text);
        if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
        if (!show) { lastText = ""; return; }

        if (text != lastText)
        {
            tmp.text = text;
            Vector2 size = tmp.GetPreferredValues(text);
            bg.size = new Vector2(size.x + 1.6f, Mathf.Max(size.y + 0.8f, 1.6f));
            bg.color = brain.CurrentState == CharacterBrain.State.Detour ? alertColor : bubbleColor;

            // 점(...)만 바뀔 때는 튀지 않게
            if (text.TrimEnd('.') != lastText.TrimEnd('.')) popTimer = 0.25f;
            lastText = text;
        }

        // 머리 위 + 카메라를 향하게
        root.position = transform.position + Vector3.up * height;
        root.rotation = cam.transform.rotation;

        float k = 1f;
        if (popTimer > 0f)
        {
            popTimer -= Time.deltaTime;
            k = 1f + 0.3f * Mathf.Sin((1f - popTimer / 0.25f) * Mathf.PI);
        }
        root.localScale = Vector3.one * scale * k;
    }

    string GetText()
    {
        Interest it = brain.CurrentInterest;
        switch (brain.CurrentState)
        {
            case CharacterBrain.State.Detour:
                if (!isCat) return "먼지 발견!";
                return it != null && it.kind == Interest.Kind.HighSpot ? "높은 곳이다!" : "어두운 곳이다!";

            case CharacterBrain.State.Busy:
                return (isCat ? "쿨쿨" : "청소 중") + Dots();

            case CharacterBrain.State.Arrived:
                return isCat ? "케이크 냠!" : "충전 완료!";

            case CharacterBrain.State.Blocked:
                return isCat ? "깜짝!" : "앗...";

            default:
                return "";   // Idle, Moving: 숨김
        }
    }

    // 1초에 3번 . → .. → ... 반복
    string Dots() => new string('.', 1 + (int)(Time.time * 3f) % 3);

    void OnDestroy()
    {
        if (root != null) Destroy(root.gameObject);
    }
}