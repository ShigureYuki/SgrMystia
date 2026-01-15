using System.Collections.Generic;
using System.Linq;
using Common.CharacterUtility;
using HarmonyLib;

namespace MetaMystia;

[HarmonyPatch(typeof(CharacterControllerUnit))]
[AutoLog]
public partial class CharacterControllerUnitPatch
{
    public static readonly List<string> PeerPlayerNames = [.. PlayerCharacter.CharacterList.Select(c => c.Name), .. PlayerCharacter.CharacterList.Select(c => c.NameCHS)];
    
    [HarmonyPatch(nameof(CharacterControllerUnit.Initialize))]
    [HarmonyPrefix]
    public static void Initialize_Prefix(CharacterControllerUnit __instance, ref bool shouldTurnOnCollider)
    {
        // Log.LogInfo($"found {__instance.name}");
        // TODO: 使用新 API 方案，并设置 IgnoreCollision
        // var PeerPlayerNames = new List<string>
        // {
        //     "幽谷響子", // CHT, JPN
        //     "Kyouko Kasodani",  // ENG
        //     "카소다니 쿄코", // KOR
        // };
        if (PeerPlayerNames.Any(name => __instance.name.Equals(name)))
        {
            shouldTurnOnCollider = true;
            Log.LogMessage($"found {__instance.name}, forcing shouldTurnOnCollider to true");
        } 
    }

    [HarmonyPatch(nameof(CharacterControllerUnit.Initialize))]
    [HarmonyPostfix]
    public static void Initialize_Postfix(CharacterControllerUnit __instance)
    {
        if (PeerPlayerNames.Any(name => __instance.name.Equals(name)))
        {
            PeerManager.EnableCollision(__instance, false);
            Log.LogMessage($"found {__instance.name}, disable collision");
        } 
    }
}