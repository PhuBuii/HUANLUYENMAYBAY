using UnityEngine;
using TMPro;
using UnityEngine.UI;

// Stub script: preserves serialized data from an older version of Loading Screen Studio.
// Do not remove — referenced by Opening prefabs.
[AddComponentMenu("")]
public class LSSLoadingScreenUILegacy : MonoBehaviour
{
    public TMP_Text SceneNameText;
    public TMP_Text DescriptionText;
    public TMP_Text ProgressText;
    public TMP_Text TipText;
    public Image BackgroundImage;
    public Image FilledImage;
    public Slider LoadBarSlider;
    public GameObject ContinueUI;
    public GameObject RootUI;
    public Image FlashImage;
    public TMP_Text SkipKeyText;
    public RectTransform LoadingCircle;
    public Canvas LoadingCircleCanvas;
    public Canvas FadeImageCanvas;
}
