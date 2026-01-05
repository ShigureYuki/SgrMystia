using MemoryPack;

namespace MetaMystia;

// Only allowed send from host
[MemoryPackable]
public partial class MapDecidedAction : NetAction
{
    public override ActionType Type => ActionType.MAP_DECIDED;
    public MapVote Decided;
    public override void OnReceivedDerived()
    {
        ShowDialogAndEnterPrepSceneOnMainThread(Decided);
    }

    public static void Broadcast(MapVote vote)
    {
        NetPacket packet = new([new MapDecidedAction
        {
            Decided = vote
        }]);
        SendToHostOrBroadcast(packet);
    }

    public static void ShowDialogAndEnterPrepSceneOnMainThread(MapVote Decided)
    {
        PluginManager.Instance.RunOnMainThread(() =>
        {
            Dialog.ShowConfirmDialog(Decided.Label, () =>
            {
                IzakayaSelectorPanelPatch.cachedSpots.TryGetValue(Decided.Label, out var spot);
                IzakayaSelectorPanelPatch.instanceRef.m_CurrentSelectedSpot = spot;
                IzakayaSelectorPanelPatch.instanceRef.m_CurrentSelectedIzakayaLevel = (Common.UI.IzakayaLevel)Decided.Level;
                SgrYuki.Utils.Panel.CloseActivePanelsBeforeSceneTransit();
                IzakayaSelectorPanelPatch._OnGuideMapInitialize_b__21_0_Original(IzakayaSelectorPanelPatch.instanceRef);
            });
        });
    }
}
