using MemoryPack;

namespace MetaMystia;

[MemoryPackable]
public partial class MessageAction : NetAction
{
    public override ActionType Type => ActionType.MESSAGE;
    
    [MemoryPackIgnore]
    private const int maxMessageLen = 1024;
    public string Message {get; private set; }
    public override void LogActionSend(bool _onlyAction, string prefix) => LogActionSend(BepInEx.Logging.LogLevel.Message, false, prefix);
    public override void LogActionReceived(bool _onlyAction = false, string prefix = "") => LogActionReceived(BepInEx.Logging.LogLevel.Message, false, prefix);

    public override void OnReceivedDerived()
    {
        PluginManager.Console.AddPeerMessage(Message);
        if (MystiaManager.MapLabel == Sender.MapLabel)
        {
            FloatingTextHelper.ShowFloatingTextOnMainThread(MpManager.Peers[SenderId].GetCharacterUnit(), Message);
        }
        Notify.ShowOnMainThread($"{Sender.CharacterNameCHS}: {Message}");
    }
    private static MessageAction CreateMsgAction(string msg)
    {
        if (msg.Length <= maxMessageLen)
        {
            return new MessageAction{Message = msg};
        } 
        else
        {
            return new MessageAction{Message = msg[..maxMessageLen] };
        }
    }

    public static void Send(string message)
    {
        FloatingTextHelper.ShowFloatingTextSelfOnMainThread(message);
        Notify.ShowOnMainThread($"你: {message}");
        SendToHostOrBroadcast(new NetPacket([CreateMsgAction(message)]));
    }
}
