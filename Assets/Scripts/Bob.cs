using UnityEngine;

// 위아래로 둥실둥실
public class Bob : MonoBehaviour
{
    public float height = 0.08f;
    public float speed = 2f;
    Vector3 start;

    void Start() { start = transform.localPosition; }
    void Update() { transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * speed) * height; }
}