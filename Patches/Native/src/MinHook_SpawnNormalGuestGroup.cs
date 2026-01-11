using System;
using System.Runtime.InteropServices;
using DEYU.Utils;
using HarmonyLib;
using Il2CppInterop.Runtime;

namespace MetaMystia;

[AutoLog]
public static partial class MinHook_SpawnNormalGuestGroup
{
    public const string GameAssembly = "GameAssembly.dll";
    static HookManager hookManager = new();
    static SpawnNormalGuestGroupDelegate _hook;
    static SpawnNormalGuestGroupDelegate _original;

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
    
    public static void InstallHook()
    {
        _hook = Hook_SpawnNormalGuestGroup;

        hookManager.InstallHookByOffset(
            GameAssembly,
            0x4DEC10,
            _hook
        );

        _original = Marshal.GetDelegateForFunctionPointer<SpawnNormalGuestGroupDelegate>(hookManager.OriginalFunction);
    }

    static IntPtr Hook_SpawnNormalGuestGroup(
        IntPtr @this,
        IntPtr normalGuests,
        IntPtr overrideSpawnPosition,
        int leaveType,
        int targetDeskCode,
        bool shouldFade,
        IntPtr method)
    {
        Log.Message("Hook_SpawnNormalGuestGroup called");
        
        if (!GuestsManagerPatch.SpawnNormalGuestGroup_WithArg_Manual_Call 
            && MpManager.IsConnectedClient 
            && MpManager.LocalScene == Common.UI.Scene.WorkScene 
            && !MpManager.InStory)
        {
            return IntPtr.Zero;
        }

        return _original(
            @this,
            normalGuests,
            overrideSpawnPosition,
            leaveType,
            targetDeskCode,
            shouldFade,
            method
        );
    }
}

