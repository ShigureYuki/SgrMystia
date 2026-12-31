using Common.UI;
using GameData.Core.Collections.CharacterUtility;

using SgrMystia.Multiplayer;
using SgrMystia.Network;
using SgrMystia.UI;

namespace SgrMystia;

public static class PlayerProfile
{
    public static Player Capture()
    {
        var resources = PlayerManager.Local.IncrementalDataBase.Copy();
        return new()
        {
            Name = PlayerIdentity.Name,
            Skin = CaptureSkin(),
            Scene = GameFlow.LocalScene,
            Stage = GameFlow.Stage,
            Resources = resources
        };
    }

    public static Skin CaptureSkin()
    {
        var skin = PlayerManager.Local.Skin;
        return new()
        {
            ClothingId = skin.CharacterId == -1 && skin.SelectedType == CharacterSkinSets.SelectedType.DLC
                ? DLCManager.ClothingId(skin.SkinIndex) : null,
            CharacterId = skin.CharacterId, SelectedType = skin.SelectedType, SkinIndex = skin.SkinIndex,
            NetSkinName = skin.NetSkinName ?? "", RotateOverride = skin.RotateOverride
        };
    }

    public static PlayerSkin ReadSkin(Skin skin) => new()
    {
        CharacterId = skin.CharacterId, SelectedType = skin.SelectedType, SkinIndex = skin.ClothingId is int id ? DLCManager.ClothingIndex(id) : skin.SkinIndex,
        NetSkinName = skin.NetSkinName, RotateOverride = skin.RotateOverride
    };

    public static void SendProfile()
    {
        PlayerManager.Local.Id = PlayerIdentity.Name;
        if (!GameSession.IsOnline) return;
        GameSession.SetLocalProfile(CaptureSkin());
        if (GameFlow.CharactersReady && PlayerManager.Local.unit != null)
            FloatingTextHelper.SetPlayerLabel(PlayerManager.Local.Uid, LiveModeManager.GetDisplayName(PlayerManager.Local.Uid), PlayerManager.Local.unit.transform);
    }

    public static void SendMotion()
    {
        if (!GameSession.IsOnline || !GameFlow.CharactersReady || GameFlow.LocalScene is not Scene.DayScene and not Scene.WorkScene
            || !PlayerManager.CharacterSpawnedAndInitialized) return;
        if (GameFlow.LocalScene == Scene.DayScene && DayScene.SceneManager.Instance.IsMapSwapping) return;
        var direction = PlayerManager.LocalInputDirection;
        var position = PlayerManager.LocalPosition;
        GameSession.Client.SendMotion(new()
        {
            X = position.x, Y = position.y, DirectionX = direction.x, DirectionY = direction.y,
            Speed = PlayerManager.Local.Speed, Sprinting = PlayerManager.LocalIsSprinting,
            Map = PlayerManager.LocalMapLabel
        });
    }
}
