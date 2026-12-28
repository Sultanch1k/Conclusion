// CHECK COPY only, in Assets/TourTemp: older tours begin at once in the ready homestead, without the first question of a new world.
using System.Linq;
using System.Reflection;
using UnityEngine;
using Conclusion.World;
static class AskTemp
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Begin()
    {
        var args=System.Environment.GetCommandLineArgs();
        if(args.Contains("-saves") && !args.Contains("-side-tour") && !args.Contains("-ask")) typeof(HamletServer).GetProperty("Asks",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,false);
    }
}
