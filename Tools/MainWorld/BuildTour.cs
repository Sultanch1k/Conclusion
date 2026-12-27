using UnityEditor;
using UnityEngine;
public static class BuildTour
{
    public static void Build()
    {
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed; PlayerSettings.runInBackground=true;
        var r=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/MainWorld.unity"},"D:/CONCLUSION/Checks/PlayerCheck/Conclusion.exe",BuildTarget.StandaloneWindows64,BuildOptions.Development|(System.Environment.GetEnvironmentVariable("CLEAN")=="1"?BuildOptions.CleanBuildCache:0));
        Debug.Log("ART build "+r.summary.result+" errors "+r.summary.totalErrors);
    }
}
