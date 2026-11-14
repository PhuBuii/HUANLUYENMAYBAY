using System.Collections;
using UnityEngine;

public class NhapTenBootstrap : MonoBehaviour
{
    [Header("Refs")]
    [Tooltip("Kéo COMPONENT NhapTenUIController vào đây.")]
    [SerializeField] private NhapTenUIController nhapTenController;

    [Tooltip("Popup / Start Root cần tắt khi bấm Bắt đầu (không bắt buộc).")]
    [SerializeField] private GameObject popupStartRoot;

    private void Awake()
    {
        // Giống QuizBootstrap: chỉ làm 1 việc
        if (nhapTenController != null)
            nhapTenController.enabled = false;
        else
            Debug.LogError("[NhapTenBootstrap] Chưa gán nhapTenController.");
    }

    private void Start()
    {
        if (nhapTenController != null)
            StartCoroutine(WarmUpFirstAircraft());
    }

    private IEnumerator WarmUpFirstAircraft()
    {
        yield return null;
        if (nhapTenController != null)
            nhapTenController.PreloadFirstAircraftAsync();
    }

    // HÀM NÀY sẽ được Button / ButtonManager / Modern UI gọi trực tiếp
    public void OnStartClicked()
    {
        if (popupStartRoot != null)
            popupStartRoot.SetActive(false);

        if (nhapTenController == null) return;

        nhapTenController.enabled = true;
        nhapTenController.UI_Begin();
    }
}
