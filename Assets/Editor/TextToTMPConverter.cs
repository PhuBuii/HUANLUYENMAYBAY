using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class TextToTMPConverter
{
    private const string LATO_BOLD_GUID = "b5743214621f4c249b61bb895e5dd9cd";

    [MenuItem("Tools/Convert Text to TMP in Current Scene")]
    public static void ConvertCurrentScene()
    {
        string assetPath = AssetDatabase.GUIDToAssetPath(LATO_BOLD_GUID);
        TMP_FontAsset latoBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (latoBold == null)
        {
            Debug.LogError("Khong tim thay Lato-Bold SDF asset. GUID: " + LATO_BOLD_GUID);
            return;
        }

        // Thu thap tat ca legacy Text trong scene (ke ca inactive)
        var allTexts = Resources.FindObjectsOfTypeAll<Text>();
        var sceneTexts = new List<Text>();
        foreach (Text t in allTexts)
        {
            if (t.hideFlags != HideFlags.None) continue;
            if (!t.gameObject.scene.IsValid()) continue;
            sceneTexts.Add(t);
        }

        if (sceneTexts.Count == 0)
        {
            Debug.Log("Khong co legacy Text nao trong scene.");
            return;
        }

        // Luu du lieu truoc khi destroy
        var records = new List<TextRecord>();
        foreach (Text t in sceneTexts)
        {
            records.Add(new TextRecord
            {
                go        = t.gameObject,
                text      = t.text,
                color     = t.color,
                fontSize  = t.fontSize,
                fontStyle = t.fontStyle,
                anchor    = t.alignment,
                raycast   = t.raycastTarget,
                richText  = t.supportRichText,
                wrapMode  = t.horizontalOverflow,
            });
        }

        // Destroy tat ca legacy Text truoc
        foreach (Text t in sceneTexts)
            Object.DestroyImmediate(t);

        // Them TMP component moi
        int converted = 0;
        foreach (TextRecord r in records)
        {
            if (r.go == null) continue;

            TextMeshProUGUI tmp = r.go.AddComponent<TextMeshProUGUI>();
            tmp.font             = latoBold;
            tmp.text             = r.text;
            tmp.color            = r.color;
            tmp.fontSize         = r.fontSize;
            tmp.fontStyle        = ConvertFontStyle(r.fontStyle);
            tmp.alignment        = ConvertAlignment(r.anchor);
            tmp.raycastTarget    = r.raycast;
            tmp.richText         = r.richText;
            tmp.enableWordWrapping = r.wrapMode == HorizontalWrapMode.Wrap;
            tmp.enableKerning    = true;
            tmp.overflowMode     = TextOverflowModes.Overflow;

            EditorUtility.SetDirty(r.go);
            converted++;
            string preview = r.text.Length > 30 ? r.text.Substring(0, 30) + "..." : r.text;
            Debug.Log("Converted [" + r.go.name + "]: " + preview);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Hoan thanh! Da convert " + converted + " Text -> TextMeshPro (Lato-Bold).");
    }

    private class TextRecord
    {
        public GameObject go;
        public string text;
        public Color color;
        public int fontSize;
        public FontStyle fontStyle;
        public TextAnchor anchor;
        public bool raycast;
        public bool richText;
        public HorizontalWrapMode wrapMode;
    }

    static FontStyles ConvertFontStyle(FontStyle fs)
    {
        switch (fs)
        {
            case FontStyle.Bold:          return FontStyles.Bold;
            case FontStyle.Italic:        return FontStyles.Italic;
            case FontStyle.BoldAndItalic: return FontStyles.Bold | FontStyles.Italic;
            default:                      return FontStyles.Normal;
        }
    }

    static TextAlignmentOptions ConvertAlignment(TextAnchor anchor)
    {
        // Left/Center/Right trong TMP = Middle-vertical (tuong duong MiddleLeft/Center/Right cua legacy)
        switch (anchor)
        {
            case TextAnchor.UpperLeft:    return TextAlignmentOptions.TopLeft;
            case TextAnchor.UpperCenter:  return TextAlignmentOptions.Top;
            case TextAnchor.UpperRight:   return TextAlignmentOptions.TopRight;
            case TextAnchor.MiddleLeft:   return TextAlignmentOptions.Left;
            case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
            case TextAnchor.MiddleRight:  return TextAlignmentOptions.Right;
            case TextAnchor.LowerLeft:    return TextAlignmentOptions.BottomLeft;
            case TextAnchor.LowerCenter:  return TextAlignmentOptions.Bottom;
            case TextAnchor.LowerRight:   return TextAlignmentOptions.BottomRight;
            default:                      return TextAlignmentOptions.Left;
        }
    }
}
