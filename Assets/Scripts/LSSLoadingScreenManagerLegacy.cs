using UnityEngine;
using UnityEngine.Events;
using TMPro;
using UnityEngine.UI;

// Stub script: preserves serialized data from an older version of Loading Screen Studio.
// Do not remove — referenced by Opening prefabs.
[AddComponentMenu("")]
public class LSSLoadingScreenManagerLegacy : MonoBehaviour
{
    public int SkipType;
    public int SceneSmoothLoad;
    public float FadeInSpeed = 3;
    public float FadeOutSpeed = 2;
    public bool useTimeScale;
    public bool useBackgrounds;
    public bool ShowDescription;
    public float TimePerBackground = 5;
    public float FadeBackgroundSpeed = 0.5f;
    public float TimeBetweenBackground = 0.5f;
    public AnimationCurve StartFadeInCurve;
    public bool RandomTips = true;
    public float TimePerTip = 5;
    public float FadeTipsSpeed = 1;
    public bool FadeLoadingBarOnFinish;
    public float mainLoadScale = 1;
    public float RoundBarProgress;
    public float LoadingCircleSpeed = 300;
    public string LoadingTextFormat = "LOADING {0}%";
    public float AudioVolume = 0.5f;
    public float FadeAudioSpeed = 0.5f;
    public float FinishSoundVolume = 0.1f;
    public AudioClip FinishSound;
    public AudioClip BackgroundAudio;
    public UnityEvent onLoaded;
    public MonoBehaviour ScreenUI;
}
