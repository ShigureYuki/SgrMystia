using System;
using Common.CharacterUtility;
using UnityEngine;

namespace MetaMystia;

public class PlayerStatus
{
    public string MapLabel { get; set; } = "";
    public bool IsDayOver = false;
    public bool IsPrepOver = false;
    public Common.UI.Scene Scene = Common.UI.Scene.EmptyScene;  // Don't clear
    public ExtraScene ExtraScene = ExtraScene.Null;
    public MapVote IzakayaVote;
    public bool Stunned = false;

    public void Clear()
    {
        MapLabel = "";
        IsDayOver = false;
        IsPrepOver = false;
        ExtraScene = ExtraScene.Null;
        IzakayaVote = null;
        Stunned = false;
    }
}


[AutoLog]
public static partial class MystiaManager
{
    private static DayScene.Input.DayScenePlayerInputGenerator _cachedInputGenerator;

    public static bool IsSprinting { get; set; } = false;
    public static Vector2 InputDirection { get; set; } = Vector2.zero;

    public static bool CharacterSpawnedAndInitialized => Common.SceneDirector.instance.characterCollection.ContainsKey("Self");
    public static PlayerStatus Status = new();
    public static string MapLabel => Status.MapLabel;
    public static MapVote IzakayaVote => Status.IzakayaVote;
    public static bool IsDayOver => Status.IsDayOver;
    public static bool IsPrepOver => Status.IsPrepOver;
    public static Common.UI.Scene Scene => Status.Scene;
    public static ExtraScene ExtraScene => Status.ExtraScene;
    public static bool Stunned => Status.Stunned;

    public static GameData.Core.Collections.CharacterUtility.CharacterSpriteSetCompact originalCompact {get; private set;} = null;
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
    public static Vector2 GetPosition() => GetRigidbody2D()?.position ?? Vector2.zero;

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
