using UnityEditor;
using UnityEngine;
// 47U, CHECK COPY ONLY: the game with Crowd and Gauge, as players get it (no development marks), to Checks/47U/<name>.
public static class Build48D
{
    public static void Build()
    {
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed; PlayerSettings.runInBackground=true;
        var r=BuildPipeline.BuildPlayer(new[]{"Assets/Stage48/World48K.unity"},"D:/CONCLUSION/Checks/47U/"+System.Environment.GetEnvironmentVariable("TRIAL")+"/Conclusion.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("ART build "+r.summary.result+" errors "+r.summary.totalErrors);
    }
}




