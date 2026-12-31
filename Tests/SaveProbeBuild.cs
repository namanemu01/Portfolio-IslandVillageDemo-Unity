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
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[]{"Assets/A1_Camp.unity"}, locationPathName = "Player/Probe.exe",
            target = BuildTarget.StandaloneWindows64, extraScriptingDefines = new[]{"CAMP_SAVE_PROBE"}
        });
        if (result.summary.result != BuildResult.Succeeded) throw new System.Exception("Probe build failed");
    }
}
