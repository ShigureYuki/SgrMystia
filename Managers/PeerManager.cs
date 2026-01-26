using System;
using Common.CharacterUtility;
using DayScene.Interactables.Collections.ConditionComponents;

using GameData.RunTime.DaySceneUtility;
using SgrYuki.Utils;
using UnityEngine;


namespace MetaMystia;

[AutoLog]
public partial class PeerManager(PlayerCharacter.Type cha)
{
    public readonly PlayerCharacter.Type CharacterType = cha;

    public string CharacterName => CharacterType.GetCharacter().Name;
    public string CharacterNameCHS => CharacterType.GetCharacter().NameCHS;
    public int CharacterID => CharacterType.GetCharacter().ID;

    public bool MystiaSpriteDayInitialized = false;
    public bool MystiaSpriteNightInitialized = false;

    public string IPAddress;
    public string MachineId;

    public string Identifier => $"{CharacterNameCHS}-{MachineId}";
    public long Latency;

    private Vector2 actualVelocity;
    private Vector2 positionOffset;
    private Vector2 currentVelocity;

    public PlayerStatus Status = new();
    public MapVote IzakayaVote => Status.IzakayaVote;
    public bool IsDayOver => Status.IsDayOver;
    public bool IsPrepOver => Status.IsPrepOver;
    public Common.UI.Scene Scene => Status.Scene;
    public ExtraScene ExtraScene => Status.ExtraScene;
    public bool Stunned => Status.Stunned;
    public string MapLabel => Status.MapLabel;
    public PlayerGameplayStatus GameplayStatus => Status.GameplayStatus;

    public System.Collections.Generic.List<string> ActiveDLCLabel = [];
    public System.Collections.Generic.HashSet<int> Recipes { get; set; } = [];
    public System.Collections.Generic.HashSet<int> Cookers { get; set; } = [];
    public System.Collections.Generic.HashSet<int> Foods { get; set; } = [];
    public System.Collections.Generic.HashSet<int> Beverages { get; set; } = [];
    public System.Collections.Generic.HashSet<int> NormalGuests { get; set; } = [];
    public System.Collections.Generic.HashSet<int> SpecialGuests { get; set; } = [];

    public void Initialize()
    {
        ResetSpeed();
        Status.Clear();
        Log.LogMessage($"initialized");
    }

    public void OnFixedUpdate()
    {
        if (MpManager.ShouldSkipAction)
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
        currentVelocity = positionOffset / 0.5f / 5f;
        positionOffset -= currentVelocity * Time.fixedDeltaTime * 5f * characterUnit.sprintMultiplier;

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
        var velocity = actualVelocity + currentVelocity;
        if (velocity.magnitude < 0.01f)
        {
            SetMoving(false);
            SetMoveSpeed(1.48f); // 原版 Kyouko 默认速度为 1, Mysita 默认为 1.48
            return;
        }
        SetMoving(true);
        characterUnit.UpdateInputVelocity(velocity);
        if (MpManager.LocalScene == Common.UI.Scene.DayScene)
        {
            var trackedNPC = RunTimeDayScene.GetTrackedNPC(CharacterName);
            var position = characterUnit.rb2d.position;
            trackedNPC?.overridePosition?.position = new Il2CppSystem.Collections.Generic.KeyValuePair<float, float>(
                position.x,
                position.y
            ); // TODO: 也许有更优雅的方式？
        }
    }

    public void ResetSpeed()
    {
        currentVelocity = Vector2.zero;
        actualVelocity = Vector2.zero;
        positionOffset = Vector2.zero;
    }

    public CharacterControllerUnit GetCharacterUnit()
    {
        switch (MpManager.LocalScene)
        {
            case Common.UI.Scene.DayScene:
                if (CharacterType == PlayerCharacter.Type.Mystia)
                {
                    var ret = DayScene.DaySceneMap.TryGetCharacter(CharacterName)?.Character;
                    if (!MystiaSpriteDayInitialized && ret != null)
                    {
                        Log.Message($"updating day kyouko's sprite to mystia..");
                        CommandScheduler.EnqueueWithNoCondition(() => UpdateCharacterSprite(ret, MystiaManager.originalCompact));
                        MystiaSpriteDayInitialized = true;
                    }
                    return ret;
                }
                return DayScene.DaySceneMap.TryGetCharacter(CharacterName)?.Character;
            case Common.UI.Scene.WorkScene:
                if (!Common.SceneDirector.Instance.characterCollection.ContainsKey(CharacterName))
                {
                    Log.LogWarning($"Character '{CharacterName}' not found in character collection, try respawn..");
                    MystiaSpriteNightInitialized = false;
                    CommandScheduler.Enqueue(
                        executeWhen: () => MystiaManager.CharacterSpawnedAndInitialized,
                        executeInfo: $"respawn night {CharacterName}",
                        execute: () => SpawnNightCharacter(MystiaManager.Position, true, true)
                    );
                    return null;
                }
                if (CharacterType == PlayerCharacter.Type.Mystia)
                {
                    var ret = Common.SceneDirector.Instance.characterCollection[CharacterName];
                    if (!MystiaSpriteNightInitialized && ret != null)
                    {
                        Log.Message($"updating night Kyouko's sprite to mystia..");
                        CommandScheduler.EnqueueWithNoCondition(() => UpdateCharacterSprite(ret, MystiaManager.originalCompact));
                        MystiaSpriteNightInitialized = true;
                    }
                    return ret;
                }
                return Common.SceneDirector.Instance.characterCollection[CharacterName];
            default:
                Log.Debug($"GetCharacterComponent called in invalid scene");
                return null;
        }
    }

    public static CharacterControllerUnit GetCharacterUnit(PlayerCharacter.Character cha, bool spawnIfNull = true)
    {
        switch (MpManager.LocalScene)
        {
            case Common.UI.Scene.DayScene:
                return DayScene.DaySceneMap.TryGetCharacter(cha.Name)?.Character;
            case Common.UI.Scene.WorkScene:
                if (!Common.SceneDirector.Instance.characterCollection.ContainsKey(cha.Name) && spawnIfNull)
                {
                    Log.LogWarning($"Character '{cha.Name}' not found in character collection, try respawn..");
                    CommandScheduler.Enqueue(
                        executeWhen: () => MystiaManager.CharacterSpawnedAndInitialized,
                        executeInfo: $"respawn night {cha.Name}",
                        execute: () => SpawnNightCharacter(MystiaManager.Position, cha.Name, cha.ID)
                    );
                    return null;
                }
                if (Common.SceneDirector.Instance.characterCollection.TryGetValue(cha.Name, out var unit)) return unit;
                return null;
            default:
                Log.Debug($"static GetCharacterComponent called in invalid scene");
                return null;
        }
    }

    public CharacterConditionComponent GetCharacterComponent() => GetCharacterUnit()?.GetComponent<CharacterConditionComponent>();
    public static CharacterConditionComponent GetCharacterComponent(string name) => DayScene.DaySceneMap.TryGetCharacter(name)?.Character?.GetComponent<CharacterConditionComponent>();
    public Rigidbody2D GetRigidbody2D() => GetCharacterUnit()?.rb2d;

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
            Log.LogDebug($"{CharacterName} moving state set to {isMoving}");
        }
        return;
    }

    public void UpdateInputDirection(Vector2 inputDirection)
    {
        var rb = GetRigidbody2D();
        if (rb == null)
        {
            Log.Debug($"Failed to get Rigidbody2D for {CharacterName}");
            return;
        }
        actualVelocity = inputDirection;

        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            Log.Debug($"Failed to get CharacterControllerUnit for {CharacterName}");
            return;
        }

        // characterUnit.UpdateInputVelocity(inputDirection);
        // 速度设置已由 OnFixedUpdate 负责
        actualVelocity = inputDirection;
        characterUnit.IsMoving = inputDirection.magnitude > 0;
        Log.LogDebug($"Update input direction: ({inputDirection.x}, {inputDirection.y})");
    }

    public void UpdateSprintState(bool isSprinting) => GetCharacterUnit()?.sprintMultiplier = isSprinting ? 1.5f : 1.0f;
    public void UpdateOffsetPosition(Vector2 syncPosition)
    {
        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            Log.Debug($"Failed to get CharacterControllerUnit for {CharacterName}");
            return;
        }
        positionOffset = syncPosition - characterUnit.rb2d.position;

        if (positionOffset.magnitude > 3.0f) // 偏差距离超过 3 直接传送
        {
            Log.Debug($"Position offset too large ({positionOffset.magnitude}), teleporting {CharacterName} to sync position");
            RunTimeDayScene.MoveCharacter(CharacterName, MapLabel, syncPosition, 0, out var oldNPCData);
            characterUnit.rb2d.position = syncPosition;
            positionOffset = Vector2.zero;
        }

    }
    public void SetMoveSpeed(float speed) => GetCharacterUnit()?.MoveSpeedMultiplier = speed;

    [OnMainThread]
    public void SyncFromPeer(string mapLabel, bool isSprinting, Vector2 inputDirection, Vector2 position)
    {
        /*
            MetaMiku 注
                UpdateInputDirection 被触发时会触发更新，每个同步包会同步 mapLabel, isSprinting, 速度, 位置
                如果 Kyouko 不在当前地图，则需更新 MapLabel 和 位置；直接更新 velocity 和 isSprinting 即可，无需进行位置修正
                如果 Kyouko 在当前地图，更新 velocity, isSprinting，并进行位置修正
        */
        Log.LogDebug($"SyncFromPeer, old MapLabel: {MapLabel}, new MapLabel: {mapLabel}, isSprinting: {isSprinting}, inputDirection: ({inputDirection.x}, {inputDirection.y}), position: ({position.x}, {position.y})");
        if (mapLabel != MapLabel)
        {
            Log.LogMessage($"{CharacterName} map changed from {MapLabel} to {mapLabel}, teleporting to new position");
            Status.MapLabel = mapLabel;
            GameData.RunTime.DaySceneUtility.RunTimeDayScene.MoveCharacter(CharacterName, mapLabel, position, 0, out var oldNPCData);
            TryAddHeightProcessor();
            UpdateInputDirection(inputDirection);
            UpdateSprintState(isSprinting);
            SyncAction.Send();
        }
        else
        {
            Log.LogDebug($"{CharacterName} is still in the same map {MapLabel}, updating position");
            UpdateInputDirection(inputDirection);
            UpdateSprintState(isSprinting);
            UpdateOffsetPosition(position);
        }
    }

    [OnMainThread]
    public void NightSyncFromPeer(Vector2 inputDirection, Vector2 position)
    {
        Log.LogDebug($"NightSyncFromPeer, inputDirection: ({inputDirection.x}, {inputDirection.y}), position: ({position.x}, {position.y})");

        UpdateInputDirection(inputDirection);
        UpdateOffsetPosition(position);
    }

    [OnMainThread]
    public void SpawnNightCharacter(Vector2 position, bool enableHeightProcessor = true, bool ignoreCollisionWithSelf = true)
    {
        if (Common.SceneDirector.Instance.characterCollection.ContainsKey(CharacterName) || MpManager.ShouldSkipAction)
        {
            Log.Message($"{CharacterName} already exists or in story, skip spawning");
            return;
        }
        Common.SceneDirector.Instance.SpawnCharacter(Common.SceneDirector.Identity.Special, CharacterID, position, CharacterName);
        Log.Message($"Spawned {CharacterName}");
        if (enableHeightProcessor)
        {
            TryAddHeightProcessor();
        }
        IgnoreCollisionWithSelf(ignoreCollisionWithSelf);
    }

    [OnMainThread]
    public static void SpawnNightCharacter(Vector2 position, string CharacterID, int CharacterIDInt)
    {
        if (Common.SceneDirector.Instance.characterCollection.ContainsKey(CharacterID) || MpManager.ShouldSkipAction)
        {
            Log.Message($"{CharacterID} already exists or in story, skip spawning");
            return;
        }
        Common.SceneDirector.Instance.SpawnCharacter(Common.SceneDirector.Identity.Special, CharacterIDInt, position, CharacterID);
        Log.Message($"Spawned {CharacterID}");
    }

    [OnMainThread]
    public void TryAddHeightProcessor()
    {
        var characterUnit = GetCharacterUnit();
        if (characterUnit == null)
        {
            Log.LogWarning($"Failed to get CharacterControllerUnit for {CharacterName}");
            return;
        }

        HeightBlendedInputProcessorComponent heightProcessor;
        if (characterUnit.GetComponent<HeightBlendedInputProcessorComponent>() != null)
        {
            TryInitHeightMap();
            Log.Debug($"{CharacterName} already has HeightBlendedInputProcessorComponent");
            return;
        }

        heightProcessor = characterUnit.AddInputProcessor<HeightBlendedInputProcessorComponent>();

        // var selfUnit = Common.SceneDirector.Instance.characterCollection["Self"];
        // var selfHeightProcessor = selfUnit.gameObject.GetComponent<Common.CharacterUtility.HeightBlendedInputProcessorComponent>();
        // heightProcessor.Initialize(selfHeightProcessor.heightMap);

        TryInitHeightMap();

        Log.LogInfo($"Added HeightBlendedInputProcessorComponent to {CharacterName}");
    }

    [OnMainThread]
    private void TryInitHeightMap()
    {
        var heightProcessor = GetCharacterUnit()?.GetComponent<HeightBlendedInputProcessorComponent>();
        if (heightProcessor == null)
        {
            Log.LogWarning($"HeightBlendedInputProcessorComponent of '{CharacterName}' is null");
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

    [OnMainThread]
    public static void EnableCollision(CharacterControllerUnit unit, bool enable = true)
    {
        unit?.UpdateColliderStatus(enable);
        unit?.rb2d?.isKinematic = !enable;
        Log.Info($"set collision for {unit?.name} to {enable}");
    }

    [OnMainThread]
    public void EnableCollision(bool enable = true) => EnableCollision(GetCharacterUnit(), enable);

    [OnMainThread]
    public bool GetIgnoreCollisionWithSelf()
    {
        var character = GetCharacterUnit();
        if (character == null)
        {
            return true;
        }
        var self = Common.SceneDirector.Instance?.characterCollection["Self"];
        if (self == null || character.cl2d == null || self.cl2d == null)
        {
            return true;
        }
        return Physics2D.GetIgnoreCollision(character.cl2d, self.cl2d);
    }

    [OnMainThread]
    public void IgnoreCollisionWithSelf(bool ignore = true) => IgnoreCollisionWithSelf(GetCharacterUnit(), ignore);

    [OnMainThread]
    public static void IgnoreCollisionWithSelf(CharacterControllerUnit unit, bool ignore = true)
    {
        IgnoreCollision(unit, MystiaManager.GetCharacterUnit(), ignore);
        Log.Debug($"IgnoreCollisionWithSelf set to {ignore}");
    }

    [OnMainThread]
    private static void IgnoreCollision(CharacterControllerUnit a, CharacterControllerUnit b, bool ignore = true)
    {
        if (a == null || b == null)
        {
            Log.Debug($"IgnoreCollision: a is null: {a == null}, b is null: {b == null}");
            return;
        }
        if (a == b) return;
        try
        {
            Physics2D.IgnoreCollision(a.cl2d, b.cl2d, ignore);
            Log.Info($"IgnoreCollision {a.name} with {b.name} set to {ignore}");
        }
        catch (Exception ex)
        {
            Log.Warning($"set ignore collision fail, reason {ex.Message}, stacktrace {ex.StackTrace}");
        }
    }

    [OnMainThread]
    public static void CharacterListIgnoreCollisionWithEachOther(bool ignore = true)
    {
        PlayerCharacter.CharacterList.ForEach((cha1) =>
        {
            PlayerCharacter.CharacterList.ForEach((cha2) =>
            {
                IgnoreCollision(GetCharacterUnit(cha1, false), GetCharacterUnit(cha2, false), ignore);
            });
        });
    }

    [OnMainThread]
    public static void CharacterListIgnoreCollisionWithSelf(bool ignore = true)
    {
        PlayerCharacter.CharacterList.ForEach((cha1) =>
        {
            IgnoreCollisionWithSelf(GetCharacterUnit(cha1, false), ignore);
        });
    }

    [OnMainThread]
    public static void UpdateCharacterSprite(CharacterControllerUnit unit, GameData.Core.Collections.CharacterUtility.CharacterSpriteSetCompact spriteSetCompact)
    {
        if (unit != null && spriteSetCompact != null)
        {
            unit.UpdateCharacterSprite(spriteSetCompact);
            Log.Message($"updated {unit.name} sprite to {spriteSetCompact.name}");
        }
        else
        {
            Log.Error($"unit is null {unit == null}, sprite is null {spriteSetCompact == null}");
            Log.LogStacktrace();
        }
    }

    [OnMainThread]
    public static void RestoreKyoukoSprite()
    {
        var unit = GetCharacterUnit(PlayerCharacter.Type.Kyouko.GetCharacter());
        UpdateCharacterSprite(unit, GetNPCSpriteSetCompact(PlayerCharacter.Kyouko.Name));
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
