using MemoryPack;
using SgrYuki.Utils;

namespace MetaMystia;

[MemoryPackable]
public partial class NotifyAction : NetAction
{
    public override ActionType Type => ActionType.NOTIFY;
    
    [MemoryPackIgnore]
    private const int maxMessageLen = 1024;
    public string Message {get; private set; }
    public override void LogActionSend(bool _onlyAction, string prefix) => LogActionSend(BepInEx.Logging.LogLevel.Message, false, prefix);
    public override void LogActionReceived(bool _onlyAction = false, string prefix = "") => LogActionReceived(BepInEx.Logging.LogLevel.Message, false, prefix);

    public override void OnReceivedDerived()
    {
        CommandScheduler.Enqueue(Notify.CanNotify, () => Notify.Show(Message));
    }
    
    private static NotifyAction CreateNotifyAction(string msg)
    {
        return msg.Length <= maxMessageLen ? new NotifyAction{Message = msg} : new NotifyAction{Message = msg[..maxMessageLen] };
    }

    public static void Send(string message)
    {
        SendToHostOrBroadcast(new NetPacket([CreateNotifyAction(message)]));
    }
}
