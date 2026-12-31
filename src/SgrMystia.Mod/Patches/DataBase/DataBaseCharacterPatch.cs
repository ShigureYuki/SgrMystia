using HarmonyLib;
using GameData.Core.Collections.CharacterUtility;

namespace SgrMystia.Patch;

[HarmonyPatch(typeof(DataBaseCharacter))]
public class DataBaseCharacterPatch
{
    [HarmonyPatch(nameof(DataBaseCharacter.Initialize))]
    [HarmonyPostfix]
    public static void Initialize_Postfix() => PlayerManager.Local.ReloadResourceTable();
}
