using System.Collections.Generic;

public static class SceneReadySignal
{
    private static readonly HashSet<string> readyScenes = new HashSet<string>();

    public static void Reset(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        readyScenes.Remove(sceneName);
    }

    public static void SetReady(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        readyScenes.Add(sceneName);
    }

    public static bool IsReady(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return true;
        return readyScenes.Contains(sceneName);
    }
}
