using System;
using System.Collections.Generic;
using Common.CharacterUtility;
using DayScene.Interactables.Collections.ConditionComponents;

using GameData.RunTime.DaySceneUtility;
using SgrYuki.Utils;
using UnityEngine;


namespace MetaMystia;

public static class PlayerCharacter
{
    public const string Mystia_ID = "Mystia";
    public const int Mystia_ID_Int = -1;
    public const string Kyouko_ID = "Kyouko";
    public const int Kyouko_ID_Int = 14;
    public const string Kosuzu_ID = "Kosuzu";
    public const int Kosuzu_ID_Int = 18;
    public const string Aunn_ID = "Aunn";
    public const int Aunn_ID_Int = 19;
    public const string Sakuya_ID = "Sakuya";
    public const int Sakuya_ID_Int = 20;


    public enum Type
    {
        Mystia,
        Kyouko,
        Kosuzu,
        Aunn,
        Sakuya
    }

    public static int IntID(this Type cha) => cha switch
    {
        Type.Mystia => Mystia_ID_Int,
        Type.Kyouko => Kyouko_ID_Int,
        Type.Kosuzu => Kosuzu_ID_Int,
        Type.Aunn => Aunn_ID_Int,
        Type.Sakuya => Sakuya_ID_Int,
        _ => Sakuya_ID_Int,
    };

    public static string CharacterID(this Type cha) => cha switch
    {
        Type.Mystia => Kyouko_ID,   // Let client generate kyouko and change sprite
        Type.Kyouko => Kyouko_ID,
        Type.Kosuzu => Kosuzu_ID,
        Type.Aunn => Aunn_ID,
        Type.Sakuya => Sakuya_ID,
        _ => Sakuya_ID,
    };

    public static string CharacterCHN(this Type cha) => cha switch
    {
        Type.Mystia => "米斯蒂娅",
        Type.Kyouko => "幽谷响子",
        Type.Kosuzu => "本居小铃",
        Type.Aunn => "高丽野阿吽",
        Type.Sakuya => "十六夜咲夜",
        _ => "十六夜咲夜",
    };

    public static List<Type> GetCharacterTypeList()
    {
        return [Type.Kyouko, Type.Kosuzu, Type.Aunn, Type.Sakuya];
    }

}


[AutoLog]
public partial class PeerManager(PlayerCharacter.Type cha)
{
    public readonly PlayerCharacter.Type CharacterType = cha;

    public string CharacterID => CharacterType.CharacterID();
    public string CharacterCHN => CharacterType.CharacterCHN();
    public int CharacterIDInt => CharacterType.IntID();

    public bool characterSpriteDayInitialized = false;
    public bool characterSpriteNightInitialized = false;

    public string MapLabel { get; private set; }
    public Common.UI.Scene Scene;

    public string IPAddress;
    public string MachineId; 

    public string Identifier => $"{CharacterCHN}-{MachineId}";

    private Vector2 actualVelocity;
    private Vector2 positionOffset;
    private Vector2 currectVelocity;

    public bool IsReady = false;
    private bool FirstSync = true;

    public MapVote IzakayaVote;

    public long Latency;

    public System.Collections.Generic.List<string> ActiveDLCLabel = [];
    public System.Collections.Generic.HashSet<int> Recipes { get; set; } = [];
    public System.Collections.Generic.HashSet<int> Cookers { get; set; } = [];
    public System.Collections.Generic.HashSet<int> Foods { get; set; } = [];
    public System.Collections.Generic.HashSet<int> Beverages { get; set; } = [];
    public System.Collections.Generic.HashSet<int> NormalGuests { get; set; } = [];
    public System.Collections.Generic.HashSet<int> SpecialGuests { get; set; } = [];

    public void Initialize()
    {
        MapLabel = "";
        actualVelocity = Vector2.zero;
        positionOffset = Vector2.zero;
        currectVelocity = Vector2.zero;
        IsReady = false;
        FirstSync = true;
        IzakayaVote = null;
        Log.LogMessage($"initialized");
    }

    public bool GetIgnoreCollision()
    {
        var character = GetCharacterUnit();
        if (character == null)
        {
            return true;
        }
        var self = Common.SceneDirector.Instance?.characterCollection["Self"];
        if (self == null)
        {
            return true;
        }
        if (character.cl2d == null || self.cl2d == null)
        {
            return true;
        }
        return Physics2D.GetIgnoreCollision(character.cl2d, self.cl2d);
    }

    public void OnFixedUpdate()
    {
        if (!MpManager.IsConnected || MpManager.InStory)
        {
            return;
        }

        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            return;
        }
        // 在每个 FixedUpdate 执行位置修正
        
        // if (positionOffset.magnitude > 0.001f)
        // {
        //     return;
        // }

        // 推测经验公式，数据可能有误：位移(px) = 速度(px/s) * 时间 * 速度倍率(目测5) * 奔跑倍率(1 or 1.5)
        // 实际速度由对端 Kyouko 同步而来
        // 修正速度要保证在「一定时间内」完成位置修正
        // 这里使用较为取巧的方法，使用比较好实现的指数衰减模型（线性还要保存历史数据）
        currectVelocity = positionOffset / 0.5f / 5f;
        positionOffset -= currectVelocity * Time.fixedDeltaTime * 5f * characterUnit.sprintMultiplier;

        // 这样假设位置偏差为 3px, dt = 0.02s
        // currectVelocity = 3 / 0.5 / 5 = 1.2 px/s
        // 位置偏差每帧减少 0.02s * 1.2 px/s * 5 = 0.12 px
        // 每帧修正 0.12px / 3px = 4%
        // 25 帧修正为 96% ^ 25 = 36%
        // 50 帧修正为 96% ^ 50 = 13%
        // 100 帧修正为 96% ^ 100 = 1.7%

        // 由于数据可能有误差，实际计算结果会有不同，但是都是指数衰减的趋势，实测观感还好
        // https://www.bilibili.com/video/av115571395922890?p=3

        // 每 Fixed Frame 都要根据 actualVelocity + currectVelocity 设置实际速度
        var velocity = actualVelocity + currectVelocity;
        if (velocity.magnitude < 0.01f)
        {
            SetMoving(false);
            SetMoveSpeed(1.48f); // 原版 Kyouko 默认速度为 1, Mysita 默认为 1.48
            return;
        }
        SetMoving(true);
        characterUnit.UpdateInputVelocity(velocity);
        if (PluginManager.CurrentGameScene == Common.UI.Scene.DayScene)
        {  
            var trackedNPC = RunTimeDayScene.GetTrackedNPC(CharacterID);
            var position = characterUnit.rb2d.position;
            trackedNPC?.overridePosition?.position = new Il2CppSystem.Collections.Generic.KeyValuePair<float, float>( 
                position.x,
                position.y
            ); // TODO: 也许有更优雅的方式？
        }
    }

    public CharacterControllerUnit GetCharacterUnit()
    {
        switch (MpManager.LocalScene)
        {
            case Common.UI.Scene.DayScene:
                if (CharacterType == PlayerCharacter.Type.Mystia)
                {
                    var ret = DayScene.DaySceneMap.TryGetCharacter(CharacterID)?.Character; 
                    if(!characterSpriteDayInitialized && ret != null)
                    {
                        Log.Message($"updating day kyouko's sprite to mystia..");
                        CommandScheduler.EnqueueWithNoCondition(() => UpdateCharacterSprite(ret, MystiaManager.originalCompact));
                        characterSpriteDayInitialized = true;
                    }
                    return ret;        
                }
                return DayScene.DaySceneMap.TryGetCharacter(CharacterID)?.Character;        
            case Common.UI.Scene.WorkScene:
                if (!Common.SceneDirector.Instance.characterCollection.ContainsKey(CharacterID))
                {
                    Log.LogWarning($"Character '{CharacterID}' not found in character collection, try respawn..");
                    CommandScheduler.Enqueue(
                        executeWhen: () => MystiaManager.CharacterSpawnedAndInitialized,
                        executeInfo: $"respawn night {CharacterID}",
                        execute: () => SpawnNightCharacter(MystiaManager.Instance.GetPosition(), true, true)
                    );
                    return null;
                }
                if (CharacterType == PlayerCharacter.Type.Mystia)
                {
                    var ret = Common.SceneDirector.Instance.characterCollection[CharacterID]; 
                    if(!characterSpriteNightInitialized && ret != null)
                    {
                        Log.Message($"updating night kyouko's sprite to mystia..");
                        CommandScheduler.EnqueueWithNoCondition(() => UpdateCharacterSprite(ret, MystiaManager.originalCompact));
                        characterSpriteNightInitialized = true;
                    }
                    return ret; 
                }
                return Common.SceneDirector.Instance.characterCollection[CharacterID];
            default:
                Log.LogWarning($"GetCharacterComponent called in invalid scene");
                return null;
        }
    }

    public static CharacterControllerUnit GetCharacterUnit(PlayerCharacter.Type cha)
    {
        switch (MpManager.LocalScene)
        {
            case Common.UI.Scene.DayScene:
                return DayScene.DaySceneMap.TryGetCharacter(cha.CharacterID())?.Character;        
            case Common.UI.Scene.WorkScene:
                if (!Common.SceneDirector.Instance.characterCollection.ContainsKey(cha.CharacterID()))
                {
                    Log.LogWarning($"Character '{cha.CharacterID()}' not found in character collection, try respawn..");
                    CommandScheduler.Enqueue(
                        executeWhen: () => MystiaManager.CharacterSpawnedAndInitialized,
                        executeInfo: $"respawn night {cha.CharacterID()}",
                        execute: () => SpawnNightCharacter(MystiaManager.Instance.GetPosition(), cha.CharacterID(), cha.IntID())
                    );
                    return null;
                }
                return Common.SceneDirector.Instance.characterCollection[cha.CharacterID()];
            default:
                Log.LogWarning($"GetCharacterComponent called in invalid scene");
                return null;
        }
    }

    public CharacterConditionComponent GetCharacterComponent()
    {
        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            return null;
        }
        var component = characterUnit.GetComponent<CharacterConditionComponent>();
        if (component == null)
        {
            Log.LogWarning($"CharacterConditionComponent of '{CharacterID}' is null");
            return null;
        }

        return component;
    }

    public Rigidbody2D GetRigidbody2D()
    {
        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            return null;
        }

        var rb = characterUnit.rb2d;
        if (rb == null)
        {
            Log.LogWarning($"Rigidbody2D of '{CharacterID}' is null");
            return null;
        }

        return rb;
    }

    public void SetMoving(bool isMoving)
    {
        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            return;
        }
        if (characterUnit.IsMoving != isMoving)
        {
            characterUnit.IsMoving = isMoving;
            Log.LogDebug($"{CharacterID} moving state set to {isMoving}");
        }
        return;
    }

    public void UpdateInputDirection(Vector2 inputDirection)
    {
        var rb = GetRigidbody2D();
        if (rb == null)
        {
            Log.Debug($"Failed to get Rigidbody2D for {CharacterID}");
            return;
        }
        actualVelocity = inputDirection;

        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            Log.Debug($"Failed to get CharacterControllerUnit for {CharacterID}");
            return;
        }
        
        // characterUnit.UpdateInputVelocity(inputDirection);
        // 速度设置已由 OnFixedUpdate 负责
        actualVelocity = inputDirection;
        characterUnit.IsMoving = inputDirection.magnitude > 0;
        Log.LogDebug($"Update input direction: ({inputDirection.x}, {inputDirection.y})");
    }

    public void UpdateSprintState(bool isSprinting)
    {
        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            Log.Debug($"Failed to get CharacterControllerUnit for {CharacterID}");
            return;
        }
        characterUnit.sprintMultiplier = isSprinting ? 1.5f : 1.0f;
        Log.LogDebug($"Update sprint state: {isSprinting}");
    }

    public void UpdateOffsetPosition(Vector2 syncPosition)
    {
        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            Log.Debug($"Failed to get CharacterControllerUnit for {CharacterID}");
            return;
        }
        positionOffset = syncPosition - characterUnit.rb2d.position;

        if (positionOffset.magnitude > 3.0f) // 偏差距离超过 3 直接传送
        {
            Log.Info($"Position offset too large ({positionOffset.magnitude}), teleporting {CharacterID} to sync position");
            RunTimeDayScene.MoveCharacter(CharacterID, MapLabel, syncPosition, 0, out var oldNPCData);
            GetCharacterUnit().rb2d.position = syncPosition;
            positionOffset = Vector2.zero;
        }

    }
    public void SetMoveSpeed(float speed)
    {
        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            Log.LogWarning($"Failed to get CharacterControllerUnit for {CharacterID}");
            return;
        }
        if (characterUnit.MoveSpeedMultiplier == speed)
        {
            return;
        }
        characterUnit.MoveSpeedMultiplier = speed;
        Log.LogDebug($"{CharacterID} move speed set to {speed}");
    }

    public void SyncFromPeer(string mapLabel, bool isSprinting, Vector2 inputDirection, Vector2 position)
    {
        if (FirstSync)
        {
            GameData.RunTime.DaySceneUtility.RunTimeDayScene.MoveCharacter(CharacterID, mapLabel, position, 0, out var oldNPCData);
            PluginManager.Instance.RunOnMainThread(() =>
            {
                TryAddHeightProcessor();
                IgnoreCollisionWithSelf();
            });
            FirstSync = false;
            Log.LogWarning($"First sync received, added HeightProcessor to {CharacterID}");
        }

        /*
            MetaMiku 注
                UpdateInputDirection 被触发时会触发更新，每个同步包会同步 mapLabel, isSprinting, 速度, 位置
                如果 Kyouko 不在当前地图，则需更新 MapLabel 和 位置；直接更新 velocity 和 isSprinting 即可，无需进行位置修正
                如果 Kyouko 在当前地图，更新 velocity, isSprinting，并进行位置修正
        */
        Log.LogDebug($"SyncFromPeer, old MapLabel: {MapLabel}, new MapLabel: {mapLabel}, isSprinting: {isSprinting}, inputDirection: ({inputDirection.x}, {inputDirection.y}), position: ({position.x}, {position.y})");
        if (mapLabel != MapLabel)
        {
            Log.LogMessage($"{CharacterID} map changed from {MapLabel} to {mapLabel}, teleporting to new position");
            MapLabel = mapLabel;
            GameData.RunTime.DaySceneUtility.RunTimeDayScene.MoveCharacter(CharacterID, mapLabel, position, 0, out var oldNPCData);
            TryAddHeightProcessor();
            UpdateInputDirection(inputDirection);
            UpdateSprintState(isSprinting);
            SyncAction.Send();
        }
        else 
        {
            Log.LogDebug($"{CharacterID} is still in the same map {MapLabel}, updating position");
            UpdateInputDirection(inputDirection);
            UpdateSprintState(isSprinting);
            UpdateOffsetPosition(position);
        }
    }

    
    public void NightSyncFromPeer(Vector2 inputDirection, Vector2 position)
    {
        Log.LogDebug($"NightSyncFromPeer, inputDirection: ({inputDirection.x}, {inputDirection.y}), position: ({position.x}, {position.y})");

        UpdateInputDirection(inputDirection);
        UpdateOffsetPosition(position);
    }

    public void SpawnNightCharacter(Vector2 position, bool enableHeightProcessor = true, bool ignoreCollisionWithSelf = true)
    {
        if (Common.SceneDirector.Instance.characterCollection.ContainsKey(CharacterID) || MpManager.InStory)
        {
            Log.LogWarning($"{CharacterID} already exists or in story, skip spawning");
            return;
        }
        Common.SceneDirector.Instance.SpawnCharacter(Common.SceneDirector.Identity.Special, CharacterIDInt, position, CharacterID);
        Log.LogWarning($"Spawned {CharacterID}");
        if (enableHeightProcessor)
        {
            TryAddHeightProcessor();
        }
        IgnoreCollisionWithSelf(ignoreCollisionWithSelf);
    }

    public static void SpawnNightCharacter(Vector2 position, string CharacterID, int CharacterIDInt)
    {
        if (Common.SceneDirector.Instance.characterCollection.ContainsKey(CharacterID) || MpManager.InStory)
        {
            Log.LogWarning($"{CharacterID} already exists or in story, skip spawning");
            return;
        }
        Common.SceneDirector.Instance.SpawnCharacter(Common.SceneDirector.Identity.Special, CharacterIDInt, position, CharacterID);
        Log.LogWarning($"Spawned {CharacterID}");
    }

    public void TryAddHeightProcessor()
    {
        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            Log.LogWarning($"Failed to get CharacterControllerUnit for {CharacterID}");
            return;
        }

        HeightBlendedInputProcessorComponent heightProcessor;
        if (characterUnit.GetComponent<HeightBlendedInputProcessorComponent>() != null)
        {
            TryInitHeightMap();
            Log.LogWarning($"{CharacterID} already has HeightBlendedInputProcessorComponent");
            return;
        }

        heightProcessor = characterUnit.AddInputProcessor<HeightBlendedInputProcessorComponent>();
        
        // var selfUnit = Common.SceneDirector.Instance.characterCollection["Self"];
        // var selfHeightProcessor = selfUnit.gameObject.GetComponent<Common.CharacterUtility.HeightBlendedInputProcessorComponent>();
        // heightProcessor.Initialize(selfHeightProcessor.heightMap);
        
        TryInitHeightMap();

        Log.LogInfo($"Added HeightBlendedInputProcessorComponent to {CharacterID}");
    }

    private void TryInitHeightMap()
    {
        var heightProcessor = GetCharacterUnit()?.GetComponent<HeightBlendedInputProcessorComponent>();
        if (heightProcessor == null)
        {
            Log.LogWarning($"HeightBlendedInputProcessorComponent of '{CharacterID}' is null");
            return;
        }

        switch (MpManager.LocalScene)
        {
            case Common.UI.Scene.DayScene:
                heightProcessor.Initialize(DayScene.SceneManager.Instance.CurrentActiveMap.height);
                break;
            case Common.UI.Scene.WorkScene:
                heightProcessor.Initialize(NightScene.MapManager.Instance.height);
                break;
            default:
                Log.LogInfo($"TryInitHeightMap called in invalid scene");
                break;
        }
    }

    public void IgnoreCollisionWithSelf(bool ignore = true)
    {
        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            Log.LogWarning($"Failed to get CharacterControllerUnit for {CharacterID}");
            return;
        }
        Physics2D.IgnoreCollision(
            characterUnit.cl2d,
            Common.SceneDirector.Instance.characterCollection["Self"].cl2d,
            ignore);
        Log.LogInfo($"IgnoreCollisionWithSelf set to {ignore}");
    }

    public static void UpdateCharacterSprite(CharacterControllerUnit unit, GameData.Core.Collections.CharacterUtility.CharacterSpriteSetCompact spriteSetCompact)
    {
        if (unit != null && spriteSetCompact != null)
        {
            unit.UpdateCharacterSprite(spriteSetCompact);
            Log.Message($"updated {unit?.name} sprite to {spriteSetCompact.name}");
        }
        else
        {
            Log.Error($"unit is null {unit == null}, sprite is null {spriteSetCompact == null}");
        }
    }

    public static void RestoreKyoukoSprite()
    {
        var unit = GetCharacterUnit(PlayerCharacter.Type.Kyouko);
        UpdateCharacterSprite(unit, GetNPCSpriteSetCompact(PlayerCharacter.Kyouko_ID));
    }

    public static GameData.Core.Collections.CharacterUtility.CharacterSpriteSetCompact GetNPCSpriteSetCompact(string npcName)
    {
        return GameData.Core.Collections.DaySceneUtility.DataBaseDay.allNPCs[npcName]?.GetVisual();
    }

    public static GameData.Core.Collections.CharacterUtility.CharacterSpriteSetCompact GetSpecialGuestSpriteSetCompact(int guestId)
    {
        return GameData.Core.Collections.CharacterUtility.DataBaseCharacter.SpecialGuestVisual[guestId]?.CharacterPixel.GetDefaultPixel(true);
    }
}
