using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

// 경비 상태: 순찰 → 의심 → 추적 → 수색 → 복귀
public enum GuardState { Patrol, Suspicious, Chase, Search, Return }

// 경비 AI 본체: FSM + 순찰 + 시야 판정(내적·광선) + 직접 추적 + 수색 + 잡힘 판정(구/구)
[RequireComponent(typeof(NavMeshAgent))]
public class GuardAI : MonoBehaviour
{
    [Header("순찰 (Patrolling)")]
    public Transform[] waypoints;
    public float waitAtWaypoint = 1.5f;   // 웨이포인트에서 멈춰 있는 시간
    public float patrolSpeed = 2f;

    [Header("시야 (내적 + 광선)")]
    public Transform eye;                  // 경비 눈 위치 (비우면 경비 자신)
    public float viewDistance = 10f;
    [Range(10f, 170f)] public float viewAngle = 90f;
    public float playerTargetHeight = 1.0f; // 플레이어 pivot에서 위로 얼마나 올린 지점을 볼지
    public LayerMask obstacleMask = ~0;     // 시야를 가리는 레이어 (벽, 상자 등 + Player)

    [Header("의심 → 추적")]
    public float suspicionTime = 0.8f;     // 이 시간만큼 계속 보이면 추적 시작
    public float chaseSpeed = 4.5f;
    public float loseSightTime = 2f;       // 이 시간 동안 안 보이면 놓친 것으로 판단
    public float repathInterval = 0.2f;    // 추적 목표 갱신 간격

    [Header("수색")]
    public float searchDuration = 6f;
    public float searchRadius = 3f;

    [Header("잡힘 판정 (구/구 충돌)")]
    public float guardRadius = 0.5f;
    public float playerRadius = 0.4f;
    public UnityEvent onCaughtPlayer;      // Inspector에서 GameManager.Lose 연결

    [Header("애니메이션 (선택)")]
    public Animator animator;
    public string speedParam = "Speed";

    public GuardState State { get; private set; }

    NavMeshAgent agent;
    Transform player;
    int waypointIndex;
    float waitTimer, suspicion, unseenTimer, searchTimer, repathTimer;
    Vector3 lastSeenPosition, homePosition;
    bool caught;

    bool HasWaypoints => waypoints != null && waypoints.Length > 0;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (eye == null) eye = transform;
        homePosition = transform.position;

        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        else Debug.LogWarning($"{name}: 'Player' 태그가 붙은 오브젝트가 없습니다.");
    }

    void Start()
    {
        ChangeState(GuardState.Patrol);
    }

    void Update()
    {
        if (caught || player == null) return;

        bool sees = CanSeePlayer();

        switch (State)
        {
            case GuardState.Patrol: UpdatePatrol(sees); break;
            case GuardState.Suspicious: UpdateSuspicious(sees); break;
            case GuardState.Chase: UpdateChase(sees); break;
            case GuardState.Search: UpdateSearch(sees); break;
            case GuardState.Return: UpdateReturn(sees); break;
        }

        CheckCatch();

        if (animator != null) animator.SetFloat(speedParam, agent.velocity.magnitude);
    }

    // ---------- 상태 전환 ----------
    void ChangeState(GuardState next)
    {
        State = next;

        Debug.Log($"{name}: {next}");   //디버그용도

        agent.isStopped = false;

        switch (next)
        {
            case GuardState.Patrol:
                agent.speed = patrolSpeed;
                waitTimer = 0f;
                if (HasWaypoints) agent.SetDestination(waypoints[waypointIndex].position);
                break;

            case GuardState.Suspicious:
                agent.isStopped = true;   // 멈춰서 플레이어 쪽을 본다
                suspicion = 0f;
                break;

            case GuardState.Chase:
                agent.speed = chaseSpeed;
                unseenTimer = 0f;
                repathTimer = 0f;
                lastSeenPosition = player.position;
                break;

            case GuardState.Search:
                agent.speed = patrolSpeed;
                searchTimer = 0f;
                agent.SetDestination(lastSeenPosition);   // 마지막 목격 지점으로
                break;

            case GuardState.Return:
                agent.speed = patrolSpeed;
                agent.SetDestination(HasWaypoints ? waypoints[waypointIndex].position : homePosition);
                break;
        }
    }

    // ---------- 상태별 동작 ----------
    void UpdatePatrol(bool sees)
    {
        if (sees) { ChangeState(GuardState.Suspicious); return; }
        if (!HasWaypoints) return;

        if (Arrived())
        {
            waitTimer += Time.deltaTime;
            if (waitTimer >= waitAtWaypoint)
            {
                waitTimer = 0f;
                waypointIndex = (waypointIndex + 1) % waypoints.Length;   // 정해진 순서 반복
                agent.SetDestination(waypoints[waypointIndex].position);
            }
        }
    }

    void UpdateSuspicious(bool sees)
    {
        FaceTowards(player.position);
        suspicion += sees ? Time.deltaTime : -Time.deltaTime;

        if (suspicion >= suspicionTime) ChangeState(GuardState.Chase);
        else if (suspicion <= 0f) ChangeState(GuardState.Return);
    }

    void UpdateChase(bool sees)
    {
        if (sees)
        {
            lastSeenPosition = player.position;
            unseenTimer = 0f;
        }
        else
        {
            unseenTimer += Time.deltaTime;
            if (unseenTimer >= loseSightTime) { ChangeState(GuardState.Search); return; }
        }

        // 예측 없이 플레이어의 현재 위치를 직접 쫓는다
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            agent.SetDestination(player.position);
        }
    }

    void UpdateSearch(bool sees)
    {
        if (sees) { ChangeState(GuardState.Chase); return; }

        searchTimer += Time.deltaTime;
        if (searchTimer >= searchDuration) { ChangeState(GuardState.Return); return; }

        // 목격 지점 주변을 무작위로 돌아본다
        if (Arrived()) agent.SetDestination(RandomPointNear(lastSeenPosition, searchRadius));
    }

    void UpdateReturn(bool sees)
    {
        if (sees) { ChangeState(GuardState.Suspicious); return; }
        if (Arrived()) ChangeState(GuardState.Patrol);
    }

    // ---------- 시야 판정: 거리 + 내적 + 광선 ----------
    public bool CanSeePlayer()
    {
        if (player == null) return false;

        Vector3 eyePos = eye.position;
        Vector3 target = player.position + Vector3.up * playerTargetHeight;
        Vector3 toPlayer = target - eyePos;

        // 높이 차를 무시하기 위해 y를 0으로 둔 수평 벡터로 판정
        Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);

        // 1) 거리: 제곱끼리 비교해서 제곱근을 피한다
        if (flat.sqrMagnitude > viewDistance * viewDistance) return false;

        // 2) 시야각: dot(정면, 플레이어 방향) >= cos(시야각/2)
        Vector3 forward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
        float cosHalf = Mathf.Cos(viewAngle * 0.5f * Mathf.Deg2Rad);
        if (Vector3.Dot(forward, flat.normalized) < cosHalf) return false;

        // 3) 가림: 눈 높이에서 플레이어 쪽으로 광선, 먼저 맞은 게 플레이어가 아니면 가려진 것
        if (Physics.Raycast(eyePos, toPlayer.normalized, out RaycastHit hit, toPlayer.magnitude,
                            obstacleMask, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(player)) return false;
        }
        return true;
    }

    // ---------- 잡힘 판정: 구/구 ----------
    void CheckCatch()
    {
        Vector3 a = transform.position;
        Vector3 b = player.position;
        b.y = a.y;   // 두 구의 중심을 같은 높이로 맞춘다 (pivot 높이가 달라도 판정되도록)

        if (SphereOverlap(a, guardRadius, b, playerRadius))
        {
            caught = true;
            agent.isStopped = true;
            onCaughtPlayer?.Invoke();
        }
    }

    // 중심 거리의 제곱 <= (r1 + r2)^2 이면 겹침 (B가 공용 함수를 만들면 그걸로 바꿔도 됨)
    static bool SphereOverlap(Vector3 c1, float r1, Vector3 c2, float r2)
    {
        float r = r1 + r2;
        return (c1 - c2).sqrMagnitude <= r * r;
    }

    // ---------- 보조 함수 ----------
    bool Arrived()
    {
        return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f;
    }

    void FaceTowards(Vector3 target)
    {
        Vector3 d = target - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 360f * Time.deltaTime);
    }

    Vector3 RandomPointNear(Vector3 center, float radius)
    {
        for (int i = 0; i < 5; i++)
        {
            Vector2 c = Random.insideUnitCircle * radius;
            Vector3 p = center + new Vector3(c.x, 0f, c.y);
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) return hit.position;
        }
        return center;
    }

    // Scene 뷰 디버그: 경비를 선택하면 시야 경계선과 잡힘 반경이 보인다
    void OnDrawGizmosSelected()
    {
        Transform e = eye != null ? eye : transform;
        Vector3 f = transform.forward; f.y = 0f; f.Normalize();
        Vector3 left = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * f;
        Vector3 right = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * f;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(e.position, e.position + left * viewDistance);
        Gizmos.DrawLine(e.position, e.position + right * viewDistance);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, guardRadius);

        if (Application.isPlaying && (State == GuardState.Chase || State == GuardState.Search))
            Gizmos.DrawSphere(lastSeenPosition, 0.2f);
    }
}