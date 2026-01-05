using MemoryPack;
using NightScene.GuestManagementUtility;
using SgrYuki.Utils;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class GuestSeatedAction : NetAction
{
    public override ActionType Type => ActionType.GUEST_SEATED;

    public string GuestUniqId { get; set; }

    public int DeskId { get; set; }

    public int SeatId { get; set; }

    public bool FirstSpawn { get; set; }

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

        bool executeWhen() => ExecuteWhen(GuestUniqId, DeskId);

        void onExecute() => Execute(GuestUniqId, DeskId, SeatId, FirstSpawn);

        void beforeExecute()
        {
            if (WorkSceneManager.IsGuestNull(GuestUniqId))
            {
                respawn();
            }
        }

        void respawn() => Respawn(GuestUniqId);

        CommandScheduler.Enqueue(
            executeWhen: executeWhen,
            executeInfo: $"Seated: guid {GuestUniqId}, DeskId {DeskId}, SeatId {SeatId}",
            execute: onExecute,
            beforeExecute: beforeExecute,
            timeoutSeconds: 15,
            onTimeout: () =>
            {
                if (WorkSceneManager.IsGuestNotNull(GuestUniqId))
                {
                    var prev = GuestsManager.instance.GetInDeskGuest(DeskId);
                    Log.LogWarning($"Seated time-out for {GuestUniqId}, will force set previous guest {WorkSceneManager.GetGuestUUID(prev)} out: DeskId {DeskId}, SeatId {SeatId}");
                    GuestsManager.instance.SetGuestOutDesk(prev);
                }
                else
                {
                    Log.LogWarning($"Seated time-out for {GuestUniqId}, guest is null, will re-generate");
                    CommandScheduler.Enqueue(
                        executeWhen: () => !MpManager.InStory,
                        executeInfo: $"Seated-Respawned: guid {GuestUniqId}",
                        execute: respawn
                    );
                    CommandScheduler.Enqueue(
                        executeWhen: executeWhen,
                        executeInfo: $"Seated again: guid {GuestUniqId}, DeskId {DeskId}, SeatId {SeatId}",
                        execute: onExecute,
                        timeoutSeconds: 15
                    );
                }
                onExecute();
            }
        );
    }

    public static void Respawn(string GuestUniqId)
    {
        var info = WorkSceneManager.GetGuestInfo(GuestUniqId);
        WorkSceneManager.SetGuestStatus(GuestUniqId, WorkSceneManager.Status.PendingGenerate);
        WorkSceneManager.SpawnGuestGroup(info, GuestUniqId);
        Log.LogWarning($"Respawned: guid {GuestUniqId}");
    }

    public static void Execute(string GuestUniqId, int DeskId, int SeatId, bool FirstSpawn)
    {
        var guestTargetDesk = GuestsManager.instance.GetInDeskGuest(DeskId);
        var guest = WorkSceneManager.GetGuest(GuestUniqId);

        if (guestTargetDesk != null && guestTargetDesk != guest)
        {
            Log.LogWarning($"guest {GuestUniqId}, guestTargetDesk not null, will force set previous guest {WorkSceneManager.GetGuestUUID(guestTargetDesk)} out, DeskId {DeskId}, SeatId {SeatId}");
            GuestsManager.instance.SetGuestOutDesk(guestTargetDesk);
            WorkSceneManager.RemoveOccupiedDesk(DeskId);
        }

        WorkSceneManager.SetGuestDeskcodeSeat(GuestUniqId, SeatId);

        var seated = GuestsManagerPatch.TrySendToSeat_Original(GuestsManager.instance, guest, FirstSpawn, DeskId, true);
        if (seated)
        {
            WorkSceneManager.SetGuestStatus(GuestUniqId, WorkSceneManager.Status.Seated);
            WorkSceneManager.SetGuestDeskcode(GuestUniqId, guest.DeskCode);
        }
        else
        {
            Log.LogError($"try send to seat fail, guest {GuestUniqId}, DeskId {DeskId}, SeatId {SeatId}");
        }
    }

    public static bool ExecuteWhen(string GuestUniqId, int DeskId)
    {
        if (WorkSceneManager.CheckStatus(GuestUniqId, WorkSceneManager.Status.Generated) && !MpManager.InStory)
        {
            if (GuestsManager.instance.GetInDeskGuest(DeskId) == null)
            {
                return true;
            }
            if (!GuestsManager.instance.CheckGuestIsInDesk(DeskId))
            {
                return true;
            }
            var guestTargetDesk = WorkSceneManager.GetGuestUUID(GuestsManager.instance.GetInDeskGuest(DeskId));
            return WorkSceneManager.GetGuestDeskcodeSeat(guestTargetDesk) != DeskId + 1;
        }
        return false;
    }

    public static void Send(string guestUniqId, int deskId, bool firstSpawn, int seatId)
    {
        NetPacket packet = new([new GuestSeatedAction
        {
            GuestUniqId = guestUniqId,
            DeskId = deskId,
            FirstSpawn = firstSpawn,
            SeatId = seatId
        }]);
        SendToHostOrBroadcast(packet);
    }
}

