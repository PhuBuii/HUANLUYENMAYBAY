using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

#if UNITY_ADDRESSABLES || ADDRESSABLES
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#endif

[UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceClassName: "AircraftButtonList_RenderAll_WithLoading")]
public class AircraftButtonList : MonoBehaviour
{
    #region ===== DATA / UI LIST =====
    [Header("Data")]
    [SerializeField] private List<AircraftData> aircrafts = new List<AircraftData>();

    [Header("ScrollView")]
    [SerializeField] private Transform contentList;
    [SerializeField] private Button aircraftButtonPrefab;

    [Header("Current Name")]
    [SerializeField] private TMP_Text aircraftNameText;
    #endregion

    #region ===== TAGS =====
    [Header("Tags (NO drag references required)")]
    [SerializeField] private string aircraftSpawnerTag = "AircraftSpawner";
    [SerializeField] private string uiListItemTag = "UI List Item";
    #endregion

    #region ===== SPAWN / WRAPPER (LIKE QUIZ + WRAPPER REQUIRED) =====
    [Header("Spawn")]
    [SerializeField] private Vector3 spawnEulerRotation = new Vector3(-90f, 0f, 0f);

    [Tooltip("Nếu bật: mỗi lần spawn sẽ dọn sạch máy bay cũ theo layer 'Aircraft' dưới AircraftSpawner.")]
    [SerializeField] private bool cleanOldAircraftByLayerBeforeSpawn = true;

    [Tooltip("Layer name dùng để nhận diện máy bay cũ cần dọn.")]
    [SerializeField] private string aircraftLayerName = "Aircraft";

    [Tooltip("Nếu bật: luôn tạo Wrapper là con của AircraftSpawner, model là con của Wrapper.")]
    [SerializeField] private bool alwaysUseWrapper = true;

    [Tooltip("Tên wrapper suffix")]
    [SerializeField] private string wrapperSuffix = "_WRAPPER";
    #endregion

    #region ===== ADDRESSABLES (BRING FROM QUIZ) =====
    [Header("Addressables (Optional - same idea as Quiz)")]
    [SerializeField] private bool useAddressables = true;

    [Tooltip("Nếu bật: Address mặc định = prefab.name (phù hợp nếu bạn đặt Address bằng tên prefab).")]
    [SerializeField] private bool addressByPrefabName = true;

    [Tooltip("Nếu AircraftData có field/properties 'address'/'Address', sẽ ưu tiên lấy làm Address (override).")]
    [SerializeField] private bool tryGetAddressFromAircraftData = true;
    #endregion

    #region ===== AUTO SCALE (BRING FROM QUIZ) =====
    [Header("Auto Scale (like Quiz)")]
    [SerializeField] private bool autoScaleDownToFit = true;
    [SerializeField] private float targetBoundsMagnitude = 60f;
    [SerializeField] private bool onlyScaleDown = true;
    [SerializeField] private float minScale = 0.01f;

    [Header("Auto Scale - Small Model Boost (keep Autofit logic)")]
    [Tooltip("Nếu model quá nhỏ, scale UP wrapper/model lên để camera (bị clamp minDistance) vẫn nhìn rõ.")]
    [SerializeField] private bool boostTinyModels = true;

    [Tooltip("Ngưỡng: nếu bounds.magnitude < targetBoundsMagnitude * ratio => coi là quá nhỏ.")]
    [Range(0.05f, 0.8f)]
    [SerializeField] private float tinyThresholdRatio = 0.35f;

    [Tooltip("Giới hạn scale-up tối đa để tránh phóng đại quá mức.")]
    [SerializeField] private float maxBoostScaleFactor = 50f;
    #endregion

    #region ===== CAMERA (TARGET LIKE QUIZ) =====
    [Header("Camera (target like Quiz)")]
    [SerializeField] private bool useOrbitControllerLikeQuiz = true;

    [Tooltip("Nếu có AutoFitCameraToSpawnedPlane, sẽ SetTarget(wrapper) và ForceAutoFitNow.")]
    [SerializeField] private AutoFitCameraToSpawnedPlane orbitController;

    [Header("Extra Ensure Full View")]
    [Tooltip("Nếu muốn nhìn rộng hơn sau AutoFit, tăng padding lên ~1.15-1.35.")]
    [SerializeField] private float fitPadding = 1.18f;

    [SerializeField] private float minDistance = 0.25f;
    [SerializeField] private float maxDistance = 250f;

    [Header("Smooth Move Camera")]
    [SerializeField] private bool smoothMoveCamera = true;
    [SerializeField] private float smoothMoveDuration = 0.18f;
    #endregion

    #region ===== LOADING UI (FAST) =====
    [Header("Loading UI")]
    [SerializeField] private GameObject loadingBarRoot;
    [SerializeField] private Slider loadingSlider;
    [SerializeField] private TMP_Text loadingText;

    [Header("Loading Settings")]
    [SerializeField] private string loadingMessage = "Đang tải...";

    [Tooltip("Tốc độ cập nhật % khi không có Addressables (Instantiate thường).")]
    [SerializeField] private float nonAddressableRampSeconds = 0.06f;

    [Tooltip("Ẩn loading NGAY khi spawn + set target camera xong.")]
    [SerializeField] private bool hideLoadingImmediatelyAfterSpawn = true;
    #endregion

    #region ===== POOL / RENDER GUARD =====
    [Header("Pool")]
    [SerializeField] private bool usePooling = true;

    [Header("Render Guard")]
    [SerializeField] private bool autoRenderOnEnable = true;
    [SerializeField] private bool renderOnlyOnce = false;

    private readonly List<Button> _pool = new List<Button>();
    private bool _renderedOnce;
    private bool _rendering;
    #endregion

    #region ===== RUNTIME =====
    private Transform _spawner;
    private Camera _mainCam;

    private GameObject _currentWrapper;
    private GameObject _currentSpawned; // model root (child of wrapper)

#if UNITY_ADDRESSABLES || ADDRESSABLES
    private AsyncOperationHandle<GameObject>? _currentAddrInstantiateHandle;
#endif

    private Coroutine _spawnCo;
    private Coroutine _camMoveCo;
    private bool _refsResolved;
    #endregion

    #region ===== UNITY =====
    private void Awake()
    {
        EnsureLoadingHidden();
        LockLoadingSliderHard();
    }

    private void OnEnable()
    {
        if (!_refsResolved) { ResolveRuntimeRefs(); _refsResolved = true; }

        if (!autoRenderOnEnable) return;
        if (renderOnlyOnce && _renderedOnce) return;
        if (_rendering) return;

        StartCoroutine(RenderAfterOneFrame());
    }

    private void OnDisable()
    {
        if (_spawnCo != null)
        {
            StopCoroutine(_spawnCo);
            _spawnCo = null;
        }
        if (_camMoveCo != null)
        {
            StopCoroutine(_camMoveCo);
            _camMoveCo = null;
        }
        ForceHideLoadingNow();
    }

    private void OnDestroy()
    {
        // Rời scene mà không ReleaseInstance thì Addressables vẫn giữ bundle của model cuối cùng
        // (destroy GameObject không giảm ref-count). Trả lại tài nguyên đối xứng với lúc spawn.
        DestroyCurrentStrong();
    }

    private IEnumerator RenderAfterOneFrame()
    {
        _rendering = true;
        yield return null;
        RenderAll();
        _renderedOnce = true;
        _rendering = false;
        TrySpawnFirstAircraftIfSceneEmpty();
    }
    #endregion

    #region ===== RESOLVE REFS =====
    private void ResolveRuntimeRefs()
    {
        if (_spawner == null)
        {
            GameObject go = null;
            if (!string.IsNullOrWhiteSpace(aircraftSpawnerTag))
            {
                try { go = GameObject.FindGameObjectWithTag(aircraftSpawnerTag); } catch { }
            }
            if (go == null)
            {
                go = GameObject.Find("AircraftSpawner");
            }
            if (go != null) _spawner = go.transform;
        }

        if (_mainCam == null)
        {
            _mainCam = Camera.main;
            if (_mainCam == null) _mainCam = FindObjectOfType<Camera>(true);
        }

        if (orbitController == null && _mainCam != null)
            orbitController = _mainCam.GetComponent<AutoFitCameraToSpawnedPlane>();
        if (orbitController == null)
            orbitController = FindObjectOfType<AutoFitCameraToSpawnedPlane>(true);
    }
    #endregion

    #region ===== RENDER BUTTONS =====
    public void RenderAll()
    {
        if (contentList == null || aircraftButtonPrefab == null)
        {
            Debug.LogError("[AircraftButtonList] contentList hoặc aircraftButtonPrefab chưa gán.");
            return;
        }

        ApplyTopDownListLayout();

        int idx = 0;
        if (aircrafts != null)
        {
            foreach (var data in aircrafts)
            {
                if (data == null) continue;
                var btn = GetButton(idx++);
                BindButton(btn, data);
            }
        }

        HideUnused(idx);
        RebuildContentLayout();
    }

    private void ApplyTopDownListLayout()
    {
        if (contentList == null) return;

        var layout = contentList.GetComponent<VerticalLayoutGroup>();
        if (layout == null) return;

        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childForceExpandHeight = false;
        layout.childControlHeight = false;
        layout.childScaleHeight = false;
    }

    private void RebuildContentLayout()
    {
        var contentRT = contentList as RectTransform;
        if (contentRT != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRT);
    }

    private Button GetButton(int index)
    {
        if (!usePooling)
        {
            var b = Instantiate(aircraftButtonPrefab, contentList);
            GlobalFontOverride.Apply(b.gameObject);
            b.gameObject.SetActive(true);
            return b;
        }

        while (_pool.Count <= index)
        {
            var b = Instantiate(aircraftButtonPrefab, contentList);
            GlobalFontOverride.Apply(b.gameObject);
            b.gameObject.SetActive(false);
            _pool.Add(b);
        }

        var btn = _pool[index];
        btn.gameObject.SetActive(true);
        return btn;
    }

    private void HideUnused(int used)
    {
        if (!usePooling) return;
        for (int i = used; i < _pool.Count; i++)
        {
            if (_pool[i] != null) _pool[i].gameObject.SetActive(false);
        }
    }

    private void BindButton(Button btn, AircraftData data)
    {
        string label = GetLabel(data);
        btn.name = "Btn_" + label;
        SetButtonLabel(btn, label);

        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() =>
        {
            if (data == null) return;

            CloseAircraftDescriptionPopupIfOpen();

            if (_spawnCo != null)
            {
                StopCoroutine(_spawnCo);
                _spawnCo = null;
            }

            ForceHideLoadingNow();
            _spawnCo = StartCoroutine(SpawnWithLoading(data));
        });
    }

    private void CloseAircraftDescriptionPopupIfOpen()
    {
        var popup = FindObjectOfType<SettingsPopupController>(true);
        if (popup != null && popup.IsAircraftFeaturesPopupOpen())
            popup.CloseAircraftFeaturesPopup();
    }

    private void TrySpawnFirstAircraftIfSceneEmpty()
    {
        if (_spawnCo != null || !isActiveAndEnabled) return;

        ResolveRuntimeRefs();
        if (_spawner == null || HasSpawnedAircraftUnderSpawner()) return;
        if (!IsFirstActiveAircraftListWithData()) return;

        var first = GetFirstAircraftData();
        if (first == null) return;

        _spawnCo = StartCoroutine(SpawnWithLoading(first, false));
    }

    private bool HasSpawnedAircraftUnderSpawner()
    {
        if (_spawner == null) return false;

        for (int i = 0; i < _spawner.childCount; i++)
        {
            var child = _spawner.GetChild(i);
            if (child != null && child.name.IndexOf(wrapperSuffix, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    private bool IsFirstActiveAircraftListWithData()
    {
        AircraftButtonList[] lists = FindObjectsOfType<AircraftButtonList>(false);
        AircraftButtonList first = null;
        string firstKey = null;

        for (int i = 0; i < lists.Length; i++)
        {
            AircraftButtonList list = lists[i];
            if (list == null || !list.isActiveAndEnabled || list.GetFirstAircraftData() == null)
                continue;

            string key = GetHierarchySortKey(list.transform);
            if (first == null || string.CompareOrdinal(key, firstKey) < 0)
            {
                first = list;
                firstKey = key;
            }
        }

        return first == this;
    }

    private AircraftData GetFirstAircraftData()
    {
        if (aircrafts == null) return null;

        for (int i = 0; i < aircrafts.Count; i++)
        {
            if (aircrafts[i] != null)
                return aircrafts[i];
        }

        return null;
    }

    private static string GetHierarchySortKey(Transform tr)
    {
        string key = string.Empty;
        while (tr != null)
        {
            key = tr.GetSiblingIndex().ToString("D4") + "/" + key;
            tr = tr.parent;
        }

        return key;
    }

    private static string GetLabel(AircraftData data)
    {
        if (data == null) return "NULL";
        if (!string.IsNullOrWhiteSpace(data.aircraftName)) return data.aircraftName;
        if (!string.IsNullOrWhiteSpace(data.name)) return data.name;
        if (data.prefab != null) return data.prefab.name;
        return "Aircraft";
    }

    private void SetButtonLabel(Button btn, string label)
    {
        var tmp = btn.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) { tmp.text = label; return; }

        var t = btn.GetComponentInChildren<Text>(true);
        if (t != null) t.text = label;
    }
    #endregion

    #region ===== SPAWN WORKFLOW (QUIZ-LIKE + CLEAN OLD BY LAYER) =====
    private IEnumerator SpawnWithLoading(AircraftData data, bool hideListAfterSpawn = true)
    {
        ResolveRuntimeRefs();

        if (_spawner == null)
        {
            Debug.LogError($"[AircraftButtonList] Không tìm thấy spawner theo tag '{aircraftSpawnerTag}'.");
            yield break;
        }

        // Nếu dùng Instantiate thường mà data.prefab null => không spawn được
        if (!useAddressables && (data == null || data.prefab == null))
            yield break;

        try
        {
            // 1) Show loading
            ShowLoading(loadingMessage);
            SetLoadingPercent(0.02f);
            Canvas.ForceUpdateCanvases();
            yield return null;

            // 2) DỌN SẠCH máy bay cũ theo layer 'Aircraft' dưới spawner (yêu cầu của bạn)
            if (cleanOldAircraftByLayerBeforeSpawn)
            {
                DestroyAnyExistingAircraftUnderSpawnerByLayer();
                // cho Destroy apply 1 frame để renderer/bounds không bị đọc nhầm
                yield return null;
            }
            else
            {
                // vẫn dọn reference cũ do script này quản lý
                DestroyCurrentStrong();
                yield return null;
            }

            // 3) Create Wrapper
            if (alwaysUseWrapper)
            {
                _currentWrapper = new GameObject(GetSafeWrapperName(data));
                _currentWrapper.transform.SetParent(_spawner, false);
                _currentWrapper.transform.localPosition = Vector3.zero;
                _currentWrapper.transform.localRotation = Quaternion.identity;
                _currentWrapper.transform.localScale = Vector3.one;
            }

            Transform parent = alwaysUseWrapper ? _currentWrapper.transform : _spawner;

            // 4) Spawn model: Addressables first (like Quiz)
            bool spawned = false;

            if (useAddressables)
            {
#if UNITY_ADDRESSABLES || ADDRESSABLES
                string addr = ResolveAddress(data);
                if (!string.IsNullOrWhiteSpace(addr))
                {
                    yield return SpawnAddressableRoutine(addr, parent);
                    spawned = (_currentSpawned != null);
                }
                else
                {
                    Debug.LogWarning($"[AircraftButtonList] Addressables enabled but address is empty for '{GetLabel(data)}'.");
                }
#endif
            }

            // 5) Fallback to Instantiate(prefab)
            if (!spawned && data != null && data.prefab != null)
            {
                yield return FastRampTo90(nonAddressableRampSeconds);

                _currentSpawned = Instantiate(data.prefab, parent);
                _currentSpawned.name = data.prefab.name;

                var tr = _currentSpawned.transform;
                tr.localPosition = Vector3.zero;
                tr.localRotation = Quaternion.Euler(spawnEulerRotation);
                tr.localScale = Vector3.one;

                spawned = true;
            }

            if (!spawned)
            {
                Debug.LogError($"[AircraftButtonList] Cannot spawn aircraft '{GetLabel(data)}'. Address='{ResolveAddress(data)}', prefab fallback={(data != null && data.prefab != null ? data.prefab.name : "NULL")}.");
                SetLoadingPercent(0f);
                yield break;
            }

            // 6) Set layer Aircraft cho wrapper/model (để lần sau dọn theo layer chắc chắn)
            ApplyLayerRecursively(alwaysUseWrapper ? _currentWrapper : _currentSpawned, aircraftLayerName);

            // 7) Camera target (giống Quiz): target = WRAPPER nếu có
            GameObject targetObj = alwaysUseWrapper ? _currentWrapper : _currentSpawned;

            if (useOrbitControllerLikeQuiz && orbitController != null)
                orbitController.SetTarget(targetObj, false);

            // 8) PostSpawnAdjust: scale + autofit + ensure full view
            SetLoadingPercent(0.92f);
            yield return PostSpawnAdjust(targetObj);

            // 9) Update name
            SetAircraftName(data);

            // 10) ẨN LOADING NGAY LẬP TỨC (yêu cầu)
            SetLoadingPercent(1f);
            if (hideLoadingImmediatelyAfterSpawn) ForceHideLoadingNow();
            else HideLoading();

            // 11) Hide UI list items by tag (giữ logic cũ)
            if (hideListAfterSpawn)
                HideUIListItemsByTag();
        }
        finally
        {
            // chống kẹt loading
            ForceHideLoadingNow();
            _spawnCo = null;
        }
    }

#if UNITY_ADDRESSABLES || ADDRESSABLES
    private IEnumerator SpawnAddressableRoutine(string address, Transform parent)
    {
        SetLoadingPercent(0.02f);

        AsyncOperationHandle<GameObject> h = Addressables.InstantiateAsync(address, parent);
        _currentAddrInstantiateHandle = h;

        while (!h.IsDone)
        {
            float p = Mathf.Clamp01(h.PercentComplete);
            SetLoadingPercent(Mathf.Lerp(0.02f, 0.90f, p));
            yield return null;
        }

        if (h.Status != AsyncOperationStatus.Succeeded)
        {
            string error = h.OperationException != null ? h.OperationException.Message : "unknown error";
            Debug.LogError($"[AircraftButtonList] Addressables instantiate failed for '{address}': {error}");
            ClearFailedAddressableHandle(h);
            _currentSpawned = null;
            yield break;
        }

        _currentSpawned = h.Result;
        if (_currentSpawned == null)
        {
            ClearFailedAddressableHandle(h);
            yield break;
        }

        if (_currentAddrInstantiateHandle.HasValue && !_currentAddrInstantiateHandle.Value.Equals(h))
            _currentAddrInstantiateHandle = h;

        if (_currentSpawned != null)
        {
            _currentSpawned.name = _currentSpawned.name.Replace("(Clone)", "").Trim();

            var tr = _currentSpawned.transform;
            tr.localPosition = Vector3.zero;
            tr.localRotation = Quaternion.Euler(spawnEulerRotation);
            tr.localScale = Vector3.one;
        }

        SetLoadingPercent(0.90f);
        yield return null;
    }

    private void ClearFailedAddressableHandle(AsyncOperationHandle<GameObject> h)
    {
        if (_currentAddrInstantiateHandle.HasValue && _currentAddrInstantiateHandle.Value.Equals(h))
            _currentAddrInstantiateHandle = null;

        if (h.IsValid())
        {
            try { Addressables.Release(h); }
            catch { }
        }
    }
#endif

    private IEnumerator FastRampTo90(float seconds)
    {
        float dur = Mathf.Max(0.01f, seconds);
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / dur);
            SetLoadingPercent(Mathf.Lerp(0.05f, 0.90f, a));
            yield return null;
        }
        SetLoadingPercent(0.90f);
    }

    private IEnumerator PostSpawnAdjust(GameObject targetObj)
    {
        yield return new WaitForEndOfFrame();

        if (targetObj == null) yield break;

        if (autoScaleDownToFit)
            AutoScaleDown(targetObj, targetBoundsMagnitude, onlyScaleDown, minScale);

        // NEW: nếu model quá nhỏ -> boost scale (không đụng logic AutoFit)
        BoostScaleIfTiny(targetObj);

        yield return null;

        if (useOrbitControllerLikeQuiz && orbitController != null)
        {
            // Sau khi scale (down hoặc boost up), fit lại đúng như Quiz
            orbitController.ForceAutoFitNow();
            yield return null;

            yield return EnsureFullViewAfterAutoFit(targetObj);
        }
    }
    #endregion

    #region ===== CLEAN OLD AIRCRAFT BY LAYER (REQUIRED) =====
    private void DestroyAnyExistingAircraftUnderSpawnerByLayer()
    {
        // Dọn reference do script này quản lý trước
        DestroyCurrentStrong();

        if (_spawner == null) return;

        // Thay vì quét tìm layer phức tạp, xóa sạch mọi transform con trực tiếp dưới spawner 
        // để tránh phụ thuộc vào việc cấu hình Layer "Aircraft" thủ công trong Editor
        for (int i = _spawner.childCount - 1; i >= 0; i--)
        {
            Transform child = _spawner.GetChild(i);
            if (child != null)
            {
                Destroy(child.gameObject);
            }
        }

#if UNITY_ADDRESSABLES || ADDRESSABLES
        // phòng trường hợp cũ là Addressables instance, release handle để không leak
        if (_currentAddrInstantiateHandle.HasValue)
        {
            try
            {
                if (_currentAddrInstantiateHandle.Value.IsValid())
                    Addressables.ReleaseInstance(_currentAddrInstantiateHandle.Value);
            }
            catch { }
            _currentAddrInstantiateHandle = null;
        }
#endif
    }
    #endregion

    #region ===== CAMERA ENSURE FULL VIEW =====
    private IEnumerator EnsureFullViewAfterAutoFit(GameObject target)
    {
        if (target == null || _mainCam == null) yield break;
        if (!TryGetBounds(target, out var b)) yield break;

        Vector3 center = b.center;
        float radius = Mathf.Max(0.02f, b.extents.magnitude) * Mathf.Max(1.01f, fitPadding);

        float vFov = _mainCam.fieldOfView * Mathf.Deg2Rad;
        float distByVFov = radius / Mathf.Tan(vFov * 0.5f);

        float hFov = 2f * Mathf.Atan(Mathf.Tan(vFov * 0.5f) * _mainCam.aspect);
        float distByHFov = radius / Mathf.Tan(hFov * 0.5f);

        float wantDist = Mathf.Clamp(Mathf.Max(distByVFov, distByHFov), minDistance, maxDistance);

        Vector3 camPos = _mainCam.transform.position;
        float curDist = Vector3.Distance(camPos, center);

        if (curDist < wantDist * 0.92f || curDist > wantDist * 1.25f)
        {
            Vector3 dir = (camPos - center);
            if (dir.sqrMagnitude < 0.0001f) dir = -_mainCam.transform.forward;
            dir = dir.normalized;

            Vector3 targetPos = center + dir * wantDist;
            Quaternion targetRot = Quaternion.LookRotation(center - targetPos, Vector3.up);

            yield return SmoothMoveCamera(targetPos, targetRot);
        }
    }

    private IEnumerator SmoothMoveCamera(Vector3 targetPos, Quaternion targetRot)
    {
        if (!smoothMoveCamera || smoothMoveDuration <= 0.001f || _mainCam == null)
        {
            if (_mainCam != null)
            {
                _mainCam.transform.position = targetPos;
                _mainCam.transform.rotation = targetRot;
            }
            yield break;
        }

        if (_camMoveCo != null)
        {
            StopCoroutine(_camMoveCo);
            _camMoveCo = null;
        }

        Vector3 startPos = _mainCam.transform.position;
        Quaternion startRot = _mainCam.transform.rotation;

        float t = 0f;
        float dur = Mathf.Max(0.05f, smoothMoveDuration);

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Clamp01(t / dur);
            _mainCam.transform.position = Vector3.Lerp(startPos, targetPos, a);
            _mainCam.transform.rotation = Quaternion.Slerp(startRot, targetRot, a);
            yield return null;
        }

        _mainCam.transform.position = targetPos;
        _mainCam.transform.rotation = targetRot;
    }
    #endregion

    #region ===== DESTROY CURRENT (STRONG) =====
    private void DestroyCurrentStrong()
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
            _currentSpawned = null;
        }
        else
#endif
        {
            if (_currentSpawned != null)
            {
                Destroy(_currentSpawned);
                _currentSpawned = null;
            }
        }

        if (_currentWrapper != null)
        {
            Destroy(_currentWrapper);
            _currentWrapper = null;
        }
    }
    #endregion

    #region ===== LOADING =====
    private void EnsureLoadingHidden()
    {
        ForceHideLoadingNow();
        if (aircraftNameText != null) aircraftNameText.text = string.Empty;
    }

    private void ShowLoading(string msg)
    {
        if (!string.IsNullOrWhiteSpace(msg)) loadingMessage = msg.Trim();
        if (loadingBarRoot != null) loadingBarRoot.SetActive(true);

        if (loadingSlider != null)
        {
            loadingSlider.minValue = 0f;
            loadingSlider.maxValue = 1f;
            loadingSlider.value = 0f;
        }
        SetLoadingPercent(0f);
        LockLoadingSliderHard();
    }

    private void HideLoading()
    {
        if (loadingBarRoot != null) loadingBarRoot.SetActive(false);
    }

    private void ForceHideLoadingNow()
    {
        if (loadingBarRoot != null) loadingBarRoot.SetActive(false);
    }

    private void SetLoadingPercent(float percent01)
    {
        percent01 = Mathf.Clamp01(percent01);

        if (loadingSlider != null) loadingSlider.value = percent01;

        if (loadingText != null)
        {
            int p = Mathf.RoundToInt(percent01 * 100f);
            loadingText.text = $"{loadingMessage} {p}%";
        }
    }

    private void LockLoadingSliderHard()
    {
        if (loadingSlider == null) return;

        loadingSlider.interactable = false;

        DisableRaycastOnImages(loadingSlider.GetComponent<Image>());

        if (loadingSlider.handleRect != null)
            DisableRaycastOnImages(loadingSlider.handleRect.GetComponent<Image>());

        if (loadingSlider.fillRect != null)
            DisableRaycastOnImages(loadingSlider.fillRect.GetComponent<Image>());

        if (loadingBarRoot != null)
        {
            var cg = loadingBarRoot.GetComponent<CanvasGroup>();
            if (cg == null) cg = loadingBarRoot.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }

        var blocker = loadingSlider.GetComponent<LoadingSliderDragBlocker>();
        if (blocker == null) blocker = loadingSlider.gameObject.AddComponent<LoadingSliderDragBlocker>();
        blocker.enabled = true;
    }

    private void DisableRaycastOnImages(Image img)
    {
        if (img != null) img.raycastTarget = false;
    }

    private class LoadingSliderDragBlocker : MonoBehaviour,
        IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerDownHandler
    {
        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.Use();
        public void OnBeginDrag(PointerEventData eventData) => eventData.Use();
        public void OnDrag(PointerEventData eventData) => eventData.Use();
        public void OnEndDrag(PointerEventData eventData) => eventData.Use();
        public void OnPointerDown(PointerEventData eventData) => eventData.Use();
    }
    #endregion

    #region ===== TAG HIDE =====
    private void HideUIListItemsByTag()
    {
        if (string.IsNullOrWhiteSpace(uiListItemTag)) return;

        GameObject[] items = null;
        try { items = GameObject.FindGameObjectsWithTag(uiListItemTag); }
        catch { return; }

        if (items == null) return;
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null) items[i].SetActive(false);
        }
    }
    #endregion

    #region ===== HELPERS =====
    private static void AutoScaleDown(GameObject model, float targetMag, bool onlyDown, float minScaleClamp)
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

    private bool TryGetBounds(GameObject go, out Bounds bounds)
    {
        bounds = new Bounds(go.transform.position, Vector3.zero);

        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0) return false;

        bool inited = false;
        foreach (var r in renderers)
        {
            if (r == null) continue;
            if (!inited)
            {
                bounds = r.bounds;
                inited = true;
            }
            else bounds.Encapsulate(r.bounds);
        }
        return inited;
    }

    private string GetSafeWrapperName(AircraftData data)
    {
        string baseName = "WRAPPER";
        if (data != null)
        {
            if (!string.IsNullOrWhiteSpace(data.aircraftName)) baseName = data.aircraftName.Trim();
            else if (!string.IsNullOrWhiteSpace(data.name)) baseName = data.name.Trim();
            else if (data.prefab != null) baseName = data.prefab.name;
        }
        return baseName + wrapperSuffix;
    }

    private void SetAircraftName(AircraftData data)
    {
        if (aircraftNameText == null) return;

        if (data == null)
        {
            aircraftNameText.text = string.Empty;
            return;
        }

        string label = data.aircraftName;
        if (string.IsNullOrWhiteSpace(label) && data.prefab != null) label = data.prefab.name;
        if (string.IsNullOrWhiteSpace(label)) label = data.name;
        aircraftNameText.text = label ?? string.Empty;
    }

    private void ApplyLayerRecursively(GameObject root, string layerName)
    {
        if (root == null) return;
        int layer = LayerMask.NameToLayer(layerName);
        if (layer < 0) return;

        var trs = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < trs.Length; i++)
        {
            if (trs[i] != null) trs[i].gameObject.layer = layer;
        }
    }

    private bool TryGetBoundsMagnitude(GameObject go, out float magnitude)
    {
        magnitude = 0f;
        if (!TryGetBounds(go, out var b)) return false;
        magnitude = b.size.magnitude;
        return magnitude > 0.0001f;
    }

    private void BoostScaleIfTiny(GameObject targetObj)
    {
        if (!boostTinyModels) return;
        if (targetObj == null) return;

        if (!TryGetBoundsMagnitude(targetObj, out float mag)) return;

        float tinyThreshold = Mathf.Max(0.01f, targetBoundsMagnitude * Mathf.Clamp(tinyThresholdRatio, 0.05f, 0.8f));

        // Nếu đã đủ lớn thì thôi
        if (mag >= tinyThreshold) return;

        // Tính factor để kéo magnitude tiến gần targetBoundsMagnitude
        float factor = targetBoundsMagnitude / Mathf.Max(0.0001f, mag);

        // Chỉ boost lên (>=1). Có clamp để tránh scale quá đà.
        factor = Mathf.Clamp(factor, 1f, Mathf.Max(1f, maxBoostScaleFactor));

        targetObj.transform.localScale *= factor;
    }

    private string ResolveAddress(AircraftData d)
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

        if (addressByPrefabName && d.prefab != null)
        {
            var n = d.prefab.name;
            if (!string.IsNullOrWhiteSpace(n))
                return n.Trim();
        }

        return string.Empty;
    }

    private static string TryGetStringMember(object obj, string memberName)
    {
        if (obj == null || string.IsNullOrWhiteSpace(memberName)) return string.Empty;

        var t = obj.GetType();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        try
        {
            var f = t.GetField(memberName, flags);
            if (f != null && f.FieldType == typeof(string))
                return (string)f.GetValue(obj);

            var p = t.GetProperty(memberName, flags);
            if (p != null && p.PropertyType == typeof(string) && p.CanRead)
                return (string)p.GetValue(obj, null);
        }
        catch { }

        return string.Empty;
    }
    #endregion
}
