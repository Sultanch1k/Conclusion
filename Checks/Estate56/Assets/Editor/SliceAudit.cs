using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
public static class SliceAudit
{
    public static void Check()
    {
        var result = MCPForUnity.Editor.Tools.ReadConsole.HandleCommand(JObject.Parse("{'action':'get','types':['error'],'count':10}"));
        Debug.Log("MCP_CHECK " + typeof(NPCNeedsService).Name + " + " + typeof(Conclusion.AI.NPCBrain).Name + " failed=" + EditorUtility.scriptCompilationFailed + " " + JsonConvert.SerializeObject(result));
    }
}
