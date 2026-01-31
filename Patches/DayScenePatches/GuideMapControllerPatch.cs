using System.Collections.Generic;
using HarmonyLib;

namespace MetaMystia;

[HarmonyPatch(typeof(Common.UI.GlobalMap.GuideMapController))]
[AutoLog]
public static partial class GuideMapControllerPatch
{
    public static Common.UI.GlobalMap.GuideMapController InstanceRef;
    public static Dictionary<string, Common.UI.GlobalMap.GuideMapSpot> Maps = [];

    [HarmonyPatch(nameof(Common.UI.GlobalMap.GuideMapController.Awake))]
    [HarmonyPostfix]
    public static void Awake_Postfix(Common.UI.GlobalMap.GuideMapController __instance)
    {
        Log.Info($"Awake_Postfix called");
        InstanceRef = __instance;
        foreach (var conn in __instance.m_MapConnections)
        {
            Maps[conn.SourceSpot.MapName] = conn.SourceSpot;
            Maps[conn.TargetSpot.MapName] = conn.TargetSpot;
        }
    }

    public static int? GetTravelCount(string map1, string map2)
    {
        if (Maps.TryGetValue(map1, out var spot1) && Maps.TryGetValue(map2, out var spot2))
        {
            var iSpot1 = new Common.UI.GlobalMap.IGuideMapSpot(spot1.Pointer);
            var iSpot2 = new Common.UI.GlobalMap.IGuideMapSpot(spot2.Pointer);
            return InstanceRef?.GetTravelCount(iSpot1, iSpot2);
        }
        return null;
    }
}
