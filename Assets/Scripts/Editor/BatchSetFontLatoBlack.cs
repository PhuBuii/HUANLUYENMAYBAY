#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Batch-thay toàn bộ font TMP_Text trong scenes (trừ Login) và UI prefabs sang Lato-Black SDF.
/// Menu: Tools → Set All Fonts to Lato-Black SDF
/// </summary>
public static class BatchSetFontLatoBlack
{
    private const string FontAssetPath = "Assets/Assets/GUI/Flat Pack/Fonts/lato/Lato-Black SDF.asset";

    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/Quiz.unity",
        "Assets/Scenes/NhapTen.unity",
        "Assets/Scenes/CauTaoMayBay.unity",
    };

    private static readonly string[] PrefabRoots =
    {
        "Assets/Prefabs/UI",
    };

    [MenuItem("Tools/Set All Fonts to Lato-Black SDF")]
    public static void RunAll()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null)
        {
            Debug.LogError($"[BatchSetFont] Không tìm thấy font: {FontAssetPath}");
            return;
        }

        int totalChanged = 0;

        // 1. Xử lý từng scene
        Scene activeScene = EditorSceneManager.GetActiveScene();
        string activeScenePath = activeScene.path;

        foreach (string scenePath in ScenePaths)
        {
            totalChanged += ProcessScene(scenePath, font);
        }

        // Mở lại scene gốc nếu cần
        if (!string.IsNullOrEmpty(activeScenePath) && activeScenePath != ScenePaths[ScenePaths.Length - 1])
            EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single);

        // 2. Xử lý UI prefabs
        foreach (string prefabRoot in PrefabRoots)
            totalChanged += ProcessPrefabFolder(prefabRoot, font);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[BatchSetFont] Hoàn thành. Tổng TMP_Text đã đổi font: {totalChanged}");
        EditorUtility.DisplayDialog("Xong!", $"Đã đổi {totalChanged} TMP_Text sang Lato-Black SDF.", "OK");
    }

    static int ProcessScene(string scenePath, TMP_FontAsset font)
    {
        if (!System.IO.File.Exists(scenePath))
        {
            Debug.LogWarning($"[BatchSetFont] Không tìm thấy scene: {scenePath}");
            return 0;
        }

        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        int count = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(includeInactive: true);
            foreach (TMP_Text t in texts)
            {
                if (t.font == font) continue;
                t.font = font;
                EditorUtility.SetDirty(t);
                count++;
            }
        }

        if (count > 0)
        {
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[BatchSetFont] {scenePath}: đổi {count} TMP_Text");
        }

        return count;
    }

    static int ProcessPrefabFolder(string folderPath, TMP_FontAsset font)
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
        int total = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            // Bỏ qua Login prefab
            if (path.Contains("Login"))
                continue;

            GameObject prefab = PrefabUtility.LoadPrefabContents(path);
            if (prefab == null) continue;

            int count = 0;
            TMP_Text[] texts = prefab.GetComponentsInChildren<TMP_Text>(includeInactive: true);
            foreach (TMP_Text t in texts)
            {
                if (t.font == font) continue;
                t.font = font;
                count++;
            }

            if (count > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(prefab, path);
                Debug.Log($"[BatchSetFont] Prefab {System.IO.Path.GetFileName(path)}: đổi {count} TMP_Text");
                total += count;
            }

            PrefabUtility.UnloadPrefabContents(prefab);
        }

        return total;
    }
}
#endif
