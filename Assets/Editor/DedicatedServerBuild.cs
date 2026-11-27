using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class DedicatedServerBuild
{
    internal const string ExecutablePath = "Builds/DedicatedServer/MulRPGDemoServer.exe";

    [MenuItem("Tools/联机/构建 Windows 无头服务器")]
    public static void BuildWindows()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Game.unity" },
            locationPathName = ExecutablePath,
            target = BuildTarget.StandaloneWindows64,
            // The launcher supplies -batchmode -nographics -server on Windows.
            subtarget = (int)StandaloneBuildSubtarget.Player
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Dedicated server build: {report.summary.result}.");
    }
}
