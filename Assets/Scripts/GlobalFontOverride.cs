using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Forces the shipped UI to use Lato-Black font at runtime.
/// </summary>
public sealed class GlobalFontOverride : MonoBehaviour
{
    private const string LegacyFontResourcePath = "Fonts/Lato-Black";

    private static GlobalFontOverride _instance;

    private readonly HashSet<int> _processedLegacyText = new HashSet<int>();
    private readonly HashSet<int> _processedTmpText = new HashSet<int>();

    private Font _legacyFont;
    private TMP_FontAsset _tmpFont;
    private bool _loggedMissingFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (_instance != null)
            return;

        var go = new GameObject(nameof(GlobalFontOverride));
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<GlobalFontOverride>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        LoadFonts();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        ApplyFontsToLoadedText();
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;

        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _processedLegacyText.Clear();
        _processedTmpText.Clear();

        ApplyFontsToLoadedText();
        StartCoroutine(ApplyFontsAtEndOfFrame());
    }

    private IEnumerator ApplyFontsAtEndOfFrame()
    {
        yield return null;
        ApplyFontsToLoadedText();
    }

    private void LoadFonts()
    {
        if (_legacyFont == null)
            _legacyFont = Resources.Load<Font>(LegacyFontResourcePath);

        if (_legacyFont == null)
        {
            if (!_loggedMissingFont)
            {
                Debug.LogWarning("GlobalFontOverride could not load Resources/" + LegacyFontResourcePath + ".ttf.");
                _loggedMissingFont = true;
            }

            return;
        }

        if (_tmpFont != null)
            return;

        _tmpFont = TMP_FontAsset.CreateFontAsset(
            _legacyFont,
            90,
            9,
            GlyphRenderMode.SDFAA,
            1024,
            1024,
            AtlasPopulationMode.Dynamic,
            true);

        _tmpFont.name = "Runtime Lato-Black";
    }

    /// <summary>
    /// Chủ động áp dụng font chữ cho một đối tượng (và các đối tượng con) ngay khi được sinh ra (Instantiated).
    /// Giúp loại bỏ hoàn toàn việc phải chạy vòng lặp quét LateUpdate.
    /// </summary>
    public static void Apply(GameObject root)
    {
        if (_instance == null) return;
        _instance.ApplyFontsToRoot(root);
    }

    public void ApplyFontsToRoot(GameObject root)
    {
        if (root == null) return;
        LoadFonts();

        if (_legacyFont == null || _tmpFont == null)
            return;

        var tmpTexts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < tmpTexts.Length; i++)
        {
            var text = tmpTexts[i];
            if (text == null) continue;

            int id = text.GetInstanceID();
            if (_processedTmpText.Contains(id) && text.font == _tmpFont)
                continue;

            text.font = _tmpFont;
            text.fontSharedMaterial = _tmpFont.material;
            text.UpdateMeshPadding();
            text.SetAllDirty();

            _processedTmpText.Add(id);
        }

        var legacyTexts = root.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < legacyTexts.Length; i++)
        {
            var text = legacyTexts[i];
            if (text == null) continue;

            int id = text.GetInstanceID();
            if (_processedLegacyText.Contains(id) && text.font == _legacyFont)
                continue;

            text.font = _legacyFont;
            text.SetAllDirty();

            _processedLegacyText.Add(id);
        }
    }

    private void ApplyFontsToLoadedText()
    {
        LoadFonts();

        if (_legacyFont == null || _tmpFont == null)
            return;

        ApplyTmpFont();
        ApplyLegacyFont();
    }

    private void ApplyTmpFont()
    {
        var texts = FindObjectsOfType<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            var text = texts[i];
            if (text == null || !text.gameObject.scene.IsValid())
                continue;

            int id = text.GetInstanceID();
            if (_processedTmpText.Contains(id) && text.font == _tmpFont)
                continue;

            text.font = _tmpFont;
            text.fontSharedMaterial = _tmpFont.material;
            text.UpdateMeshPadding();
            text.SetAllDirty();

            _processedTmpText.Add(id);
        }
    }

    private void ApplyLegacyFont()
    {
        var texts = FindObjectsOfType<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            var text = texts[i];
            if (text == null || !text.gameObject.scene.IsValid())
                continue;

            int id = text.GetInstanceID();
            if (_processedLegacyText.Contains(id) && text.font == _legacyFont)
                continue;

            text.font = _legacyFont;
            text.SetAllDirty();

            _processedLegacyText.Add(id);
        }
    }
}
