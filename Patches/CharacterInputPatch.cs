using Common.CharacterUtility;
using Common.UI;
using HarmonyLib;
using MetaMystia.Network;
using UnityEngine;


namespace MetaMystia;

[HarmonyPatch(typeof(Common.CharacterUtility.CharacterControllerInputGeneratorComponent))]
[AutoLog]
public partial class CharacterInputPatch
{
    [HarmonyPatch(nameof(CharacterControllerInputGeneratorComponent.UpdateInputDirection))]
    [HarmonyPrefix]
    public static void UpdateInputDirection_Prefix(CharacterControllerInputGeneratorComponent __instance, ref Vector2 inputDirection)
    {
        if (!MpManager.IsConnected)
        {
            return;
        }

        if (MpManager.LocalScene is not Scene.DayScene and not Scene.WorkScene)
        {
            return;
        }

        try
        {
            var characterCollection = Common.SceneDirector.Instance.characterCollection;
            if (!characterCollection.ContainsKey("Self"))
            {
                Log.LogWarning($"characterCollection does not contain 'Self' key");
                return;
            }
            if (__instance.name == characterCollection["Self"].name)
            {
                MystiaManager.InputDirection = inputDirection;
                if (inputDirection == Vector2.zero)
                {
                    GamePlayStatusTransitAction.Send(PlayerGameplayStatus.Idle);
                }
                else if (MystiaManager.IsSprinting)
                {
                    GamePlayStatusTransitAction.Send(PlayerGameplayStatus.Run);
                }
                else
                {
                    GamePlayStatusTransitAction.Send(PlayerGameplayStatus.Walk);
                }
                SyncAction.Send();
            }
        }
        catch (System.Exception e)
        {
            Log.LogError($"Error in UpdateInputDirection_Prefix: {e.Message}");
        }
    }
}
