using System;
using BepInEx;
using Common.CharacterUtility;

using SgrYuki;
using UnityEngine;

namespace MetaMystia;


[AutoLog]
public static partial class MystiaManager
{
    private static DayScene.Input.DayScenePlayerInputGenerator _cachedInputGenerator;

    public static bool IsSprinting { get; set; } = false;
    public static Vector2 InputDirection { get; set; } = Vector2.zero;

    public static GameObject FloatingText;

    public static bool CharacterSpawnedAndInitialized => Common.SceneDirector.instance.characterCollection.ContainsKey("Self");
    public static Network.PlayerStatus Status = new();
    public static string MapLabel => Status.MapLabel;
    public static Network.MapVote IzakayaVote => Status.IzakayaVote;
    public static bool IsDayOver => Status.IsDayOver;
    public static bool IsPrepOver => Status.IsPrepOver;
    public static Common.UI.Scene Scene => Status.Scene;
    public static Network.ExtraScene ExtraScene => Status.ExtraScene;
    public static bool Stunned => Status.Stunned;

    public static GameData.Core.Collections.CharacterUtility.CharacterSpriteSetCompact originalCompact { get; private set; } = null;
    private static Sprite originalNightScenePortrayalSprite = null;

    public static void Initialize()
    {
        Log.LogInfo($"MystiaManager initialized");
        _cachedInputGenerator = null;
        IsSprinting = false;
        InputDirection = Vector2.zero;
        Status.Clear();
    }

    public static DayScene.Input.DayScenePlayerInputGenerator GetInputGenerator(bool forceRefresh = false)
    {
        if (_cachedInputGenerator == null || forceRefresh)
        {
            var characters = UnityEngine.Object.FindObjectsOfType<DayScene.Input.DayScenePlayerInputGenerator>();
            if (characters == null || characters.Length == 0)
            {
                Log.LogWarning($"Cannot find DayScenePlayerInputGenerator instance");
                return null;
            }
            if (characters.Length > 1)
            {
                Log.LogWarning($"Found {characters.Length} DayScenePlayerInputGenerator instances, using the first one");
            }

            _cachedInputGenerator = characters[0];
        }

        return _cachedInputGenerator;
    }

    public static CharacterControllerUnit GetCharacterUnit(bool forceRefresh = false)
    {
        switch (MpManager.LocalScene)
        {
            case Common.UI.Scene.DayScene:
                var inputGenerator = GetInputGenerator(forceRefresh);
                if (inputGenerator == null)
                {
                    Log.LogWarning($"GetInputGenerator returned null");
                    return null;
                }
                var characterUnit = inputGenerator.Character;
                return characterUnit;
            case Common.UI.Scene.WorkScene:
                if (!CharacterSpawnedAndInitialized)
                {
                    Log.LogWarning($"Character 'Self' not found in character collection");
                    return null;
                }
                return Common.SceneDirector.Instance.characterCollection["Self"];
            default:
                Log.LogWarning($"GetCharacterComponent called in invalid scene");
                return null;
        }
    }

    private static Rigidbody2D GetRigidbody2D(bool forceRefresh = false) => GetCharacterUnit(forceRefresh)?.rb2d;
    public static Vector2 Position => GetRigidbody2D()?.position ?? Vector2.zero;

    [OnMainThread]
    public static bool TeleportTo(string map, Vector2 position)
    {
        // int? travelCount = GuideMapControllerPatch.GetTravelCount(MapLabel, map);
        int? travelCount = 0;
        if (travelCount == null)
        {
            Notify.Show($"请先打开一次地图页面再进行传送！");
            return false;
        }
        if (MpManager.LocalScene != Common.UI.Scene.DayScene)
        {
            Notify.Show($"请在白天传送！");
            return false;
        }
        Action onSwapFinish = () =>
        {
            CommandScheduler.DelayExecute(
                delaySeconds: 0.1f,
                execute: () =>
                {
                    Log.Info($"teleported {GetRigidbody2D()?.position} to {position}");
                    GetRigidbody2D()?.position = position;
                });
        };
        DayScene.SceneManager.Instance.SwapMap(map, map, travelCount.Value, false, false, onSwapFinish: onSwapFinish);
        return true;
    }

    [OnMainThread]
    public static bool TeleportTo(PeerManager peer)
    {
        var peerPosition = peer.GetRigidbody2D()?.position;
        if (peerPosition == null || peer.MapLabel.IsNullOrWhiteSpace())
        {
            Log.Warning($"Failed to teleport to {peer.CharacterName}, position {peerPosition}, map {peer.MapLabel}");
            Notify.Show($"无法传送到目标 {peer.CharacterNameCHS}");
            return false;
        }
        if (TeleportTo(peer.MapLabel, peerPosition.Value))
        {
            Notify.Show($"已传送到 {peer.CharacterNameCHS}！");
            return true;
        }
        return false;
    }

    public static void RestoreCharacterSprite() => UpdateCharacterSprite(originalCompact);
    public static void UpdateCharacterSprite() => UpdateCharacterSprite(PeerManager.GetNPCSpriteSetCompact(MpManager.CharacterType.GetCharacter().Name));

    private static void UpdateCharacterSprite(GameData.Core.Collections.CharacterUtility.CharacterSpriteSetCompact spriteSetCompact)
    {
        PeerManager.UpdateCharacterSprite(GetCharacterUnit(), spriteSetCompact);
    }

    public static void StoreOriginalCharacterSprite(bool overrideExisting = false)
    {
        if (originalCompact == null || overrideExisting)
        {
            var skinInfo = GameData.RunTime.Common.RunTimeAlbum.PlayerSkinSet();
            var special = new Il2CppSystem.Nullable<int>();
            originalCompact = GameData.Core.Collections.CharacterUtility.DataBaseCharacter.SelfSpriteSet.GetPixel(skinInfo, true, special);
            Log.Message($"stored original compact {originalCompact.name}");
        }
    }

    public static void StoreOriginalWorkScenePortrayal(bool overrideExisting = false)
    {
        if (originalNightScenePortrayalSprite == null || overrideExisting)
        {
            originalNightScenePortrayalSprite = NightScene.UI.UIManager.Instance.characterPortrayal.activeSprite;
            Log.Message($"stored original NightSceneSprite {originalNightScenePortrayalSprite.name}");
        }
    }

    private static void SetWorkScenePortrayal(Sprite sprite)
    {
        if (sprite != null && MpManager.LocalScene == Common.UI.Scene.WorkScene)
        {
            NightScene.UI.UIManager.Instance.SetPortrayal(sprite, Vector2.zero);
            Log.Message($"SetWorkscenePortrayal to {sprite.name}");
        }
    }
    private static void SetWorkScenePortrayal(int characterId)
    {
        try
        {
            var sprite = GetCharacterPortrayal(characterId);
            SetWorkScenePortrayal(sprite);
        }
        catch (Exception ex)
        {
            Log.Warning($"SetWorkscenePortrayal, {ex.Message}, {ex.StackTrace}");
        }
    }
    public static void SetWorkScenePortrayal() => SetWorkScenePortrayal(MpManager.CharacterType.GetCharacter().ID);
    public static void RestoreWorkScenePortrayal() => SetWorkScenePortrayal(originalNightScenePortrayalSprite);

    public static Sprite GetCharacterPortrayal(int characterId)
    {
        var asset = GameData.Core.Collections.CharacterUtility.DataBaseCharacter.SpecialGuestVisual[characterId].characterPortrayal.defaultPortrayal.m_VisualAssetAtlasReference[0];
        var sprite = asset.Asset.Cast<Sprite>();
        return sprite;
    }

    public static void Test()
    {
        // var a = GetNPCSpriteSetCompact(PlayerCharacter.Kyouko_ID);
        // var b = new Common.UI.SelectedPartnerDescriber();
        // var c = DLCManager.CoreDataPack.NormalNpcProfile.Asset.Cast<GameData.Profile.NPCProfile>().allNPCData[0];
        // var d = GameData.Core.Collections.CharacterUtility.DataBaseCharacter.SpecialGuestVisual[14].characterPortrayal.defaultPortrayal.m_VisualAssetAtlasReference[0];
        // var e = d.Asset.Cast<UnityEngine.Sprite>();
        // NightScene.UI.UIManager.Instance.characterPortrayal.activeSprite
        // MetaMystia.PeerManager.SetWorkscenePortrayal(13)
        // NightScene.UI.UIManager.Instance.SetPortrayal(e, Vector2.zero);
    }
}
