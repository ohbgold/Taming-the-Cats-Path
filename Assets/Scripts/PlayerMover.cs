using UnityEngine;
using UnityEngine.InputSystem;   // 새 Input System으로 키보드 읽기

// 이 스크립트를 붙이면 CharacterController가 없을 때 자동으로 추가됨
[RequireComponent(typeof(CharacterController))]
public class PlayerMover : MonoBehaviour
{
    [Header("이동 속도")]
    public float walkSpeed = 3f;      // 걷기 최고 속도
    public float runSpeed = 5.5f;     // 달리기(Shift) 최고 속도

    [Header("가속 / 감속")]
    public float acceleration = 12f;  // 키를 누를 때 빨라지는 정도
    public float deceleration = 16f;  // 키를 뗄 때 멈추는 정도

    [Header("회전")]
    public float turnSpeed = 720f;    // 초당 최대 회전 각도

    [Header("중력")]
    public float gravity = -20f;

    [Header("참조")]
    public Transform cameraTransform; // 비워두면 Main Camera 자동 사용

    CharacterController controller;
    Vector3 currentVelocity;          // 현재 수평 속도 (가속을 위해 저장)
    float verticalVelocity;           // 중력으로 생기는 아래 방향 속도

    // 나중에 애니메이션(Blend Tree)에서 속도를 읽어갈 때 사용
    public float CurrentSpeed => currentVelocity.magnitude;
    public bool IsRunning { get; private set; }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null) cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;   // 키보드가 없으면 아무것도 안 함

        // 1) 키 입력을 방향 값으로 바꾸기 (-1 ~ 1)
        Vector2 input = Vector2.zero;
        if (kb.wKey.isPressed) input.y += 1;
        if (kb.sKey.isPressed) input.y -= 1;
        if (kb.dKey.isPressed) input.x += 1;
        if (kb.aKey.isPressed) input.x -= 1;
        input = Vector2.ClampMagnitude(input, 1f); // 대각선이 더 빨라지지 않게

        IsRunning = kb.leftShiftKey.isPressed;

        // 2) 카메라가 보는 방향 기준으로 이동 방향 계산 (높이 성분은 제거)
        Vector3 camForward = cameraTransform.forward; camForward.y = 0; camForward.Normalize();
        Vector3 camRight = cameraTransform.right; camRight.y = 0; camRight.Normalize();
        Vector3 moveDir = camForward * input.y + camRight * input.x;

        // 3) 가속/감속: 목표 속도까지 조금씩 다가가기
        float targetSpeed = IsRunning ? runSpeed : walkSpeed;
        Vector3 targetVelocity = moveDir * targetSpeed;
        bool hasInput = moveDir.sqrMagnitude > 0.01f;
        float rate = hasInput ? acceleration : deceleration;
        currentVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity, rate * Time.deltaTime);

        // 4) 이동 방향으로 부드럽게 회전
        if (hasInput)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        // 5) 중력 (땅에 붙어 있으면 살짝 눌러주기)
        if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        // 6) 실제 이동
        Vector3 motion = currentVelocity + Vector3.up * verticalVelocity;
        controller.Move(motion * Time.deltaTime);
    }
}