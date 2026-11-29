using UnityEngine;

// 바닥에 그리는 경비 시야 부채꼴: 매 프레임 메시를 코드로 만들고, 벽에 닿는 곳에서 잘라 낸다
// 이 오브젝트는 경비의 자식으로 두고 위치·회전 0, 크기 1로 둔다
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class VisionCone : MonoBehaviour
{
    public GuardAI guard;                    // 비우면 부모에서 찾는다 (시야각·거리를 그대로 가져온다)
    [Range(4, 64)] public int segments = 24; // 부채꼴을 나누는 삼각형 개수
    public float heightAboveFloor = 0.05f;   // 바닥과 겹쳐 깜빡이지 않도록 살짝 띄움
    public float rayHeight = 0.5f;           // 벽 판정 광선 높이
    public LayerMask wallMask = ~0;          // 벽·상자 레이어만 (Player, Guard 레이어는 빼기)
    public Color calmColor = new Color(1f, 0.85f, 0.2f, 0.25f);
    public Color alertColor = new Color(1f, 0.2f, 0.2f, 0.35f);

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP 셰이더의 색 속성

    Mesh mesh;
    Material mat;
    Vector3[] verts;
    int[] tris;

    void Awake()
    {
        if (guard == null) guard = GetComponentInParent<GuardAI>();
        mesh = new Mesh { name = "VisionCone" };
        GetComponent<MeshFilter>().mesh = mesh;
        mat = GetComponent<MeshRenderer>().material;
    }

    void LateUpdate()
    {
        if (guard == null) return;

        int count = segments + 2;   // 중심점 1개 + 호 위의 점 segments+1개
        if (verts == null || verts.Length != count)
        {
            verts = new Vector3[count];
            tris = new int[segments * 3];
            for (int i = 0; i < segments; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }
        }

        float half = guard.viewAngle * 0.5f;
        float step = guard.viewAngle / segments;
        Vector3 origin = transform.position + Vector3.up * rayHeight;

        verts[0] = new Vector3(0f, heightAboveFloor, 0f);
        for (int i = 0; i <= segments; i++)
        {
            Vector3 localDir = Quaternion.Euler(0f, -half + step * i, 0f) * Vector3.forward;
            Vector3 worldDir = transform.TransformDirection(localDir);

            float dist = guard.viewDistance;
            if (Physics.Raycast(origin, worldDir, out RaycastHit hit, dist, wallMask, QueryTriggerInteraction.Ignore))
                dist = hit.distance;   // 벽에 막힌 만큼 부채꼴을 줄인다

            verts[i + 1] = localDir * dist + Vector3.up * heightAboveFloor;
        }

        mesh.Clear();
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateBounds();

        mat.SetColor(BaseColorId, guard.State == GuardState.Chase ? alertColor : calmColor);
    }
}