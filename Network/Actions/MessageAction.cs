using MemoryPack;
using SgrYuki;

namespace SgrMystia.Network;

[MemoryPackable]
public partial class MessageAction : Action
{
    public override ActionType Type => ActionType.MESSAGE;

    [MemoryPackIgnore]
    private const int maxMessageLen = 1024;
    public string Message { get; private set; }
    protected override BepInEx.Logging.LogLevel OnReceiveLogLevel => BepInEx.Logging.LogLevel.Message;
    protected override BepInEx.Logging.LogLevel OnSendLogLevel => BepInEx.Logging.LogLevel.Message;

    public override void OnReceivedDerived()
    {
        PluginManager.Console.AddPeerMessage(Message);
        if (MystiaManager.MapLabel == Sender.MapLabel)
        {
            FloatingTextHelper.ShowFloatingTextOnMainThread(MpManager.Peers[SenderId], Message);
        }
        Notify.ShowExternOnMainThread($"{Sender.CharacterNameCHS}: {Message}");
    }
    private static MessageAction CreateMsgAction(string msg)
    {
        if (msg.Length <= maxMessageLen)
        {
            return new MessageAction { Message = msg };
        }
        else
        {
            return new MessageAction { Message = msg[..maxMessageLen] };
        }
    }

    public static void Send(string message)
    {
        FloatingTextHelper.ShowFloatingTextSelfOnMainThread(message);
        Notify.ShowExternOnMainThread(TextId.ChatMessageSelf.Get(message));
        CreateMsgAction(message).SendToHostOrBroadcast();
    }
}
