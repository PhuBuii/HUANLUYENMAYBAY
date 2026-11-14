using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FlagsListRenderer_FromResources : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("TextAsset chứa JSON map code->countryName")]
    [SerializeField] private TextAsset countriesJson;

    [Tooltip("Đường dẫn Resources folder (không cần 'Resources/')")]
    [SerializeField] private string resourcesFolder = "Flags";

    [Header("UI")]
    [SerializeField] private Transform listContainer;
    [SerializeField] private GameObject flagsItemPrefab;

    [Header("Prefab Binding")]
    [SerializeField] private string imageObjectName = "Image";
    [SerializeField] private string textObjectName = "Text (TMP)";

    [Header("Performance")]
    [Tooltip("Items tạo mỗi frame khi build danh sách UI")]
    [SerializeField] private int itemsPerFrame = 60;
    [Tooltip("Sprites preload mỗi frame khi khởi động (trước khi mở tab)")]
    [SerializeField] private int preloadPerFrame = 30;

    [Header("Options")]
    [SerializeField] private bool sortByCountryName = true;

    // Preloaded data (ready before tab opens)
    private (string code, string name)[] _entries;
    private Sprite[] _sprites;
    private bool _preloadDone;

    // UI state
    private readonly List<GameObject> _itemPool = new List<GameObject>();
    private bool _hasRendered;
    private Coroutine _co;

    // ── Lifecycle ──────────────────────────────────────────────────────────

    private void Start()
    {
        StartCoroutine(PreloadCo());
    }

    private void OnEnable()
    {
        if (_hasRendered) return;
        if (_co != null) StopCoroutine(_co);
        _co = StartCoroutine(RenderWhenReadyCo());
    }

    private void OnDisable()
    {
        if (_co != null) { StopCoroutine(_co); _co = null; }
    }

    // ── Public API ─────────────────────────────────────────────────────────

    public void Render()
    {
        _hasRendered = false;
        ClearList();
        if (_co != null) StopCoroutine(_co);
        _co = StartCoroutine(RenderWhenReadyCo());
    }

    public void Clear()
    {
        _hasRendered = false;
        ClearList();
    }

    // ── Preload (runs at scene start in background) ─────────────────────

    private IEnumerator PreloadCo()
    {
        if (countriesJson == null) { _preloadDone = true; yield break; }

        var map = SimpleJsonMap.Parse(countriesJson.text);
        if (map == null || map.Count == 0) { _preloadDone = true; yield break; }

        var list = new List<(string code, string name)>(map.Count);
        foreach (var kv in map)
            list.Add((kv.Key, kv.Value));

        if (sortByCountryName)
            list.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        else
            list.Sort((a, b) => string.Compare(a.code, b.code, StringComparison.OrdinalIgnoreCase));

        _entries = list.ToArray();
        _sprites = new Sprite[_entries.Length];

        for (int i = 0; i < _entries.Length; i++)
        {
            _sprites[i] = Resources.Load<Sprite>($"{resourcesFolder}/{_entries[i].code}");
            if (preloadPerFrame > 0 && (i + 1) % preloadPerFrame == 0)
                yield return null;
        }

        _preloadDone = true;

        // Nếu tab đang mở và đang chờ preload xong, wake up RenderWhenReadyCo
    }

    // ── Render (only instantiates UI, sprites already in memory) ───────

    private IEnumerator RenderWhenReadyCo()
    {
        while (!_preloadDone) yield return null;

        if (listContainer == null || flagsItemPrefab == null) { _co = null; yield break; }

        ClearList();

        int created = 0;
        for (int i = 0; i < _entries.Length; i++)
        {
            if (_sprites[i] == null) continue;

            var go = GetItem(created);

            var img = FindChild<Image>(go, imageObjectName);
            if (img != null) { img.sprite = _sprites[i]; img.color = Color.white; }

            var tmp = FindChild<TMP_Text>(go, textObjectName);
            if (tmp != null) tmp.text = _entries[i].name;

            created++;
            if (itemsPerFrame > 0 && (created % itemsPerFrame) == 0)
                yield return null;
        }

        HideUnused(created);
        _hasRendered = true;
        _co = null;
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private void ClearList()
    {
        if (listContainer == null) return;

        for (int i = listContainer.childCount - 1; i >= 0; i--)
        {
            GameObject child = listContainer.GetChild(i).gameObject;
            if (_itemPool.Contains(child))
                child.SetActive(false);
            else
                Destroy(child);
        }
    }

    private GameObject GetItem(int index)
    {
        while (_itemPool.Count <= index)
        {
            GameObject created = Instantiate(flagsItemPrefab, listContainer);
            GlobalFontOverride.Apply(created);
            _itemPool.Add(created);
        }

        GameObject go = _itemPool[index];
        if (go == null || go.transform.parent != listContainer)
        {
            go = Instantiate(flagsItemPrefab, listContainer);
            GlobalFontOverride.Apply(go);
            _itemPool[index] = go;
        }

        go.transform.SetSiblingIndex(index);
        go.SetActive(true);
        return go;
    }

    private void HideUnused(int usedCount)
    {
        for (int i = usedCount; i < _itemPool.Count; i++)
        {
            if (_itemPool[i] != null)
                _itemPool[i].SetActive(false);
        }
    }

    private static T FindChild<T>(GameObject root, string childName) where T : Component
    {
        if (root == null) return null;
        if (!string.IsNullOrEmpty(childName))
        {
            var t = root.transform.Find(childName);
            if (t != null) { var c = t.GetComponent<T>(); if (c != null) return c; }
        }
        return root.GetComponentInChildren<T>(true);
    }

    // ── Simple JSON parser ─────────────────────────────────────────────────

    private static class SimpleJsonMap
    {
        public static Dictionary<string, string> Parse(string json)
        {
            try
            {
                var dict = new Dictionary<string, string>();
                int i = 0;
                SkipWs(json, ref i);
                if (i >= json.Length || json[i] != '{') return dict;
                i++;
                while (true)
                {
                    SkipWs(json, ref i);
                    if (i < json.Length && json[i] == '}') { i++; break; }
                    string key = ReadStr(json, ref i);
                    SkipWs(json, ref i);
                    if (i >= json.Length || json[i] != ':') break;
                    i++;
                    SkipWs(json, ref i);
                    string val = ReadStr(json, ref i);
                    dict[key] = val;
                    SkipWs(json, ref i);
                    if (i < json.Length && json[i] == ',') { i++; continue; }
                    if (i < json.Length && json[i] == '}') { i++; break; }
                    break;
                }
                return dict;
            }
            catch { return new Dictionary<string, string>(); }
        }

        private static void SkipWs(string s, ref int i)
        { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        private static string ReadStr(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length || s[i] != '"') return "";
            i++;
            var sb = new System.Text.StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') break;
                if (c == '\\' && i < s.Length)
                {
                    char e = s[i++];
                    switch (e)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 3 < s.Length)
                            {
                                string hex = s.Substring(i, 4); i += 4;
                                if (ushort.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out var code))
                                    sb.Append((char)code);
                            }
                            break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
