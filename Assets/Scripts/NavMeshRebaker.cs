using UnityEngine;
using Unity.AI.Navigation;   // NavMeshSurface가 들어 있는 패키지

// 가구가 놓일 때마다 고양이용·로봇용 NavMesh를 다시 굽기
public class NavMeshRebaker : MonoBehaviour
{
    public NavMeshSurface[] surfaces;   // NavMesh_Cat, NavMesh_Robot

    void OnEnable() { Furniture.OnAnyFurniturePlaced += Rebake; }
    void OnDisable() { Furniture.OnAnyFurniturePlaced -= Rebake; }

    public void Rebake()
    {
        foreach (NavMeshSurface s in surfaces)
            s.BuildNavMesh();   // 그 자리에서 바로 새로 굽기 (방이 작아서 순간이면 끝)
        Debug.Log("NavMesh rebaked");
    }
}