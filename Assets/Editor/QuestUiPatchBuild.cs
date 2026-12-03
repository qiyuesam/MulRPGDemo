using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class QuestUiPatchBuild
{
    private const string Source = "Assets/HotUpdate/QuestUiPatch.bytes";
    private const string BundleName = "quest-ui.bundle";

    [MenuItem("Tools/热更新/构建 Windows 任务补丁")]
    public static void BuildWindows()
    {
        string output = Path.GetFullPath("Builds/HotUpdate/Windows64");
        string staging = Path.Combine(output, "build-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            var bundleBuild = new AssetBundleBuild
            {
                assetBundleName = BundleName,
                assetNames = new[] { Source },
                addressableNames = new[] { QuestUiPatch.AssetName }
            };
            var result = BuildPipeline.BuildAssetBundles(staging, new[] { bundleBuild },
                BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
                BuildTarget.StandaloneWindows64);
            if (result == null)
                throw new InvalidOperationException("任务补丁 AssetBundle 构建失败。");

            byte[] bundle = File.ReadAllBytes(Path.Combine(staging, BundleName));
            var manifest = new QuestUiPatch.Manifest
            {
                apiVersion = QuestUiPatch.ApiVersion,
                platform = QuestUiPatch.Platform,
                size = bundle.Length,
                sha256 = QuestUiPatch.Hash(bundle)
            };
            if (!manifest.IsCompatible)
                throw new InvalidOperationException("任务补丁超过客户端支持的大小。");

            string bundlePath = Path.Combine(output, manifest.BundleName);
            if (!File.Exists(bundlePath) || QuestUiPatch.Hash(File.ReadAllBytes(bundlePath)) != manifest.sha256)
                PublishFile(Path.Combine(staging, BundleName), bundlePath);

            string manifestSource = Path.Combine(staging, QuestUiPatch.ManifestName);
            File.WriteAllText(manifestSource, JsonUtility.ToJson(manifest, true));
            PublishFile(manifestSource, Path.Combine(output, QuestUiPatch.ManifestName));
            Debug.Log($"[HotUpdate] Windows 任务补丁构建完成。{output}");
        }
        finally
        {
            Directory.Delete(staging, true);
        }
    }

    private static void PublishFile(string source, string destination)
    {
        if (File.Exists(destination))
            File.Replace(source, destination, null);
        else
            File.Move(source, destination);
    }
}
