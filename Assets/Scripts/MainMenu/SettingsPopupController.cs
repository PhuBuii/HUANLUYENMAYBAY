using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class SettingsPopupController : MonoBehaviour
{
    [Header("Popup Root (panel)")]
    [SerializeField] private GameObject popupRoot;

    [Header("Tab Content (OpenList)")]
    [Tooltip("Panel/Canvas content dạng tab. Awake sẽ SetActive(false).")]
    [SerializeField] private GameObject openListContent;

    [Header("Scene")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string loadingScreenPrefab = SceneTransitionLoader.DefaultLoadingScreenPrefab;

    // =========================
    // Aircraft Features Popup
    // =========================
    [Header("Aircraft Features Popup (Modern UI Pack)")]
    [Tooltip("Kéo object popup 'PopupDescription' (root panel) vào đây.")]
    [SerializeField] private GameObject aircraftFeaturesPopup;

    [Header("Aircraft Popup - UI References (giống notifications)")]
    [Tooltip("Kéo TMP Text hiển thị phần Description trong PopupDescription vào đây.")]
    [SerializeField] private TMP_Text aircraftDescriptionTMP;

    [Tooltip("Danh sách AircraftData (ScriptableObject) - bạn tự kéo vào.")]
    [SerializeField] private List<AircraftData> aircraftList = new List<AircraftData>();

#pragma warning disable CS0414
    [Tooltip("Tên layer dùng cho model máy bay trong scene (giữ để tương thích inspector, không dùng trong logic mới).")]
    [SerializeField] private string aircraftLayerName = "Aircraft";
#pragma warning restore CS0414

    [Tooltip("Nếu description null/empty sẽ hiển thị dòng này.")]
    [SerializeField] private string fallbackDescription = "Nội dung này đang được cập nhật";

    [Header("Aircraft Popup - Visibility (CanvasGroup)")]
    [Tooltip("Nếu để trống, script sẽ tự Get/Add CanvasGroup trên aircraftFeaturesPopup.")]
    [SerializeField] private CanvasGroup aircraftPopupCanvasGroup;

    [Tooltip("Delay tắt GameObject sau khi ẩn để tránh xung đột ButtonManager.")]
    [SerializeField] private float closeDeactivateDelay = 0.10f;

    [Header("Aircraft Popup - Layout")]
    [SerializeField, Range(0.25f, 0.95f)] private float aircraftPopupHeightRatio = 0.75f;
    [SerializeField] private float aircraftPopupMinHeight = 260f;
    [SerializeField] private float aircraftPopupTopMargin = 18f;
    [SerializeField] private float aircraftPopupBottomMargin = 18f;
    [SerializeField] private float aircraftPopupTextVerticalPadding = 88f;
    [SerializeField] private float actionButtonsGap = 14f;

    // =========================
    // Notification (Modern UI Pack)
    // =========================
    [Header("Notification Manager (Modern UI Pack)")]
    [Tooltip("Kéo Component Notification Manager (Script) vào đây.")]
    [SerializeField] private Component notificationManagerComponent;

    [Tooltip("Nếu pack dùng 1 notification object để mở, kéo notification prefab/instance vào đây (optional).")]
    [SerializeField] private GameObject optionalNotificationObject;

    [Header("Notification UI References (kéo từ notification prefab/instance)")]
    [SerializeField] private TMP_Text notificationTitleTMP;
    [SerializeField] private Image notificationIconImage;
    [SerializeField] private Image notificationBackgroundImage;

    [Header("Noti Visuals (Inspector)")]
    [SerializeField] private Color colorWrong = new Color(0.90f, 0.20f, 0.20f, 1f);
    [SerializeField] private Sprite iconWrong;

    private Coroutine _closeAircraftPopupRoutine;
    private RectTransform _aircraftFeaturesPopupRT;
    private readonly Vector3[] _popupCorners = new Vector3[4];

    private void Reset()
    {
        if (popupRoot == null) popupRoot = gameObject;
    }

    private void Awake()
    {
        if (popupRoot != null) popupRoot.SetActive(false);
        if (openListContent != null) openListContent.SetActive(false);

        if (aircraftFeaturesPopup != null)
        {
            _aircraftFeaturesPopupRT = aircraftFeaturesPopup.GetComponent<RectTransform>();
            SetAircraftPopupVisible(false);
            ApplyFixedAircraftPopupLayout();
            aircraftFeaturesPopup.SetActive(false);
        }

        if (optionalNotificationObject != null)
            optionalNotificationObject.SetActive(false);

        NormalizeTopActionButtonsGap();
    }

    // =========================================================
    // FIX DOUBLE-CLICK COROUTINE: TẮT OBJECT TRỄ 1 FRAME
    // =========================================================
    private void SafeSetActive(GameObject go, bool active)
    {
        if (go == null) return;

        if (active)
        {
            if (!go.activeSelf) go.SetActive(true);
        }
        else
        {
            if (go.activeSelf)
                StartCoroutine(DisableNextFrame(go));
        }
    }

    private IEnumerator DisableNextFrame(GameObject go)
    {
        yield return null;
        if (go != null) go.SetActive(false);
    }

    // ---------------------------
    // Popup
    // ---------------------------
    public void OpenPopup()
    {
        SafeSetActive(popupRoot, true);
        CloseList();
    }

    public void ClosePopup()
    {
        CloseList();
        SafeSetActive(popupRoot, false);
    }

    // ---------------------------
    // Tab Content (OpenList)
    // ---------------------------
    public void OpenList()
    {
        SafeSetActive(openListContent, true);
    }

    public void CloseList()
    {
        SafeSetActive(openListContent, false);
    }

    public void ToggleOpenList()
    {
        bool isOpen = openListContent != null && openListContent.activeSelf;
        if (isOpen) CloseList();
        else OpenList();
    }

    // ---------------------------
    // Buttons
    // ---------------------------
    public void OnClick_Menu()
    {
        ClosePopup();

        if (string.IsNullOrEmpty(mainMenuSceneName))
            return;

        SceneTransitionLoader.Load(mainMenuSceneName, loadingScreenPrefab);
    }

    public void OnClick_Exit()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // =========================================================
    // AIRCRAFT FEATURES POPUP
    // - CHỈ tìm trong AircraftSpawner
    // - CHỈ lấy object có "_WRAPPER"
    // - Tách "B-1_WRAPPER" -> "B-1" rồi dò aircraftList
    // =========================================================
    public void OpenAircraftFeaturesPopup()
    {
        ApplyFixedAircraftPopupLayout();
        NormalizeTopActionButtonsGap();

        // 1) Lấy wrapperName từ đúng cây: AircraftSpawner -> Wrapper -> *_WRAPPER
        string wrapperName = FindWrapperNameUnderAircraftSpawner();
        if (string.IsNullOrWhiteSpace(wrapperName))
        {
            ShowWrong("Chưa có máy bay.");
            return;
        }

        // 2) Tách key: "B-1_WRAPPER" -> "B-1"
        string aircraftKey = NormalizeAircraftKey(wrapperName);
        if (string.IsNullOrWhiteSpace(aircraftKey))
        {
            ShowWrong("Chưa có máy bay.");
            return;
        }

        // 3) Match lấy description theo logic hiện tại
        string descToShow = fallbackDescription;

        AircraftData matched = FindAircraftDataByKey(aircraftKey);
        if (matched != null && !string.IsNullOrWhiteSpace(matched.description))
            descToShow = matched.description;

        // 4) Mở popup + dịch model sang trái
        SetAircraftPopupVisible(true);
        ApplyFixedAircraftPopupLayout();
        ApplyAircraftDescription(descToShow);
        ShiftModel(true);
    }

    public void CloseAircraftFeaturesPopup()
    {
        if (!IsAircraftFeaturesPopupOpen())
        {
            ShiftModel(false);
            return;
        }

        // Ẩn ngay bằng CanvasGroup để click thấy đóng liền
        SetAircraftPopupVisible(false);
        ShiftModel(false);

        // Tắt GO trễ một chút để tránh xung đột ButtonManager
        if (_closeAircraftPopupRoutine != null)
            StopCoroutine(_closeAircraftPopupRoutine);

        _closeAircraftPopupRoutine = StartCoroutine(DeactivateAircraftPopupLater());
    }

    private IEnumerator DeactivateAircraftPopupLater()
    {
        yield return new WaitForSecondsRealtime(closeDeactivateDelay);

        if (aircraftFeaturesPopup != null)
            aircraftFeaturesPopup.SetActive(false);

        _closeAircraftPopupRoutine = null;
    }

    public bool IsAircraftFeaturesPopupOpen()
    {
        if (aircraftFeaturesPopup == null || !aircraftFeaturesPopup.activeSelf)
            return false;

        return aircraftPopupCanvasGroup == null || aircraftPopupCanvasGroup.alpha > 0.01f;
    }

    private void ApplyAircraftDescription(string desc)
    {
        if (aircraftDescriptionTMP == null)
            return;

        aircraftDescriptionTMP.text = string.IsNullOrWhiteSpace(desc) ? fallbackDescription : desc;
        EnsureAircraftDescriptionScroll();
        StopCoroutine(nameof(RefreshAircraftDescriptionScrollNextFrame));
        StartCoroutine(nameof(RefreshAircraftDescriptionScrollNextFrame));
    }

    private void EnsureAircraftDescriptionScroll()
    {
        ApplyFixedAircraftPopupLayout();

        RectTransform textRT = aircraftDescriptionTMP.rectTransform;
        RectTransform viewport = textRT != null ? textRT.parent as RectTransform : null;
        if (viewport == null) return;

        aircraftDescriptionTMP.enableWordWrapping = true;
        aircraftDescriptionTMP.overflowMode = TextOverflowModes.Overflow;
        aircraftDescriptionTMP.raycastTarget = false;

        ContentSizeFitter viewportFitter = viewport.GetComponent<ContentSizeFitter>();
        if (viewportFitter != null)
            viewportFitter.enabled = false;

        HorizontalOrVerticalLayoutGroup viewportLayout = viewport.GetComponent<HorizontalOrVerticalLayoutGroup>();
        if (viewportLayout != null)
            viewportLayout.enabled = false;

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
        scrollRect.content = textRT;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 28f;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scrollRect.verticalScrollbar = EnsureAircraftDescriptionScrollbar(viewport);
    }

    private IEnumerator RefreshAircraftDescriptionScrollNextFrame()
    {
        yield return null;
        RefreshAircraftDescriptionScrollLayout();

        yield return null;
        RefreshAircraftDescriptionScrollLayout();
    }

    private void RefreshAircraftDescriptionScrollLayout()
    {
        ApplyFixedAircraftPopupLayout();

        RectTransform textRT = aircraftDescriptionTMP != null ? aircraftDescriptionTMP.rectTransform : null;
        RectTransform viewport = textRT != null ? textRT.parent as RectTransform : null;
        if (textRT == null || viewport == null) return;

        ScrollRect scrollRect = viewport.GetComponent<ScrollRect>();
        if (scrollRect == null) return;

        Canvas.ForceUpdateCanvases();

        float viewportHeight = CalculateAircraftDescriptionViewportHeight(viewport);

        LayoutElement viewportLayout = viewport.GetComponent<LayoutElement>();
        if (viewportLayout == null)
            viewportLayout = viewport.gameObject.AddComponent<LayoutElement>();
        viewportLayout.minHeight = viewportHeight;
        viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, viewportHeight);
        viewportLayout.preferredHeight = viewportHeight;
        viewportLayout.flexibleHeight = 0f;

        float textWidth = Mathf.Max(40f, viewport.rect.width - 28f);
        aircraftDescriptionTMP.ForceMeshUpdate();
        Vector2 preferred = aircraftDescriptionTMP.GetPreferredValues(aircraftDescriptionTMP.text, textWidth, 0f);
        float contentHeight = Mathf.Max(viewportHeight, Mathf.Ceil(preferred.y + 16f));

        textRT.anchorMin = new Vector2(0f, 1f);
        textRT.anchorMax = new Vector2(1f, 1f);
        textRT.pivot = new Vector2(0f, 1f);
        textRT.anchoredPosition = new Vector2(8f, -6f);
        textRT.sizeDelta = new Vector2(-28f, contentHeight);

        bool canScroll = contentHeight > viewportHeight + 1f;
        if (scrollRect.verticalScrollbar != null)
            scrollRect.verticalScrollbar.gameObject.SetActive(canScroll);

        LayoutRebuilder.ForceRebuildLayoutImmediate(viewport);
        scrollRect.verticalNormalizedPosition = 1f;
    }

    private float CalculateAircraftDescriptionViewportHeight(RectTransform viewport)
    {
        float fallback = Mathf.Max(140f, viewport.rect.height);
        RectTransform panel = FindPopupContentPanel(_aircraftFeaturesPopupRT) ?? _aircraftFeaturesPopupRT;
        if (panel == null || panel.rect.height <= 0f)
            return fallback;

        float available = panel.rect.height - aircraftPopupTextVerticalPadding;
        float maxHeight = Mathf.Max(140f, available);
        return Mathf.Clamp(available, 140f, maxHeight);
    }

    private void ApplyFixedAircraftPopupLayout()
    {
        if (aircraftFeaturesPopup != null && _aircraftFeaturesPopupRT == null)
            _aircraftFeaturesPopupRT = aircraftFeaturesPopup.GetComponent<RectTransform>();

        RectTransform panel = FindPopupContentPanel(_aircraftFeaturesPopupRT) ?? _aircraftFeaturesPopupRT;
        if (panel == null) return;

        ContentSizeFitter panelFitter = panel.GetComponent<ContentSizeFitter>();
        if (panelFitter != null)
            panelFitter.enabled = false;

        float referenceHeight = GetAircraftPopupReferenceHeight();
        if (referenceHeight <= 0f) return;

        float maxHeight = Mathf.Max(aircraftPopupMinHeight, referenceHeight - aircraftPopupTopMargin - aircraftPopupBottomMargin);
        float targetHeight = Mathf.Clamp(referenceHeight * aircraftPopupHeightRatio, aircraftPopupMinHeight, maxHeight);

        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetHeight);
        CenterAircraftPopupVertically(panel);

        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
    }

    private void CenterAircraftPopupVertically(RectTransform panel)
    {
        if (panel == null) return;

        Canvas canvas = _aircraftFeaturesPopupRT != null
            ? _aircraftFeaturesPopupRT.GetComponentInParent<Canvas>(true)
            : GetComponentInParent<Canvas>(true);

        RectTransform referenceRT = canvas != null ? canvas.transform as RectTransform : panel.parent as RectTransform;
        if (referenceRT == null) return;

        Vector3[] referenceCorners = new Vector3[4];
        Vector3[] panelCorners = new Vector3[4];
        referenceRT.GetWorldCorners(referenceCorners);
        panel.GetWorldCorners(panelCorners);

        float referenceCenterY = (referenceCorners[0].y + referenceCorners[1].y) * 0.5f;
        float panelCenterY = (panelCorners[0].y + panelCorners[1].y) * 0.5f;
        float scaleY = Mathf.Abs(panel.lossyScale.y);
        if (scaleY <= 0.0001f) return;

        Vector2 anchoredPosition = panel.anchoredPosition;
        anchoredPosition.y += (referenceCenterY - panelCenterY) / scaleY;
        panel.anchoredPosition = anchoredPosition;
    }

    private float GetAircraftPopupReferenceHeight()
    {
        Canvas canvas = _aircraftFeaturesPopupRT != null
            ? _aircraftFeaturesPopupRT.GetComponentInParent<Canvas>(true)
            : GetComponentInParent<Canvas>(true);

        RectTransform canvasRT = canvas != null ? canvas.transform as RectTransform : null;
        if (canvasRT != null && canvasRT.rect.height > 0f)
            return canvasRT.rect.height;

        if (Screen.height > 0)
            return Screen.height;

        return _aircraftFeaturesPopupRT != null ? _aircraftFeaturesPopupRT.rect.height : 0f;
    }

    private void NormalizeTopActionButtonsGap()
    {
        RectTransform descriptionButton = FindActionButtonByText("MO TA MAY BAY");
        if (descriptionButton == null) return;

        RectTransform menuButton = FindNearestMenuButton(descriptionButton);
        if (menuButton == null) return;

        Canvas.ForceUpdateCanvases();

        Vector3[] descriptionCorners = new Vector3[4];
        Vector3[] menuCorners = new Vector3[4];
        descriptionButton.GetWorldCorners(descriptionCorners);
        menuButton.GetWorldCorners(menuCorners);

        float descriptionLeft = descriptionCorners[0].x;
        float descriptionRight = descriptionCorners[2].x;
        float menuLeft = menuCorners[0].x;
        float menuRight = menuCorners[2].x;
        float scaleX = Mathf.Abs(descriptionButton.lossyScale.x);
        if (scaleX <= 0.0001f) return;

        float requiredGap = actionButtonsGap * scaleX;
        float shiftWorld = 0f;
        if (menuLeft >= descriptionLeft)
        {
            float gap = menuLeft - descriptionRight;
            if (gap < requiredGap)
                shiftWorld = requiredGap - gap;
        }
        else
        {
            float gap = descriptionLeft - menuRight;
            if (gap < requiredGap)
                shiftWorld = -(requiredGap - gap);
        }

        if (Mathf.Abs(shiftWorld) <= 0.01f) return;

        Vector2 anchoredPosition = descriptionButton.anchoredPosition;
        anchoredPosition.x -= shiftWorld / scaleX;
        descriptionButton.anchoredPosition = anchoredPosition;
    }

    private RectTransform FindActionButtonByText(string normalizedText)
    {
        TMP_Text[] labels = GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text label in labels)
        {
            if (label == null) continue;

            string current = NormalizeUiText(label.text);
            if (!current.Contains(normalizedText)) continue;

            Button button = label.GetComponentInParent<Button>(true);
            if (button != null)
                return button.transform as RectTransform;

            RectTransform currentRT = label.rectTransform;
            while (currentRT != null)
            {
                if (currentRT.name.IndexOf("Button", StringComparison.OrdinalIgnoreCase) >= 0)
                    return currentRT;

                currentRT = currentRT.parent as RectTransform;
            }
        }

        return null;
    }

    private RectTransform FindNearestMenuButton(RectTransform descriptionButton)
    {
        TMP_Text[] labels = GetComponentsInChildren<TMP_Text>(true);
        RectTransform best = null;
        float bestDistance = float.MaxValue;

        Vector3[] descriptionCorners = new Vector3[4];
        descriptionButton.GetWorldCorners(descriptionCorners);
        float descriptionCenterY = (descriptionCorners[0].y + descriptionCorners[1].y) * 0.5f;

        foreach (TMP_Text label in labels)
        {
            if (label == null) continue;
            if (NormalizeUiText(label.text) != "MENU") continue;

            Button button = label.GetComponentInParent<Button>(true);
            RectTransform candidate = button != null ? button.transform as RectTransform : label.rectTransform;
            if (candidate == null || candidate == descriptionButton) continue;

            Vector3[] candidateCorners = new Vector3[4];
            candidate.GetWorldCorners(candidateCorners);

            float candidateCenterY = (candidateCorners[0].y + candidateCorners[1].y) * 0.5f;
            if (Mathf.Abs(candidateCenterY - descriptionCenterY) > 80f) continue;

            float distance = Mathf.Abs(candidateCorners[0].x - descriptionCorners[2].x);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }

        return best;
    }

    private static string NormalizeUiText(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        string decomposed = value.Normalize(NormalizationForm.FormD);
        StringBuilder builder = new StringBuilder(decomposed.Length);

        for (int i = 0; i < decomposed.Length; i++)
        {
            char c = decomposed[i];
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category != UnicodeCategory.NonSpacingMark)
                builder.Append(c);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC).ToUpperInvariant().Trim();
    }

    private Scrollbar EnsureAircraftDescriptionScrollbar(RectTransform viewport)
    {
        Transform found = viewport.Find("Scrollbar Vertical");
        Scrollbar scrollbar = found != null ? found.GetComponent<Scrollbar>() : null;
        if (scrollbar != null)
            return scrollbar;

        GameObject scrollbarGO = new GameObject("Scrollbar Vertical", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        scrollbarGO.transform.SetParent(viewport, false);

        RectTransform scrollbarRT = scrollbarGO.GetComponent<RectTransform>();
        scrollbarRT.anchorMin = new Vector2(1f, 0f);
        scrollbarRT.anchorMax = new Vector2(1f, 1f);
        scrollbarRT.pivot = new Vector2(1f, 0.5f);
        scrollbarRT.anchoredPosition = new Vector2(-4f, 0f);
        scrollbarRT.sizeDelta = new Vector2(8f, -8f);

        Image track = scrollbarGO.GetComponent<Image>();
        track.color = new Color(1f, 1f, 1f, 0.16f);
        track.raycastTarget = true;

        GameObject slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
        slidingArea.transform.SetParent(scrollbarGO.transform, false);
        RectTransform slidingRT = slidingArea.GetComponent<RectTransform>();
        slidingRT.anchorMin = Vector2.zero;
        slidingRT.anchorMax = Vector2.one;
        slidingRT.offsetMin = new Vector2(0f, 3f);
        slidingRT.offsetMax = new Vector2(0f, -3f);

        GameObject handleGO = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleGO.transform.SetParent(slidingArea.transform, false);
        RectTransform handleRT = handleGO.GetComponent<RectTransform>();
        handleRT.anchorMin = Vector2.zero;
        handleRT.anchorMax = Vector2.one;
        handleRT.sizeDelta = Vector2.zero;

        Image handle = handleGO.GetComponent<Image>();
        handle.color = new Color(1f, 1f, 1f, 0.95f);
        handle.raycastTarget = true;

        scrollbar = scrollbarGO.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.targetGraphic = handle;
        scrollbar.handleRect = handleRT;
        scrollbar.value = 1f;
        return scrollbar;
    }

    private void ShiftModel(bool popupOpen)
    {
        var orbit = Camera.main?.GetComponent<AutoFitCameraToSpawnedPlane>();
        if (orbit == null) return;

        if (!popupOpen) { orbit.SetPanOffset(Vector3.zero); return; }

        StartCoroutine(ShiftModelToLeftCenter(orbit));
    }

    private IEnumerator ShiftModelToLeftCenter(AutoFitCameraToSpawnedPlane orbit)
    {
        yield return null;  // chờ canvas layout xong
        Canvas.ForceUpdateCanvases();

        if (_aircraftFeaturesPopupRT == null) yield break;

        // Dùng "Content Description" child nếu có (left edge chính xác hơn),
        // fallback về root popup nếu không tìm thấy.
        RectTransform target = FindPopupContentPanel(_aircraftFeaturesPopupRT) ?? _aircraftFeaturesPopupRT;
        target.GetWorldCorners(_popupCorners);
        orbit.CenterInScreenRegion(_popupCorners[0].x, Screen.width);
    }

    private static RectTransform FindPopupContentPanel(RectTransform popupRoot)
    {
        if (popupRoot == null) return null;
        Transform named = popupRoot.Find("Content Description");
        return named as RectTransform;
    }

    private void SetAircraftPopupVisible(bool visible)
    {
        if (aircraftFeaturesPopup == null) return;

        if (visible && _closeAircraftPopupRoutine != null)
        {
            StopCoroutine(_closeAircraftPopupRoutine);
            _closeAircraftPopupRoutine = null;
        }

        // Đảm bảo GO bật để CanvasGroup hoạt động
        if (!aircraftFeaturesPopup.activeSelf)
            aircraftFeaturesPopup.SetActive(true);

        if (visible && !aircraftFeaturesPopup.activeSelf)
            aircraftFeaturesPopup.SetActive(true);

        // Ensure CanvasGroup
        if (aircraftPopupCanvasGroup == null)
        {
            aircraftPopupCanvasGroup = aircraftFeaturesPopup.GetComponent<CanvasGroup>();
            if (aircraftPopupCanvasGroup == null)
                aircraftPopupCanvasGroup = aircraftFeaturesPopup.AddComponent<CanvasGroup>();
        }

        aircraftPopupCanvasGroup.alpha = visible ? 1f : 0f;
        aircraftPopupCanvasGroup.interactable = visible;
        aircraftPopupCanvasGroup.blocksRaycasts = visible;
    }

    // =========================================================
    // 1) CHỈ TÌM TRONG AircraftSpawner
    //    AircraftSpawner
    //      └ Wrapper
    //          └ B-1_WRAPPER
    // =========================================================
    private static string FindWrapperNameUnderAircraftSpawner()
    {
        GameObject spawnerGo = GameObject.Find("AircraftSpawner");
        if (spawnerGo == null) return null;

        Transform spawner = spawnerGo.transform;

        // 1) ƯU TIÊN: tìm con trực tiếp có "_WRAPPER" (đúng như ảnh bạn gửi)
        for (int i = 0; i < spawner.childCount; i++)
        {
            Transform child = spawner.GetChild(i);
            if (child == null) continue;
            if (!child.gameObject.activeInHierarchy) continue;

            if (child.name.IndexOf("_WRAPPER", StringComparison.OrdinalIgnoreCase) >= 0)
                return child.name;
        }

        // 2) FALLBACK: nếu không có con trực tiếp thì tìm sâu trong descendants (BFS)
        Transform found = null;
        var queue = new System.Collections.Generic.Queue<Transform>();
        queue.Enqueue(spawner);

        while (queue.Count > 0)
        {
            Transform cur = queue.Dequeue();
            if (cur == null) continue;

            if (cur != spawner &&
                cur.gameObject.activeInHierarchy &&
                cur.name.IndexOf("_WRAPPER", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                found = cur;
                break;
            }

            for (int i = 0; i < cur.childCount; i++)
                queue.Enqueue(cur.GetChild(i));
        }

        return found != null ? found.name : null;
    }

    // =========================================================
    // 2) Normalize key: chỉ đổi CLONE -> WRAPPER
    //    "B-1_WRAPPER" -> "B-1"
    // =========================================================
    private static string NormalizeAircraftKey(string nameOrWrapper)
    {
        if (string.IsNullOrWhiteSpace(nameOrWrapper)) return string.Empty;

        string s = nameOrWrapper.Trim();

        // Dọn (Clone) nếu có (không dựa vào nó nữa, chỉ dọn để tránh lệch)
        s = s.Replace("(Clone)", "", StringComparison.OrdinalIgnoreCase).Trim();

        // Cắt theo _WRAPPER
        int idx = s.IndexOf("_WRAPPER", StringComparison.OrdinalIgnoreCase);
        if (idx >= 0) s = s.Substring(0, idx);

        return s.Trim();
    }

    // =========================================================
    // 3) Dò list: giữ logic hiện tại
    //    - so aircraftName
    //    - rồi so prefab.name
    // =========================================================
    private AircraftData FindAircraftDataByKey(string aircraftKey)
    {
        if (aircraftList == null || aircraftList.Count == 0) return null;

        string key = NormalizeAircraftKey(aircraftKey);

        for (int i = 0; i < aircraftList.Count; i++)
        {
            AircraftData data = aircraftList[i];
            if (data == null) continue;

            if (!string.IsNullOrWhiteSpace(data.aircraftName) &&
                string.Equals(NormalizeAircraftKey(data.aircraftName), key, StringComparison.OrdinalIgnoreCase))
                return data;

            if (data.prefab != null &&
                string.Equals(NormalizeAircraftKey(data.prefab.name), key, StringComparison.OrdinalIgnoreCase))
                return data;
        }

        return null;
    }

    // =========================================================
    // Notification - đỏ (error)
    // =========================================================
    private void ShowWrong(string msg)
    {
        ApplyNotificationUI(msg, iconWrong, colorWrong);
        OpenNotificationManager_Strong();
    }

    private void ApplyNotificationUI(string title, Sprite icon, Color bg)
    {
        if (notificationTitleTMP != null)
            notificationTitleTMP.text = title;

        if (notificationIconImage != null)
        {
            notificationIconImage.sprite = icon;
            notificationIconImage.enabled = (icon != null);
        }

        if (notificationBackgroundImage != null)
            notificationBackgroundImage.color = bg;

        if (optionalNotificationObject != null && !optionalNotificationObject.activeSelf)
            optionalNotificationObject.SetActive(true);
    }

    private void OpenNotificationManager_Strong()
    {
        // Gọi thẳng Modern UI Pack một lần. Trước đây gọi 6 tên hàm qua reflection + SendMessage
        // trên 2 object, làm animation thông báo chạy lại nhiều lần.
        var manager = notificationManagerComponent as Michsky.MUIP.NotificationManager;
        if (manager == null && optionalNotificationObject != null)
            manager = optionalNotificationObject.GetComponent<Michsky.MUIP.NotificationManager>();

        if (manager != null) { manager.OpenNotification(); return; }

        if (notificationManagerComponent != null && !TryInvokeMethod(notificationManagerComponent, "OpenNotification"))
            Debug.LogWarning("[SettingsPopupController] Không tìm thấy NotificationManager để mở thông báo.", this);
    }

    private static bool TryInvokeMethod(Component target, string methodName, params object[] args)
    {
        if (target == null) return false;

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        try
        {
            var t = target.GetType();
            MethodInfo best = null;
            var methods = t.GetMethods(flags);
            int want = args == null ? 0 : args.Length;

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
        catch
        {
            return false;
        }
    }
}
