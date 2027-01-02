using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class A4PlayerBuild
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new System.Exception("Build in a disposable copy");
        var args = System.Environment.GetCommandLineArgs();
        var edition = System.Array.IndexOf(args,"-islandEditionRescue") >= 0 ? "Rescue" :
            System.Array.IndexOf(args,"-islandEditionB2") >= 0 ? "B2" :
            System.Array.IndexOf(args,"-islandEditionB1") >= 0 ? "B1" : "A4";
        PlayerSettings.companyName = "IslandVillage";
        PlayerSettings.productName = "IslandVillage-" + edition;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        if (!EditorApplication.ExecuteMenuItem("Island/Open Camp") ||
            Object.FindObjectsByType<Camp>(FindObjectsSortMode.None).Length != 1)
            throw new System.Exception("Expected one camp");
        var result = BuildPipeline.BuildPlayer(new[]{"Assets/A1_Camp.unity"}, "Player/IslandVillage.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (result.summary.result != BuildResult.Succeeded) throw new System.Exception("Build failed");
        Debug.Log(edition + "_PLAYER_OK " + result.summary.totalSize);
    }
}
