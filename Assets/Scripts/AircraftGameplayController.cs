using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_ADDRESSABLES || ADDRESSABLES
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#endif
using Michsky.MUIP;

public class AircraftGameplayController : MonoBehaviour
{
    #region Inspector - Canvas Flow
    [Header("Canvas Flow")]
    [SerializeField] protected GameObject canvasStartRoot;
    [SerializeField] protected bool requireStartClick = true;
    [SerializeField] protected GameObject loadingRoot;
    [SerializeField] protected Image loadingFill;
    [SerializeField] protected TextMeshProUGUI loadingTextTMP;
    #endregion

    #region Inspector - Addressables
    [Header("Addressables")]
    [SerializeField] protected bool useAddressables = true;
    [SerializeField] protected bool addressByPrefabName = true;
    [SerializeField] protected bool tryGetAddressFromAircraftData = true;
    [SerializeField] protected bool contributeModelLoadToLoadingUI = true;
    [Tooltip("Tải sẵn mô hình của câu kế tiếp khi người chơi đang làm câu hiện tại. Tốn thêm 1 mô hình trong RAM; tắt nếu WebGL thiếu bộ nhớ.")]
    [SerializeField] protected bool prefetchNextQuestion = true;

    [Header("Loading Timeouts")]
    [SerializeField] protected float firstAircraftPreloadTimeoutSeconds = 60f;
    [SerializeField] protected float firstAircraftSpawnTimeoutSeconds = 90f;
    #endregion

    #region Inspector - Notification
    [Header("Notification Manager (Modern UI Pack)")]
    [SerializeField] protected Component notificationManagerComponent;
    [SerializeField] protected GameObject optionalNotificationObject;

    [Header("Notification UI References")]
    [SerializeField] protected TMP_Text notificationTitleTMP;
    [SerializeField] protected Image notificationIconImage;
    [SerializeField] protected Image notificationBackgroundImage;

    [Header("Noti Visuals")]
    [SerializeField] protected Color colorCorrect = new Color(0.20f, 0.80f, 0.20f, 1f);
    [SerializeField] protected Color colorWrong = new Color(0.90f, 0.20f, 0.20f, 1f);
    [SerializeField] protected Color colorTimeout = new Color(1.00f, 0.80f, 0.20f, 1f);

    [SerializeField] protected Sprite iconCorrect;
    [SerializeField] protected Sprite iconWrong;
    [SerializeField] protected Sprite iconWarning;
    [SerializeField] protected Sprite iconTimeout;

    [SerializeField] protected float notificationDuration = 1.2f;

    [Tooltip("Trả lời sai hoặc hết giờ thì dừng lại (hiện đáp án đúng) cho tới khi bấm Tiếp / Enter. Trả lời đúng vẫn tự chuyển câu.")]
    [SerializeField] protected bool pauseOnWrongAnswer = true;
    #endregion

    #region Inspector - Spawner
    [Header("Spawn Settings")]
    [SerializeField] protected Transform aircraftSpawner;
    [SerializeField] protected Vector3 spawnEuler = new Vector3(-90f, 0f, 0f);
    [SerializeField] protected bool destroyPrevious = true;

    [Header("Spawn - Auto Scale")]
    [SerializeField] protected bool autoScaleDownToFit = true;
    [SerializeField] protected float targetBoundsMagnitude = 60f;
    [SerializeField] protected bool onlyScaleDown = true;
    [SerializeField] protected float minScale = 0.01f;

    [Header("Spawn - Orbit Camera Controller")]
    [SerializeField] protected AutoFitCameraToSpawnedPlane orbitController;
    #endregion

    #region Inspector - Library
    [Header("Aircraft Library")]
    [SerializeField] protected AircraftData[] aircraftList;
    #endregion

    #region Inspector - UI Header
    [Header("UI Header")]
    [SerializeField] protected TextMeshProUGUI txtCurrentIndexGreen;
    [SerializeField] protected TextMeshProUGUI txtTotalWhite;
    [SerializeField] protected TextMeshProUGUI txtScoreNumber;
    #endregion

    #region Inspector - UI Timer
    [Header("UI - Timer")]
    [SerializeField] protected TextMeshProUGUI txtTime;
    [SerializeField] protected Image imgProgressFill;
    #endregion

    #region Inspector - Rules
    [Header("Game Rules")]
    [Min(1)]
    [Tooltip("Thời gian tối đa mỗi câu. Theo chỉ tiêu, từ 7 giây trở lên đã 0 điểm nên 10 giây là đủ.")]
    [SerializeField] protected int secondsPerQuestion = 10;
    [Min(1)]
    [SerializeField] protected int maxQuestionsPerRound = 10;
    #endregion

    #region Inspector - Final Popup
    [Header("Final Popup")]
    [SerializeField] protected GameObject finalPopupRoot;
    [SerializeField] protected TextMeshProUGUI txtFinalScoreRatio;
    [SerializeField] protected TextMeshProUGUI txtFinalRank;

    [SerializeField] protected Image star1;
    [SerializeField] protected Image star2;
    [SerializeField] protected Image star3;
    [SerializeField] protected Color starOffColor = Color.white;
    [SerializeField] protected Color starOnColor = new Color(0.20f, 0.80f, 0.20f, 1f);

    [Header("Typography")]
    [SerializeField] protected TMP_FontAsset quizFontOverride;

    [Header("BangDiemChiTiet (tu dong tao neu de trong)")]
    [SerializeField] protected GameObject detailedPopupRoot;
    [SerializeField] protected TextMeshProUGUI txtDetailedSummary;
    [SerializeField] protected TextMeshProUGUI txtDetailedQuestionColumn;
    [SerializeField] protected TextMeshProUGUI txtDetailedTargetColumn;
    [SerializeField] protected TextMeshProUGUI txtDetailedAnswerColumn;
    [SerializeField] protected TextMeshProUGUI txtDetailedTimeColumn;
    [SerializeField] protected TextMeshProUGUI txtDetailedPointColumn;
    [SerializeField] protected TextMeshProUGUI txtDetailedResultColumn;
    [SerializeField] protected Button buttonDetailedConfirm;
    [SerializeField] protected Color detailedPopupOverlayColor = new Color(0f, 0f, 0f, 0.72f);
    [SerializeField] protected Color detailedPopupCardColor = new Color(0.16f, 0.20f, 0.24f, 0.98f);
    [SerializeField] protected Color detailedPopupAccentColor = new Color(1.00f, 0.14f, 0.27f, 1f);

    [Header("Final Popup - Fallback Details")]
    [Tooltip("Neu da co san text trong prefab thi script van se do ket qua vao day lam backup.")]
    [SerializeField] protected TMP_Text txtResultDetails;

    [Header("Final Popup Buttons")]
    [SerializeField] protected Button buttonMenu;
    [SerializeField] protected Button buttonRestart;
    [SerializeField] protected Button buttonExit;
    [SerializeField] protected ButtonManager buttonEndTest;

    [Header("Scenes")]
    [SerializeField] protected string mainHomeSceneName = "MainMenu";
    [SerializeField] protected string transitionLoadingScreenPrefab = SceneTransitionLoader.DefaultLoadingScreenPrefab;
    #endregion

    #region Runtime Variables
    protected readonly List<AircraftData> _pool = new List<AircraftData>();
    protected int[] _order;

    protected int _qIndex;
    protected int _score;
    protected int _correctCount;

    protected float _timeLeft;
    protected bool _locked;
    protected bool _timeUpHandledThisQuestion;
    protected bool _isInitialized;
    protected readonly Dictionary<Transform, Vector3> _finalPopupButtonBaseScales = new Dictionary<Transform, Vector3>();

    // Trạng thái từng câu hỏi (Quiz & Nhập tên dùng chung)
    protected int[] _chosen;   
    protected bool[] _wasCorrect;
    protected float[] _timePerQuestion;
    protected int[]   _pointsPerQuestion;
    protected string[] _aircraftNamePerQuestion;
    protected string[] _selectedAnswerPerQuestion;
    protected string[] _correctAnswerPerQuestion;
    protected float[] _remainingTimePerQuestion;
    protected string[][] _optionsPerQuestion;
    protected int[] _selectedOptionIndexPerQuestion;
    protected int[] _correctOptionIndexPerQuestion;

    // Đặc thù Nhập Tên
    protected bool[] _revealed;
    protected string[] _enteredText;

    protected GameObject _currentInstance;

#if UNITY_ADDRESSABLES || ADDRESSABLES
    protected AsyncOperationHandle<GameObject>? _currentAddrInstantiateHandle;
    protected AsyncOperationHandle<GameObject>? _preloadHandle;
    protected bool _preloadOrderBuilt;
    protected AsyncOperationHandle<GameObject>? _nextPrefetchHandle;
    protected string _nextPrefetchAddress;
#endif

    protected Coroutine _autoNextCrt;
    protected bool _waitingAutoNext;

    // For loading flow
    protected bool _firstSpawnReady;
    // false trong lúc mô hình của câu hiện tại đang tải; đồng hồ và nhận đáp án chỉ chạy khi true.
    protected bool _modelReady = true;
    // true khi đang dừng sau câu sai/hết giờ, chờ người học bấm Tiếp.
    protected bool _pausedAfterWrong;

    protected static bool IsPractice => GameDifficulty.Practice;
    protected int _lastLoadingPct = -1;
    protected bool _beginFlowRunning;
    protected Coroutine _spawnRoutine;
    protected Coroutine _postSpawnRoutine;

    // Model load progress (Addressables)
    protected float _modelLoadProgress01;
    protected bool _modelLoading;

#if UNITY_EDITOR
    [NonSerialized] protected bool _isBuildingDetailedPopupInEditor;
#endif

    protected const string DefaultFontAssetPath = "Assets/Assets/GUI/Flat Pack/Fonts/lato/Lato-Bold SDF.asset";
    #endregion

    #region Pool / Order
    protected void BuildPool()
    {
        _pool.Clear();
        if (aircraftList == null) return;

        for (int i = 0; i < aircraftList.Length; i++)
        {
            var d = aircraftList[i];
            if (d == null) continue;

            if (!useAddressables && d.prefab == null) continue;

            _pool.Add(d);
        }
    }

    protected void BuildOrder()
    {
        int poolSize = _pool.Count;

        var allIndices = new int[poolSize];
        for (int i = 0; i < poolSize; i++) allIndices[i] = i;
        for (int i = poolSize - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (allIndices[i], allIndices[j]) = (allIndices[j], allIndices[i]);
        }

        int n = Mathf.Min(poolSize, maxQuestionsPerRound);
        _order = new int[n];
        for (int i = 0; i < n; i++) _order[i] = allIndices[i];

        _chosen   = new int[n];
        _revealed = new bool[n];
        _wasCorrect = new bool[n];
        _timePerQuestion     = new float[n];
        _pointsPerQuestion   = new int[n];
        _aircraftNamePerQuestion = new string[n];
        _selectedAnswerPerQuestion = new string[n];
        _enteredText = new string[n];
        _correctAnswerPerQuestion = new string[n];
        _remainingTimePerQuestion = new float[n];
        _optionsPerQuestion = new string[n][];
        _selectedOptionIndexPerQuestion = new int[n];
        _correctOptionIndexPerQuestion = new int[n];

        Array.Fill(_remainingTimePerQuestion, Mathf.Max(1f, secondsPerQuestion));
        Array.Fill(_selectedOptionIndexPerQuestion, -1);
        Array.Fill(_correctOptionIndexPerQuestion, -1);
        for (int i = 0; i < n; i++) _enteredText[i] = string.Empty;
    }
    #endregion

    #region Spawn / Camera
    protected void Spawn(AircraftData data)
    {
        if (aircraftSpawner == null || data == null)
        {
            _firstSpawnReady = true; _modelReady = true;
            return;
        }

        _modelReady = false;
        _pausedAfterWrong = false;
        StopActiveModelRoutines();

        if (destroyPrevious)
            DestroyCurrentInstanceStrong();

        if (useAddressables)
        {
#if UNITY_ADDRESSABLES || ADDRESSABLES
            string addr = ResolveAddress(data);
            if (!string.IsNullOrWhiteSpace(addr))
            {
                Debug.Log($"[{GetType().Name}] Loading Addressable aircraft '{GetAircraftName(data)}' from '{addr}'.");
                _spawnRoutine = StartCoroutine(SpawnAddressableRoutine(addr));
                return;
            }
#endif
            if (data.prefab != null)
            {
                SpawnByInstantiate(data.prefab);
                return;
            }
            _firstSpawnReady = true; _modelReady = true;
            return;
        }

        if (data.prefab != null)
            SpawnByInstantiate(data.prefab);
        else
            _firstSpawnReady = true; _modelReady = true;
    }

    protected void SpawnByInstantiate(GameObject prefab)
    {
        if (prefab == null || aircraftSpawner == null) { _firstSpawnReady = true; _modelReady = true; return; }

        _currentInstance = Instantiate(prefab, aircraftSpawner);
        _currentInstance.name = prefab.name;

        var t = _currentInstance.transform;
        t.localPosition = Vector3.zero;
        t.localScale = Vector3.one;
        t.localRotation = Quaternion.Euler(spawnEuler);

        if (orbitController != null)
            orbitController.SetTarget(_currentInstance, false);

        _postSpawnRoutine = StartCoroutine(PostSpawnAdjust());
    }

#if UNITY_ADDRESSABLES || ADDRESSABLES
    protected IEnumerator SpawnAddressableRoutine(string address)
    {
        _modelLoading = true;
        _modelLoadProgress01 = 0f;

        AsyncOperationHandle<GameObject> h = Addressables.InstantiateAsync(address, aircraftSpawner);
        _currentAddrInstantiateHandle = h;

        while (!h.IsDone)
        {
            _modelLoadProgress01 = Mathf.Clamp01(h.PercentComplete);
            yield return null;
        }

        _modelLoadProgress01 = 1f;
        _modelLoading = false;

        ReleasePreloadHandle();
        // Instance đã giữ ref riêng vào bundle, nên handle tải-trước của đúng địa chỉ này không còn cần thiết.
        if (_nextPrefetchHandle.HasValue && _nextPrefetchAddress == address)
            ReleaseNextPrefetch();

        if (h.Status != AsyncOperationStatus.Succeeded)
        {
            string error = h.OperationException != null ? h.OperationException.Message : "unknown error";
            Debug.LogError($"[{GetType().Name}] Addressables instantiate failed for '{address}': {error}");

            if (_currentAddrInstantiateHandle.HasValue && _currentAddrInstantiateHandle.Value.Equals(h))
                _currentAddrInstantiateHandle = null;

            if (h.IsValid())
            {
                try { Addressables.Release(h); }
                catch { }
            }

            _firstSpawnReady = true; _modelReady = true;
            _spawnRoutine = null;
            yield break;
        }

        yield return null;

        _currentInstance = h.Result;
        if (_currentInstance != null)
        {
            _currentInstance.name = _currentInstance.name.Replace("(Clone)", "").Trim();

            var t = _currentInstance.transform;
            t.localPosition = Vector3.zero;
            t.localScale = Vector3.one;
            t.localRotation = Quaternion.Euler(spawnEuler);

            if (orbitController != null)
                orbitController.SetTarget(_currentInstance, false);
        }

        yield return PostSpawnAdjust();
        _spawnRoutine = null;
    }
#endif

    protected IEnumerator PostSpawnAdjust()
    {
        yield return new WaitForEndOfFrame();

        if (_currentInstance == null)
        {
            _firstSpawnReady = true; _modelReady = true;
            _postSpawnRoutine = null;
            yield break;
        }

        if (autoScaleDownToFit)
            AutoScaleDown(_currentInstance, targetBoundsMagnitude, onlyScaleDown, minScale);

        yield return null;

        if (orbitController != null)
        {
            orbitController.ForceAutoFitNow();
            if (GameDifficulty.IsActive)
            {
                var view = GameDifficulty.RandomView();
                orbitController.SetDifficultyView(orbitController.RealMetersToUnits(GameDifficulty.CameraDistanceMeters), view.Yaw, view.Pitch);

                if (GameDifficulty.Practice || GameDifficulty.Current == GameDifficulty.Level.Easy)
                {
                    orbitController.LockInput(false, false);
                }
                else if (GameDifficulty.Current == GameDifficulty.Level.Medium)
                {
                    orbitController.LockInput(false, true); // Khóa zoom, cho phép xoay
                }
                else
                {
                    orbitController.LockInput(true, true); // Khóa toàn bộ
                }
            }
        }

        _firstSpawnReady = true; _modelReady = true;
        _postSpawnRoutine = null;

#if UNITY_ADDRESSABLES || ADDRESSABLES
        PrefetchNextQuestionModel();
#endif
    }

    protected void StopActiveModelRoutines()
    {
        if (_spawnRoutine != null)
        {
            StopCoroutine(_spawnRoutine);
            _spawnRoutine = null;
        }

        if (_postSpawnRoutine != null)
        {
            StopCoroutine(_postSpawnRoutine);
            _postSpawnRoutine = null;
        }

        _modelLoading = false;
        _modelLoadProgress01 = 0f;
    }

    protected void DestroyCurrentInstanceStrong()
    {
#if UNITY_ADDRESSABLES || ADDRESSABLES
        if (_currentAddrInstantiateHandle.HasValue)
        {
            try
            {
                if (_currentAddrInstantiateHandle.Value.IsValid())
                    Addressables.ReleaseInstance(_currentAddrInstantiateHandle.Value);
            }
            catch { }

            _currentAddrInstantiateHandle = null;
            _currentInstance = null;
            return;
        }
#endif
        if (_currentInstance != null)
        {
            Destroy(_currentInstance);
            _currentInstance = null;
        }
    }

    protected static void AutoScaleDown(GameObject model, float targetMag, bool onlyDown, float minScaleClamp)
    {
        if (model == null) return;

        var rends = model.GetComponentsInChildren<Renderer>(true);
        if (rends == null || rends.Length == 0) return;

        bool hasAny = false;
        Bounds b = new Bounds();

        for (int i = 0; i < rends.Length; i++)
        {
            var r = rends[i];
            if (r == null || !r.enabled) continue;

            if (!hasAny) { b = r.bounds; hasAny = true; }
            else b.Encapsulate(r.bounds);
        }

        if (!hasAny) return;

        float mag = b.size.magnitude;
        if (mag <= 0.0001f) return;

        float factor = targetMag / mag;
        if (onlyDown && factor >= 1f) return;

        factor = Mathf.Max(factor, minScaleClamp);
        model.transform.localScale *= factor;
    }
    #endregion

    #region Helpers
    protected string ResolveAddress(AircraftData d)
    {
        if (d == null) return string.Empty;

        if (!string.IsNullOrWhiteSpace(d.address))
            return d.address.Trim();

        if (tryGetAddressFromAircraftData)
        {
            string addr = TryGetStringMember(d, "address");
            if (string.IsNullOrWhiteSpace(addr))
                addr = TryGetStringMember(d, "Address");
            if (!string.IsNullOrWhiteSpace(addr))
                return addr.Trim();
        }

        if (addressByPrefabName && d.prefab != null && !string.IsNullOrWhiteSpace(d.prefab.name))
            return d.prefab.name.Trim();

        return string.Empty;
    }

    protected static string TryGetStringMember(object obj, string memberName)
    {
        if (obj == null || string.IsNullOrWhiteSpace(memberName)) return string.Empty;
        var t = obj.GetType();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        try
        {
            var f = t.GetField(memberName, flags);
            if (f != null && f.FieldType == typeof(string)) return (string)f.GetValue(obj);
            var p = t.GetProperty(memberName, flags);
            if (p != null && p.PropertyType == typeof(string) && p.CanRead) return (string)p.GetValue(obj, null);
        }
        catch { }
        return string.Empty;
    }

    protected string GetAircraftName(AircraftData d)
    {
        if (d == null) return "";
        if (!string.IsNullOrWhiteSpace(d.aircraftName)) return d.aircraftName;
        if (d.prefab != null && !string.IsNullOrWhiteSpace(d.prefab.name)) return d.prefab.name;
        if (!string.IsNullOrWhiteSpace(d.name)) return d.name;

        if (tryGetAddressFromAircraftData)
        {
            string addr = TryGetStringMember(d, "address");
            if (string.IsNullOrWhiteSpace(addr)) addr = TryGetStringMember(d, "Address");
            if (!string.IsNullOrWhiteSpace(addr)) return addr.Trim();
        }
        return "Aircraft";
    }

    // ===== CHỈ TIÊU NHẬN DẠNG MÁY BAY (theo màn "Chỉ tiêu nhận dạng" trong MainMenu) =====
    // < 3 giây: 9-10 điểm | < 4 giây: 7-8 | < 5 giây: 6 | < 6 giây: 5 | < 7 giây: 4 | từ 7 giây: 0 (không đạt).
    // Các mốc 2,0 s và 3,5 s tách đôi hai khoảng "9-10" và "7-8" (giả định, chỉnh ở đây nếu đơn vị quy định khác).
    protected const float ChiTieuMocKhongDat = 7f;
    private static readonly float[] ChiTieuMocGiay = { 2f, 3f, 3.5f, 4f, 5f, 6f, ChiTieuMocKhongDat };
    private static readonly int[] ChiTieuDiem      = { 10, 9,  8,    7,  6,  5,  4 };

    /// <summary>Điểm (thang 10) cho một câu trả lời ĐÚNG theo thời gian nhận dạng (giây).</summary>
    protected int CalculatePointsByTime(float t)
    {
        float seconds = Mathf.Max(0f, t);
        for (int i = 0; i < ChiTieuMocGiay.Length; i++)
        {
            if (seconds < ChiTieuMocGiay[i])
                return ChiTieuDiem[i];
        }
        return 0; // đúng nhưng quá 7 giây: không đạt chỉ tiêu
    }

    /// <summary>Điểm trung bình thang 10 của cả lượt (câu sai/bỏ qua tính 0).</summary>
    protected float GetAveragePoints()
    {
        int n = _order != null ? _order.Length : 0;
        return n > 0 ? (float)_score / n : 0f;
    }

    /// <summary>Xếp loại theo điểm trung bình: Giỏi ≥ 9, Khá ≥ 7, Đạt ≥ 5, còn lại Không đạt.</summary>
    protected int GetStarsByScore(int totalPoints)
    {
        int n = Mathf.Max(1, _order != null ? _order.Length : 0);
        float average = (float)totalPoints / n;

        if (average >= 9f) return 3;
        if (average >= 7f) return 2;
        if (average >= 5f) return 1;
        return 0;
    }

    /// <summary>
    /// Dừng coroutine tự động chuyển câu hỏi tiếp theo. Dùng chung cho cả Quiz và NhapTen.
    /// </summary>
    protected void StopAutoNext()
    {
        if (_autoNextCrt != null)
        {
            StopCoroutine(_autoNextCrt);
            _autoNextCrt = null;
        }
        _waitingAutoNext = false;
    }
    #endregion

    #region UI Common
    // Cache số giây đang hiển thị: chỉ tạo chuỗi mới khi số đổi (1 lần/giây thay vì mỗi frame).
    private int _lastTimerSecondShown = -1;

    protected void UpdateTimerUI()
    {
        if (IsPractice)
        {
            // Luyện tập: không tính giờ.
            if (txtTime && _lastTimerSecondShown != int.MinValue)
            {
                _lastTimerSecondShown = int.MinValue;
                txtTime.text = "--";
            }
            if (imgProgressFill) imgProgressFill.fillAmount = 1f;
            return;
        }

        if (txtTime)
        {
            int sec = Mathf.CeilToInt(_timeLeft);
            if (sec != _lastTimerSecondShown)
            {
                _lastTimerSecondShown = sec;
                txtTime.text = sec.ToString();
            }
        }
        if (imgProgressFill)
            imgProgressFill.fillAmount = Mathf.Clamp01(_timeLeft / Mathf.Max(1f, secondsPerQuestion));
    }

    protected void UpdateScoreUI()
    {
        if (txtScoreNumber) txtScoreNumber.text = _correctCount.ToString();
    }

    protected void UpdateHeaderUI()
    {
        int total = _order != null ? _order.Length : _pool.Count;
        if (txtCurrentIndexGreen) txtCurrentIndexGreen.text = (_qIndex + 1).ToString();
        if (txtTotalWhite)        txtTotalWhite.text        = total.ToString();
    }

    protected void SetLoadingUI(float normalized01)
    {
        normalized01 = Mathf.Clamp01(normalized01);

        if (loadingFill != null)
            loadingFill.fillAmount = normalized01;

        int pct = Mathf.RoundToInt(normalized01 * 100f);

        if (pct == _lastLoadingPct) return;
        _lastLoadingPct = pct;

        if (loadingTextTMP != null)
            loadingTextTMP.text = $"ĐANG TẢI {pct}%";
    }

    protected void SetDetailedPopupActive(bool active)
    {
        if (detailedPopupRoot) detailedPopupRoot.SetActive(active);
    }

    protected void ShowDetailedPopup() => SetDetailedPopupActive(true);
    #endregion

    #region Notifications (MUIP)
    protected void HideNotificationImmediate()
    {
        if (optionalNotificationObject != null)
            optionalNotificationObject.SetActive(false);
    }

    protected void OpenNotificationManager_Strong()
    {
        if (notificationManagerComponent == null) return;

        // Gọi thẳng Modern UI Pack. Trước đây gọi qua reflection + SendMessage nhiều lần,
        // làm thông báo mở 2 lần và có thể gọi nhầm hàm cùng tên của component khác.
        if (notificationManagerComponent is NotificationManager manager)
        {
            manager.OpenNotification();
            return;
        }

        if (!TryInvokeMethod(notificationManagerComponent, "OpenNotification"))
            Debug.LogWarning($"[{GetType().Name}] notificationManagerComponent không phải NotificationManager và không có OpenNotification().", this);
    }

    protected static bool TryInvokeMethod(Component target, string methodName, params object[] args)
    {
        if (target == null) return false;

        var t = target.GetType();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        try
        {
            MethodInfo best = null;
            var methods = t.GetMethods(flags);
            int want = (args == null) ? 0 : args.Length;

            for (int i = 0; i < methods.Length; i++)
            {
                var m = methods[i];
                if (m.Name != methodName) continue;

                var ps = m.GetParameters();
                if (ps.Length != want) continue;

                bool ok = true;
                for (int k = 0; k < ps.Length; k++)
                {
                    if (args[k] == null) continue;
                    if (!ps[k].ParameterType.IsAssignableFrom(args[k].GetType()))
                    {
                        ok = false;
                        break;
                    }
                }

                if (ok) { best = m; break; }
            }

            if (best == null) return false;
            best.Invoke(target, args);
            return true;
        }
        catch { return false; }
    }
    #endregion

    #region Popup & Bảng điểm Runtime Generation
    protected void EnsureDetailedPopupBuilt()
    {
        if (detailedPopupRoot == null)
            detailedPopupRoot = CreateDetailedPopupRuntime();

        BindDetailedPopupReferencesFromHierarchy(detailedPopupRoot);
        ApplyDetailedPopupLayout();
    }

    protected void OnDetailedConfirmClicked()
    {
        SetDetailedPopupActive(false);
        ShowFinalPopup();
    }

    protected void ShowFinalPopup()
    {
        if (finalPopupRoot == null) return;

        finalPopupRoot.SetActive(true);
        ConfigureFinalPopupButtonVisuals();

        int stars = GetStarsByScore(_score);
        string rank = IsPractice ? "LUYỆN TẬP" : stars switch
        {
            3 => "GIỎI",
            2 => "KHÁ",
            1 => "ĐẠT",
            _ => "KHÔNG ĐẠT"
        };
        if (IsPractice)
            stars = _correctCount == _order.Length ? 3 : (_correctCount * 10 >= _order.Length * 8 ? 2 : (_correctCount * 2 >= _order.Length ? 1 : 0));
        ApplyStars(stars);

        if (txtFinalScoreRatio != null)
        {
            // Popup trong scene không có ô xếp loại riêng (txtFinalRank trống), nên ghi xếp loại
            // và điểm trung bình thành dòng nhỏ dưới số câu đúng.
            string sub = IsPractice
                ? $"{rank}"
                : $"{rank} · {GetAveragePoints():0.0}/10 điểm";
            txtFinalScoreRatio.text = txtFinalRank != null
                ? $"{_correctCount}/{_order.Length}"
                : $"{_correctCount}/{_order.Length}\n<size=38%>{sub}</size>";
        }

        if (txtFinalRank != null)
            txtFinalRank.text = rank;

        if (txtResultDetails != null)
        {
            txtResultDetails.text = $"Điểm trung bình theo chỉ tiêu: {GetAveragePoints():0.0} / 10.\n" +
                                    $"Số câu nhận dạng đúng: {_correctCount} / {_order.Length} câu.\n" +
                                    $"Xếp loại: {rank}";
        }
    }

    protected void ApplyStars(int count)
    {
        if (star1) star1.color = (count >= 1) ? starOnColor : starOffColor;
        if (star2) star2.color = (count >= 2) ? starOnColor : starOffColor;
        if (star3) star3.color = (count >= 3) ? starOnColor : starOffColor;
    }

    protected void BuildDetailedPopupContent()
    {
        BindDetailedPopupReferencesFromHierarchy(detailedPopupRoot);
        ApplyDetailedPopupLayout();

        if (txtDetailedSummary != null)
        {
            txtDetailedSummary.text = $"KẾT QUẢ CHI TIẾT - ĐIỂM TB: {GetAveragePoints():0.0}/10 " +
                                      $"({_correctCount}/{_order.Length} CÂU ĐÚNG)";
        }

        // Calculate row line counts
        int[] rowLineCounts = new int[_order.Length];
        for (int i = 0; i < _order.Length; i++)
        {
            string rawName = _aircraftNamePerQuestion[i] ?? string.Empty;
            string ans = _selectedAnswerPerQuestion[i];
            if (string.IsNullOrWhiteSpace(ans)) ans = "Không trả lời";

            var nameLines = WrapText(rawName, 20);
            var ansLines = WrapText(ans, 20);

            rowLineCounts[i] = Mathf.Max(1, Mathf.Max(nameLines.Count, ansLines.Count));
        }

        if (txtDetailedQuestionColumn != null) txtDetailedQuestionColumn.text = BuildDetailedColumnTexts(0, rowLineCounts);
        if (txtDetailedTargetColumn != null)   txtDetailedTargetColumn.text   = BuildDetailedColumnTexts(1, rowLineCounts);
        if (txtDetailedAnswerColumn != null)   txtDetailedAnswerColumn.text   = BuildDetailedColumnTexts(2, rowLineCounts);
        if (txtDetailedTimeColumn != null)     txtDetailedTimeColumn.text     = BuildDetailedColumnTexts(3, rowLineCounts);
        if (txtDetailedPointColumn != null)    txtDetailedPointColumn.text    = BuildDetailedColumnTexts(4, rowLineCounts);
        if (txtDetailedResultColumn != null)   txtDetailedResultColumn.text   = BuildDetailedColumnTexts(5, rowLineCounts);

        ApplyDetailedPopupLayout();
        StartCoroutine(RefreshDetailedPopupLayoutNextFrame());
    }

    protected string BuildDetailedColumnTexts(int colIndex, int[] rowLineCounts)
    {
        if (_order == null) return string.Empty;

        var sb = new System.Text.StringBuilder();

        for (int i = 0; i < _order.Length; i++)
        {
            if (i > 0) sb.Append("\n");

            int targetLineCount = rowLineCounts[i];
            System.Collections.Generic.List<string> cellLines = new System.Collections.Generic.List<string>();

            switch (colIndex)
            {
                case 0: // Câu
                    cellLines.Add($"{i + 1}.");
                    break;
                case 1: // Đáp án (Mục tiêu)
                    string rawName = _aircraftNamePerQuestion[i] ?? string.Empty;
                    cellLines = WrapText(rawName, 20);
                    break;
                case 2: // Trả lời (User answer)
                    string ans = _selectedAnswerPerQuestion[i];
                    if (string.IsNullOrWhiteSpace(ans)) ans = "Không trả lời";
                    cellLines = WrapText(ans, 20);
                    break;
                case 3: // Thời gian phản xạ
                    float t = _timePerQuestion[i];
                    if (_chosen[i] == 0 && _revealed[i] == false && t <= 0.001f)
                        cellLines.Add("Hết giờ");
                    else
                        cellLines.Add($"{t:F1}s");
                    break;
                case 4: // Điểm số
                    cellLines.Add($"{_pointsPerQuestion[i]}đ");
                    break;
                case 5: // Kết quả đúng/sai
                    bool correct = _wasCorrect[i];
                    if (!correct)
                        cellLines.Add("<color=#FF4500>SAI</color>");
                    else if (_pointsPerQuestion[i] <= 0)
                        cellLines.Add("<color=#FFC107>CHẬM</color>"); // đúng nhưng quá 7 giây
                    else
                        cellLines.Add("<color=#32CD32>ĐÚNG</color>");
                    break;
            }

            // Append cell lines and pad with empty lines if needed
            for (int k = 0; k < targetLineCount; k++)
            {
                if (k > 0) sb.Append("\n");
                if (k < cellLines.Count)
                    sb.Append(cellLines[k]);
            }
        }

        return sb.ToString();
    }

    public static System.Collections.Generic.List<string> WrapText(string text, int maxChars)
    {
        System.Collections.Generic.List<string> lines = new System.Collections.Generic.List<string>();
        if (string.IsNullOrEmpty(text))
        {
            lines.Add(string.Empty);
            return lines;
        }

        // Split by existing newlines if any
        string[] initialLines = text.Split(new[] { "\r\n", "\n" }, System.StringSplitOptions.None);
        foreach (string initLine in initialLines)
        {
            string remaining = initLine;
            while (remaining.Length > maxChars)
            {
                int wrapIndex = remaining.LastIndexOf(' ', maxChars);
                if (wrapIndex == -1)
                {
                    // No space found, hard cut
                    wrapIndex = maxChars;
                }
                lines.Add(remaining.Substring(0, wrapIndex).TrimEnd());
                remaining = remaining.Substring(wrapIndex).TrimStart();
            }
            lines.Add(remaining);
        }
        return lines;
    }

    protected void BindDetailedPopupReferencesFromHierarchy(GameObject root)
    {
        if (root == null) return;

        txtDetailedSummary        = ResolveDetailedComponent(root, txtDetailedSummary, "TxtSummary", "SummaryText", "Title", "TitleText");
        txtDetailedQuestionColumn = ResolveDetailedComponent(root, txtDetailedQuestionColumn, "ColQuestion", "QuestionValue");
        txtDetailedTargetColumn   = ResolveDetailedComponent(root, txtDetailedTargetColumn, "ColTarget", "TargetValue");
        txtDetailedAnswerColumn   = ResolveDetailedComponent(root, txtDetailedAnswerColumn, "ColAnswer", "AnswerValue");
        txtDetailedTimeColumn     = ResolveDetailedComponent(root, txtDetailedTimeColumn, "ColTime", "TimeValue");
        txtDetailedPointColumn    = ResolveDetailedComponent(root, txtDetailedPointColumn, "ColPoint", "PointValue", "ScoreValue");
        txtDetailedResultColumn   = ResolveDetailedComponent(root, txtDetailedResultColumn, "ColResult", "KetQuaValue", "ResultValue");
        buttonDetailedConfirm     = ResolveDetailedComponent(root, buttonDetailedConfirm, "BtnConfirm", "Button XacNhan");

        if (buttonDetailedConfirm != null)
        {
            buttonDetailedConfirm.onClick.RemoveAllListeners();
            buttonDetailedConfirm.onClick.AddListener(OnDetailedConfirmClicked);
        }
    }

    protected static T FindComponentInChildrenByName<T>(GameObject root, string name) where T : Component
    {
        if (root == null) return null;
        var comps = root.GetComponentsInChildren<T>(true);
        for (int i = 0; i < comps.Length; i++)
        {
            if (comps[i].gameObject.name == name) return comps[i];
        }
        return null;
    }

    protected static T FindComponentInChildrenByNames<T>(GameObject root, params string[] names) where T : Component
    {
        if (root == null || names == null) return null;
        for (int i = 0; i < names.Length; i++)
        {
            T found = FindComponentInChildrenByName<T>(root, names[i]);
            if (found != null) return found;
        }
        return null;
    }

    protected static T ResolveDetailedComponent<T>(GameObject root, T current, params string[] names) where T : Component
    {
        T found = FindComponentInChildrenByNames<T>(root, names);
        if (found != null)
            return found;

        if (current != null && IsChildOfRoot(current.transform, root != null ? root.transform : null))
            return current;

        return null;
    }

    protected static bool IsChildOfRoot(Transform child, Transform root)
    {
        if (child == null || root == null) return false;
        Transform current = child;
        while (current != null)
        {
            if (current == root) return true;
            current = current.parent;
        }
        return false;
    }

    protected IEnumerator RefreshDetailedPopupLayoutNextFrame()
    {
        yield return null;
        ApplyDetailedPopupLayout();

        yield return null;
        ApplyDetailedPopupLayout();
    }

    protected void ApplyDetailedPopupLayout()
    {
        RectTransform table = FindOrCreateDetailedTableRect();
        if (table == null) return;

        RectTransform card = FindDetailedCardRect();
        ConfigureDetailedSummaryAndDescription(card);

        table.anchorMin = new Vector2(0.05f, 0.16f);
        table.anchorMax = new Vector2(0.95f, 0.72f);
        table.pivot = new Vector2(0.5f, 0.5f);
        table.anchoredPosition = Vector2.zero;
        table.sizeDelta = Vector2.zero;

        Image tableBg = table.GetComponent<Image>();
        if (tableBg == null)
            tableBg = table.gameObject.AddComponent<Image>();
        tableBg.color = new Color(1f, 1f, 1f, 0.08f);
        tableBg.raycastTarget = true;

        RectTransform viewport = FindOrCreateChildRect(table, "DetailedTableViewport");
        RectTransform content = FindOrCreateChildRect(viewport, "DetailedTableContent");
        ScrollRect scrollRect = EnsureDetailedTableScrollRect(viewport, content, table);

        float[] x = { 0.03f, 0.12f, 0.35f, 0.55f, 0.68f, 0.78f, 0.96f };
        ConfigureDetailedHeader(table, "QuestionHeader", "\u0043\u00E2u", x[0], x[1], TextAlignmentOptions.Left);
        ConfigureDetailedHeader(table, "TargetHeader", "\u0110\u00E1p \u00E1n", x[1], x[2], TextAlignmentOptions.Left);
        ConfigureDetailedHeader(table, "AnswerHeader", "Tr\u1EA3 l\u1EDDi", x[2], x[3], TextAlignmentOptions.Left);
        ConfigureDetailedHeader(table, "TimeHeader", "Th\u1EDDi gian", x[3], x[4], TextAlignmentOptions.Center);
        ConfigureDetailedHeader(table, "PointHeader", "\u0110i\u1EC3m", x[4], x[5], TextAlignmentOptions.Center);
        ConfigureDetailedHeader(table, "KetQuaHeader", "K\u1EBFt qu\u1EA3", x[5], x[6], TextAlignmentOptions.Center);
        ConfigureDetailedHeaderDivider(table);

        txtDetailedQuestionColumn = EnsureDetailedValueColumn(txtDetailedQuestionColumn, content, "ColQuestion");
        txtDetailedTargetColumn   = EnsureDetailedValueColumn(txtDetailedTargetColumn, content, "ColTarget");
        txtDetailedAnswerColumn   = EnsureDetailedValueColumn(txtDetailedAnswerColumn, content, "ColAnswer");
        txtDetailedTimeColumn     = EnsureDetailedValueColumn(txtDetailedTimeColumn, content, "ColTime");
        txtDetailedPointColumn    = EnsureDetailedValueColumn(txtDetailedPointColumn, content, "ColPoint");
        txtDetailedResultColumn   = EnsureDetailedValueColumn(txtDetailedResultColumn, content, "ColResult");

        Canvas.ForceUpdateCanvases();

        float tableHeight = Mathf.Max(160f, table.rect.height);
        float viewportHeight = Mathf.Max(120f, tableHeight - 86f);
        viewport.anchorMin = new Vector2(0f, 0f);
        viewport.anchorMax = new Vector2(1f, 1f);
        viewport.offsetMin = new Vector2(0f, 8f);
        viewport.offsetMax = new Vector2(-8f, -78f);

        int rowCount = GetDetailedRowCount();
        float rowHeight = 40f;
        float contentHeight = Mathf.Max(viewportHeight, rowCount * rowHeight + 10f);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, contentHeight);

        ConfigureDetailedValueText(txtDetailedQuestionColumn, x[0], x[1], contentHeight, TextAlignmentOptions.TopLeft);
        ConfigureDetailedValueText(txtDetailedTargetColumn, x[1], x[2], contentHeight, TextAlignmentOptions.TopLeft);
        ConfigureDetailedValueText(txtDetailedAnswerColumn, x[2], x[3], contentHeight, TextAlignmentOptions.TopLeft);
        ConfigureDetailedValueText(txtDetailedTimeColumn, x[3], x[4], contentHeight, TextAlignmentOptions.Top);
        ConfigureDetailedValueText(txtDetailedPointColumn, x[4], x[5], contentHeight, TextAlignmentOptions.Top);
        ConfigureDetailedValueText(txtDetailedResultColumn, x[5], x[6], contentHeight, TextAlignmentOptions.Top);

        if (txtDetailedSummary != null)
        {
            txtDetailedSummary.enableWordWrapping = true;
            txtDetailedSummary.overflowMode = TextOverflowModes.Ellipsis;
            txtDetailedSummary.alignment = TextAlignmentOptions.Center;
        }

        bool canScroll = contentHeight > viewportHeight + 1f;
        scrollRect.vertical = canScroll;
        if (scrollRect.verticalScrollbar != null)
            scrollRect.verticalScrollbar.gameObject.SetActive(false);
        scrollRect.verticalNormalizedPosition = 1f;

        LayoutRebuilder.ForceRebuildLayoutImmediate(table);
    }

    protected void ConfigureDetailedSummaryAndDescription(RectTransform card)
    {
        if (card == null) return;

        if (txtDetailedSummary != null)
        {
            if (txtDetailedSummary.transform.parent != card)
                txtDetailedSummary.transform.SetParent(card, false);

            RectTransform summaryRT = txtDetailedSummary.rectTransform;
            summaryRT.anchorMin = new Vector2(0.06f, 1f);
            summaryRT.anchorMax = new Vector2(0.94f, 1f);
            summaryRT.pivot = new Vector2(0.5f, 1f);
            summaryRT.anchoredPosition = new Vector2(0f, -24f);
            summaryRT.sizeDelta = new Vector2(0f, 56f);

            txtDetailedSummary.enableAutoSizing = true;
            txtDetailedSummary.fontSizeMin = 26f;
            txtDetailedSummary.fontSizeMax = 48f;
            txtDetailedSummary.fontSize = 48f;
            txtDetailedSummary.fontStyle = FontStyles.Bold;
            txtDetailedSummary.color = new Color(1f, 0.14f, 0.27f, 1f);
            txtDetailedSummary.enableWordWrapping = true;
            txtDetailedSummary.overflowMode = TextOverflowModes.Ellipsis;
            txtDetailedSummary.alignment = TextAlignmentOptions.Center;
            ApplyFontOverride(txtDetailedSummary);
        }

        TextMeshProUGUI description = FindComponentInChildrenByName<TextMeshProUGUI>(card.gameObject, "TxtDetailedDescription");
        if (description == null)
        {
            GameObject descriptionGO = new GameObject("TxtDetailedDescription", typeof(RectTransform), typeof(TextMeshProUGUI));
            descriptionGO.transform.SetParent(card, false);
            description = descriptionGO.GetComponent<TextMeshProUGUI>();
        }

        description.text = "B\u1EA3ng k\u1EBFt qu\u1EA3 chi ti\u1EBFt t\u1EEBng c\u00E2u: \u0111\u00E1p \u00E1n \u0111\u00E3 ch\u1ECDn/nh\u1EADp, th\u1EDDi gian tr\u1EA3 l\u1EDDi, \u0111i\u1EC3m v\u00E0 k\u1EBFt qu\u1EA3 \u0111\u00FAng/sai.";
        description.fontSize = 20f;
        description.fontStyle = FontStyles.Bold;
        description.color = new Color(0.95f, 0.97f, 1f, 0.95f);
        description.alignment = TextAlignmentOptions.Center;
        description.enableWordWrapping = true;
        description.overflowMode = TextOverflowModes.Ellipsis;
        description.raycastTarget = false;
        ApplyFontOverride(description);

        RectTransform descRT = description.rectTransform;
        descRT.anchorMin = new Vector2(0.08f, 1f);
        descRT.anchorMax = new Vector2(0.92f, 1f);
        descRT.pivot = new Vector2(0.5f, 1f);
        descRT.anchoredPosition = new Vector2(0f, -86f);
        descRT.sizeDelta = new Vector2(0f, 48f);
    }

    protected RectTransform FindOrCreateDetailedTableRect()
    {
        RectTransform table = FindAncestorRectByName(txtDetailedQuestionColumn != null ? txtDetailedQuestionColumn.rectTransform : null, "Table");
        if (table == null)
            table = FindRectTransformInChildrenByName(detailedPopupRoot, "Table");
        if (table != null)
            return table;

        RectTransform parent = FindDetailedCardRect();
        if (parent == null) return null;

        GameObject tableGO = new GameObject("Table", typeof(RectTransform), typeof(Image));
        tableGO.transform.SetParent(parent, false);
        return tableGO.GetComponent<RectTransform>();
    }

    protected RectTransform FindDetailedCardRect()
    {
        if (txtDetailedSummary != null && txtDetailedSummary.rectTransform.parent is RectTransform summaryParent)
            return summaryParent;

        RectTransform card = FindRectTransformInChildrenByName(detailedPopupRoot, "Card");
        if (card != null) return card;

        card = FindRectTransformInChildrenByName(detailedPopupRoot, "PopupCard");
        if (card != null) return card;

        card = FindRectTransformInChildrenByName(detailedPopupRoot, "Panel");
        if (card != null) return card;

        return detailedPopupRoot != null ? detailedPopupRoot.GetComponent<RectTransform>() : null;
    }

    protected static RectTransform FindAncestorRectByName(RectTransform start, string name)
    {
        Transform current = start;
        while (current != null)
        {
            if (current.name == name)
                return current as RectTransform;
            current = current.parent;
        }
        return null;
    }

    protected static RectTransform FindRectTransformInChildrenByName(GameObject root, string name)
    {
        if (root == null) return null;
        RectTransform[] rects = root.GetComponentsInChildren<RectTransform>(true);
        for (int i = 0; i < rects.Length; i++)
        {
            if (rects[i].gameObject.name == name)
                return rects[i];
        }
        return null;
    }

    protected static RectTransform FindOrCreateChildRect(RectTransform parent, string name)
    {
        if (parent == null) return null;

        Transform found = parent.Find(name);
        if (found != null && found is RectTransform foundRect)
            return foundRect;

        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    protected ScrollRect EnsureDetailedTableScrollRect(RectTransform viewport, RectTransform content, RectTransform table)
    {
        if (viewport.GetComponent<RectMask2D>() == null)
            viewport.gameObject.AddComponent<RectMask2D>();

        Image viewportImage = viewport.GetComponent<Image>();
        if (viewportImage == null)
        {
            viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0f);
        }
        viewportImage.raycastTarget = true;

        ScrollRect scrollRect = viewport.GetComponent<ScrollRect>();
        if (scrollRect == null)
            scrollRect = viewport.gameObject.AddComponent<ScrollRect>();

        scrollRect.viewport = viewport;
        scrollRect.content = content;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 28f;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        scrollRect.verticalScrollbar = null;

        Transform oldScrollbar = table.Find("DetailedTableScrollbar");
        if (oldScrollbar != null)
            oldScrollbar.gameObject.SetActive(false);

        return scrollRect;
    }

    protected Scrollbar EnsureDetailedTableScrollbar(RectTransform table)
    {
        Transform found = table.Find("DetailedTableScrollbar");
        Scrollbar scrollbar = found != null ? found.GetComponent<Scrollbar>() : null;
        if (scrollbar != null)
            return scrollbar;

        GameObject scrollbarGO = new GameObject("DetailedTableScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        scrollbarGO.transform.SetParent(table, false);

        RectTransform scrollbarRT = scrollbarGO.GetComponent<RectTransform>();
        scrollbarRT.anchorMin = new Vector2(1f, 0f);
        scrollbarRT.anchorMax = new Vector2(1f, 1f);
        scrollbarRT.pivot = new Vector2(1f, 0.5f);
        scrollbarRT.offsetMin = new Vector2(-10f, 8f);
        scrollbarRT.offsetMax = new Vector2(-2f, -82f);

        Image track = scrollbarGO.GetComponent<Image>();
        track.color = new Color(1f, 1f, 1f, 0.16f);
        track.raycastTarget = true;

        RectTransform sliding = FindOrCreateChildRect(scrollbarRT, "Sliding Area");
        sliding.anchorMin = Vector2.zero;
        sliding.anchorMax = Vector2.one;
        sliding.offsetMin = new Vector2(0f, 3f);
        sliding.offsetMax = new Vector2(0f, -3f);

        RectTransform handleRT = FindOrCreateChildRect(sliding, "Handle");
        Image handle = handleRT.GetComponent<Image>();
        if (handle == null)
            handle = handleRT.gameObject.AddComponent<Image>();
        handle.color = new Color(1f, 1f, 1f, 0.95f);
        handle.raycastTarget = true;
        handleRT.anchorMin = Vector2.zero;
        handleRT.anchorMax = Vector2.one;
        handleRT.sizeDelta = Vector2.zero;

        scrollbar = scrollbarGO.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.targetGraphic = handle;
        scrollbar.handleRect = handleRT;
        scrollbar.value = 1f;
        return scrollbar;
    }

    protected TextMeshProUGUI EnsureDetailedValueColumn(TextMeshProUGUI text, RectTransform content, string name)
    {
        if (text == null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(content, false);
            text = go.GetComponent<TextMeshProUGUI>();
            text.color = Color.white;
            text.text = string.Empty;
        }
        else if (text.transform.parent != content)
        {
            text.transform.SetParent(content, false);
        }

        ApplyFontOverride(text);
        return text;
    }

    protected void ConfigureDetailedValueText(TextMeshProUGUI text, float minX, float maxX, float height, TextAlignmentOptions alignment)
    {
        if (text == null) return;

        RectTransform rt = text.rectTransform;
        rt.anchorMin = new Vector2(minX, 1f);
        rt.anchorMax = new Vector2(maxX, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, height);

        text.fontSize = 24f;
        text.lineSpacing = 8f;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.richText = true;
        text.margin = new Vector4(4f, 3f, 4f, 3f);
    }

    protected void ConfigureDetailedHeader(RectTransform table, string name, string label, float minX, float maxX, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = FindComponentInChildrenByName<TextMeshProUGUI>(table.gameObject, name);
        if (text == null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(table, false);
            text = go.GetComponent<TextMeshProUGUI>();
        }

        text.text = label;
        text.fontSize = 22f;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(1f, 0.92f, 0.55f, 1f);
        text.alignment = alignment;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        ApplyFontOverride(text);

        RectTransform rt = text.rectTransform;
        rt.anchorMin = new Vector2(minX, 1f);
        rt.anchorMax = new Vector2(maxX, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -17f);
        rt.sizeDelta = new Vector2(0f, 34f);
    }

    protected void ConfigureDetailedHeaderDivider(RectTransform table)
    {
        RectTransform divider = FindOrCreateChildRect(table, "HeaderDivider");
        Image image = divider.GetComponent<Image>();
        if (image == null)
            image = divider.gameObject.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.20f);
        image.raycastTarget = false;

        divider.anchorMin = new Vector2(0f, 1f);
        divider.anchorMax = new Vector2(1f, 1f);
        divider.pivot = new Vector2(0.5f, 1f);
        divider.anchoredPosition = new Vector2(0f, -60f);
        divider.sizeDelta = new Vector2(-18f, 2f);
    }

    protected int GetDetailedRowCount()
    {
        if (_order != null && _order.Length > 0)
            return _order.Length;

        return Mathf.Max(
            CountTextLines(txtDetailedQuestionColumn),
            CountTextLines(txtDetailedTargetColumn),
            CountTextLines(txtDetailedAnswerColumn),
            CountTextLines(txtDetailedTimeColumn),
            CountTextLines(txtDetailedPointColumn),
            CountTextLines(txtDetailedResultColumn),
            1);
    }

    protected static int CountTextLines(TMP_Text text)
    {
        if (text == null || string.IsNullOrEmpty(text.text))
            return 0;

        int count = 1;
        string value = text.text;
        for (int i = 0; i < value.Length; i++)
        {
            if (value[i] == '\n')
                count++;
        }
        return count;
    }

    protected GameObject CreateDetailedPopupRuntime()
    {
        var root = new GameObject("BangDiemChiTietPopup_Runtime");
        var rootCanvas = root.AddComponent<Canvas>();
        rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        rootCanvas.sortingOrder = 999;
        root.AddComponent<GraphicRaycaster>();

        var overlay = new GameObject("Overlay_Bg");
        overlay.transform.SetParent(root.transform, false);
        var overlayImg = overlay.AddComponent<Image>();
        overlayImg.color = detailedPopupOverlayColor;
        var overlayRT = overlay.GetComponent<RectTransform>();
        overlayRT.anchorMin = Vector2.zero;
        overlayRT.anchorMax = Vector2.one;
        overlayRT.sizeDelta = Vector2.zero;

        var card = new GameObject("PopupCard");
        card.transform.SetParent(root.transform, false);
        var cardImg = card.AddComponent<Image>();
        cardImg.color = detailedPopupCardColor;
        var cardRT = card.GetComponent<RectTransform>();
        cardRT.anchorMin = new Vector2(0.5f, 0.5f);
        cardRT.anchorMax = new Vector2(0.5f, 0.5f);
        cardRT.sizeDelta = new Vector2(980f, 640f);

        // Title
        var title = new GameObject("TxtSummary");
        title.transform.SetParent(card.transform, false);
        var titleText = title.AddComponent<TextMeshProUGUI>();
        titleText.text = "KẾT QUẢ THI CHI TIẾT";
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.fontSize = 28;
        titleText.fontStyle = FontStyles.Bold;
        titleText.color = Color.white;
        var titleRT = title.GetComponent<RectTransform>();
        titleRT.anchorMin = new Vector2(0f, 1f);
        titleRT.anchorMax = new Vector2(1f, 1f);
        titleRT.pivot = new Vector2(0.5f, 1f);
        titleRT.anchoredPosition = new Vector3(0f, -25f, 0f);
        titleRT.sizeDelta = new Vector2(0f, 40f);

        // Header Table
        var header = new GameObject("HeaderLine");
        header.transform.SetParent(card.transform, false);
        var headerImg = header.AddComponent<Image>();
        headerImg.color = detailedPopupAccentColor;
        var headerRT = header.GetComponent<RectTransform>();
        headerRT.anchorMin = new Vector2(0f, 1f);
        headerRT.anchorMax = new Vector2(1f, 1f);
        headerRT.pivot = new Vector2(0.5f, 1f);
        headerRT.anchoredPosition = new Vector3(0f, -80f, 0f);
        headerRT.sizeDelta = new Vector2(-40f, 2f);

        // Table Columns Container
        var table = new GameObject("TableContainer");
        table.transform.SetParent(card.transform, false);
        var tableRT = table.GetComponent<RectTransform>();
        tableRT.anchorMin = new Vector2(0f, 0.15f);
        tableRT.anchorMax = new Vector2(1f, 0.83f);
        tableRT.sizeDelta = new Vector2(-60f, 0f);

        // Col 1: Question
        var c1 = new GameObject("ColQuestion");
        c1.transform.SetParent(table.transform, false);
        var txtC1 = c1.AddComponent<TextMeshProUGUI>();
        txtC1.fontSize = 18;
        txtC1.color = Color.white;
        txtC1.alignment = TextAlignmentOptions.TopLeft;
        var rtC1 = c1.GetComponent<RectTransform>();
        rtC1.anchorMin = new Vector2(0f, 0f);
        rtC1.anchorMax = new Vector2(0.28f, 1f);
        rtC1.sizeDelta = Vector2.zero;

        // Col 2: Answer
        var c2 = new GameObject("ColAnswer");
        c2.transform.SetParent(table.transform, false);
        var txtC2 = c2.AddComponent<TextMeshProUGUI>();
        txtC2.fontSize = 18;
        txtC2.color = Color.white;
        txtC2.alignment = TextAlignmentOptions.TopLeft;
        var rtC2 = c2.GetComponent<RectTransform>();
        rtC2.anchorMin = new Vector2(0.30f, 0f);
        rtC2.anchorMax = new Vector2(0.58f, 1f);
        rtC2.sizeDelta = Vector2.zero;

        // Col 3: Time
        var c3 = new GameObject("ColTime");
        c3.transform.SetParent(table.transform, false);
        var txtC3 = c3.AddComponent<TextMeshProUGUI>();
        txtC3.fontSize = 18;
        txtC3.color = Color.white;
        txtC3.alignment = TextAlignmentOptions.Top;
        var rtC3 = c3.GetComponent<RectTransform>();
        rtC3.anchorMin = new Vector2(0.60f, 0f);
        rtC3.anchorMax = new Vector2(0.72f, 1f);
        rtC3.sizeDelta = Vector2.zero;

        // Col 4: Point
        var c4 = new GameObject("ColPoint");
        c4.transform.SetParent(table.transform, false);
        var txtC4 = c4.AddComponent<TextMeshProUGUI>();
        txtC4.fontSize = 18;
        txtC4.color = Color.white;
        txtC4.alignment = TextAlignmentOptions.Top;
        var rtC4 = c4.GetComponent<RectTransform>();
        rtC4.anchorMin = new Vector2(0.74f, 0f);
        rtC4.anchorMax = new Vector2(0.84f, 1f);
        rtC4.sizeDelta = Vector2.zero;

        // Col 5: Result
        var c5 = new GameObject("ColResult");
        c5.transform.SetParent(table.transform, false);
        var txtC5 = c5.AddComponent<TextMeshProUGUI>();
        txtC5.fontSize = 18;
        txtC5.color = Color.white;
        txtC5.alignment = TextAlignmentOptions.Top;
        var rtC5 = c5.GetComponent<RectTransform>();
        rtC5.anchorMin = new Vector2(0.86f, 0f);
        rtC5.anchorMax = new Vector2(1.00f, 1f);
        rtC5.sizeDelta = Vector2.zero;

        // Button Confirm
        var btn = new GameObject("BtnConfirm");
        btn.transform.SetParent(card.transform, false);
        btn.AddComponent<Image>().color = detailedPopupAccentColor;
        var btnComp = btn.AddComponent<Button>();
        var btnRT = btn.GetComponent<RectTransform>();
        btnRT.anchorMin = new Vector2(0.5f, 0f);
        btnRT.anchorMax = new Vector2(0.5f, 0f);
        btnRT.pivot = new Vector2(0.5f, 0f);
        btnRT.anchoredPosition = new Vector3(0f, 25f, 0f);
        btnRT.sizeDelta = new Vector2(240f, 50f);

        var btnText = new GameObject("Text");
        btnText.transform.SetParent(btn.transform, false);
        var txtBtn = btnText.AddComponent<TextMeshProUGUI>();
        txtBtn.text = "XÁC NHẬN";
        txtBtn.alignment = TextAlignmentOptions.Center;
        txtBtn.fontSize = 16;
        txtBtn.fontStyle = FontStyles.Bold;
        txtBtn.color = Color.white;
        var rtBtnText = btnText.GetComponent<RectTransform>();
        rtBtnText.anchorMin = Vector2.zero;
        rtBtnText.anchorMax = Vector2.one;
        rtBtnText.sizeDelta = Vector2.zero;

        BindDetailedPopupReferencesFromHierarchy(root);

        if (quizFontOverride != null)
        {
            titleText.font = quizFontOverride;
            txtC1.font = quizFontOverride;
            txtC2.font = quizFontOverride;
            txtC3.font = quizFontOverride;
            txtC4.font = quizFontOverride;
            txtC5.font = quizFontOverride;
            txtBtn.font = quizFontOverride;
        }

        return root;
    }

#if UNITY_EDITOR
    protected void EnsureDetailedPopupHierarchyInEditor()
    {
        if (Application.isPlaying) return;
        if (detailedPopupRoot == null)
        {
            var found = GameObject.Find("BangDiemChiTietPopup_Runtime");
            if (found != null) detailedPopupRoot = found;
        }
        if (detailedPopupRoot == null)
            RebuildDetailedPopupHierarchyInEditor();
    }

    protected void RebuildDetailedPopupHierarchyInEditor()
    {
        if (detailedPopupRoot != null)
        {
            DestroyImmediate(detailedPopupRoot);
            detailedPopupRoot = null;
        }
        detailedPopupRoot = CreateDetailedPopupRuntime();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
#endif

    protected static void SetColumnAnchorMaxX(RectTransform t, float newMaxX)
    {
        if (t == null) return;
        var min = t.anchorMin;
        var max = t.anchorMax;
        t.anchorMax = new Vector2(newMaxX, max.y);
    }
    #endregion

    #region Basic Scene Bindings & Font overrides
    protected Color GetButtonBaseColor(Button btn)
    {
        if (btn == null) return Color.white;
        var img = btn.GetComponent<Image>();
        if (img != null) return img.color;
        var block = btn.colors;
        return block.normalColor;
    }

    protected void ConfigureFinalPopupButtonVisuals()
    {
        if (finalPopupRoot == null) return;

        Button menu = ResolveFinalPopupButton(buttonMenu, "Button Home", "ButtonMenu", "Button Menu");
        Button restart = ResolveFinalPopupButton(buttonRestart, "ButtonRestart", "Button Restart");
        Button exit = ResolveFinalPopupButton(buttonExit, "ButtonExit", "Button Exit", "Exit");
        ButtonManager menuManager = ResolveFinalPopupButtonManager("Button Home", "ButtonMenu", "Button Menu");
        ButtonManager restartManager = ResolveFinalPopupButtonManager("ButtonRestart", "Button Restart");
        ButtonManager exitManager = ResolveFinalPopupButtonManager("ButtonExit", "Button Exit", "Exit");

        Color actionColor = new Color(1f, 0.13725491f, 0.27450982f, 1f);
        Color actionHoverColor = new Color(1f, 0.38f, 0.52f, 1f);
        Color actionPressedColor = new Color(0.78f, 0.04f, 0.16f, 1f);

        ConfigureFinalCircleButton(menu, actionColor, actionHoverColor, actionPressedColor);
        ConfigureFinalCircleButton(restart, actionColor, actionHoverColor, actionPressedColor);
        ConfigureFinalButtonIconColor(menu, Color.white);
        ConfigureFinalButtonIconColor(restart, Color.white);
        ConfigureFinalHoverFeedback(
            ResolveFinalPopupButtonObject(menu, menuManager, "Button Home", "ButtonMenu", "Button Menu"),
            menu != null ? menu.GetComponent<Image>() : null,
            actionColor,
            actionHoverColor,
            actionPressedColor);
        ConfigureFinalHoverFeedback(
            ResolveFinalPopupButtonObject(restart, restartManager, "ButtonRestart", "Button Restart"),
            restart != null ? restart.GetComponent<Image>() : null,
            actionColor,
            actionHoverColor,
            actionPressedColor);

        Color closeColor = new Color(0.82f, 0.08f, 0.16f, 1f);
        Color closeHoverColor = new Color(1f, 0.18f, 0.28f, 1f);
        Color closePressedColor = new Color(0.62f, 0.02f, 0.08f, 1f);
        ConfigureFinalCircleButton(exit, closeColor, closeHoverColor, closePressedColor);
        ConfigureFinalButtonIconColor(exit, Color.white);
        ConfigureFinalHoverFeedback(
            ResolveFinalPopupButtonObject(exit, exitManager, "ButtonExit", "Button Exit", "Exit"),
            exit != null ? exit.GetComponent<Image>() : null,
            closeColor,
            closeHoverColor,
            closePressedColor);
    }

    protected Button ResolveFinalPopupButton(Button current, params string[] names)
    {
        if (current != null && IsChildOfRoot(current.transform, finalPopupRoot != null ? finalPopupRoot.transform : null))
            return current;
        if (finalPopupRoot == null || names == null) return null;

        for (int i = 0; i < names.Length; i++)
        {
            Button found = FindComponentInChildrenByName<Button>(finalPopupRoot, names[i]);
            if (found != null) return found;
        }

        return null;
    }

    protected ButtonManager ResolveFinalPopupButtonManager(params string[] names)
    {
        if (finalPopupRoot == null || names == null) return null;

        for (int i = 0; i < names.Length; i++)
        {
            ButtonManager found = FindComponentInChildrenByName<ButtonManager>(finalPopupRoot, names[i]);
            if (found != null) return found;
        }

        return null;
    }

    protected GameObject ResolveFinalPopupButtonObject(Button button, ButtonManager manager, params string[] names)
    {
        if (button != null) return button.gameObject;
        if (manager != null) return manager.gameObject;
        if (finalPopupRoot == null || names == null) return null;

        for (int i = 0; i < names.Length; i++)
        {
            RectTransform found = FindRectTransformInChildrenByName(finalPopupRoot, names[i]);
            if (found != null) return found.gameObject;
        }

        return null;
    }

    protected void ConfigureFinalCircleButton(Button button, Color normal, Color highlighted, Color pressed)
    {
        if (button == null) return;

        Image image = button.GetComponent<Image>();
        if (image != null)
        {
            image.color = normal;
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            button.targetGraphic = image;
        }

        button.transition = Selectable.Transition.ColorTint;
        button.spriteState = new SpriteState();

        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = highlighted;
        colors.selectedColor = highlighted;
        colors.pressedColor = pressed;
        colors.disabledColor = new Color(normal.r, normal.g, normal.b, 0.45f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    protected void ConfigureFinalHoverFeedback(GameObject target, Graphic graphic, Color normal, Color highlighted, Color pressed)
    {
        if (target == null) return;

        Transform targetTransform = target.transform;
        if (!_finalPopupButtonBaseScales.TryGetValue(targetTransform, out Vector3 baseScale))
        {
            baseScale = targetTransform.localScale;
            _finalPopupButtonBaseScales[targetTransform] = baseScale;
        }

        SetFinalHoverVisual(targetTransform, graphic, normal, baseScale);

        EventTrigger trigger = target.GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = target.AddComponent<EventTrigger>();

        if (trigger.triggers == null)
            trigger.triggers = new List<EventTrigger.Entry>();

        RemoveFinalHoverEntries(trigger);

        AddFinalHoverEntry(trigger, EventTriggerType.PointerEnter, _ =>
            SetFinalHoverVisual(targetTransform, graphic, highlighted, baseScale * 1.08f));
        AddFinalHoverEntry(trigger, EventTriggerType.PointerExit, _ =>
            SetFinalHoverVisual(targetTransform, graphic, normal, baseScale));
        AddFinalHoverEntry(trigger, EventTriggerType.PointerDown, _ =>
            SetFinalHoverVisual(targetTransform, graphic, pressed, baseScale * 0.96f));
        AddFinalHoverEntry(trigger, EventTriggerType.PointerUp, _ =>
            SetFinalHoverVisual(targetTransform, graphic, highlighted, baseScale * 1.08f));
    }

    protected void RemoveFinalHoverEntries(EventTrigger trigger)
    {
        if (trigger == null || trigger.triggers == null) return;

        for (int i = trigger.triggers.Count - 1; i >= 0; i--)
        {
            EventTriggerType type = trigger.triggers[i].eventID;
            if (type == EventTriggerType.PointerEnter ||
                type == EventTriggerType.PointerExit ||
                type == EventTriggerType.PointerDown ||
                type == EventTriggerType.PointerUp)
            {
                trigger.triggers.RemoveAt(i);
            }
        }
    }

    protected void AddFinalHoverEntry(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> callback)
    {
        if (trigger == null) return;

        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(callback);
        trigger.triggers.Add(entry);
    }

    protected void SetFinalHoverVisual(Transform target, Graphic graphic, Color color, Vector3 scale)
    {
        if (graphic != null)
            graphic.color = color;

        if (target != null)
            target.localScale = scale;
    }

    protected void ConfigureFinalButtonIconColor(Button button, Color color)
    {
        if (button == null) return;

        Graphic[] graphics = button.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];
            if (graphic == null || graphic.gameObject == button.gameObject) continue;
            graphic.color = color;
        }

        TMP_Text[] texts = button.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == null) continue;
            texts[i].color = color;
            texts[i].fontStyle = FontStyles.Bold;
        }
    }

    protected void BindEndTestButton()
    {
        if (buttonEndTest == null) return;
        buttonEndTest.onClick = new UnityEngine.Events.UnityEvent();
        buttonEndTest.onClick.AddListener(UI_EndTest_Call);
    }

    protected virtual void UI_EndTest_Call() {}

    protected void ApplyQuizFontOverride()
    {
        if (quizFontOverride == null) return;

        var texts = GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
            ApplyFontOverride(texts[i]);
    }

    protected void ApplyFontOverride(TMP_Text text)
    {
        if (text == null || quizFontOverride == null) return;

        text.font = quizFontOverride;
        if (quizFontOverride.material != null)
            text.fontSharedMaterial = quizFontOverride.material;

        text.UpdateMeshPadding();
        text.SetAllDirty();
    }

    protected virtual void OnMenuClicked()
    {
        Time.timeScale = 1f;
        SceneTransitionLoader.Load(mainHomeSceneName, transitionLoadingScreenPrefab);
    }

    protected virtual void OnRestartClicked()
    {
        Time.timeScale = 1f;
        SceneTransitionLoader.ReloadActiveScene(transitionLoadingScreenPrefab);
    }

    protected virtual void OnExitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    #endregion

    #region Missing Utility Methods (stubs used by subclasses)
    /// <summary>
    /// Kiểm tra cấu hình gameplay có hợp lệ không (pool và order đã sẵn sàng).
    /// </summary>
    protected bool ValidateGameplayConfiguration(string context)
    {
        if (_pool == null || _pool.Count == 0)
        {
            Debug.LogWarning($"[{context}] ValidateGameplayConfiguration: Pool rỗng hoặc null.");
            return false;
        }

        if (_order == null || _order.Length == 0)
        {
            Debug.LogWarning($"[{context}] ValidateGameplayConfiguration: Order rỗng hoặc null.");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Hiển thị thông báo lỗi trên loading UI rồi trả về null để caller dùng yield return.
    /// </summary>
    protected IEnumerator AbortBeginFlowAfterError(string context, string message)
    {
        Debug.LogError($"[{context}] AbortBeginFlowAfterError: {message}");

        if (loadingTextTMP != null)
            loadingTextTMP.text = message;

        SetLoadingUI(0f);
        yield return new WaitForSeconds(2f);

        if (loadingRoot != null) loadingRoot.SetActive(false);
        if (canvasStartRoot != null) canvasStartRoot.SetActive(requireStartClick);

        _beginFlowRunning = false;
        _locked = true;
    }

    /// <summary>
    /// Xóa cache UI (timer, header, score) để buộc vẽ lại từ đầu.
    /// </summary>
    protected void InvalidateUiCache()
    {
        _lastLoadingPct = -1;

        // Xóa text UI cơ bản để tránh hiển thị giá trị cũ
        if (txtCurrentIndexGreen != null) txtCurrentIndexGreen.text = string.Empty;
        if (txtTotalWhite != null)        txtTotalWhite.text        = string.Empty;
        if (txtScoreNumber != null)       txtScoreNumber.text       = string.Empty;
        if (txtTime != null)              txtTime.text              = string.Empty;
        _lastTimerSecondShown = -1;
        if (imgProgressFill != null)      imgProgressFill.fillAmount = 1f;
    }

    /// <summary>
    /// Kiểm tra pool và order có đủ câu hỏi để bắt đầu chơi không.
    /// </summary>
    protected bool HasPlayableQuestionSet(string context)
    {
        if (_pool == null || _pool.Count == 0)
        {
            Debug.LogWarning($"[{context}] HasPlayableQuestionSet: Pool rỗng.");
            return false;
        }

        if (_order == null || _order.Length == 0)
        {
            Debug.LogWarning($"[{context}] HasPlayableQuestionSet: Order rỗng.");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Thử lấy address để preload. Trả về true nếu có address hợp lệ.
    /// </summary>
    protected bool TryResolveAddressForLoad(AircraftData data, out string address)
    {
        address = ResolveAddress(data);
        return !string.IsNullOrWhiteSpace(address);
    }

#if UNITY_ADDRESSABLES || ADDRESSABLES
    protected bool BeginFirstAircraftPreload(string context)
    {
        if (!useAddressables) return false;

        BuildPool();
        BuildOrder();
        _preloadOrderBuilt = true;

        if (!HasPlayableQuestionSet(context))
        {
            _preloadOrderBuilt = false;
            return false;
        }

        if (!TryResolveAddressForLoad(_pool[_order[0]], out string address))
        {
            Debug.LogWarning($"[{context}] Cannot preload first aircraft because address is empty: {GetAircraftName(_pool[_order[0]])}");
            _preloadOrderBuilt = false;
            return false;
        }

        ReleasePreloadHandle();
        _preloadOrderBuilt = true;

        _modelLoading = true;
        _modelLoadProgress01 = 0f;
        Debug.Log($"[{context}] Preloading first aircraft '{GetAircraftName(_pool[_order[0]])}' from '{address}'.");
        _preloadHandle = Addressables.LoadAssetAsync<GameObject>(address);
        return true;
    }

    protected IEnumerator WaitForFirstAircraftPreload(string context, float progressFrom, float progressTo, float timeoutSeconds)
    {
        if (!_preloadOrderBuilt || !_preloadHandle.HasValue || !_preloadHandle.Value.IsValid())
            yield break;

        AsyncOperationHandle<GameObject> handle = _preloadHandle.Value;
        float elapsed = 0f;

        while (!handle.IsDone && elapsed < timeoutSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            _modelLoadProgress01 = Mathf.Clamp01(handle.PercentComplete);
            SetLoadingUI(Mathf.Lerp(progressFrom, progressTo, _modelLoadProgress01));
            yield return null;
        }

        if (!handle.IsDone)
        {
            Debug.LogWarning($"[{context}] First aircraft preload timed out. Continuing with normal Addressables instantiate.");
            _modelLoading = false;
            _modelLoadProgress01 = 0f;
            ReleasePreloadHandle();
            yield break;
        }

        _modelLoadProgress01 = 1f;
        _modelLoading = false;

        if (handle.Status != AsyncOperationStatus.Succeeded)
        {
            string error = handle.OperationException != null ? handle.OperationException.Message : "unknown error";
            Debug.LogWarning($"[{context}] First aircraft preload failed: {error}");
            _modelLoading = false;
            _modelLoadProgress01 = 0f;
            ReleasePreloadHandle();
            yield break;
        }

        SetLoadingUI(progressTo);
        yield return null;
    }

    /// <summary>
    /// Tải sẵn (chỉ nạp asset, chưa Instantiate) mô hình của câu kế tiếp. Khi tới câu đó,
    /// InstantiateAsync gần như tức thì vì bundle đã nằm trong RAM.
    /// </summary>
    protected void PrefetchNextQuestionModel()
    {
        if (!prefetchNextQuestion || !useAddressables) return;
        if (_order == null || _pool.Count == 0) return;

        int next = _qIndex + 1;
        if (next < 0 || next >= _order.Length)
        {
            ReleaseNextPrefetch();
            return;
        }

        if (!TryResolveAddressForLoad(_pool[_order[next]], out string address)) return;
        if (_nextPrefetchHandle.HasValue && _nextPrefetchAddress == address) return;

        ReleaseNextPrefetch();
        _nextPrefetchAddress = address;
        _nextPrefetchHandle = Addressables.LoadAssetAsync<GameObject>(address);
    }

    protected void ReleaseNextPrefetch()
    {
        if (_nextPrefetchHandle.HasValue && _nextPrefetchHandle.Value.IsValid())
        {
            try { Addressables.Release(_nextPrefetchHandle.Value); }
            catch { }
        }

        _nextPrefetchHandle = null;
        _nextPrefetchAddress = null;
    }

    protected void ReleasePreloadHandle()
    {
        if (_preloadHandle.HasValue && _preloadHandle.Value.IsValid())
        {
            try { Addressables.Release(_preloadHandle.Value); }
            catch { }
        }

        _preloadHandle = null;
        _preloadOrderBuilt = false;
    }
#endif

    /// <summary>
    /// Tách các Canvas runtime (bảng điểm, popup) ra khỏi Canvas tĩnh để tránh xung đột sort order.
    /// Đây là stub an toàn — subclass override nếu cần hành vi đặc biệt.
    /// </summary>
    protected virtual void IsolateDynamicUiCanvases()
    {
        // Stub: detailedPopupRoot đã được tạo dưới dạng ScreenSpaceOverlay riêng biệt
        // trong CreateDetailedPopupRuntime() nên không cần thêm gì ở đây.
    }

    /// <summary>
    /// Giải phóng handle preload Addressables nếu có. Gọi trong OnDestroy của subclass.
    /// </summary>
    protected void ReleasePrefetchedModel()
    {
        StopActiveModelRoutines();

#if UNITY_ADDRESSABLES || ADDRESSABLES
        ReleasePreloadHandle();
        ReleaseNextPrefetch();

        if (_currentAddrInstantiateHandle.HasValue && _currentAddrInstantiateHandle.Value.IsValid())
        {
            try { Addressables.ReleaseInstance(_currentAddrInstantiateHandle.Value); }
            catch { }
        }
        _currentAddrInstantiateHandle = null;
        _currentInstance = null;
#else
        if (_currentInstance != null)
        {
            Destroy(_currentInstance);
            _currentInstance = null;
        }
#endif
    }
    #endregion
}
