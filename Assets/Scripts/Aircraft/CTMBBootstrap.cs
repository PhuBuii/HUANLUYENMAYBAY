using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CTMBBootstrap : MonoBehaviour
{
    [Header("UI Start (Boot)")]
    [SerializeField] private GameObject uiStartRoot;
    [SerializeField] private GameObject popupStartRoot;

    [Header("UI Loading")]
    [SerializeField] private GameObject uiLoadingRoot;
    [SerializeField] private Image loadingFillImage;              // Image type = Filled
    [SerializeField] private TMP_Text loadingPercentText;         // TMP: "Loading 45%..."
    [SerializeField] private float fakeLoadingDuration = 0.6f;

    [Header("Scene Objects (Disable At Boot)")]
    [SerializeField] private GameObject mainCameraRoot;
    [SerializeField] private GameObject directionalLightRoot;
    [SerializeField] private GameObject skyRoot;
    [SerializeField] private GameObject cauTaoCanvasRoot;

    [Header("Heavy Scripts (Disable At Boot)")]
    [SerializeField] private MonoBehaviour[] heavyScripts;

    [Header("Optional Extra Objects To Disable At Boot")]
    [SerializeField] private GameObject[] extraDisableAtBoot;

    [Header("Auto Start Configuration")]
    [SerializeField] private bool autoStart = false;
    [SerializeField] private bool hideLocalLoadingIfAutoStart = false;

    private bool _started;

    private void Awake()
    {
        _started = false;

        // 1) Chỉ để UI Start nếu không autoStart
        if (autoStart)
        {
            if (uiStartRoot != null) uiStartRoot.SetActive(false);
            if (popupStartRoot != null) popupStartRoot.SetActive(false);
        }
        else
        {
            if (uiStartRoot != null) uiStartRoot.SetActive(true);
            if (popupStartRoot != null) popupStartRoot.SetActive(true);
        }

        // 2) Loading tắt
        if (uiLoadingRoot != null) uiLoadingRoot.SetActive(false);
        SetLoadingProgress(0f);

        // 3) Tắt các phần nặng
        SafeSetActive(cauTaoCanvasRoot, false);
        SafeSetActive(mainCameraRoot, false);
        SafeSetActive(directionalLightRoot, false);
        SafeSetActive(skyRoot, false);

        if (extraDisableAtBoot != null)
        {
            foreach (var go in extraDisableAtBoot)
                SafeSetActive(go, false);
        }

        // 4) Tắt script nặng
        if (heavyScripts != null)
        {
            foreach (var s in heavyScripts)
            {
                if (s != null) s.enabled = false;
            }
        }
    }

    private void Start()
    {
        if (autoStart)
        {
            OnStartClicked();
        }
    }

    public void OnStartClicked()
    {
        if (_started) return;
        _started = true;

        StartCoroutine(BootSequence());
    }

    private IEnumerator BootSequence()
    {
        // A) Ẩn UI Start, hiện Loading
        if (popupStartRoot != null) popupStartRoot.SetActive(false);
        if (uiStartRoot != null) uiStartRoot.SetActive(false);

        bool showLocalLoading = !(autoStart && hideLocalLoadingIfAutoStart);
        if (showLocalLoading && uiLoadingRoot != null) uiLoadingRoot.SetActive(true);
        SetLoadingProgress(0f);

        // B) Bật theo nhịp + chạy % mượt
        SafeSetActive(skyRoot, true);
        yield return FillTo(0.25f);

        SafeSetActive(directionalLightRoot, true);
        yield return null;
        yield return FillTo(0.5f);

        SafeSetActive(mainCameraRoot, true);
        yield return null;
        yield return FillTo(0.75f);

        SafeSetActive(cauTaoCanvasRoot, true);
        yield return null;
        yield return FillTo(0.9f);

        EnableHeavyScripts(true);
        yield return null;
        SetLoadingProgress(1f);

        // C) Tắt Loading ngay
        if (uiLoadingRoot != null) uiLoadingRoot.SetActive(false);
    }

    private IEnumerator FillTo(float target)
    {
        float start = loadingFillImage != null ? loadingFillImage.fillAmount : 0f;
        float t = 0f;
        float dur = Mathf.Max(0.05f, fakeLoadingDuration * 0.25f);

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / dur);
            SetLoadingProgress(Mathf.Lerp(start, target, p));
            yield return null;
        }

        SetLoadingProgress(target);
    }

    /// <summary>
    /// Set tiến trình loading 0..1 và tự cập nhật Fill + TMP text "Loading XX%..."
    /// </summary>
    public void SetLoadingProgress(float value01)
    {
        float v = Mathf.Clamp01(value01);

        if (loadingFillImage != null)
            loadingFillImage.fillAmount = v;

        if (loadingPercentText != null)
        {
            int percent = Mathf.RoundToInt(v * 100f);
            loadingPercentText.text = $"Đang tải {percent}%...";
        }
    }

    private void EnableHeavyScripts(bool enable)
    {
        if (heavyScripts == null) return;
        foreach (var s in heavyScripts)
        {
            if (s != null) s.enabled = enable;
        }
    }

    private void SafeSetActive(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }
}
