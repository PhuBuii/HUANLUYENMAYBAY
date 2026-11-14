using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AircraftWebGLOptimizer
{
    private const string AircraftDataRoot = "Assets/Prefabs/MayBay";
    private const string AircraftModelsGroupName = "Aircraft Models WebGL - Pack Separately";
    private const string ModelLabel = "aircraft-model";

    private static readonly string[] LegacyAircraftFolderGuids =
    {
        "c17609562b66e4a438ef25c93d4176c7", // I. MAY BAY MY
        "7552f61e9b1d5ad428be30425556ec90", // II. MAY BAY TRUNG QUOC
        "46f0ba46e735ad14fb70e3e5c02c9ea4", // III. MAY BAY NGA
        "74457081c8c90c24286a2166b80cd9b4", // IV. MAY BAY CUA MOT SO NUOC KHAC
        "79da2acde76b9a840a8e0b17705d6aef", // V. MAY BAY DAN SU
        "2597644b942741146a02054ec2573de3", // VI. UAV MAY BAY KHONG NGUOI LAI
    };

    [MenuItem("Tools/Nhan Dang May Bay/WebGL Optimizer/Prepare 1-2-3 Safe")]
    public static void PrepareSafe()
    {
        PrepareSafe(showDialog: true);
    }

    public static void PrepareSafeBatch()
    {
        PrepareSafe(showDialog: false);
    }

    [MenuItem("Tools/Nhan Dang May Bay/WebGL Optimizer/1. Populate AircraftData Addresses")]
    public static void PopulateAircraftDataAddressesMenu()
    {
        int changed = PopulateAircraftDataAddresses();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Aircraft WebGL Optimizer", $"Updated {changed} AircraftData address values.", "OK");
    }

    [MenuItem("Tools/Nhan Dang May Bay/WebGL Optimizer/3. Split Addressables By Prefab")]
    public static void SplitAddressablesByPrefabMenu()
    {
        var result = SplitAddressablesByPrefab();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog(
            "Aircraft WebGL Optimizer",
            $"Created/updated {result.entriesCreatedOrMoved} prefab entries.\nRemoved {result.legacyFoldersRemoved} legacy folder entries.",
            "OK");
    }

    public static void PrepareSafe(bool showDialog)
    {
        int addressChanges = PopulateAircraftDataAddresses();
        var addressableResult = SplitAddressablesByPrefab();
        AssetDatabase.SaveAssets();

        string message =
            $"AircraftData addresses updated: {addressChanges}\n" +
            $"Addressable prefab entries prepared: {addressableResult.entriesCreatedOrMoved}\n" +
            $"Legacy aircraft folder entries removed: {addressableResult.legacyFoldersRemoved}\n\n" +
            "Player builds will not serialize AircraftData.prefab, so the heavy model references stay out of data.unity3d.";

        Debug.Log("[AircraftWebGLOptimizer] " + message.Replace("\n", " | "));
        if (showDialog)
            EditorUtility.DisplayDialog("Aircraft WebGL Optimizer", message, "OK");
    }

    private static int PopulateAircraftDataAddresses()
    {
        int changed = 0;
        foreach (AircraftData data in LoadAircraftDataAssets())
        {
            if (data == null || data.prefab == null)
                continue;

            string prefabPath = NormalizePath(AssetDatabase.GetAssetPath(data.prefab));
            if (string.IsNullOrWhiteSpace(prefabPath))
                continue;

            if (data.address == prefabPath)
                continue;

            Undo.RecordObject(data, "Populate AircraftData address");
            data.address = prefabPath;
            EditorUtility.SetDirty(data);
            changed++;
        }

        return changed;
    }

    private static AddressableSplitResult SplitAddressablesByPrefab()
    {
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            Debug.LogError("[AircraftWebGLOptimizer] AddressableAssetSettings not found.");
            return default;
        }

        AddressableAssetGroup modelGroup = GetOrCreateModelGroup(settings);
        ConfigureModelGroup(modelGroup);

        settings.AddLabel(ModelLabel);

        int moved = 0;
        foreach (AircraftData data in LoadAircraftDataAssets())
        {
            if (data == null || data.prefab == null)
                continue;

            string prefabPath = NormalizePath(AssetDatabase.GetAssetPath(data.prefab));
            string prefabGuid = AssetDatabase.AssetPathToGUID(prefabPath);
            if (string.IsNullOrWhiteSpace(prefabGuid))
                continue;

            AddressableAssetEntry entry = settings.CreateOrMoveEntry(prefabGuid, modelGroup, readOnly: false, postEvent: true);
            entry.address = prefabPath;
            entry.SetLabel(ModelLabel, true, true);
            entry.SetLabel(GetCategoryLabel(prefabPath), true, true);
            moved++;
        }

        int removedLegacyFolders = 0;
        foreach (string guid in LegacyAircraftFolderGuids)
        {
            AddressableAssetEntry existing = settings.FindAssetEntry(guid);
            if (existing == null)
                continue;

            settings.RemoveAssetEntry(guid, postEvent: true);
            removedLegacyFolders++;
        }

        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();

        return new AddressableSplitResult
        {
            entriesCreatedOrMoved = moved,
            legacyFoldersRemoved = removedLegacyFolders
        };
    }

    private static AddressableAssetGroup GetOrCreateModelGroup(AddressableAssetSettings settings)
    {
        AddressableAssetGroup group = settings.FindGroup(AircraftModelsGroupName);
        if (group != null)
            return group;

        List<AddressableAssetGroupSchema> schemasToCopy = null;
        if (settings.DefaultGroup != null)
            schemasToCopy = new List<AddressableAssetGroupSchema>(settings.DefaultGroup.Schemas);

        if (schemasToCopy != null && schemasToCopy.Count > 0)
        {
            return settings.CreateGroup(
                AircraftModelsGroupName,
                false,
                false,
                true,
                schemasToCopy);
        }

        return settings.CreateGroup(
            AircraftModelsGroupName,
            false,
            false,
            true,
            null,
            typeof(BundledAssetGroupSchema),
            typeof(ContentUpdateGroupSchema));
    }

    private static void ConfigureModelGroup(AddressableAssetGroup group)
    {
        if (group == null)
            return;

        BundledAssetGroupSchema bundled = group.GetSchema<BundledAssetGroupSchema>();
        if (bundled == null)
            bundled = group.AddSchema<BundledAssetGroupSchema>();

        bundled.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
        bundled.BundleNaming = BundledAssetGroupSchema.BundleNamingStyle.OnlyHash;
        bundled.IncludeInBuild = true;
        bundled.UseAssetBundleCache = true;
        bundled.UseAssetBundleCrc = true;
        bundled.UseAssetBundleCrcForCachedBundles = true;

        if (group.GetSchema<ContentUpdateGroupSchema>() == null)
            group.AddSchema<ContentUpdateGroupSchema>();

        EditorUtility.SetDirty(group);
        EditorUtility.SetDirty(bundled);
    }

    private static IEnumerable<AircraftData> LoadAircraftDataAssets()
    {
        string[] guids = AssetDatabase.FindAssets("t:AircraftData", new[] { AircraftDataRoot });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AircraftData data = AssetDatabase.LoadAssetAtPath<AircraftData>(path);
            if (data != null)
                yield return data;
        }
    }

    private static string NormalizePath(string path)
    {
        return string.IsNullOrWhiteSpace(path) ? string.Empty : path.Replace('\\', '/');
    }

    private static string GetCategoryLabel(string prefabPath)
    {
        string path = NormalizePath(prefabPath).ToLowerInvariant();
        if (path.Contains("/i. may bay my/")) return "aircraft-my";
        if (path.Contains("/ii. may bay trung quoc/")) return "aircraft-trung-quoc";
        if (path.Contains("/iii. may bay nga/")) return "aircraft-nga";
        if (path.Contains("/iv. may bay cua mot so nuoc khac/")) return "aircraft-nuoc-khac";
        if (path.Contains("/v. may bay dan su/")) return "aircraft-dan-su";
        if (path.Contains("/vi. uav may bay khong nguoi lai/")) return "aircraft-uav";
        return "aircraft-other";
    }

    private struct AddressableSplitResult
    {
        public int entriesCreatedOrMoved;
        public int legacyFoldersRemoved;
    }
}

public sealed class AircraftWebGLOptimizerBuildPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        AircraftWebGLOptimizer.PrepareSafe(showDialog: false);
    }
}
