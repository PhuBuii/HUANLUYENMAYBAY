using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PhuHieuMayBayListRender : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("TextAsset chứa JSON map code -> tên máy bay")]
    [SerializeField] private TextAsset phuHieuJson;

    [Tooltip("Đường dẫn Resources (KHÔNG ghi 'Resources/')")]
    [SerializeField] private string resourcesFolder = "PhuHieuMayBay";
    // Assets/Resources/PhuHieuMayBay/

    [Header("UI")]
    [Tooltip("Content/List trong Scroll View")]
    [SerializeField] private Transform listContainer;

    [Tooltip("Prefab item Phù hiệu máy bay")]
    [SerializeField] private GameObject phuHieuItemPrefab;

    [Header("Prefab Binding")]
    [SerializeField] private string imageObjectName = "Image";
    [SerializeField] private string textObjectName = "Text (TMP)";

    [Header("Performance")]
    [SerializeField] private int itemsPerFrame = 25;
    [SerializeField] private bool renderOnEnable = true;

    [Header("Options")]
    [SerializeField] private bool sortByName = true;

    private readonly List<GameObject> _itemPool = new List<GameObject>();
    private Coroutine _renderCo;
    private readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();

    private void OnEnable()
    {
        if (renderOnEnable)
            Render();
    }

    private void OnDisable()
    {
        if (_renderCo != null)
        {
            StopCoroutine(_renderCo);
            _renderCo = null;
        }
    }

    public void Render()
    {
        if (_renderCo != null)
            StopCoroutine(_renderCo);

        _renderCo = StartCoroutine(RenderCoroutine());
    }

    public void Clear()
    {
        DeactivateListItems();
    }

    private IEnumerator RenderCoroutine()
    {
        if (phuHieuJson == null || listContainer == null || phuHieuItemPrefab == null)
        {
            Debug.LogError("[PhuHieuMayBay] Thiếu dữ liệu Inspector.");
            yield break;
        }

        DeactivateListItems();

        var map = SimpleJsonMap.Parse(phuHieuJson.text);
        if (map.Count == 0)
        {
            Debug.LogError("[PhuHieuMayBay] JSON rỗng hoặc lỗi.");
            yield break;
        }

        var list = new List<(string code, string name)>();
        foreach (var kv in map)
            list.Add((kv.Key, kv.Value));

        if (sortByName)
            list.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
        else
            list.Sort((a, b) => string.Compare(a.code, b.code, StringComparison.OrdinalIgnoreCase));

        int count = 0;

        foreach (var item in list)
        {
            string path = $"{resourcesFolder}/{item.code}";
            if (!_spriteCache.TryGetValue(path, out Sprite sprite))
            {
                sprite = Resources.Load<Sprite>(path);
                _spriteCache[path] = sprite;
            }

            if (sprite == null)
                continue; // không có file thì bỏ qua

            GameObject go = GetItem(count);

            // Image
            var img = FindInPrefab<Image>(go, imageObjectName);
            if (img != null)
            {
                img.sprite = sprite;
                img.color = Color.white;
            }

            // Text
            var txt = FindInPrefab<TMP_Text>(go, textObjectName);
            if (txt != null)
                txt.text = item.name;

            count++;
            if (itemsPerFrame > 0 && count % itemsPerFrame == 0)
                yield return null;
        }

        HideUnused(count);
        _renderCo = null;
    }

    private void DeactivateListItems()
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
            GameObject created = Instantiate(phuHieuItemPrefab, listContainer);
            GlobalFontOverride.Apply(created);
            _itemPool.Add(created);
        }

        GameObject go = _itemPool[index];
        if (go == null || go.transform.parent != listContainer)
        {
            go = Instantiate(phuHieuItemPrefab, listContainer);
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

    private static T FindInPrefab<T>(GameObject root, string childName) where T : Component
    {
        if (root == null) return null;

        if (!string.IsNullOrEmpty(childName))
        {
            Transform t = root.transform.Find(childName);
            if (t != null)
            {
                T c = t.GetComponent<T>();
                if (c != null) return c;
            }
        }

        return root.GetComponentInChildren<T>(true);
    }

    // Parser JSON dạng: { "KEY": "VALUE" }
    private static class SimpleJsonMap
    {
        public static Dictionary<string, string> Parse(string json)
        {
            try
            {
                Dictionary<string, string> dict = new();
                int i = 0;

                if (string.IsNullOrEmpty(json)) return dict;
                Skip(json, ref i);
                if (i >= json.Length) return dict;
                if (json[i] != '{') return dict;
                i++;

                while (i < json.Length)
                {
                    Skip(json, ref i);
                    if (i >= json.Length) break;
                    if (json[i] == '}') break;

                    string key = Read(json, ref i);
                    Skip(json, ref i);
                    if (i >= json.Length) break;
                    i++; // :
                    Skip(json, ref i);
                    string val = Read(json, ref i);

                    dict[key] = val;

                    Skip(json, ref i);
                    if (i < json.Length && json[i] == ',') i++;
                }

                return dict;
            }
            catch
            {
                return new Dictionary<string, string>();
            }
        }

        private static void Skip(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        private static string Read(string s, ref int i)
        {
            i++; // "
            var sb = new System.Text.StringBuilder();
            while (i < s.Length && s[i] != '"')
                sb.Append(s[i++]);
            i++; // "
            return sb.ToString();
        }
    }
}
