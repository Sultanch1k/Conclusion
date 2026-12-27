using UnityEditor;
using UnityEngine;
// The game for the owner and friends: no test scripts, no development marks. Run by friends.sh in the check copy.
public static class BuildFriends
{
    public static void Build()
    {
        PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow; PlayerSettings.runInBackground=true; PlayerSettings.resizableWindow=true;
        var r=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/MainWorld.unity"},"D:/CONCLUSION/Builds/Conclusion/Conclusion.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        Debug.Log("ART build "+r.summary.result+" errors "+r.summary.totalErrors+" MB "+r.summary.totalSize/1048576);
    }
}
