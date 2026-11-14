using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class AutoFitCameraToSpawnedPlane : MonoBehaviour
{
    [Header("Refs (Target Model Instance)")]
    [SerializeField] private GameObject targetModel;

    [Header("Controls (Sketchfab-like)")]
    [SerializeField] private int orbitButton = 0; // LMB
    [SerializeField] private int panButton = 1;   // RMB

    [Header("Speeds")]
    [SerializeField] private float orbitSpeed = 200f;   // deg/sec
    [SerializeField] private float panSpeed = 0.025f;   // scaled by distance
    [SerializeField] private float zoomSpeed = 1.0f;    // wheel multiplier

    [Header("Damping (mượt)")]
    [SerializeField] private float orbitDamp = 0.10f;   // 0.08-0.12
    [SerializeField] private float panDamp = 0.10f;
    [SerializeField] private float zoomDamp = 0.10f;

    [Header("Angles")]
    [SerializeField] private float pitchMin = -20f;
    [SerializeField] private float pitchMax = 75f;

    [Header("Zoom Clamp")]
    [SerializeField] private float minDistance = 10f;
    [SerializeField] private float maxDistance = 500f;

    [Header("Auto-Fit")]
    [SerializeField] private bool autoFitOnModelChange = true;
    [SerializeField] private float fitPadding = 1.25f;
    [SerializeField] private float fitMinDistance = 10f;
    [SerializeField] private float fitMaxDistance = 400f;

    [Header("Real-World Scale")]
    [Tooltip("Kích thước đường chéo 3D thực tế của máy bay (mét). Dùng để đổi mét sang Unity units.")]
    [SerializeField] private float realWorldDiagonalMeters = 15f;

    private Camera _cam;
    private float _viewPitchMin;
    private bool _orbitLocked;
    private bool _zoomLocked;

    private Vector3 _pivot;
    private Vector3 _panOffset, _panOffsetTarget;

    private float _yaw, _pitch;
    private float _yawTarget, _pitchTarget;

    private float _distance, _distanceTarget;

    private float _yawVel, _pitchVel, _distVel;
    private Vector3 _panVel;

    private bool _dragOrbit, _dragPan;
    private int _lastInstanceId;
    private float _lastFitRadiusUnits;

    private void Awake()
    {
        _cam = GetComponent<Camera>();

        var e = transform.eulerAngles;
        _yaw = _yawTarget = e.y;
        _pitch = _pitchTarget = e.x;

        _distance = _distanceTarget = Mathf.Clamp(30f, minDistance, maxDistance);
    }

    public void SetTarget(GameObject model, bool requestAutoFit)
{
    targetModel = model;

    int id = model != null ? model.GetInstanceID() : 0;

    if (autoFitOnModelChange && requestAutoFit)
    {
        _lastInstanceId = 0; // ép LateUpdate fit
    }
    else
    {
        // KHÔNG ép fit ở LateUpdate -> tránh fit 2 lần
        _lastInstanceId = id;
    }
}

// Giữ hàm cũ để code khác không bị lỗi compile
public void SetTarget(GameObject model)
{
    SetTarget(model, true);
}

    private void LateUpdate()
    {
        var model = targetModel;

        if (autoFitOnModelChange)
        {
            int id = model != null ? model.GetInstanceID() : 0;
            if (id != _lastInstanceId)
            {
                _lastInstanceId = id;
                if (model != null) AutoFit(model);
            }
        }

        if (model == null) return;

        HandleInput();

        _yaw = Mathf.SmoothDampAngle(_yaw, _yawTarget, ref _yawVel, orbitDamp);
        _pitch = Mathf.SmoothDamp(_pitch, _pitchTarget, ref _pitchVel, orbitDamp);
        _distance = Mathf.SmoothDamp(_distance, _distanceTarget, ref _distVel, zoomDamp);
        _panOffset = Vector3.SmoothDamp(_panOffset, _panOffsetTarget, ref _panVel, panDamp);

        ApplyCamera();
    }

    private void HandleInput()
    {
        if (IsPointerOverUI())
        {
            _dragOrbit = false;
            _dragPan = false;
            return;
        }

        if (!_orbitLocked)
        {
            if (Input.GetMouseButtonDown(orbitButton)) _dragOrbit = true;
            if (Input.GetMouseButtonUp(orbitButton)) _dragOrbit = false;

            if (_dragOrbit && Input.GetMouseButton(orbitButton))
            {
                float dx = Input.GetAxis("Mouse X");
                float dy = Input.GetAxis("Mouse Y");

                // Mouse X/Y là độ dịch chuyển của từng frame nên KHÔNG nhân Time.deltaTime
                // (nhân vào làm tốc độ xoay phụ thuộc FPS). 1/60 giữ cảm giác cũ ở 60 FPS.
                const float OrbitFrameScale = 1f / 60f;
                _yawTarget += dx * orbitSpeed * OrbitFrameScale;
                _pitchTarget -= dy * orbitSpeed * OrbitFrameScale;
                _pitchTarget = Mathf.Clamp(_pitchTarget, Mathf.Min(pitchMin, _viewPitchMin), pitchMax);
            }

            if (Input.GetMouseButtonDown(panButton)) _dragPan = true;
            if (Input.GetMouseButtonUp(panButton)) _dragPan = false;

            if (_dragPan && Input.GetMouseButton(panButton))
            {
                float dx = -Input.GetAxis("Mouse X");
                float dy = -Input.GetAxis("Mouse Y");

                float k = Mathf.Max(0.001f, _distanceTarget) * panSpeed;
                _panOffsetTarget += (_cam.transform.right * dx + _cam.transform.up * dy) * k;
            }
        }
        else
        {
            _dragOrbit = false;
            _dragPan = false;
        }

        if (!_zoomLocked)
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.001f)
            {
                float factor = Mathf.Exp(-scroll * zoomSpeed * 0.1f);
                _distanceTarget *= factor;
                _distanceTarget = Mathf.Clamp(_distanceTarget, minDistance, maxDistance);
            }
        }
    }

    private void ApplyCamera()
    {
        Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
        Vector3 lookAt = _pivot + _panOffset;

        Vector3 camPos = lookAt + rot * new Vector3(0f, 0f, -_distance);
        transform.position = camPos;
        transform.rotation = rot;
        transform.LookAt(lookAt);
    }

    private void AutoFit(GameObject model)
    {
        var rends = model.GetComponentsInChildren<Renderer>(true);
        if (rends == null || rends.Length == 0) return;

        bool hasAny = false;
        Bounds b = new Bounds();
        Vector3 pivotFallback = model.transform.position;

        for (int i = 0; i < rends.Length; i++)
        {
            var r = rends[i];
            if (r == null) continue;

            if (!r.enabled) continue;

            if (r is ParticleSystemRenderer) continue;
            if (r is TrailRenderer) continue;
            if (r is LineRenderer) continue;

            var rb = r.bounds;
            if (!IsFinite(rb.center) || !IsFinite(rb.extents)) continue;

            float far = Vector3.Distance(rb.center, pivotFallback);
            if (far > 2000f) continue;

            if (!hasAny)
            {
                b = rb;
                hasAny = true;
            }
            else
            {
                b.Encapsulate(rb);
            }
        }

        if (!hasAny) return;

        _pivot = b.center;
        _panOffsetTarget = Vector3.zero;  // animate pan back to center, don't snap

        float radius = b.extents.magnitude;
        radius = Mathf.Max(0.01f, radius);
        _lastFitRadiusUnits = radius;

        float vFov = _cam.fieldOfView * Mathf.Deg2Rad;
        float hFov = 2f * Mathf.Atan(Mathf.Tan(vFov * 0.5f) * _cam.aspect);

        float fovToUse = Mathf.Min(vFov, hFov);

        float dist = radius / Mathf.Sin(fovToUse * 0.5f);
        dist *= fitPadding;

        float minBySize = b.size.magnitude * 0.9f;
        dist = Mathf.Max(dist, minBySize);

        dist = Mathf.Clamp(dist, fitMinDistance, fitMaxDistance);

        _distanceTarget = Mathf.Clamp(dist, minDistance, maxDistance);
        _distance = _distanceTarget;  // snap distance so model is immediately visible
    }

    private bool IsFinite(Vector3 v)
    {
        return !(float.IsNaN(v.x) || float.IsInfinity(v.x) ||
                 float.IsNaN(v.y) || float.IsInfinity(v.y) ||
                 float.IsNaN(v.z) || float.IsInfinity(v.z));
    }

    public void ForceAutoFitNow()
{
    if (targetModel == null) return;

    AutoFit(targetModel);

    // Đánh dấu đã fit cho instance hiện tại để LateUpdate không fit lại
    _lastInstanceId = targetModel.GetInstanceID();
}

    /// <summary>Pan camera so the model visually centers inside [0 .. popupLeftPx] screen region.
    /// Uses the current orbit distance and camera FOV — no external math needed.</summary>
    public void CenterInScreenRegion(float popupLeftPx, float screenWidth)
    {
        if (screenWidth <= 0f) { _panOffsetTarget = Vector3.zero; return; }

        float screenDeltaPx = popupLeftPx * 0.5f - screenWidth * 0.5f;
        float halfFrustumW  = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * _cam.aspect * _distanceTarget;
        float worldDeltaX   = screenDeltaPx / screenWidth * halfFrustumW * 2f;

        _panOffsetTarget = transform.right * (-worldDeltaX);
    }

    /// <summary>Đặt camera ở góc cố định theo cấp độ. Gọi sau ForceAutoFitNow() để giữ _pivot.</summary>
    public void SetDifficultyView(float distance, float yaw, float pitch = 0f)
    {
        // Góc nhìn ngửa (pitch âm) có thể thấp hơn pitchMin; nới giới hạn để kéo chuột không bị giật về.
        _viewPitchMin = Mathf.Min(0f, pitch);
        _distanceTarget = distance;
        _distance       = distance;
        _yawTarget      = yaw;
        _yaw            = yaw;
        _pitchTarget    = pitch;
        _pitch          = pitch;
        _panOffsetTarget = Vector3.zero;
        _panOffset       = Vector3.zero;
    }

    /// <summary>
    /// Đổi khoảng cách thực tế (mét) sang Unity units dựa trên tỉ lệ của model.
    /// Gọi sau ForceAutoFitNow() để đảm bảo _lastFitRadiusUnits đã có giá trị.
    /// </summary>
    public float RealMetersToUnits(float realMeters)
    {
        if (_lastFitRadiusUnits <= 0f || realWorldDiagonalMeters <= 0f)
            return realMeters; // fallback nếu chưa auto-fit

        float unitsPerMeter = (_lastFitRadiusUnits * 2f) / realWorldDiagonalMeters;
        return Mathf.Clamp(realMeters * unitsPerMeter, minDistance, maxDistance);
    }

    public void LockInput()   { _orbitLocked = true; _zoomLocked = true; }
    public void LockInput(bool orbitLocked, bool zoomLocked) { _orbitLocked = orbitLocked; _zoomLocked = zoomLocked; }
    public void UnlockInput() { _orbitLocked = false; _zoomLocked = false; }

    /// <summary>Smooth pan camera so model appears shifted in screen space. Pass Vector3.zero to reset.</summary>
    public void SetPanOffset(Vector3 worldOffset)
    {
        _panOffsetTarget = worldOffset;
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
