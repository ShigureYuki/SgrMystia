using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
[AutoLog]
public partial class SyncAction : NetAction
{
    public override ActionType Type => ActionType.SYNC;
    public float Vx {get; set; }
    public float Vy {get; set; }
    public float Px {get; set; }
    public float Py {get; set; }
    public bool IsSprinting{get; set;}
    public string MapLabel {get; set; }

    public override void LogActionSend(bool onlyAction, string prefix) => LogActionSend(BepInEx.Logging.LogLevel.Debug, onlyAction, prefix);
    public override void LogActionReceived(bool onlyAction = false, string prefix = "") => LogActionReceived(BepInEx.Logging.LogLevel.Debug, onlyAction, prefix);


    public override void OnReceivedDerived()
    {
        if (MpManager.LocalScene != Common.UI.Scene.DayScene || MpManager.InStory)
        {
            Log.Debug("skipping on received");
            return;
        }
        PluginManager.Instance.RunOnMainThread(() =>
            Sender.SyncFromPeer(MapLabel, IsSprinting,
                new UnityEngine.Vector2(Vx, Vy), new UnityEngine.Vector2(Px, Py)));
    }

    // Also send nightsync
    public static void Send()
    {
        if (!MpManager.IsConnected)
        {
            return;
        }
        if (MpManager.InStory || (MpManager.LocalScene != Common.UI.Scene.DayScene && MpManager.LocalScene != Common.UI.Scene.WorkScene))
        {
            Log.Debug("skipping send");
            return;
        }

        var inputDirection = MystiaManager.InputDirection;
        var position = MystiaManager.GetPosition();

        NetPacket packet;
        if (MpManager.LocalScene == Common.UI.Scene.WorkScene)
        {
            packet = NetPacket.FromSingleAction(new NightSyncAction
            {
                Vx = inputDirection.x,
                Vy = inputDirection.y,
                Px = position.x,
                Py = position.y
            });
        }
        else
        {
            var mapLabel = MystiaManager.MapLabel;
            var isSprinting = MystiaManager.IsSprinting;

            packet = NetPacket.FromSingleAction(new SyncAction
            {
                IsSprinting = isSprinting,
                Vx = inputDirection.x,
                Vy = inputDirection.y,
                MapLabel = mapLabel,
                Px = position.x,
                Py = position.y
            });
        }

        SendToHostOrBroadcast(packet);
    }
}
