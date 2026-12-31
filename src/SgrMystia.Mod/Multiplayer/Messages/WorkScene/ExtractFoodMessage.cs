using MemoryPack;

using GameData.RunTime.NightSceneUtility;

using SgrMystia.Patch;

namespace SgrMystia.Multiplayer.Messages;

/// <summary>
/// 任何玩家 → 全体玩家：通告某个料理被从保温箱中取出，与 StoreFood 对应
/// </summary>
[MemoryPackable]
public partial class ExtractFoodMessage : MultiplayerMessage
{
    public SellableFood Food { get; set; }

    protected override bool OnSendLogOnlyMessage => true;
    protected override bool OnReceiveLogOnlyMessage => true;

    [CheckScene(Common.UI.Scene.WorkScene)]
    public override void OnReceivedDerived()
    {
        var stored = Food?.GetFromLocal();
        if (stored == null) return;
        IzakayaConfigure.Instance.RemoveStoredFood(stored);
        WorkSceneStoragePannelPatch.instanceRef?.UpdateFoodField();
        WorkSceneStoragePannelPatch.instanceRef?.m_FoodsGroup?.UpdateElements();
    }

    public static void Send(SellableFood food) =>
        new ExtractFoodMessage { Food = food }.Enqueue();
}
