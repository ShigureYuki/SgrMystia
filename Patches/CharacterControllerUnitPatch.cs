using System.Collections.Generic;
using System.Linq;
using Common.CharacterUtility;
using HarmonyLib;

namespace MetaMystia;

[HarmonyPatch(typeof(CharacterControllerUnit))]
[AutoLog]
public partial class CharacterControllerUnitPatch
{
    [HarmonyPatch(nameof(CharacterControllerUnit.Initialize))]
    [HarmonyPrefix]
    public static void Initialize_Prefix(CharacterControllerUnit __instance, ref bool shouldTurnOnCollider)
    {
        // Log.LogInfo($"found {__instance.name}");
        // TODO: 使用新 API 方案来替换 KyoukoNames 方案，并设置 IgnoreCollision
        var kyoukoNames = new List<string>
        {
            "幽谷响子", // CHS
            "幽谷響子", // CHT, JPN
            "Kyouko Kasodani",  // ENG
            "카소다니 쿄코", // KOR

            "高丽野阿吽",
            "本居小铃",
            PlayerCharacter.Kyouko_ID,
            PlayerCharacter.Aunn_ID,
            PlayerCharacter.Kosuzu_ID
        };
        if (kyoukoNames.Any(name => __instance.name.Equals(name)))
        {
            shouldTurnOnCollider = true;
            Log.LogMessage($"found {__instance.name}, forcing shouldTurnOnCollider to true");
        } 
    }
}