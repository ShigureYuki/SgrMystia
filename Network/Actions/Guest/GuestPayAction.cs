using GameData.Core.Collections;
using MemoryPack;
using NightScene.EventUtility;
using NightScene.GuestManagementUtility;
using NightScene.Tiles;
using SgrYuki.Utils;

namespace MetaMystia;

public enum GuestPayType
{
    Fund,
    Tip
}

[MemoryPackable]
[AutoLog]
public partial class GuestPayAction : NetAction
{
    public override ActionType Type => ActionType.GUEST_PAY;
    public GuestPayType PayType;
    public int Amount;

    [MemoryPackAllowSerialize]
    public EventManager.ServeType ServeType;
    public float ComboBuff;
    public float MoodBuff;
    public float ExtraBuff;
    public override void LogActionSend(bool _onlyAction, string prefix) => LogActionSend(BepInEx.Logging.LogLevel.Info, false, prefix);
    public override void OnReceivedDerived()
    {
        if (MpManager.LocalScene != Common.UI.Scene.WorkScene)
        {
            return;
        }
        CommandScheduler.EnqueueWithNoCondition(() => {
            switch (PayType)
            {
                case GuestPayType.Fund:
                    NightSceneEventManagerPatch.FundEdit_Original(EventManager.Instance, Amount, EventManager.MathOperation.Add);
                    break;
                case GuestPayType.Tip:
                    NightSceneEventManagerPatch.TipEdit_Original(EventManager.Instance, Amount, ServeType, ComboBuff, MoodBuff, ExtraBuff);
                    break;
                default:
                    break;
            }
        });
    }

    public static void SendFund(int amount)
    {
        NetPacket packet = new([new GuestPayAction
        {
            Amount = amount,
            PayType = GuestPayType.Fund
        }]);
        SendToHostOrBroadcast(packet);
    }

    public static void SendTip(int amount, EventManager.ServeType serveType, float comboBuff, float moodBuff, float extraBuff)
    {
        NetPacket packet = new([new GuestPayAction
        {
            Amount = amount,
            PayType = GuestPayType.Tip,
            ServeType = serveType,
            ComboBuff = comboBuff,
            MoodBuff = moodBuff,
            ExtraBuff = extraBuff
        }]);
        SendToHostOrBroadcast(packet);
    }
}
