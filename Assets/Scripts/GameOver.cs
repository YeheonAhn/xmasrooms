using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 잡히는 즉시 게임 오버: 씬의 모든 경비를 자동으로 찾아 연결한다 (GuardAI 수정 불필요)
// 사용법: 씬에 빈 오브젝트를 만들어 붙이고, Inspector에서 패널과 문구를 연결한다
public class GameOver : MonoBehaviour
{
    [Header("엔딩 씬 (비우면 아래 패널을 띄움)")]
    public string endingSceneName = "";

    [Header("게임 오버 패널")]
    public GameObject gameOverPanel;       // 처음엔 꺼 둔다 (스크립트가 자동으로 끔)
    public TMPro.TMP_Text messageText;
    public string caughtMessage = "경비에게 잡혔다";

    [Header("게임 오버 때 끌 컴포넌트 (플레이어 이동·마우스 시점 스크립트)")]
    public Behaviour[] disableOnGameOver;

    [Header("게임 오버 때 시간 정지 (경비·타이머 모두 멈춤)")]
    public bool freezeTime = true;

    bool over;

    void Start()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        // 씬에 있는 모든 경비의 On Caught Player 이벤트에 자동 연결
        foreach (GuardAI guard in FindObjectsByType<GuardAI>(FindObjectsSortMode.None))
            guard.onCaughtPlayer.AddListener(OnCaught);
    }

    void OnCaught()
    {
        Show(caughtMessage);
    }

    // 다른 엔딩(시간 초과, 탈출 성공)도 이 함수로 띄울 수 있다
    // 예: FindAnyObjectByType<GameOver>().Show("시간 초과");
    public void Show(string message)
    {
        if (over) return;   // 여러 경비가 동시에 잡아도 한 번만
        over = true;

        // 엔딩 씬이 지정되어 있으면 바로 이동
        if (!string.IsNullOrEmpty(endingSceneName))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(endingSceneName);
            return;
        }

        foreach (Behaviour b in disableOnGameOver)
            if (b != null) b.enabled = false;

        if (messageText != null) messageText.text = message + "\n\nR:   RePlay  \n\nESC:  End";
        if (gameOverPanel != null) gameOverPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (freezeTime) Time.timeScale = 0f;
    }

    void Update()
    {
        if (!over) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.rKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;   // 시간 정지를 풀고 다시 시작
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        else if (kb.escapeKey.wasPressedThisFrame)
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}