using System;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace RiceWithoutIce.UnityResDB.McpAutomation
{
    [McpForUnityTool("resdb_automation_v1",Description="Bounded precompiled ResDB inspection, guarded Material copy, product queries and owned result lookup.",AutoRegister=false,Group="testing",RequiresPolling=false)]
    public static class ResdbAutomationTool
    {
        private static readonly AutomationEngine Engine=new AutomationEngine(new UnityAutomationHost(),new FixedCoreQueryHost());
        static ResdbAutomationTool()
        {
            AssemblyReloadEvents.beforeAssemblyReload+=Engine.Dispose;
            EditorApplication.quitting+=Engine.Dispose;
        }
        public sealed class Parameters
        {
            [ToolParameter("Strict resdb-automation-request-v1 JSON string.",Required=true)]
            public string request_json { get; set; }
        }
        public static object HandleCommand(JObject parameters)
        {
            try
            {
                Contract.Keys(parameters,"request_json");
                return Engine.Handle(Contract.Str(parameters,"request_json",32768));
            }
            catch(Exception e) { return new JObject {["success"]=false,["error"]=e.GetType().Name+":"+e.Message,["data"]=new JObject {["status"]="rejected"}}; }
        }
    }
}
