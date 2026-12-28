using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SaveProbeBuild
{
    public static void Run()
    {
        PlayerSettings.companyName = "IslandVillageTests";
        PlayerSettings.productName = "SaveProbe-" + System.Guid.NewGuid().ToString("N");
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        if (!EditorApplication.ExecuteMenuItem("Island/Open Camp")) throw new System.Exception("Camp unavailable");
        var result = BuildPipeline.BuildPlayer(new[]{"Assets/A1_Camp.unity"}, "Player/Probe.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (result.summary.result != BuildResult.Succeeded) throw new System.Exception("Probe build failed");
    }
}
