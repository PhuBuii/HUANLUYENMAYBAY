using System.Collections.Generic;
using Michsky.LSS;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneTransitionLoader
{
    public const string DefaultLoadingScreenPrefab = "Standard";

    private static readonly Dictionary<string, GameObject> PrewarmedPrefabs = new Dictionary<string, GameObject>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void PrewarmDefaultLoadingScreen()
    {
        Application.runInBackground = true;
        Prewarm(DefaultLoadingScreenPrefab);
    }

    public static bool Prewarm(string prefabName = DefaultLoadingScreenPrefab)
    {
        string resolvedPrefab = ResolvePrefabName(prefabName);
        if (PrewarmedPrefabs.ContainsKey(resolvedPrefab))
            return true;

        GameObject prefab = Resources.Load<GameObject>("Loading Screens/" + resolvedPrefab);
        if (prefab == null)
        {
            Debug.LogError("[SceneTransitionLoader] Loading screen prefab not found: " + resolvedPrefab);
            return false;
        }

        PrewarmedPrefabs[resolvedPrefab] = prefab;
        return true;
    }

    public static void Load(string sceneName, string prefabName = DefaultLoadingScreenPrefab)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return;

        if (LoadingScreen.processLoading)
            return;

        Time.timeScale = 1f;
        Application.runInBackground = true;
        Application.backgroundLoadingPriority = ThreadPriority.High;

        string resolvedScene = sceneName.Trim();
        string resolvedPrefab = ResolvePrefabName(prefabName);

        if (!Prewarm(resolvedPrefab))
        {
            SceneManager.LoadScene(resolvedScene, LoadSceneMode.Single);
            return;
        }

        LoadingScreen.prefabName = resolvedPrefab;
        LoadingScreen.LoadScene(resolvedScene);
    }

    public static void ReloadActiveScene(string prefabName = DefaultLoadingScreenPrefab)
    {
        Load(SceneManager.GetActiveScene().name, prefabName);
    }

    private static string ResolvePrefabName(string prefabName)
    {
        return string.IsNullOrWhiteSpace(prefabName) ? DefaultLoadingScreenPrefab : prefabName.Trim();
    }
}
