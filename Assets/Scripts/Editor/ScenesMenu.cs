#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ScenesMenu
{
    private const string OutputPath = "Assets/Editor/ScenesMenu_Generated.cs";
    private const string MenuRoot = "Scene/";

    static ScenesMenu()
    {
        // Regenerate khi danh sách scene build settings thay đổi
        EditorBuildSettings.sceneListChanged += Generate;
        Generate();
    }

    [MenuItem(MenuRoot + "Regenerate (Build Settings)", priority = 1)]
    public static void ManualGenerate()
    {
        Generate();
        AssetDatabase.Refresh();
        Debug.Log("[ScenesMenu] Regenerated menu items from Build Settings.");
    }

    private static void Generate()
    {
        try
        {
            var scenes = EditorBuildSettings.scenes
                .Where(s => s != null && s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .Distinct()
                .ToArray();

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath) ?? "Assets/Editor");

            var sb = new StringBuilder();
            sb.AppendLine("#if UNITY_EDITOR");
            sb.AppendLine("using UnityEditor;");
            sb.AppendLine("using UnityEditor.SceneManagement;");
            sb.AppendLine();
            sb.AppendLine("/// <summary>");
            sb.AppendLine("/// AUTO-GENERATED. DO NOT EDIT MANUALLY.");
            sb.AppendLine("/// Generated from EditorBuildSettings.scenes.");
            sb.AppendLine("/// </summary>");
            sb.AppendLine("public static class ScenesMenu_Generated");
            sb.AppendLine("{");

            int priority = 10;

            foreach (var path in scenes)
            {
                var sceneName = Path.GetFileNameWithoutExtension(path);
                var safeMethod = MakeSafeIdentifier(sceneName);

                // Menu path: Scene/<SceneName>
                // Escape "/" trong sceneName nếu có
                var menuPath = MenuRoot + sceneName.Replace("/", "_");

                sb.AppendLine($"    [MenuItem(\"{menuPath}\", priority = {priority})]");
                sb.AppendLine($"    private static void Open_{safeMethod}()");
                sb.AppendLine("    {");
                sb.AppendLine("        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())");
                sb.AppendLine($"            EditorSceneManager.OpenScene(\"{path}\");");
                sb.AppendLine("    }");
                sb.AppendLine();

                priority += 1;
            }

            sb.AppendLine("}");
            sb.AppendLine("#endif");

            File.WriteAllText(OutputPath, sb.ToString(), Encoding.UTF8);
        }
        catch (Exception ex)
        {
            Debug.LogError("[ScenesMenu] Generate failed: " + ex);
        }
    }

    private static string MakeSafeIdentifier(string name)
    {
        // Chuyển thành tên method hợp lệ
        var chars = name.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray();
        var s = new string(chars);
        if (string.IsNullOrEmpty(s)) s = "Scene";
        if (char.IsDigit(s[0])) s = "_" + s;
        return s;
    }
}
#endif
