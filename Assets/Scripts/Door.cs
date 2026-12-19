using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

// 복도의 문: 가까이 가서 E → 스테이지 씬으로. 문 위에 별 표시, 앞 스테이지를 깨야 열림
public class Door : MonoBehaviour
{
    [Header("스테이지")]
    public string sceneName = "Stage1";
    public string title = "1. 거실";
    public string requiredStage = "";      // 비우면 처음부터 열림

    [Header("연결")]
    public TMP_Text label;                 // 문 위 이름 + 별
    public GameObject prompt;              // "E 들어가기"
    public Transform spawnPoint;           // 스테이지에서 돌아오면 설 자리
    public float range = 1.5f;

    Transform player;
    bool Unlocked => string.IsNullOrEmpty(requiredStage) || GameProgress.IsCleared(requiredStage);

    void Start()
    {
        player = GameObject.FindWithTag("Player").transform;

        int s = GameProgress.GetStars(sceneName);
        label.text = Unlocked
            ? $"{title}\n{new string('★', s)}{new string('☆', 3 - s)}"
            : $"{title}\n잠김";
        if (prompt != null) prompt.SetActive(false);

        // 방금 이 문으로 나왔으면 문 앞에 세우기
        if (GameProgress.lastStage == sceneName && spawnPoint != null) Teleport(spawnPoint);
    }

    void Update()
    {
        Vector3 d = player.position - transform.position; d.y = 0f;
        bool canEnter = d.magnitude < range && Unlocked;

        if (prompt != null && prompt.activeSelf != canEnter) prompt.SetActive(canEnter);
        if (canEnter && Keyboard.current.eKey.wasPressedThisFrame) SceneManager.LoadScene(sceneName);
    }

    // CharacterController는 켜진 채로 위치를 바꾸면 무시되므로 잠깐 끄고 이동
    void Teleport(Transform p)
    {
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.SetPositionAndRotation(p.position, p.rotation);
        if (cc != null) cc.enabled = true;
    }
}