using System.Collections;
using UnityEngine;

public class UILogoSpin_StayPut : MonoBehaviour
{
    [SerializeField] float speed = 120f;
    RectTransform rt; Vector2 pos; Quaternion baseRot; float yaw; bool ok;

    void Awake()
    {
        rt = (RectTransform)transform;
        // Compensate anchoredPosition so visual position doesn't shift when pivot changes
        Vector2 oldPivot = rt.pivot;
        Vector2 newPivot = new Vector2(.5f, .5f);
        rt.anchoredPosition += Vector2.Scale(newPivot - oldPivot, rt.sizeDelta);
        rt.pivot = newPivot;
        baseRot = rt.localRotation;
    }

    void OnEnable() => StartCoroutine(Init());

    IEnumerator Init()
    {
        Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases();
        pos = rt.anchoredPosition; ok = true;
    }

    void LateUpdate()
    {
        if (!ok) return;
        rt.anchoredPosition = pos;
        yaw = Mathf.Repeat(yaw + speed * Time.unscaledDeltaTime, 360f);
        rt.localRotation = baseRot * Quaternion.AngleAxis(yaw, Vector3.up);
    }
}
