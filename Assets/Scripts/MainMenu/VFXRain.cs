using UnityEngine;

public sealed class VFXRain : MonoBehaviour
{
    [Header("Prefab Particle Rain (kéo prefab vào)")]
    [SerializeField] private ParticleSystem rainPrefab;

    [Header("Camera")]
    [SerializeField] private Camera targetCamera;

    [Header("Placement")]
    [Tooltip("Đặt mưa ở trước camera bao xa (world units).")]
    [SerializeField] private float distanceInFront = 2.0f;

    [Header("Fullscreen Coverage")]
    [Tooltip("Tự scale theo frustum để phủ kín màn hình.")]
    [SerializeField] private bool autoScaleToFrustum = true;

    [Tooltip("Phủ dư ra để không hở viền.")]
    [SerializeField] private float overscan = 1.25f;

    [Header("Manual Scale (dùng khi tắt autoScaleToFrustum)")]
    [SerializeField] private Vector3 manualScale = Vector3.one;

    private ParticleSystem _instance;

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponentInParent<Camera>();
            if (targetCamera == null) targetCamera = Camera.main;
        }

        EnsureInstance();
        ApplyTransform();
        PlayLoop();
    }

    private void LateUpdate()
    {
        if (_instance == null) return;
        ApplyTransform();
    }

    private void OnEnable()
    {
        EnsureInstance();
        PlayLoop();
    }

    private void OnDisable()
    {
        StopAndClear();
    }

    private void EnsureInstance()
    {
        if (_instance != null) return;
        if (rainPrefab == null) return;

        _instance = Instantiate(rainPrefab, transform, false);
        _instance.name = rainPrefab.name;

        // Bảo đảm loop
        var main = _instance.main;
        main.loop = true;

        // Vì đặt trong camera: simulation local thường ổn nhất
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
    }

    private void ApplyTransform()
    {
        if (_instance == null) return;

        // Đặt mưa trước camera
        _instance.transform.localPosition = new Vector3(0f, 0f, distanceInFront);
        _instance.transform.localRotation = Quaternion.identity;

        if (!autoScaleToFrustum || targetCamera == null)
        {
            _instance.transform.localScale = manualScale;
            return;
        }

        float d = Mathf.Max(0.01f, distanceInFront);

        float height;
        float width;

        if (targetCamera.orthographic)
        {
            height = 2f * targetCamera.orthographicSize;
            width = height * targetCamera.aspect;
        }
        else
        {
            height = 2f * d * Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            width = height * targetCamera.aspect;
        }

        width *= overscan;
        height *= overscan;

        // Scale X/Y để “phủ kín view”
        _instance.transform.localScale = new Vector3(width, height, 1f);
    }

    private void PlayLoop()
    {
        if (_instance == null) return;

        // Nếu prefab đang stopped
        _instance.Play(true);
    }

    private void StopAndClear()
    {
        if (_instance == null) return;
        _instance.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
