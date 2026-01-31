using MemoryPack;

namespace MetaMystia.Network;

[MemoryPackable]
public partial class NotifyAction : Action
{
    public override ActionType Type => ActionType.NOTIFY;

    [MemoryPackIgnore]
    private const int maxMessageLen = 1024;
    public string Message { get; private set; }
    protected override BepInEx.Logging.LogLevel OnReceiveLogLevel => BepInEx.Logging.LogLevel.Message;
    protected override BepInEx.Logging.LogLevel OnSendLogLevel => BepInEx.Logging.LogLevel.Message;
    public override void OnReceivedDerived()
    {
        Notify.ShowExternOnMainThread(Message);
    }

    private static NotifyAction CreateNotifyAction(string msg)
    {
        return msg.Length <= maxMessageLen ? new NotifyAction { Message = msg } : new NotifyAction { Message = msg[..maxMessageLen] };
    }

    public static void Send(string message)
    {
        CreateNotifyAction(message).SendToHostOrBroadcast();
    }
}
