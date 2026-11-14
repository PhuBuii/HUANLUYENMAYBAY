using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ảnh nền phủ kín toàn màn hình mà không bị méo (giống "background-size: cover").
/// Giữ đúng tỉ lệ ảnh, căn giữa canvas gốc; phần thừa bị cắt ở mép.
/// Dùng cho ảnh nền đặt bên trong popup/panel không full màn hình, hoặc khi màn hình 4:3, 5:4, 21:9
/// làm ảnh bị kéo giãn hay hở viền.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class CoverRootCanvas : MonoBehaviour
{
    [Tooltip("Tỉ lệ rộng/cao của ảnh. 0 = lấy theo sprite của Image.")]
    [SerializeField] private float aspectOverride;

    private RectTransform _rt;
    private RectTransform _canvasRt;
    private Vector2 _lastCanvasSize;
    private Vector3 _lastParentScale;
    private Vector3 _lastCanvasPos;

    private void OnEnable()
    {
        _canvasRt = null;
        Apply();
    }

    private void LateUpdate()
    {
        // Chỉ tính lại khi kích thước màn hình hoặc tỉ lệ cha thay đổi (ví dụ popup đang phóng to khi mở).
        if (_canvasRt == null
            || _canvasRt.rect.size != _lastCanvasSize
            || _canvasRt.position != _lastCanvasPos
            || (_rt.parent != null && _rt.parent.lossyScale != _lastParentScale))
        {
            Apply();
        }
    }

    public void Apply()
    {
        _rt = (RectTransform)transform;
        var canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        _canvasRt = (RectTransform)canvas.rootCanvas.transform;

        float aspect = aspectOverride;
        if (aspect <= 0f)
        {
            var img = GetComponent<Image>();
            if (img != null && img.sprite != null && img.sprite.rect.height > 0f)
                aspect = img.sprite.rect.width / img.sprite.rect.height;
        }
        if (aspect <= 0f) return;

        Vector2 cs = _canvasRt.rect.size;
        if (cs.x <= 0f || cs.y <= 0f) return;

        Vector2 size = cs.x / cs.y > aspect
            ? new Vector2(cs.x, cs.x / aspect)
            : new Vector2(cs.y * aspect, cs.y);

        // Đổi từ đơn vị canvas gốc sang đơn vị của cha (cha có thể đang bị scale do animation).
        var parent = _rt.parent;
        float parentScale = parent != null ? parent.lossyScale.x : 1f;
        float ownScale = _rt.localScale.x;
        if (Mathf.Abs(parentScale) < 1e-5f || Mathf.Abs(ownScale) < 1e-5f) return;
        float ratio = _canvasRt.lossyScale.x / (parentScale * ownScale);

        _rt.anchorMin = _rt.anchorMax = _rt.pivot = new Vector2(0.5f, 0.5f);
        _rt.sizeDelta = size * ratio;
        _rt.position = _canvasRt.TransformPoint(_canvasRt.rect.center);

        _lastCanvasSize = cs;
        _lastCanvasPos = _canvasRt.position;
        _lastParentScale = parent != null ? parent.lossyScale : Vector3.one;
    }
}
