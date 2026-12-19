using UnityEngine;
using UnityEngine.InputSystem;

// 플레이어가 가구를 집고, 돌리고, 놓는 기능
public class PlayerInteractor : MonoBehaviour
{
    [Header("거리")]
    public float reach = 1.5f;
    public float placeDistance = 1.5f;

    [Header("배치")]
    public float gridSize = 0.5f;
    public float carryLift = 0.4f;

    [Header("감지 대상")]
    public LayerMask furnitureMask;

    [Header("스테이지")]
    public StageManager stage;           // 이동 횟수 확인용

    Furniture carried;
    Quaternion carriedRot;

    public bool IsCarrying => carried != null;

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        Debug.DrawRay(transform.position, transform.forward * reach, Color.red);

        if (carried == null)
        {
            if (kb.eKey.wasPressedThisFrame) TryPickUp();
        }
        else
        {
            if (kb.qKey.wasPressedThisFrame) carriedRot *= Quaternion.Euler(0, -90, 0);
            if (kb.rKey.wasPressedThisFrame) carriedRot *= Quaternion.Euler(0, 90, 0);

            carried.SetCarriedPose(GetSnappedTarget(), carriedRot, carryLift);

            if (kb.eKey.wasPressedThisFrame) TryPlace();
        }
    }

    void TryPickUp()
    {
        if (!Physics.SphereCast(transform.position, 0.3f, transform.forward,
                                out RaycastHit hit, reach, furnitureMask)) return;

        Furniture f = hit.collider.GetComponentInParent<Furniture>();
        if (f == null) return;

        if (f.isFixed)                          // 고정 가구
        {
            stage?.ShowNotice("This one is fixed!");
            return;
        }
        if (stage != null && !stage.CanMove)    // 이동 횟수 소진
        {
            stage.ShowNotice("No moves left!  [Backspace] Reset");
            return;
        }

        carried = f;
        carriedRot = f.transform.rotation;
        f.PickUp();
    }

    Vector3 GetSnappedTarget()
    {
        Vector3 p = transform.position + transform.forward * placeDistance;
        p.x = Mathf.Round(p.x / gridSize) * gridSize;
        p.z = Mathf.Round(p.z / gridSize) * gridSize;
        return p;
    }

    void TryPlace()
    {
        if (carried.CanPlace(carryLift))
        {
            carried.Place();
            carried = null;
        }
        else
        {
            stage?.ShowNotice("Can't place here!");
        }
    }
}