using UnityEngine;

/// <summary>
/// Adds fill and rim directional lights as children of this GameObject.
/// Attach to the same root as the key (directional) light so CTMBBootstrap's
/// enable/disable automatically controls all three lights together.
/// </summary>
[DisallowMultipleComponent]
public class ThreePointLighting : MonoBehaviour
{
    [Header("Fill Light")]
    [SerializeField] private Color fillColor = new Color(0.6f, 0.75f, 1.0f);
    [SerializeField] private float fillIntensity = 0.55f;
    [SerializeField] private Vector3 fillRotation = new Vector3(30f, 150f, 0f);

    [Header("Rim / Back Light")]
    [SerializeField] private Color rimColor = new Color(0.85f, 0.9f, 1.0f);
    [SerializeField] private float rimIntensity = 0.30f;
    [SerializeField] private Vector3 rimRotation = new Vector3(-15f, 195f, 0f);

    private Light _fill;
    private Light _rim;

    private void OnEnable()
    {
        EnsureLights();
        _fill.enabled = true;
        _rim.enabled  = true;
    }

    private void OnDisable()
    {
        if (_fill != null) _fill.enabled = false;
        if (_rim  != null) _rim.enabled  = false;
    }

    private void EnsureLights()
    {
        if (_fill == null) _fill = CreateLight("FillLight",  fillColor, fillIntensity, fillRotation);
        if (_rim  == null) _rim  = CreateLight("RimLight",   rimColor,  rimIntensity,  rimRotation);
    }

    private Light CreateLight(string goName, Color color, float intensity, Vector3 euler)
    {
        var go = new GameObject(goName);
        go.transform.SetParent(transform, false);
        go.transform.eulerAngles = euler;

        var l = go.AddComponent<Light>();
        l.type      = LightType.Directional;
        l.color     = color;
        l.intensity = intensity;
        l.shadows   = LightShadows.None;
        return l;
    }
}
