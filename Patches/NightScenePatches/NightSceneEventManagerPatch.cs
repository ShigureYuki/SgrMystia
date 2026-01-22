
using System;
using HarmonyLib;
using NightScene.EventUtility;
using SgrYuki.Utils;

namespace MetaMystia;

[HarmonyPatch(typeof(NightScene.EventUtility.EventManager))]
[AutoLog]
public static partial class NightSceneEventManagerPatch
{
    [HarmonyPatch(nameof(EventManager.Fever))]
    [HarmonyPrefix]
    public static void Fever_Prefix(EventManager __instance, int durationSec)
    {
        Log.Info($"Fever Prefix, durationSec {durationSec}");
        if (QTERewardManagerPatch.BuffLocalTrigger)
        {
            BuffAction.Send(QTEBuff.Fever);
        }
    }

    [HarmonyPatch(nameof(EventManager.Initialize))]
    [HarmonyPostfix]
    public static void Initialize_Postfix(EventManager __instance)
    {
        WorkSceneManager.GetWholeNightTimeOriginal = __instance.GetWholeNightTime;
        if (MpManager.IsConnected)
        {
            __instance.GetWholeNightTime = WorkSceneManager.GetWholeNightTimeReplaced;
            Log.Info($"Initialize_Postfix called, replaced GetWholeNightTime");
        }
    }

    [HarmonyPatch(nameof(EventManager.StartGuestSpawningAndTiming))]
    [HarmonyPrefix]
    public static void StartGuestSpawningAndTiming_Prefix(EventManager __instance, ref int gameTotalSeconds)
    {
        if (MpManager.IsConnected)
        {
            gameTotalSeconds = __instance.GetWholeNightTime.Invoke();
            Log.Info($"StartGuestSpawningAndTiming_Prefix called, gameTotalSeconds set to {gameTotalSeconds}s");
        }
    }

    [HarmonyPatch(nameof(EventManager.FundEdit))]
    [HarmonyPrefix]
    public static bool FundEdit_Prefix(EventManager __instance, ref float value)
    {
        if (MpManager.IsConnectedHost)
        {
            var newValue = (float)Math.Round(value * MpManager.MultiplayerFundModifier);
            Log.Info($"{Log.GetCallerName()}, value {value} => {newValue}");
            value = newValue;
        }
        if (MpManager.IsConnectedClient && !MpManager.InStory && !MpManager.PeerServerOutWorkScene)
        {
            Log.Info($"FundEdit_Prefix prevented, value {value}");
            return false;
        }
        return true;
    }

    [HarmonyPatch(nameof(EventManager.FundEdit))]
    [HarmonyPostfix]
    public static void FundEdit_Postfix(EventManager __instance, float value, EventManager.MathOperation mathOperation)
    {
        if (MpManager.IsConnectedHost)
        {
            Log.Info($"FundEdit_Postfix called, value {value}, mathOperation {mathOperation}");
            GuestPayAction.SendFund((int)value, mathOperation);
        }
    }

    [HarmonyPatch(nameof(EventManager.FundEdit))]
    [HarmonyReversePatch]
    public static void FundEdit_Original(EventManager __instance, float value, EventManager.MathOperation mathOperation)
    {
        throw new System.NotImplementedException();
    }

    [HarmonyPatch(nameof(EventManager.TipEdit))]
    [HarmonyPrefix]
    public static bool TipEdit_Prefix(EventManager __instance, ref int value, EventManager.ServeType serveType)
    {
        if (MpManager.IsConnectedHost)
        {
            int newValue = (int)(value * MpManager.MultiplayerTipModifier);
            Log.Info($"{Log.GetCallerName()}, value {value} => {newValue}");
            value = newValue;
        }
        if (MpManager.IsConnectedClient && !MpManager.InStory && !MpManager.PeerServerOutWorkScene)
        {
            Log.Debug($"TipEdit_Prefix prevented, value {value}, type {serveType}");
            return false;
        }
        return true;
    }

    [HarmonyPatch(nameof(EventManager.TipEdit))]
    [HarmonyPostfix]
    public static void TipEdit_Postfix(EventManager __instance, int value, EventManager.ServeType serveType, float comboBuff, float moodBuff, float extraBuff)
    {
        if (MpManager.IsConnectedHost)
        {
            Log.Debug($"TipEdit_Postfix called, value {value}, serveType {serveType}, comboBuff {comboBuff}, moodBuff {moodBuff}, extraBuff {extraBuff}");
            GuestPayAction.SendTip(value, serveType, comboBuff, moodBuff, extraBuff);
        }
    }

    [HarmonyPatch(nameof(EventManager.TipEdit))]
    [HarmonyReversePatch]
    public static void TipEdit_Original(EventManager __instance, int value, EventManager.ServeType serveType, float comboBuff, float moodBuff, float extraBuff)
    {
        throw new System.NotImplementedException();
    }

    [HarmonyPatch(nameof(EventManager.ComboEdit))]
    [HarmonyPrefix]
    public static bool ComboEdit_Prefix(EventManager __instance, float value, EventManager.MathOperation mathOperation)
    {
        if (MpManager.IsConnectedClient && !MpManager.InStory && !MpManager.PeerServerOutWorkScene)
        {
            Log.Debug($"{Log.GetCallerName()} prevented, value {value}, mathOperation {mathOperation}");
            return false;
        }
        return true;
    }

    [HarmonyPatch(nameof(EventManager.ComboEdit))]
    [HarmonyPostfix]
    public static void ComboEdit_Postfix(EventManager __instance, float value, EventManager.MathOperation mathOperation)
    {
        if (MpManager.IsConnectedHost)
        {
            Log.Debug($"{Log.GetCallerName()} called, value {value}, mathOperation {mathOperation}");
            GuestPayAction.SendCombo((int)value, mathOperation);
        }
    }

    [HarmonyPatch(nameof(EventManager.ComboEdit))]
    [HarmonyReversePatch]
    public static void ComboEdit_Original(EventManager __instance, float value, EventManager.MathOperation mathOperation)
    {
        throw new System.NotImplementedException();
    }

    [HarmonyPatch(nameof(EventManager.RegisterTimedBuff))]
    [HarmonyPostfix]
    public static void RegisterTimedBuff_Postfix(EventManager __instance, int duration, EventManager.BuffType buffType)
    {
        Log.Info($"{Log.GetCallerName()}, duration {duration}, buffType {buffType}");
    }

    [HarmonyPatch(nameof(EventManager.RegisterTimedBuffInternal))]
    [HarmonyPostfix]
    public static void RegisterTimedBuffInternal_Postfix(EventManager __instance, EventManager.BuffType buffType, int totalSeconds)
    {
        Log.Info($"{Log.GetCallerName()}, totalSeconds {totalSeconds}, buffType {buffType}");
    }

    // [HarmonyPatch(nameof(EventManager.ShouldEvaluateUnderSparrowTune), MethodType.Getter)]
    // [HarmonyPostfix]
    // public static void ShouldEvaluateUnderSparrowTune_Getter_Postfix(EventManager __instance, ref bool __result)
    // {
    //     Log.Warning($"{Log.GetCallerName()}, __result {__result}");
    //     Log.Warning($"RegisteredTimeBuff {__instance.registeredTimedBuff.GetKeys().DumpElements()}");
    //     Log.Warning($"ShouldEvaluateUnderSparrowTuneCheck {__instance.ShouldEvaluateUnderSparrowTuneCheck.DumpElements()}");
    // }


    public static System.Collections.Generic.List<EventManager.BuffType> GetRegisteredTimeBuff()
    {
        return EventManager.Instance?.registeredTimedBuff.GetKeys();
    }

    // public static EventManager._OnTiming_d__523 instanceRef;
    // [HarmonyPatch(typeof(NightScene.EventUtility.EventManager._OnTiming_d__523), nameof(EventManager._OnTiming_d__523.MoveNext))]
    // [HarmonyPostfix]
    // public static void MoveNext_Postfix(EventManager._OnTiming_d__523 __instance)
    // {
    //     Log.Info($"MoveNext_Postfix called");
    //     instanceRef = __instance;
    // }
}