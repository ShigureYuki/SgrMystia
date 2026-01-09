using System;
using GameData.Core.Collections.NightSceneUtility;
using MemoryPack;
using NightScene.GuestManagementUtility;
using SgrYuki.Utils;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class GuestGenNormalOrderAction : NetAction
{
    public override ActionType Type => ActionType.GUEST_GEN_NORMAL_ORDER;
    public string GuestUniqId { get; set; }

    public GuestOrder Order { get; set; }
    public string Message { get; set; }

    public override void LogActionSend(bool _onlyAction, string prefix)
    {
        LogActionSend(BepInEx.Logging.LogLevel.Info, false, prefix);
    }

    public override void OnReceivedDerived()
    {
        
        if (MpManager.LocalScene != Common.UI.Scene.WorkScene)
        {
            return;
        }

        bool executeWhen()
        {
            return WorkSceneManager.CheckStatusIn(GuestUniqId, [WorkSceneManager.Status.PendingOrder, WorkSceneManager.Status.OrderEvaluated]) && !MpManager.InStory;
        }

        void executeGenOrder(int maxExecuteCount)
        {
            var guest = WorkSceneManager.GetGuest(GuestUniqId);
            var array = guest.GetAllGuests().TryCast<Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<GuestBase>>();
            var normalOrder = Order.ToNormalOrder(array[0]);
            WorkSceneManager.orders.Enqueue((normalOrder, Message));

            try
            {
                GuestsManagerPatch.GenerateOrderSession_Original(GuestsManager.instance, guest, true);
                WorkSceneManager.DelayedSafeAddMaxPatient(guest);
                WorkSceneManager.ResetGuestOrderServed(GuestUniqId);
                WorkSceneManager.SetGuestStatus(GuestUniqId, WorkSceneManager.Status.OrderGenerated);
            }
            catch (Exception ex)
            {
                Log.Error($"error in generating order for {GuestUniqId}, reason {ex.Message}, {ex.StackTrace}");
                if (ex.Message.Contains("AddOrderImpl::Unable to add order") && maxExecuteCount < 1)
                {
                    Log.Error($"error in generating order for {GuestUniqId}, try execute again");
                    executeGenOrder(maxExecuteCount + 1);
                }
            }
        }

        string exeInfo = $"Gen normal order: guid {GuestUniqId}, order food {Order.RequestFoodIdOrTag}, bev {Order.RequestFoodIdOrTag}";
        CommandScheduler.Enqueue(
            executeWhen: executeWhen,
            execute: () => executeGenOrder(0),
            executeInfo: exeInfo,
            timeoutSeconds: 60,
            onTimeout: () =>
            {
                int desk = WorkSceneManager.GetGuestDeskcode(GuestUniqId) - 1;
                Log.Error($"{exeInfo} timeout, desk {desk}");
                WorkSceneManager.SetGuestStatus(GuestUniqId, WorkSceneManager.Status.Null);
                void GenNormalOrderLeaveFromDesk()
                {
                    var guest = WorkSceneManager.GetGuest(GuestUniqId);
                    if (WorkSceneManager.IsGuestNotNull(guest) && desk != -1)
                    {
                        Log.Warning($"{exeInfo} timeout, calling RemoveGuestAndOrder");
                        WorkSceneManager.RemoveGuestAndOrder(desk);
                    }
                    WorkSceneManager.SetGuestStatus(GuestUniqId, WorkSceneManager.Status.Left);
                }
                CommandScheduler.Enqueue(
                        executeWhen: () => !MpManager.InStory,
                        executeInfo: $"GenNormalOrder-LeaveFromDesk: guid {GuestUniqId}",
                        execute: GenNormalOrderLeaveFromDesk,
                        timeoutSeconds: 15
                    );
                CommandScheduler.Enqueue(
                        executeWhen: () => WorkSceneManager.CheckStatus(GuestUniqId, WorkSceneManager.Status.Left) && !MpManager.InStory,
                        executeInfo: $"GenNormalOrder-Respawned: guid {GuestUniqId}",
                        execute: () => GuestSeatedAction.Respawn(GuestUniqId),
                        timeoutSeconds: 15
                    );
                CommandScheduler.Enqueue(
                        executeWhen: () => GuestSeatedAction.ExecuteWhen(GuestUniqId, desk),
                        executeInfo: $"Seated again: guid {GuestUniqId}, DeskId {desk}",
                        execute: () => GuestSeatedAction.Execute(GuestUniqId, desk, -1, true),
                        timeoutSeconds: 15
                    );

                var exeInfoGenOrder = $"{exeInfo} execute after respawn";
                CommandScheduler.Enqueue(
                        executeWhen: executeWhen,
                        executeInfo: exeInfoGenOrder,
                        execute: () => executeGenOrder(0),
                        timeoutSeconds: 15,
                        onTimeout: () =>
                        {
                            Log.Error($"{exeInfoGenOrder} timeout, try remove");
                            GenNormalOrderLeaveFromDesk();
                        }
                    );
            }
        );
    }

    public static void Send(string guestUniqId, int requestFoodId, int requestBevId, int deskCode, bool notShowInUI, bool isFree, string message)
    {
        var order = new GuestOrder(requestFoodId, requestBevId, deskCode, notShowInUI, isFree);
        NetPacket packet = new([new GuestGenNormalOrderAction
        {
            GuestUniqId = guestUniqId,
            Order = order,
            Message = message
        }]);
        SendToHostOrBroadcast(packet);
    }

}

