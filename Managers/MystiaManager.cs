using System;
using Common.CharacterUtility;
using UnityEngine;

namespace MetaMystia;

[AutoLog]
public partial class MystiaManager
{
    public const string Mystia_ID = "Mystia";
    private static MystiaManager _instance;
    private static readonly object _lock = new object();
    
    private DayScene.Input.DayScenePlayerInputGenerator _cachedInputGenerator;
    public static string MapLabel { get; set; } = "";
    public static bool IsSprinting { get; set; } = false;
    public static Vector2 InputDirection { get; set; } = Vector2.zero;

    public static bool CharacterSpawnedAndInitialized => Common.SceneDirector.instance.characterCollection.ContainsKey("Self");

    public static MapVote MyVote;
    public static bool IsDayOver = false;

    public static GameData.Core.Collections.CharacterUtility.CharacterSpriteSetCompact originalCompact {get; private set;} = null;
    public static Sprite originalNightSceneSprite {get; private set;} = null;

    public static MystiaManager Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (_lock)
                {
                    _instance ??= new MystiaManager();
                }
            }
            return _instance;
        }
    }

    private MystiaManager()
    {
    }

    public void Initialize()
    {
        Log.LogInfo($"MystiaManager initialized");

        _cachedInputGenerator = null;
        MapLabel = "";
        IsSprinting = false;
        InputDirection = Vector2.zero;
        MyVote = null;
        IsDayOver = false;
    }

    public DayScene.Input.DayScenePlayerInputGenerator GetInputGenerator(bool forceRefresh = false)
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

    public CharacterControllerUnit GetCharacterUnit(bool forceRefresh = false)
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
                if (!MystiaManager.CharacterSpawnedAndInitialized)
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

    private Rigidbody2D GetRigidbody2D(bool forceRefresh = false)
    {
        var characterUnit = GetCharacterUnit(forceRefresh);
        if (characterUnit == null)
        {
            Log.LogWarning($"GetCharacterUnit returned null");
            return null;
        }
        var rb = characterUnit.rb2d;
        return rb;
    }

    public Vector2 GetPosition()
    {
        var rb = GetRigidbody2D();
        if (rb == null)
        {
            Log.LogWarning($"GetRigidbody2D returned null");
            return Vector2.zero;
        }
        return rb.position;
    }

    public static void RestoreCharacterSprite() => Instance.UpdateCharacterSprite(originalCompact);
    public static void UpdateCharacterSprite() => Instance.UpdateCharacterSprite(PeerManager.GetNPCSpriteSetCompact(MpManager.CharacterType.GetCharacter().Name));

    private void UpdateCharacterSprite(GameData.Core.Collections.CharacterUtility.CharacterSpriteSetCompact spriteSetCompact)
    {
        PeerManager.UpdateCharacterSprite(GetCharacterUnit(), spriteSetCompact);
    }

    public void StoreOriginalCharacterSprite(bool overrideExisting = false)
    {
        if (originalCompact == null || overrideExisting)
        {
            var skinInfo = GameData.RunTime.Common.RunTimeAlbum.PlayerSkinSet();
            var special = new Il2CppSystem.Nullable<int>();
            originalCompact = GameData.Core.Collections.CharacterUtility.DataBaseCharacter.SelfSpriteSet.GetPixel(skinInfo, true, special);
            Log.Message($"stored original compact {originalCompact.name}");
        }
    }

    public static void RestoreNightSceneSprite() => SetWorkscenePortrayalSprite(originalNightSceneSprite);
    public void StoreOriginalNightSceneSprite(bool overrideExisting = false)
    {
        if (originalNightSceneSprite == null || overrideExisting)
        {
            originalNightSceneSprite = NightScene.UI.UIManager.Instance.characterPortrayal.activeSprite;
            Log.Message($"stored original NightSceneSprite {originalNightSceneSprite.name}");
        }
    }

    private static void SetWorkscenePortrayalSprite(Sprite sprite)
    {
        if (sprite != null && MpManager.LocalScene == Common.UI.Scene.WorkScene)
        {
            NightScene.UI.UIManager.Instance.SetPortrayal(sprite, Vector2.zero);
            Log.Message($"SetWorkscenePortrayal to {sprite.name}");
        }
    }
    private static void SetWorkscenePortrayal(int characterId)
    {
        try
        {
            var sprite = GetCharacterSprite(characterId);
            SetWorkscenePortrayalSprite(sprite);
        }
        catch (Exception ex)
        {
            Log.Warning($"SetWorkscenePortrayal, {ex.Message}, {ex.StackTrace}");
        }
    }
    public static void SetWorkscenePortrayal() => SetWorkscenePortrayal(MpManager.CharacterType.GetCharacter().ID);
    public static void RestoreWorkscenePortrayal() => SetWorkscenePortrayal(PlayerCharacter.Type.Mystia.GetCharacter().ID);

    public static Sprite GetCharacterSprite(int characterId)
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
