using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
#if UNITY_ADDRESSABLES || ADDRESSABLES
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

public class NhapTenUIController : AircraftGameplayController
{
    #region Inspector - Input Field & Visuals
    [Header("Input Options")]
    [SerializeField] private TMP_InputField inputAnswer;
    [SerializeField] private Image imgAnswer;
    [SerializeField] private Image imgAnswerCheck;
    [SerializeField] private TMP_Text txtCorrectAnswer;
    [SerializeField] private bool showCorrectAnswerOnWrong = true;
    #endregion

    private Color _defaultAnswerColor;
    private Color _defaultAnswerCheckColor;
    private string _currentCorrectName;

    private enum NotiKind { Correct, Wrong, Unentered, Timeout }

    #region Unity Lifecycle
    private void Awake()
    {
        _locked = true;
        _isInitialized = false;

        CacheDefaultColors();
        BindAllListenersOnce();

        if (finalPopupRoot) finalPopupRoot.SetActive(false);
        EnsureDetailedPopupBuilt();
        SetDetailedPopupActive(false);
        ResolveNhapTenRuntimeReferences();
        BindEndTestButton();
        // ApplyQuizFontOverride(); // Tạm thời bỏ override font vì Lato-Black SDF không hỗ trợ tiếng Việt đầy đủ
        IsolateDynamicUiCanvases();

        if (orbitController == null)
        {
            var cam = Camera.main;
            if (cam != null) orbitController = cam.GetComponent<AutoFitCameraToSpawnedPlane>();
        }

        ApplyEnterSceneState();
    }

    private void Start()
    {
        if (finalPopupRoot) finalPopupRoot.SetActive(false);
        HideCorrectAnswer();

        if (!requireStartClick)
            UI_Begin();
    }

    private void OnDestroy()
    {
        ReleasePrefetchedModel();
    }

    private void OnValidate()
    {
#if UNITY_EDITOR
        if (Application.isPlaying) return;
        if (_isBuildingDetailedPopupInEditor) return;

        ResolveNhapTenRuntimeReferences();

        _isBuildingDetailedPopupInEditor = true;
        try
        {
            EnsureDetailedPopupHierarchyInEditor();
            ApplyQuizFontOverride();
        }
        finally
        {
            _isBuildingDetailedPopupInEditor = false;
        }
#endif
    }

    private void Update()
    {
        if (!_isInitialized) return;
        if (_pool.Count == 0) return;
        if (_enteredText == null || _revealed == null || _wasCorrect == null) return;

        // Đang dừng sau câu sai: Enter / Space / → để sang câu. Bỏ qua phím Enter của chính lần nộp đáp án.
        if (_pausedAfterWrong && Time.frameCount > _submitFrame)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                NextQuestion();
                return;
            }
        }

        if (_locked) return;
        if (_waitingAutoNext) return;
        if (!_modelReady) return; // mô hình chưa hiện thì chưa tính giờ

        _timeLeft -= Time.deltaTime;
        // Luyện tập: không giới hạn thời gian (vẫn đo để ghi vào bảng điểm).
        if (_timeLeft < 0f && !IsPractice) _timeLeft = 0f;

        if (_remainingTimePerQuestion != null && _qIndex < _remainingTimePerQuestion.Length)
            _remainingTimePerQuestion[_qIndex] = _timeLeft;

        UpdateTimerUI();

        if (!IsPractice && _timeLeft <= 0f && !_timeUpHandledThisQuestion)
        {
            _timeUpHandledThisQuestion = true;

            if (!_revealed[_qIndex])
                CommitUnansweredAsWrong();
            if (showCorrectAnswerOnWrong && !_wasCorrect[_qIndex]) ShowCorrectAnswerNow();
            ShowResult(NotiKind.Timeout, _wasCorrect[_qIndex]);
        }
    }

    private int _submitFrame = -1;

    /// <summary>Đúng: báo rồi tự sang câu. Sai/hết giờ: báo, hiện đáp án đúng và dừng chờ Enter / nút Tiếp.</summary>
    private void ShowResult(NotiKind kind, bool wasCorrect)
    {
        if (!wasCorrect && (pauseOnWrongAnswer || IsPractice))
        {
            _locked = true;
            LockInput(true);
            _pausedAfterWrong = true;
            ShowNotification(kind);
            return;
        }

        ShowNotiAndAutoNext(kind);
    }
    #endregion

    #region Scene Flow
    private void ApplyEnterSceneState()
    {
        if (canvasStartRoot) canvasStartRoot.SetActive(requireStartClick);
        // NhapTen scene canvas root might be referenced under a child variable:
        // We will look for standard references in parent. In NhapTen this is the canvasStartRoot and child canvas container.
        // Let's toggle the canvasStartRoot. The gameplay canvas is toggled via base hierarchy or direct field.
        // To be safe, we will find the sibling of canvasStartRoot or let active hierarchy toggle.
        if (canvasStartRoot != null && !requireStartClick) canvasStartRoot.SetActive(false);
        if (loadingRoot) loadingRoot.SetActive(false);

        _locked = true;
        LockInput(true);

        InvalidateUiCache();
        SetLoadingUI(0f);

        _timeLeft = Mathf.Max(1f, secondsPerQuestion);
        UpdateTimerUI();
    }

    public void PreloadFirstAircraftAsync()
    {
#if UNITY_ADDRESSABLES || ADDRESSABLES
        BeginFirstAircraftPreload("NhapTen Preload");
#endif
    }

    public void UI_Begin()
    {
        if (_beginFlowRunning) return;
        if (_isInitialized) return;

        StartCoroutine(BeginFlowRoutine());
    }

    private IEnumerator BeginFlowRoutine()
    {
        _beginFlowRunning = true;

        if (canvasStartRoot) canvasStartRoot.SetActive(false);

        if (loadingRoot)
        {
            loadingRoot.SetActive(true);
            Canvas.ForceUpdateCanvases();
        }

        // Trong Nhập Tên, canvas gameplay thường là canvas con cùng cấp được kích hoạt sau loading
        GameObject canvasGameplay = null;
        if (inputAnswer != null)
        {
            Transform currentTransform = inputAnswer.transform;
            while (currentTransform != null)
            {
                if (currentTransform.name == "CanvasGameplay" || currentTransform.name == "CanvasNhapTen")
                {
                    canvasGameplay = currentTransform.gameObject;
                    break;
                }
                currentTransform = currentTransform.parent;
            }
            if (canvasGameplay == null)
            {
                Canvas c = inputAnswer.GetComponentInParent<Canvas>(true);
                if (c != null) canvasGameplay = c.gameObject;
            }
        }
        if (canvasGameplay == null) canvasGameplay = GameObject.Find("CanvasGameplay") ?? GameObject.Find("CanvasNhapTen");

        if (canvasGameplay != null) canvasGameplay.SetActive(false);

        _locked = true;
        LockInput(true);

        SetLoadingUI(0.03f);
        yield return null;

#if UNITY_ADDRESSABLES || ADDRESSABLES
        if (_preloadOrderBuilt)
        {
            SetLoadingUI(0.35f);
            yield return null;
        }
        else
#endif
        {
            SetLoadingUI(0.15f);
            BuildPool();
            yield return null;

            SetLoadingUI(0.35f);
            BuildOrder();
            yield return null;
        }

        if (!ValidateGameplayConfiguration("NhapTen"))
        {
            yield return AbortBeginFlowAfterError("NhapTen", "CẤU HÌNH NHẬP TÊN CHƯA HỢP LỆ");
            yield break;
        }

        _modelLoadProgress01 = 0f;
        _modelLoading = false;

        SetLoadingUI(0.55f);
#if UNITY_ADDRESSABLES || ADDRESSABLES
        if (_preloadOrderBuilt)
            yield return WaitForFirstAircraftPreload("NhapTen Preload", 0.55f, 0.90f, firstAircraftPreloadTimeoutSeconds);
#endif

        SetLoadingUI(0.90f);
        _isInitialized = true;

        _firstSpawnReady = false;
        StartQuiz();

        float safeTimeout = Mathf.Max(5f, firstAircraftSpawnTimeoutSeconds);
        float t = 0f;

        while (!_firstSpawnReady && t < safeTimeout)
        {
            t += Time.unscaledDeltaTime;

            if (contributeModelLoadToLoadingUI && _modelLoading)
            {
                float mapped = Mathf.Lerp(0.90f, 0.99f, Mathf.Clamp01(_modelLoadProgress01));
                SetLoadingUI(mapped);
            }
            else
            {
                SetLoadingUI(0.97f);
            }

            yield return null;
        }

        if (!_firstSpawnReady || _currentInstance == null)
        {
            yield return AbortBeginFlowAfterError("NhapTen", "KHÔNG TẢI ĐƯỢC MÔ HÌNH MÁY BAY");
            yield break;
        }

        SetLoadingUI(1.0f);
        yield return null;

        if (loadingRoot) loadingRoot.SetActive(false);
        if (canvasGameplay != null) canvasGameplay.SetActive(true);

        // Removed dangerous fallback logic that could throw NullReferenceException if parent is null.
        // We already correctly activated canvasGameplay above.

        _locked = false;
        LockInput(false);

        _beginFlowRunning = false;
    }
    #endregion

    #region Quiz Controls
    private void StartQuiz()
    {
        _score = 0;
        _correctCount = 0;
        _qIndex = 0;
        _waitingAutoNext = false;
        _timeUpHandledThisQuestion = false;
        InvalidateUiCache();
        if (finalPopupRoot) finalPopupRoot.SetActive(false);
        SetDetailedPopupActive(false);
        HideNotificationImmediate();

        LoadQuestion(0);
    }

    private void LoadQuestion(int qIndex)
    {
        StopAutoNext();

        _timeUpHandledThisQuestion = false;
        _locked = true;
        LockInput(true);

        _qIndex = Mathf.Clamp(qIndex, 0, Mathf.Max(0, _order.Length - 1));

        var data = _pool[_order[_qIndex]];
        _currentCorrectName = GetAircraftName(data);

        if (_correctAnswerPerQuestion != null && _qIndex < _correctAnswerPerQuestion.Length)
            _correctAnswerPerQuestion[_qIndex] = _currentCorrectName;

        if (_aircraftNamePerQuestion != null && _qIndex < _aircraftNamePerQuestion.Length)
            _aircraftNamePerQuestion[_qIndex] = _currentCorrectName;

        Spawn(data);

        HideCorrectAnswer();
        ResetAnswerVisual();

        UpdateHeaderUI();
        UpdateScoreUI();

        float defaultTime = Mathf.Max(1f, secondsPerQuestion);
        if (_remainingTimePerQuestion != null && _qIndex < _remainingTimePerQuestion.Length)
            _timeLeft = Mathf.Clamp(_remainingTimePerQuestion[_qIndex], 0f, defaultTime);
        else
            _timeLeft = defaultTime;

        if (!_revealed[_qIndex] && _timeLeft <= 0f)
            _timeLeft = defaultTime;

        UpdateTimerUI();

        RestoreIfAlreadyAnswered();

        _locked = _revealed[_qIndex];
        LockInput(_locked);
    }

    public void UI_Prev() => PrevQuestion();
    public void UI_Next() => NextQuestion();
    public void UI_Restart() => OnRestartClicked();

    private void PrevQuestion()
    {
        if (!_isInitialized) return;
        if (_waitingAutoNext) return;
        if (_qIndex <= 0) return;

        LoadQuestion(_qIndex - 1);
    }

    private void NextQuestion()
    {
        if (!_isInitialized) return;
        if (_waitingAutoNext) return;
        if (!_modelReady) return; // đang tải mô hình: không cho bỏ qua câu (tránh bị chấm sai oan)

        if (_pausedAfterWrong)
        {
            // Người học đã xem đáp án đúng, giờ sang câu.
            _pausedAfterWrong = false;
            GoNextAfterNoti();
            return;
        }

        if (!_revealed[_qIndex])
        {
            CommitUnansweredAsWrong();
            if (showCorrectAnswerOnWrong) ShowCorrectAnswerNow();
            ShowNotiAndAutoNext(NotiKind.Unentered);
            return;
        }

        if (showCorrectAnswerOnWrong && !_wasCorrect[_qIndex]) ShowCorrectAnswerNow();
        ShowNotiAndAutoNext(_wasCorrect[_qIndex] ? NotiKind.Correct : NotiKind.Wrong);
    }

    private void GoNextAfterNoti()
    {
        if (_order == null || _qIndex >= _order.Length - 1)
        {
            FinishQuizAndShowPopup();
            return;
        }

        LoadQuestion(_qIndex + 1);
    }

    protected override void UI_EndTest_Call()
    {
        if (!_isInitialized) return;
        if (finalPopupRoot != null && finalPopupRoot.activeInHierarchy) return;
        if (detailedPopupRoot != null && detailedPopupRoot.activeInHierarchy) return;

        StopAutoNext();
        _waitingAutoNext = false;
        _timeUpHandledThisQuestion = true;
        _locked = true;
        LockInput(true);

        CloseEndTestPopup();
        HideNotificationImmediate();
        FillUnansweredQuestionsWithZeroLocal();
        BuildDetailedPopupContent();
        ShowDetailedPopup();
    }

    private void FillUnansweredQuestionsWithZeroLocal()
    {
        if (_order == null) return;

        for (int i = 0; i < _order.Length; i++)
        {
            string correctAnswer = _correctAnswerPerQuestion != null ? _correctAnswerPerQuestion[i] : GetAircraftName(_pool[_order[i]]);
            if (string.IsNullOrWhiteSpace(correctAnswer)) correctAnswer = GetAircraftName(_pool[_order[i]]);

            if (_correctAnswerPerQuestion != null && i < _correctAnswerPerQuestion.Length && string.IsNullOrWhiteSpace(_correctAnswerPerQuestion[i]))
                _correctAnswerPerQuestion[i] = correctAnswer;

            // Map variables to parent's tracking arrays so table builder works
            if (_aircraftNamePerQuestion != null && i < _aircraftNamePerQuestion.Length && string.IsNullOrWhiteSpace(_aircraftNamePerQuestion[i]))
                _aircraftNamePerQuestion[i] = correctAnswer;

            if (_revealed != null && i < _revealed.Length && _revealed[i])
                continue;

            if (_revealed != null && i < _revealed.Length) _revealed[i] = true;
            if (_chosen != null && i < _chosen.Length) _chosen[i] = 1;
            if (_wasCorrect != null && i < _wasCorrect.Length) _wasCorrect[i] = false;
            if (_enteredText != null && i < _enteredText.Length) _enteredText[i] = string.Empty;
            if (_selectedAnswerPerQuestion != null && i < _selectedAnswerPerQuestion.Length) _selectedAnswerPerQuestion[i] = "Chưa nhập";
            if (_timePerQuestion != null && i < _timePerQuestion.Length) _timePerQuestion[i] = 0f;
            if (_pointsPerQuestion != null && i < _pointsPerQuestion.Length) _pointsPerQuestion[i] = 0;
            if (_remainingTimePerQuestion != null && i < _remainingTimePerQuestion.Length) _remainingTimePerQuestion[i] = 0f;
        }

        _correctCount = 0;
        if (_wasCorrect != null)
        {
            for (int i = 0; i < _order.Length; i++)
                if (i < _wasCorrect.Length && _wasCorrect[i]) _correctCount++;
        }
    }

    private void CloseEndTestPopup()
    {
        if (buttonEndTest == null) return;
        Transform popup = FindAncestorByName(buttonEndTest.transform, "Popup");
        if (popup != null)
            popup.gameObject.SetActive(false);
    }

    private Transform FindAncestorByName(Transform child, string name)
    {
        Transform cur = child;
        while (cur != null)
        {
            if (cur.name == name) return cur;
            cur = cur.parent;
        }
        return null;
    }
    #endregion

    #region Input Action
    private void BindAllListenersOnce()
    {
        if (inputAnswer)
            inputAnswer.onSubmit.AddListener(OnAnswerSubmitted);

        if (buttonMenu) buttonMenu.onClick.AddListener(OnMenuClicked);
        if (buttonRestart) buttonRestart.onClick.AddListener(OnRestartClicked);
        if (buttonExit) buttonExit.onClick.AddListener(OnExitClicked);
    }

    private void OnAnswerSubmitted(string value) => TryCheckAnswerAndNotify(value);

    private void TryCheckAnswerAndNotify(string raw)
    {
        if (!_isInitialized) return;
        if (_locked || _waitingAutoNext || !_modelReady) return;
        if (_revealed == null || _wasCorrect == null || _enteredText == null) return;
        if (_qIndex < 0 || _qIndex >= _revealed.Length) return;
        if (_revealed[_qIndex]) return;

        string userText = NormalizeAnswer(raw);
        _enteredText[_qIndex] = raw ?? string.Empty;
        if (_selectedAnswerPerQuestion != null)
            _selectedAnswerPerQuestion[_qIndex] = _enteredText[_qIndex];

        // Dùng so sánh chuẩn hóa thông minh mới (loại bỏ gạch ngang, khoảng trắng, viết thường)
        bool correctNow = MatchesCorrectAnswer(userText);

        _wasCorrect[_qIndex] = correctNow;
        _revealed[_qIndex]   = true;
        if (_chosen != null) _chosen[_qIndex] = 1;

        float timeUsed = secondsPerQuestion - _timeLeft;
        if (_timePerQuestion != null) _timePerQuestion[_qIndex] = timeUsed;

        int pointsEarned = correctNow ? CalculatePointsByTime(timeUsed) : 0;
        if (_pointsPerQuestion != null) _pointsPerQuestion[_qIndex] = pointsEarned;
        _score += pointsEarned;
        if (correctNow) _correctCount++;

        UpdateScoreUI();
        ApplyResultVisual(correctNow);

        if (!correctNow && showCorrectAnswerOnWrong) ShowCorrectAnswerNow();

        _submitFrame = Time.frameCount;
        ShowResult(correctNow ? NotiKind.Correct : NotiKind.Wrong, correctNow);
    }

    private void CommitUnansweredAsWrong()
    {
        if (_revealed == null || _wasCorrect == null || _enteredText == null) return;
        if (_qIndex < 0 || _qIndex >= _revealed.Length) return;
        if (_revealed[_qIndex]) return;

        _enteredText[_qIndex] = string.Empty;
        if (_selectedAnswerPerQuestion != null)
            _selectedAnswerPerQuestion[_qIndex] = "Không nhập (Hết giờ)";

        _wasCorrect[_qIndex]  = false;
        _revealed[_qIndex]    = true;
        if (_chosen != null) _chosen[_qIndex] = 1;

        float timeUsed = secondsPerQuestion - _timeLeft;
        if (_timePerQuestion != null) _timePerQuestion[_qIndex] = timeUsed;
        if (_pointsPerQuestion != null) _pointsPerQuestion[_qIndex] = 0;

        ApplyResultVisual(false);
    }
    #endregion

    #region Normalization & UI Helper
    /// <summary>
    /// Chuẩn hóa câu trả lời: Xóa dấu gạch ngang '-', khoảng trắng ' ', và dấu chấm '.' 
    /// giúp học viên tránh bị chấm sai oan khi gõ sai dấu định dạng (ví dụ: Su30, Su 30, Su-30 đều khớp).
    /// </summary>
    private static string NormalizeAnswer(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return string.Empty;

        // Bỏ dấu tiếng Việt/dấu phụ, chữ thường, bỏ khoảng trắng và ký tự phân cách.
        string decomposed = s.Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(decomposed.Length);
        for (int i = 0; i < decomposed.Length; i++)
        {
            char c = decomposed[i];
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark)
                continue;
            if (char.IsLetterOrDigit(c))
                sb.Append(c == 'đ' || c == 'Đ' ? 'd' : char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }

    /// <summary>Đúng nếu khớp tên chính hoặc một trong các tên gọi khác (aliases) của máy bay hiện tại.</summary>
    private bool MatchesCorrectAnswer(string normalizedUserText)
    {
        if (string.IsNullOrEmpty(normalizedUserText)) return false;

        if (normalizedUserText == NormalizeAnswer(_currentCorrectName))
            return true;

        if (_pool != null && _order != null && _qIndex >= 0 && _qIndex < _order.Length)
        {
            AircraftData data = _pool[_order[_qIndex]];
            if (data != null && data.aliases != null)
            {
                for (int i = 0; i < data.aliases.Length; i++)
                {
                    if (normalizedUserText == NormalizeAnswer(data.aliases[i]))
                        return true;
                }
            }
        }

        return false;
    }

    private void RestoreIfAlreadyAnswered()
    {
        if (_revealed == null || _enteredText == null || _wasCorrect == null) return;
        if (_qIndex < 0 || _qIndex >= _revealed.Length) return;
        if (!_revealed[_qIndex]) return;

        if (inputAnswer)
            inputAnswer.SetTextWithoutNotify(_enteredText[_qIndex] ?? string.Empty);

        ApplyResultVisual(_wasCorrect[_qIndex]);

        if (!_wasCorrect[_qIndex] && showCorrectAnswerOnWrong) ShowCorrectAnswerNow();
    }

    private void LockInput(bool locked)
    {
        if (inputAnswer)
        {
            inputAnswer.interactable = !locked;
            if (!locked)
            {
                inputAnswer.Select();
                inputAnswer.ActivateInputField();
            }
        }
    }

    private void CacheDefaultColors()
    {
        _defaultAnswerColor      = (imgAnswer      != null) ? imgAnswer.color      : Color.white;
        _defaultAnswerCheckColor = (imgAnswerCheck  != null) ? imgAnswerCheck.color : Color.white;
    }

    private void ResetAnswerVisual()
    {
        if (inputAnswer)
            inputAnswer.SetTextWithoutNotify(
                (_enteredText != null && _qIndex >= 0 && _qIndex < _enteredText.Length)
                    ? (_enteredText[_qIndex] ?? string.Empty)
                    : string.Empty);

        if (imgAnswer) imgAnswer.color = _defaultAnswerColor;
        if (imgAnswerCheck) { imgAnswerCheck.color = _defaultAnswerCheckColor; imgAnswerCheck.gameObject.SetActive(false); }
    }

    private void ApplyResultVisual(bool isCorrect)
    {
        Color c = isCorrect ? colorCorrect : colorWrong;
        if (imgAnswer) imgAnswer.color = c;
        if (imgAnswerCheck) { imgAnswerCheck.gameObject.SetActive(true); imgAnswerCheck.color = c; }
    }

    private void HideCorrectAnswer()
    {
        if (txtCorrectAnswer == null) return;
        txtCorrectAnswer.gameObject.SetActive(false);
        txtCorrectAnswer.text = string.Empty;
    }

    private void ShowCorrectAnswerNow()
    {
        if (txtCorrectAnswer == null) return;
        txtCorrectAnswer.text = _currentCorrectName ?? string.Empty;
        txtCorrectAnswer.gameObject.SetActive(true);
    }
    #endregion

    #region Notification / AutoNext
    private void ShowNotiAndAutoNext(NotiKind kind)
    {
        if (_waitingAutoNext) return;

        _waitingAutoNext = true;
        _locked = true;
        LockInput(true);

        ShowNotification(kind);

        if (_autoNextCrt != null) StopCoroutine(_autoNextCrt);
        _autoNextCrt = StartCoroutine(AutoNextAfterDuration());
    }

    private IEnumerator AutoNextAfterDuration()
    {
        yield return new WaitForSeconds(Mathf.Max(0.05f, notificationDuration));

        _waitingAutoNext = false;
        _autoNextCrt = null;

        GoNextAfterNoti();
    }

    private void FinishQuizAndShowPopup()
    {
        StopAutoNext();
        _locked = true;
        LockInput(true);

        FillUnansweredQuestionsWithZeroLocal();
        BuildDetailedPopupContent();
        ShowDetailedPopup();
    }

    private void ShowNotification(NotiKind kind)
    {
        string title = kind switch
        {
            NotiKind.Correct => "ĐÚNG",
            NotiKind.Wrong => "SAI",
            NotiKind.Unentered => "CHƯA NHẬP",
            NotiKind.Timeout => "HẾT GIỜ",
            _ => "CẢNH BÁO"
        };

        Color bg = kind switch
        {
            NotiKind.Correct => colorCorrect,
            NotiKind.Wrong => colorWrong,
            NotiKind.Unentered => colorWrong,
            NotiKind.Timeout => colorTimeout,
            _ => colorTimeout
        };

        Sprite icon = kind switch
        {
            NotiKind.Correct => iconCorrect,
            NotiKind.Wrong => iconWrong,
            NotiKind.Unentered => iconWarning,
            NotiKind.Timeout => iconTimeout,
            _ => iconWarning
        };

        if (notificationTitleTMP != null)
            notificationTitleTMP.text = title;

        if (notificationBackgroundImage != null)
            notificationBackgroundImage.color = bg;

        if (notificationIconImage != null)
        {
            notificationIconImage.sprite = icon;
            notificationIconImage.enabled = (icon != null);
        }

        if (optionalNotificationObject != null && !optionalNotificationObject.activeSelf)
            optionalNotificationObject.SetActive(true);

        OpenNotificationManager_Strong();
    }
    #endregion

    #region Setup Refs
    private void ResolveNhapTenRuntimeReferences()
    {
        if (aircraftSpawner == null)
        {
            var go = GameObject.Find("AircraftSpawner");
            if (go != null) aircraftSpawner = go.transform;
        }

        if (buttonDetailedConfirm != null)
        {
            buttonDetailedConfirm.onClick.RemoveAllListeners();
            buttonDetailedConfirm.onClick.AddListener(OnDetailedConfirmClicked);
        }
    }
    #endregion
}
