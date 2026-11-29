using UnityEngine;

// 경비 머리 위 「?」·「!」 빌보드: 상태에 맞는 마크를 켜고, 매 프레임 카메라 쪽으로 돌린다
public class GuardMark : MonoBehaviour
{
    public GuardAI guard;               // 비우면 부모에서 찾는다
    public GameObject questionMark;     // 의심·수색 중에 표시
    public GameObject exclamationMark;  // 추적 중에 표시

    Camera cam;

    void Start()
    {
        cam = Camera.main;
        if (guard == null) guard = GetComponentInParent<GuardAI>();
    }

    void LateUpdate()
    {
        if (guard != null)
        {
            bool alert = guard.State == GuardState.Chase;
            bool suspicious = guard.State == GuardState.Suspicious || guard.State == GuardState.Search;
            if (questionMark != null) questionMark.SetActive(suspicious);
            if (exclamationMark != null) exclamationMark.SetActive(alert);
        }

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        // 빌보드: 카메라 → 마크 방향을 정면으로 삼는다 (Quad·TextMeshPro 모두 카메라에서 읽히는 방향)
        Vector3 dir = transform.position - cam.transform.position;
        if (dir.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
    }
}