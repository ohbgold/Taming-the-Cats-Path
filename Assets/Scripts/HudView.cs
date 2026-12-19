using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 상단 HUD: 아이콘 + 숫자. 값이 바뀌면 톡 튀어서 "내 행동으로 바뀌었다"를 보여줌
public class HudView : MonoBehaviour
{
    [Header("연결")]
    public StageManager stage;
    public PathChecker robot;
    public PathChecker cat;

    [Header("이동 횟수 칩")]
    public RectTransform movesChip;
    public TMP_Text movesText;
    public Image movesBg;

    [Header("목표 칩")]
    public TMP_Text parText;

    [Header("로봇 / 고양이 칩")]
    public RectTransform robotChip;
    public TMP_Text robotText;
    public Image robotBg;
    public RectTransform catChip;
    public TMP_Text catText;
    public Image catBg;

    [Header("예측 배지")]
    public RectTransform badge;
    public TMP_Text badgeText;
    public Image badgeBg;

    [Header("안내 패널")]
    public GameObject statusPanel;
    public TMP_Text statusText;

    [Header("색")]
    public Color chipColor = new Color(1f, 1f, 1f, 0.92f);
    public Color goodColor = new Color(0.40f, 0.78f, 0.52f);
    public Color warnColor = new Color(1f, 0.75f, 0.35f);
    public Color badColor = new Color(0.93f, 0.42f, 0.42f);
    public Color leadColor = new Color(1f, 0.93f, 0.55f);

    int lastMoves = -1;
    string lastRobot, lastCat;
    bool? lastWin;

    void Update()
    {
        UpdateMoves();
        UpdateEta();
        UpdateBadge();
        UpdateStatusPanel();
    }

    // 이동 횟수: 남은 횟수에 따라 색 변화
    void UpdateMoves()
    {
        int used = stage.MovesUsed;
        int left = stage.moveLimit - used;
        movesText.text = $"{used} / {stage.moveLimit}";
        movesBg.color = left <= 0 ? badColor : left == 1 ? warnColor : chipColor;
        if (used != lastMoves) { if (lastMoves >= 0) Pop(movesChip); lastMoves = used; }

        parText.text = $"목표 {stage.parMoves}";
    }

    // 예상 도착 시간 + 앞서는 쪽 강조
    void UpdateEta()
    {
        string r = Fmt(robot.ETA), c = Fmt(cat.ETA);
        robotText.text = r;
        catText.text = c;
        if (r != lastRobot) { if (lastRobot != null) Pop(robotChip); lastRobot = r; }
        if (c != lastCat) { if (lastCat != null) Pop(catChip); lastCat = c; }

        bool robotWins = RobotWins();
        robotBg.color = robotWins ? leadColor : chipColor;
        catBg.color = robotWins ? chipColor : leadColor;
    }

    // 가운데 예측 배지
    void UpdateBadge()
    {
        bool robotWins = RobotWins();
        if (!robot.CanReach) badgeText.text = "로봇이 갇혔어요!";
        else if (!cat.CanReach) badgeText.text = "로봇 승리 예상 (고양이 차단)";
        else if (robotWins) badgeText.text = $"로봇 승리 예상  +{cat.ETA - robot.ETA:0.0}초";
        else badgeText.text = $"고양이 승리 예상  -{robot.ETA - cat.ETA:0.0}초";
        badgeBg.color = robotWins ? goodColor : badColor;
        if (lastWin != robotWins) { if (lastWin.HasValue) Pop(badge, 1.3f); lastWin = robotWins; }
    }

    // 안내·결과 문구가 있을 때만 검은 패널 표시 (매 프레임 검사)
    void UpdateStatusPanel()
    {
        if (statusPanel == null || statusText == null) return;
        bool show = !string.IsNullOrEmpty(statusText.text);
        if (statusPanel.activeSelf != show) statusPanel.SetActive(show);
    }

    bool RobotWins() => robot.CanReach && robot.ETA <= cat.ETA;

    string Fmt(float t) => float.IsInfinity(t) ? "막힘" : $"{t:0.0}초";

    void Pop(RectTransform rt, float scale = 1.2f)
    {
        if (rt != null) StartCoroutine(PopRoutine(rt, scale));
    }

    // 0.25초 동안 커졌다가 원래 크기로
    IEnumerator PopRoutine(RectTransform rt, float scale)
    {
        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f + (scale - 1f) * Mathf.Sin(Mathf.Clamp01(t / 0.25f) * Mathf.PI);
            rt.localScale = Vector3.one * k;
            yield return null;
        }
        rt.localScale = Vector3.one;
    }
}