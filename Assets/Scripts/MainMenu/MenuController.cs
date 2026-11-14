using System.Collections;
using UnityEngine;
using Michsky.LSS;
#if UNITY_ADDRESSABLES || ADDRESSABLES
using UnityEngine.AddressableAssets;
#endif

public class MenuController : MonoBehaviour
{
    [Header("Target Scenes")]
    public string sceneQuiz         = "Quiz";
    public string sceneNhapTen      = "NhapTen";
    public string sceneCauTaoMayBay = "CauTaoMayBay";

    [Header("Canvas Groups")]
    [SerializeField] private CanvasGroup menuGroup;
    [SerializeField] private CanvasGroup nhanDangGroup;
    [SerializeField] private CanvasGroup capDoGroup;

    [Header("LSS Manager")]
    [SerializeField] private LoadingScreenManager lssManager;

    [Tooltip("Ép TimeScale về 1 trước khi chuyển scene.")]
    [SerializeField] private bool forceTimeScaleTo1 = true;

    [Tooltip("Số frame nhường để UI kịp ẩn trước khi LSS hiện.")]
    [Range(1, 4)]
    [SerializeField] private int framesToWaitBeforeLoad = 2;

    [SerializeField] private ThreadPriority backgroundLoadingPriority = ThreadPriority.High;

    private bool _isLoading;
    private bool _pendingQuiz;

    private void Start()
    {
        Application.backgroundLoadingPriority = backgroundLoadingPriority;

#if UNITY_ADDRESSABLES || ADDRESSABLES
        // Khởi tạo catalog Addressables ngay ở menu (idempotent) để câu đầu của Quiz/NhapTen không phải chờ.
        // AddressablePrewarm.cs làm đúng việc này nhưng không được gắn vào scene/prefab nào.
        Addressables.InitializeAsync();
#endif

        if (lssManager != null)
            SceneTransitionLoader.Prewarm(lssManager.prefabHelper);

        ShowMenu();
    }

    // ── UI groups ───────────────────────────────────────────────────────────────

    private static void SetGroup(CanvasGroup g, bool on)
    {
        if (g == null) return;
        g.alpha          = on ? 1f : 0f;
        g.interactable   = on;
        g.blocksRaycasts = on;
    }

    private static void SetGroupInput(CanvasGroup g, bool enabled)
    {
        if (g == null) return;
        g.interactable = enabled;
        g.blocksRaycasts = enabled;
    }

    public void ShowMenu()           { SetGroup(menuGroup, true);  SetGroup(nhanDangGroup, false); SetGroup(capDoGroup, false); }
    public void ShowNhanDangMayBay() { SetGroup(menuGroup, false); SetGroup(nhanDangGroup, true);  SetGroup(capDoGroup, false); }
    public void ShowCapDo()          { SetGroup(menuGroup, false); SetGroup(nhanDangGroup, false); SetGroup(capDoGroup, true);  }

    public void OnClick_NhanDangMayBay()     => ShowNhanDangMayBay();
    public void OnClick_Back()               => ShowMenu();
    public void OnClick_NhanDangTracNghiem() { _pendingQuiz = true;  ShowCapDo(); }
    public void OnClick_NhanDangTenGoi()     { _pendingQuiz = false; ShowCapDo(); }
    public void OnClick_BackFromCapDo()      => ShowNhanDangMayBay();

    public void OnDifficulty_De()  => StartWithDifficulty(GameDifficulty.Level.Easy,   false);
    public void OnDifficulty_Vua() => StartWithDifficulty(GameDifficulty.Level.Medium, false);
    public void OnDifficulty_Kho() => StartWithDifficulty(GameDifficulty.Level.Hard,   false);
    /// <summary>Luyện tập: góc nhìn/khoảng cách như mức Dễ, không tính giờ, sai thì dừng để xem đáp án.</summary>
    public void OnDifficulty_LuyenTap() => StartWithDifficulty(GameDifficulty.Level.Easy, true);

    private void StartWithDifficulty(GameDifficulty.Level level, bool practice)
    {
        GameDifficulty.Current = level;
        GameDifficulty.Practice = practice;
        if (_pendingQuiz) GoQuiz(); else GoNhapTen();
    }

    public void OnClick_Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void GoQuiz()         => Load(sceneQuiz);
    public void GoNhapTen()      => Load(sceneNhapTen);
    public void GoCauTaoMayBay() => Load(sceneCauTaoMayBay);

    // ── Loading ─────────────────────────────────────────────────────────────────

    private void Load(string sceneName)
    {
        if (_isLoading) return;
        _isLoading = true;

        SetGroupInput(menuGroup,     false);
        SetGroupInput(nhanDangGroup, false);
        SetGroupInput(capDoGroup,    false);

        if (forceTimeScaleTo1) Time.timeScale = 1f;

        string prefabName = (lssManager != null) ? lssManager.prefabHelper : SceneTransitionLoader.DefaultLoadingScreenPrefab;
        SceneTransitionLoader.Load(sceneName, prefabName);
    }
}
