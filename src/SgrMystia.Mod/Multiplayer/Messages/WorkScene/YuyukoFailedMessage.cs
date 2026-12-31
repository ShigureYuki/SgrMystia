using MemoryPack;

using SgrMystia.Patch;

namespace SgrMystia.Multiplayer.Messages;

/// <summary>主机确认幽幽子挑战失败，客机进入原版失败流程。</summary>
[MemoryPackable]
public partial class YuyukoFailedMessage : MultiplayerMessage
{
    [RequireHostSender]
    [ClientOnlyReceive]
    [CheckScene(Common.UI.Scene.WorkScene)]
    public override void OnReceivedDerived() => YuyukoBossDataPatch.ReceiveFailure();

    public static void Send() => new YuyukoFailedMessage().Enqueue();
}
