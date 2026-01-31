using System;
using System.Runtime.InteropServices;
using DEYU.Utils;
using GameData.Core.Collections.CharacterUtility;
using Il2CppInterop.Runtime;
using MetaMystia.Network;
using NightScene.GuestManagementUtility;
using SgrYuki.Utils;

namespace MetaMystia;


[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate IntPtr SpawnNormalGuestGroupDelegate(
    IntPtr @this,
    IntPtr normalGuests,
    IntPtr overrideSpawnPosition,
    int leaveType,
    int targetDeskCode,
    [MarshalAs(UnmanagedType.I1)] bool shouldFade,
    IntPtr method
);

[AutoLog]
public partial class MinHook_SpawnNormalGuestGroup : MinHookBase<SpawnNormalGuestGroupDelegate>
{
    private static MinHook_SpawnNormalGuestGroup _instance;
    public MinHook_SpawnNormalGuestGroup() => _instance = this;

    protected override IntPtr HookTargetPtr
    {
        get
        {
            Il2CppSystem.Type[] argTypes =
                [
                    Il2CppType.From(typeof(Il2CppSystem.Collections.Generic.IEnumerable<GameData.Core.Collections.NightSceneUtility.NormalGuest>)),
                    Il2CppType.From(typeof(Il2CppSystem.Nullable<UnityEngine.Vector3>)),
                    Il2CppType.From(typeof(GuestGroupController.LeaveType)),
                    Il2CppType.From(typeof(int)),
                    Il2CppType.From(typeof(bool))
                ];
            return HookManager.GetMethodPtr(typeof(GuestsManager), nameof(GuestsManager.SpawnNormalGuestGroup), argTypes);
        }
    }

    protected override IntPtr HookImplPtr => Marshal.GetFunctionPointerForDelegate((SpawnNormalGuestGroupDelegate)HookImpl);

    private static IntPtr HookImpl(
        IntPtr @this,                   // GuestsManager
        IntPtr normalGuests,            // Il2CppSystem.Collections.Generic.IEnumerable<NormalGuest>
        IntPtr overrideSpawnPosition,   // Il2CppSystem.Nullable<UnityEngine.Vector3>
        int leaveType,
        int targetDeskCode,
        bool shouldFade,
        IntPtr method)
    {
        Log.DebugCaller($"called");
        if (!GuestsManagerPatch.SpawnNormalGuestGroup_WithArg_Manual_Call
            && MpManager.IsConnectedClient
            && MpManager.LocalScene == Common.UI.Scene.WorkScene
            && !MpManager.InStory)
        {
            return IntPtr.Zero;
        }

        IntPtr res = _instance.Original(
            @this,
            normalGuests,
            overrideSpawnPosition,
            leaveType,
            targetDeskCode,
            shouldFade,
            method
        );

        if (res == IntPtr.Zero)
        {
            Log.WarningCaller($"failed to SpawnNormalGuestGroup, skip");
            return IntPtr.Zero;
        }

        if (MpManager.IsConnectedHost && MpManager.LocalScene == Common.UI.Scene.WorkScene && !MpManager.InStory)
        {
            var guestGroupControllerCvt = new GuestGroupController(res);
            // var normalGuestsCvt = new Il2CppSystem.Collections.Generic.IEnumerable<NormalGuest>(normalGuests);
            var overrideSpawnPositionCvt = new Il2CppSystem.Nullable<UnityEngine.Vector3>(overrideSpawnPosition);

            // uuid stored in PostInitializeGuestGroup_Prefix
            string uuid = WorkSceneManager.GetGuestUUID(guestGroupControllerCvt);
            var array = guestGroupControllerCvt.GetAllGuests().ToIl2CppReferenceArray();

            var guestVisualArraySorted = DataBaseCharacter.NormalGuestVisual.Get(array[0].id).SortByToString();
            int visualId1 = GuestsManagerPatch.IndexAt(uuid, guestVisualArraySorted, array[0].CharacterPixel);

            var info = new WorkSceneManager.GuestInfo
            {
                Id = array[0].id,
                VisualId = visualId1,
                IsSpecial = false,
                LeaveType = (GuestGroupController.LeaveType)leaveType
            };
            if (overrideSpawnPositionCvt.HasValue && overrideSpawnPositionCvt.Value.sqrMagnitude > 0.25 * 0.25 * 3 && overrideSpawnPositionCvt.Value.sqrMagnitude < 15 * 15 * 3) // min: 0.25*0.25*3 / max: 15*15*3
            {
                info.OverrideSpawnPosition = overrideSpawnPositionCvt.Value;
                Log.InfoCaller($"overrideSpawnPositionCvt, {overrideSpawnPositionCvt.Value}");
            }
            if (array.Length > 1)
            {
                var guestVisualArray2Sorted = DataBaseCharacter.NormalGuestVisual.Get(array[1].id).SortByToString();
                int visualId2 = GuestsManagerPatch.IndexAt(uuid, guestVisualArray2Sorted, array[1].CharacterPixel);
                info.Id2 = array[1].id;
                info.VisualId2 = visualId2;
            }
            GuestSpawnAction.Send(uuid, info);

            // 通过FSM转移状态
            var fsm = WorkSceneManager.GetOrCreateGuestFSM(uuid);
            fsm.ChangeState(WorkSceneManager.Status.Generated);
        }
        return res;
    }
}

