using System.Collections;
using UnityEngine;

// QuizBootstrap: khi scene hiện ra (chờ click BẮT ĐẦU), preload aircraft đầu tiên vào RAM ngay

public class QuizBootstrap : MonoBehaviour
{
    [Header("Refs")]
    [Tooltip("Kéo COMPONENT QuizUIController vào đây.")]
    [SerializeField] private QuizUIController_TMP quizController;

    [Tooltip("Nếu có popup/start root muốn tắt ngay khi bấm bắt đầu thì kéo vào (không bắt buộc).")]
    [SerializeField] private GameObject popupStartRoot;

    [Header("Optional - Sky 3D")]
    [Tooltip("Kéo GameObject Sky3D (skydome/sky model) vào đây để tắt lúc đầu và bật khi Start.")]
    [SerializeField] private GameObject sky3D;

    [Tooltip("Bật Sky sau khi bấm Start (khuyến nghị bật sau 1-2 frame để mượt).")]
    [SerializeField] private bool enableSkyAfterStart = true;

    [Tooltip("Số frame chờ trước khi bật Sky (0 = bật ngay).")]
    [SerializeField] private int skyEnableDelayFrames = 2;

    private void Awake()
    {
        // Chỉ làm việc nhẹ ở Awake: tắt các phần nặng từ đầu
        if (quizController != null)
            quizController.enabled = false;
        else
            Debug.LogError("[QuizBootstrap] Chưa gán quizController.");

        // Tắt Sky3D ngay từ đầu để giảm load/render ban đầu
        if (sky3D != null)
            sky3D.SetActive(false);
    }

    private void Start()
    {
        // Preload aircraft đầu tiên ngay khi scene hiện lên (trong khi chờ người dùng click BẮT ĐẦU)
        // Khi UI_Begin() chạy, bundle đã có trong RAM → spawn gần như tức thì
        if (quizController != null)
            StartCoroutine(WarmUpFirstAircraft());
    }

    private IEnumerator WarmUpFirstAircraft()
    {
        yield return null; // 1 frame để scene ổn định
        if (quizController != null)
            quizController.PreloadFirstAircraftAsync();
    }

    // HÀM NÀY sẽ được Button Manager gọi trực tiếp
    public void OnStartClicked()
    {
        if (popupStartRoot != null)
            popupStartRoot.SetActive(false);

        // Bật Sky sau khi bấm Start (nếu cấu hình)
        if (enableSkyAfterStart && sky3D != null)
            StartCoroutine(EnableSkyLater());

        if (quizController == null) return;

        quizController.enabled = true;
        quizController.UI_Begin();
    }

    private IEnumerator EnableSkyLater()
    {
        // Chờ vài frame để tránh spike đúng khoảnh khắc bật các hệ nặng
        for (int i = 0; i < skyEnableDelayFrames; i++)
            yield return null;

        if (sky3D != null)
            sky3D.SetActive(true);
    }
}
