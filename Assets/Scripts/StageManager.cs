using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.SceneManagement;

// 스테이지 진행 관리: 배치 → 실행 → 결과 (경주 규칙)
public class StageManager : MonoBehaviour
{
    public enum Phase { Planning, Running, Result }

    [Header("캐릭터 (PathChecker가 붙은 오브젝트)")]
    public PathChecker robot;
    public PathChecker cat;

    [Header("플레이어")]
    public PlayerMover playerMover;
    public PlayerInteractor playerInteractor;

    [Header("이동 제한")]
    public int moveLimit = 3;
    public int parMoves = 2;
    public NavMeshRebaker rebaker;

    [Header("씬")]
    public string stageId = "Stage1";
    public string hubScene = "Hub";

    [Header("UI")]
    public TMP_Text statusText;
    public TMP_Text movesText;

    [Header("판정")]
    public float maxRunTime = 15f;

    public Phase CurrentPhase { get; private set; }
    public bool CanMove => movesUsed < moveLimit;
    public int MovesUsed => movesUsed;

    CharacterBrain robotBrain, catBrain;
    Vector3 robotStartPos, catStartPos;
    Quaternion robotStartRot, catStartRot;
    float runTimer;
    int movesUsed;
    string notice;
    float noticeTimer;

    void OnEnable() { Furniture.OnFurnitureMoved += OnFurnitureMoved; }
    void OnDisable() { Furniture.OnFurnitureMoved -= OnFurnitureMoved; }
    void OnFurnitureMoved() { movesUsed++; }

    void Start()
    {
        robotBrain = robot.GetComponent<CharacterBrain>();
        catBrain = cat.GetComponent<CharacterBrain>();

        robotStartPos = robot.transform.position; robotStartRot = robot.transform.rotation;
        catStartPos = cat.transform.position; catStartRot = cat.transform.rotation;

        EnterPlanning();
    }

    void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame) { GoToHub(); return; }
        Keyboard kb = Keyboard.current;
        bool spacePressed = kb != null && kb.spaceKey.wasPressedThisFrame;
        bool resetPressed = kb != null && kb.backspaceKey.wasPressedThisFrame;

        if (noticeTimer > 0f) noticeTimer -= Time.deltaTime;
        if (movesText != null) movesText.text = $"MOVES  {movesUsed} / {moveLimit}\nTARGET  {parMoves}";

        switch (CurrentPhase)
        {
            case Phase.Planning:
                UpdatePrediction();
                if (spacePressed) TryStartRun();
                else if (resetPressed && !playerInteractor.IsCarrying) ResetLayout();
                break;

            case Phase.Running:
                UpdateRun();
                break;

            case Phase.Result:
                if (spacePressed) ResetLayout();
                break;
        }
    }

    // ---------- 예측 (배치 단계) ----------
    void UpdatePrediction()
    {
        float rEta = robot.ETA;
        float cEta = cat.ETA;
        bool robotWins = robot.CanReach && rEta <= cEta;   // 동시면 로봇 승리

        robot.raceWinning = robotWins;   // 선 색: 로봇이 이기면 초록
        cat.raceWinning = robotWins;

        string result;
        if (!robot.CanReach) result = "Robot is BLOCKED";
        else if (!cat.CanReach) result = "ROBOT WINS (cat blocked)";
        else if (robotWins) result = $"ROBOT WINS by {cEta - rEta:0.0}s";
        else result = $"CAT WINS by {rEta - cEta:0.0}s";

        statusText.text = noticeTimer > 0f ? notice : "";

        // 들를 예정인 미끼 표시
        foreach (Interest it in Interest.All) if (it != null) it.SetPlanned(false);
        foreach (var s in robot.Plan) if (s.interest != null) s.interest.SetPlanned(true);
        foreach (var s in cat.Plan) if (s.interest != null) s.interest.SetPlanned(true);
    }

    string Fmt(float t) => float.IsInfinity(t) ? "--" : $"{t:0.0}s";

    void GoToHub()
    {
        GameProgress.lastStage = stageId;
        SceneManager.LoadScene(hubScene);
    }

    public void ShowNotice(string message)
    {
        notice = message;
        noticeTimer = 2f;
    }

    // ---------- 단계 전환 ----------
    void EnterPlanning()
    {
        robotBrain.ResetTo(robotStartPos, robotStartRot);
        catBrain.ResetTo(catStartPos, catStartRot);
        foreach (Interest it in Interest.All)        // 청소된 먼지 되살리기, 들른 기록 지우기
            if (it != null) it.ResetState();
        playerMover.enabled = true;
        playerInteractor.enabled = true;
        CurrentPhase = Phase.Planning;
        robot.frozen = false;
        cat.frozen = false;
    }

    void ResetLayout()
    {
        foreach (Furniture f in Furniture.All) f.ResetToStart();
        movesUsed = 0;
        if (rebaker != null) rebaker.Rebake();
        EnterPlanning();
        ShowNotice("Layout reset!");
    }

    void TryStartRun()
    {
        if (playerInteractor.IsCarrying)
        {
            ShowNotice("Put the furniture down first!");
            return;
        }
        playerMover.enabled = false;
        playerInteractor.enabled = false;

        robotBrain.StartRun();
        catBrain.StartRun();
        robot.frozen = true;
        cat.frozen = true;

        runTimer = 0f;
        CurrentPhase = Phase.Running;
    }

    // ---------- 실행 (경주 판정) ----------
    void UpdateRun()
    {
        statusText.text = $"실행 중  {runTimer:0.0}초";

        runTimer += Time.deltaTime;
        statusText.text = "";   // 실행 중엔 말풍선이 상태를 보여줌

        // 로봇을 먼저 검사 → 같은 프레임에 둘 다 도착하면 로봇 승리
        if (robotBrain.CurrentState == CharacterBrain.State.Arrived)
        {
            catBrain.Halt();   // 충전음에 놀라 멈춤
            ShowResult(true, "로봇이 먼저 충전했어요! 고양이가 놀라 숨었어요.");
            return;
        }
        if (catBrain.CurrentState == CharacterBrain.State.Arrived)
        {
            robotBrain.Halt();
            ShowResult(false, "고양이가 케이크를 가져갔어요!");
            return;
        }

        // 둘 다 멈췄거나 시간 초과 → 로봇이 도착 못함
        if ((robotBrain.IsFinished && catBrain.IsFinished) || runTimer > maxRunTime)
        {
            ShowResult(false, "로봇이 충전기에 가지 못했어요.");
        }
    }

    void ShowResult(bool success, string reason)
    {
        if (success)
        {
            int stars = movesUsed <= parMoves ? 3 : movesUsed <= parMoves + 1 ? 2 : 1;
            GameProgress.SaveStars(stageId, stars);
            string starText = new string('★', stars) + new string('☆', 3 - stars);
            statusText.text = $"클리어!  {starText}\n{reason}\n[Space] 다시 하기   [Esc] 복도로";
        }
        else
        {
            statusText.text = $"실패\n{reason}\n[Space] 처음부터   [Esc] 복도로";
        }
        CurrentPhase = Phase.Result;
    }
}