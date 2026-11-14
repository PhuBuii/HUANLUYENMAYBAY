#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// AUTO-GENERATED. DO NOT EDIT MANUALLY.
/// Generated from EditorBuildSettings.scenes.
/// </summary>
public static class ScenesMenu_Generated
{
    [MenuItem("Scene/Login", priority = 10)]
    private static void Open_Login()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene("Assets/Scenes/Login.unity");
    }

    [MenuItem("Scene/MainMenu", priority = 11)]
    private static void Open_MainMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
    }

    [MenuItem("Scene/CauTaoMayBay", priority = 12)]
    private static void Open_CauTaoMayBay()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene("Assets/Scenes/CauTaoMayBay.unity");
    }

    [MenuItem("Scene/Quiz", priority = 13)]
    private static void Open_Quiz()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene("Assets/Scenes/Quiz.unity");
    }

    [MenuItem("Scene/NhapTen", priority = 14)]
    private static void Open_NhapTen()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene("Assets/Scenes/NhapTen.unity");
    }

}
#endif
