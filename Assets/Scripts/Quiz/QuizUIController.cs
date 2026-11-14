using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
#if UNITY_ADDRESSABLES || ADDRESSABLES
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

public class QuizUIController_TMP : AircraftGameplayController
{
    #region Inspector - UI Options
    [Header("UI - Quiz Canvas Root")]
    [SerializeField] private GameObject canvasQuizRoot;

    [Header("UI - Options Text")]
    [SerializeField] private TextMeshProUGUI txtA;
    [SerializeField] private TextMeshProUGUI txtB;
    [SerializeField] private TextMeshProUGUI txtC;
    [SerializeField] private TextMeshProUGUI txtD;

    [Header("UI - Option Buttons")]
    [SerializeField] private Button btnA;
    [SerializeField] private Button btnB;
    [SerializeField] private Button btnC;
    [SerializeField] private Button btnD;
    #endregion

    private Color _baseA, _baseB, _baseC, _baseD;
    private readonly string[] _currentOptions = new string[4];
    private int _currentCorrectOption = -1;

    private enum NotiKind { Correct, Wrong, Unchosen, Timeout }

    #region Unity Lifecycle
    private void Awake()
    {
        _locked = true;
        _isInitialized = false;

        _baseA = GetButtonBaseColor(btnA);
        _baseB = GetButtonBaseColor(btnB);
        _baseC = GetButtonBaseColor(btnC);
        _baseD = GetButtonBaseColor(btnD);

        if (btnA) btnA.onClick.AddListener(() => OnOptionClicked(0));
        if (btnB) btnB.onClick.AddListener(() => OnOptionClicked(1));
        if (btnC) btnC.onClick.AddListener(() => OnOptionClicked(2));
        if (btnD) btnD.onClick.AddListener(() => OnOptionClicked(3));

        if (buttonMenu) buttonMenu.onClick.AddListener(OnMenuClicked);
        if (buttonRestart) buttonRestart.onClick.AddListener(OnRestartClicked);
        if (buttonExit) buttonExit.onClick.AddListener(OnExitClicked);

        if (finalPopupRoot) finalPopupRoot.SetActive(false);
        EnsureDetailedPopupBuilt();
        SetDetailedPopupActive(false);
        ResolveQuizRuntimeReferences();
        BindEndTestButton();
        // ApplyQuizFontOverride();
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

        ResolveQuizRuntimeReferences();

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
        if (_chosen == null || _wasCorrect == null) return;
        if (_qIndex < 0 || _qIndex >= _chosen.Length) return;

        HandleKeyboardShortcuts();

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

            bool answered = (_chosen[_qIndex] == 1);
            if (!answered)
                MarkUnchosenAsWrongAndHighlightCorrect();

            ShowResult(NotiKind.Timeout, false);
        }
    }

    /// <summary>Phím 1-4 / A-D chọn đáp án; Enter, Space, → sang câu (khi đã trả lời); ← về câu trước.</summary>
    private void HandleKeyboardShortcuts()
    {
        if (finalPopupRoot != null && finalPopupRoot.activeInHierarchy) return;
        if (detailedPopupRoot != null && detailedPopupRoot.activeInHierarchy) return;

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1) || Input.GetKeyDown(KeyCode.A)) { OnOptionClicked(0); return; }
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2) || Input.GetKeyDown(KeyCode.B)) { OnOptionClicked(1); return; }
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3) || Input.GetKeyDown(KeyCode.C)) { OnOptionClicked(2); return; }
        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4) || Input.GetKeyDown(KeyCode.D)) { OnOptionClicked(3); return; }

        bool nextKey = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                       || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.RightArrow);
        if (nextKey && IsQuestionAnswered(_qIndex)) { UI_Next(); return; }

        if (Input.GetKeyDown(KeyCode.LeftArrow)) UI_Prev();
    }

    /// <summary>Đúng: báo rồi tự sang câu. Sai/hết giờ: báo và dừng để xem đáp án (nếu bật pauseOnWrongAnswer hoặc đang luyện tập).</summary>
    private void ShowResult(NotiKind kind, bool wasCorrect)
    {
        if (!wasCorrect && (pauseOnWrongAnswer || IsPractice))
        {
            _locked = true;
            LockAnswers(true);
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
        if (canvasQuizRoot) canvasQuizRoot.SetActive(!requireStartClick);
        if (loadingRoot) loadingRoot.SetActive(false);
        if (finalPopupRoot) finalPopupRoot.SetActive(false);
        SetDetailedPopupActive(false);

        _locked = true;
        LockAnswers(true);

        InvalidateUiCache();
        SetLoadingUI(0f);

        _timeLeft = Mathf.Max(1f, secondsPerQuestion);
        UpdateTimerUI();
    }

    public void PreloadFirstAircraftAsync()
    {
#if UNITY_ADDRESSABLES || ADDRESSABLES
        BeginFirstAircraftPreload("Quiz Preload");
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

        if (canvasQuizRoot) canvasQuizRoot.SetActive(false);

        _locked = true;
        LockAnswers(true);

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

        if (!ValidateGameplayConfiguration("Quiz"))
        {
            yield return AbortBeginFlowAfterError("Quiz", "CẤU HÌNH QUIZ CHƯA HỢP LỆ");
            yield break;
        }

        _modelLoadProgress01 = 0f;
        _modelLoading = false;

        SetLoadingUI(0.55f);
#if UNITY_ADDRESSABLES || ADDRESSABLES
        if (_preloadOrderBuilt)
            yield return WaitForFirstAircraftPreload("Quiz Preload", 0.55f, 0.90f, firstAircraftPreloadTimeoutSeconds);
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
            yield return AbortBeginFlowAfterError("Quiz", "KHÔNG TẢI ĐƯỢC MÔ HÌNH MÁY BAY");
            yield break;
        }

        SetLoadingUI(1.0f);
        yield return null;

        if (loadingRoot) loadingRoot.SetActive(false);
        if (canvasQuizRoot) canvasQuizRoot.SetActive(true);

        _locked = false;
        LockAnswers(false);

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

        _qIndex = Mathf.Clamp(qIndex, 0, _order.Length - 1);

        ResetOptionColors();

        var data = _pool[_order[_qIndex]];

        if (_aircraftNamePerQuestion != null && _qIndex < _aircraftNamePerQuestion.Length)
            _aircraftNamePerQuestion[_qIndex] = GetAircraftName(data);

        Spawn(data);

        PrepareOptionsForQuestion(data, _qIndex);
        ApplyOptionsToUI();

        if (_correctAnswerPerQuestion != null && _qIndex < _correctAnswerPerQuestion.Length)
            _correctAnswerPerQuestion[_qIndex] = _currentOptions[_currentCorrectOption];

        ApplyLoadedQuestionState(_qIndex);

        UpdateHeaderUI();
        UpdateScoreUI();
    }

    private void PrepareOptionsForQuestion(AircraftData data, int questionIndex)
    {
        if (HasStoredOptions(questionIndex))
        {
            RestoreStoredOptions(questionIndex);
            return;
        }

        GenerateOptionsFor(data);
        StoreCurrentOptions(questionIndex);
    }

    private bool HasStoredOptions(int questionIndex)
    {
        if (_optionsPerQuestion == null || _correctOptionIndexPerQuestion == null) return false;
        if (questionIndex < 0 || questionIndex >= _optionsPerQuestion.Length) return false;

        string[] storedOptions = _optionsPerQuestion[questionIndex];
        if (storedOptions == null || storedOptions.Length != 4) return false;

        int correctOptionIndex = _correctOptionIndexPerQuestion[questionIndex];
        return correctOptionIndex >= 0 && correctOptionIndex < storedOptions.Length;
    }

    private void StoreCurrentOptions(int questionIndex)
    {
        if (_optionsPerQuestion == null || _correctOptionIndexPerQuestion == null) return;
        if (questionIndex < 0 || questionIndex >= _optionsPerQuestion.Length) return;

        _optionsPerQuestion[questionIndex] = (string[])_currentOptions.Clone();
        _correctOptionIndexPerQuestion[questionIndex] = _currentCorrectOption;
    }

    private void RestoreStoredOptions(int questionIndex)
    {
        if (!HasStoredOptions(questionIndex)) return;

        string[] storedOptions = _optionsPerQuestion[questionIndex];
        for (int i = 0; i < _currentOptions.Length; i++)
            _currentOptions[i] = storedOptions[i];

        _currentCorrectOption = _correctOptionIndexPerQuestion[questionIndex];
    }

    private void ApplyLoadedQuestionState(int questionIndex)
    {
        bool answered = IsQuestionAnswered(questionIndex);
        float defaultTime = Mathf.Max(1f, secondsPerQuestion);

        if (_remainingTimePerQuestion != null && questionIndex < _remainingTimePerQuestion.Length)
            _timeLeft = Mathf.Clamp(_remainingTimePerQuestion[questionIndex], 0f, defaultTime);
        else
            _timeLeft = defaultTime;

        if (!answered && _timeLeft <= 0f)
            _timeLeft = defaultTime;

        if (answered)
        {
            _locked = true;
            _timeUpHandledThisQuestion = true;
            LockAnswers(true);
            RestoreAnsweredQuestionVisuals(questionIndex);
        }
        else
        {
            bool keepLockedForLoading = _beginFlowRunning || (loadingRoot != null && loadingRoot.activeInHierarchy);
            _locked = keepLockedForLoading;
            _timeUpHandledThisQuestion = false;
            LockAnswers(keepLockedForLoading);
        }

        UpdateTimerUI();
    }

    private bool IsQuestionAnswered(int questionIndex)
    {
        return _chosen != null
            && questionIndex >= 0
            && questionIndex < _chosen.Length
            && _chosen[questionIndex] == 1;
    }

    private void RestoreAnsweredQuestionVisuals(int questionIndex)
    {
        int selectedOptionIndex = -1;
        if (_selectedOptionIndexPerQuestion != null && questionIndex < _selectedOptionIndexPerQuestion.Length)
            selectedOptionIndex = _selectedOptionIndexPerQuestion[questionIndex];

        if (selectedOptionIndex >= 0)
            HighlightResult(selectedOptionIndex, _wasCorrect != null && questionIndex < _wasCorrect.Length && _wasCorrect[questionIndex]);
        else
            HighlightCorrectOptionOnly();
    }

    private void GenerateOptionsFor(AircraftData correct)
    {
        if (correct == null) return;
        string correctName = GetAircraftName(correct);

        var choices = new List<string> { correctName };

        var wrongPool = new List<AircraftData>();
        for (int i = 0; i < _pool.Count; i++)
        {
            var p = _pool[i];
            if (p != null && GetAircraftName(p) != correctName)
                wrongPool.Add(p);
        }

        for (int i = wrongPool.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (wrongPool[i], wrongPool[j]) = (wrongPool[j], wrongPool[i]);
        }

        // Dễ: đáp án nhiễu KHÁC loại (dễ loại trừ). Vừa: ngẫu nhiên. Khó: đáp án nhiễu CÙNG loại (dễ nhầm).
        // (Trước đây Dễ và Vừa cùng lọc khác loại, Khó ngẫu nhiên → Khó đôi khi dễ hơn Vừa.)
        var level = GameDifficulty.Current;
        bool preferDifferent = level == GameDifficulty.Level.Easy;
        bool preferSame = level == GameDifficulty.Level.Hard;
        string correctCategory = correct.category;

        int wrongAdded = 0;

        // Pass 1: lọc theo loại
        if ((preferDifferent || preferSame) && !string.IsNullOrWhiteSpace(correctCategory))
        {
            for (int i = 0; i < wrongPool.Count; i++)
            {
                if (wrongAdded >= 3) break;
                var p = wrongPool[i];
                if (p != null && (p.category == correctCategory) == preferSame)
                {
                    string wName = GetAircraftName(p);
                    if (!choices.Contains(wName))
                    {
                        choices.Add(wName);
                        wrongAdded++;
                    }
                }
            }
        }

        // Pass 2: Fallback (add remaining unique options regardless of category)
        for (int i = 0; i < wrongPool.Count; i++)
        {
            if (wrongAdded >= 3) break;
            string wName = GetAircraftName(wrongPool[i]);
            if (!choices.Contains(wName))
            {
                choices.Add(wName);
                wrongAdded++;
            }
        }

        while (choices.Count < 4)
            choices.Add("Mục tiêu thử nghiệm " + (choices.Count + 1));

        var indices = new List<int> { 0, 1, 2, 3 };
        for (int i = 3; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (indices[i], indices[j]) = (indices[j], indices[i]);
        }

        for (int i = 0; i < 4; i++)
        {
            int choiceIdx = indices[i];
            _currentOptions[i] = choices[choiceIdx];
            if (choiceIdx == 0)
                _currentCorrectOption = i;
        }
    }

    private void ApplyOptionsToUI()
    {
        if (txtA) txtA.text = _currentOptions[0];
        if (txtB) txtB.text = _currentOptions[1];
        if (txtC) txtC.text = _currentOptions[2];
        if (txtD) txtD.text = _currentOptions[3];
    }
    #endregion

    #region Option Clicked & Scoring
    private void OnOptionClicked(int i)
    {
        if (!_isInitialized) return;
        if (_locked || _waitingAutoNext || !_modelReady) return;
        if (_qIndex < 0 || _qIndex >= _order.Length) return;
        if (_chosen == null || _wasCorrect == null || _selectedOptionIndexPerQuestion == null) return;
        if (_chosen[_qIndex] == 1) return;

        _chosen[_qIndex] = 1;
        _selectedOptionIndexPerQuestion[_qIndex] = i;

        bool correct = (i == _currentCorrectOption);
        _wasCorrect[_qIndex] = correct;

        float timeUsed = secondsPerQuestion - _timeLeft;
        if (_timePerQuestion != null) _timePerQuestion[_qIndex] = timeUsed;

        int pts = correct ? CalculatePointsByTime(timeUsed) : 0;
        if (_pointsPerQuestion != null) _pointsPerQuestion[_qIndex] = pts;

        _score += pts;
        if (correct) _correctCount++;

        if (_selectedAnswerPerQuestion != null)
            _selectedAnswerPerQuestion[_qIndex] = _currentOptions[i];

        UpdateScoreUI();
        HighlightResult(i, correct);

        _locked = true;
        LockAnswers(true);

        ShowResult(correct ? NotiKind.Correct : NotiKind.Wrong, correct);
    }

    public void UI_Next()
    {
        if (!_isInitialized) return;
        if (_waitingAutoNext) return;
        if (!_modelReady) return; // đang tải mô hình: không cho bỏ qua câu (tránh bị chấm sai oan)

        bool answered = IsQuestionAnswered(_qIndex);
        if (!answered)
        {
            MarkUnchosenAsWrongAndHighlightCorrect();
            ShowNotiAndAutoNext(NotiKind.Unchosen);
            return;
        }

        if (_qIndex >= _order.Length - 1)
        {
            FinishQuizAndShowPopup();
            return;
        }

        LoadQuestion(_qIndex + 1);
    }

    public void UI_Prev()
    {
        if (!_isInitialized) return;
        if (_waitingAutoNext) return;
        if (_qIndex <= 0) return;

        LoadQuestion(_qIndex - 1);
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
        LockAnswers(true);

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
            int poolIndex = _order[i];
            string correctAnswer = GetAircraftName(_pool[poolIndex]);

            if (_correctAnswerPerQuestion != null && i < _correctAnswerPerQuestion.Length && string.IsNullOrWhiteSpace(_correctAnswerPerQuestion[i]))
                _correctAnswerPerQuestion[i] = correctAnswer;

            // Đồng bộ mảng tên máy bay với NhapTenUIController để bảng điểm chi tiết hiển thị đúng tên
            if (_aircraftNamePerQuestion != null && i < _aircraftNamePerQuestion.Length && string.IsNullOrWhiteSpace(_aircraftNamePerQuestion[i]))
                _aircraftNamePerQuestion[i] = correctAnswer;

            if (_chosen != null && i < _chosen.Length && _chosen[i] == 1)
                continue;

            if (_chosen != null && i < _chosen.Length) _chosen[i] = 1;
            if (_wasCorrect != null && i < _wasCorrect.Length) _wasCorrect[i] = false;
            if (_selectedAnswerPerQuestion != null && i < _selectedAnswerPerQuestion.Length) _selectedAnswerPerQuestion[i] = "Chưa chọn";
            if (_timePerQuestion != null && i < _timePerQuestion.Length) _timePerQuestion[i] = 0f;
            if (_pointsPerQuestion != null && i < _pointsPerQuestion.Length) _pointsPerQuestion[i] = 0;
            if (_remainingTimePerQuestion != null && i < _remainingTimePerQuestion.Length) _remainingTimePerQuestion[i] = 0f;
        }

        _correctCount = 0;
        if (_wasCorrect != null)
        {
            for (int i = 0; i < _order.Length; i++)
            {
                if (i < _wasCorrect.Length && _wasCorrect[i]) _correctCount++;
            }
        }
    }

    private void MarkUnchosenAsWrongAndHighlightCorrect()
    {
        if (_chosen == null || _wasCorrect == null || _selectedAnswerPerQuestion == null) return;
        if (_qIndex < 0 || _qIndex >= _chosen.Length) return;

        _chosen[_qIndex] = 1;
        _wasCorrect[_qIndex] = false;
        _selectedAnswerPerQuestion[_qIndex] = "Không chọn (Hết giờ)";

        if (_timePerQuestion != null) _timePerQuestion[_qIndex] = secondsPerQuestion;
        if (_pointsPerQuestion != null) _pointsPerQuestion[_qIndex] = 0;

        HighlightCorrectOptionOnly();
    }

    private void HighlightResult(int chosenIndex, bool isCorrect)
    {
        Color c = isCorrect ? colorCorrect : colorWrong;
        SetOptionColor(chosenIndex, c);
        if (!isCorrect)
            HighlightCorrectOptionOnly();
    }

    private void HighlightCorrectOptionOnly()
    {
        if (_currentCorrectOption >= 0 && _currentCorrectOption < 4)
            SetOptionColor(_currentCorrectOption, colorCorrect);
    }

    private void ResetOptionColors()
    {
        SetOptionColor(0, _baseA);
        SetOptionColor(1, _baseB);
        SetOptionColor(2, _baseC);
        SetOptionColor(3, _baseD);
    }

    private void SetOptionColor(int index, Color c)
    {
        Button btn = index switch
        {
            0 => btnA,
            1 => btnB,
            2 => btnC,
            3 => btnD,
            _ => null
        };
        if (btn == null) return;
        var img = btn.GetComponent<Image>();
        if (img != null) img.color = c;
    }

    private void LockAnswers(bool locked)
    {
        if (btnA) btnA.interactable = !locked;
        if (btnB) btnB.interactable = !locked;
        if (btnC) btnC.interactable = !locked;
        if (btnD) btnD.interactable = !locked;
    }
    #endregion

    #region Notification / AutoNext
    private void ShowNotiAndAutoNext(NotiKind kind)
    {
        if (_waitingAutoNext) return;

        _waitingAutoNext = true;
        _locked = true;
        LockAnswers(true);

        ShowNotification(kind);

        if (_autoNextCrt != null) StopCoroutine(_autoNextCrt);
        _autoNextCrt = StartCoroutine(AutoNextAfterDuration());
    }

    private IEnumerator AutoNextAfterDuration()
    {
        yield return new WaitForSeconds(Mathf.Max(0.05f, notificationDuration));

        _waitingAutoNext = false;
        _autoNextCrt = null;

        if (_order == null || _qIndex >= _order.Length - 1)
        {
            FinishQuizAndShowPopup();
        }
        else
        {
            LoadQuestion(_qIndex + 1);
        }
    }

    private void FinishQuizAndShowPopup()
    {
        StopAutoNext();
        _locked = true;
        LockAnswers(true);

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
            NotiKind.Unchosen => "CHƯA CHỌN",
            NotiKind.Timeout => "HẾT GIỜ",
            _ => "CẢNH BÁO"
        };

        Color bg = kind switch
        {
            NotiKind.Correct => colorCorrect,
            NotiKind.Wrong => colorWrong,
            NotiKind.Unchosen => colorWrong,
            NotiKind.Timeout => colorTimeout,
            _ => colorTimeout
        };

        Sprite icon = kind switch
        {
            NotiKind.Correct => iconCorrect,
            NotiKind.Wrong => iconWrong,
            NotiKind.Unchosen => iconWarning,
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
    private void ResolveQuizRuntimeReferences()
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
