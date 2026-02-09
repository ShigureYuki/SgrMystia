using System;
using System.Runtime.InteropServices;
using DEYU.AssetHandleUtility;
using GameData.Core.Collections.NightSceneUtility;
using SgrYuki.Utils;

namespace MetaMystia;


[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate IntPtr IAssetHandle_AssetGetter_Delegate(
    IntPtr @this,
    IntPtr method
);

[AutoLog]
public partial class MinHook_IAssetHandle_AssetGetter : MinHookBase<IAssetHandle_AssetGetter_Delegate>
{
    private static MinHook_IAssetHandle_AssetGetter _instance;
    public MinHook_IAssetHandle_AssetGetter() => _instance = this;

    // In fact you can change "GameData.Core.Collections.NightSceneUtility.SpellBase"(return type) to anything that is used as an Asset and instantiated in the original game
    protected override IntPtr HookTargetPtr => HookManager.GetGenericClassInstanceVirtualPropertyGetterPtr<IAssetHandle<SpellBase>>(
        "Asset", "GameData.Core.Collections.NightSceneUtility.SpellBase", ShigureIAssetHandleHelper<SpellBase>.CreateAssetHandle(null));

    protected override IntPtr HookImplPtr => Marshal.GetFunctionPointerForDelegate((IAssetHandle_AssetGetter_Delegate)HookImpl);

    private static IntPtr HookImpl(
        IntPtr @this,
        IntPtr method)
    {
        if (ShigureIAssetHandleHelper<SpellBase>.Registry.TryGetValue(@this, out var asset))
        {
            Log.MessageCaller($"replaced {@this} asset");
            return asset.Pointer;
        }
        if (ShigureIAssetHandleHelper<UnityEngine.Sprite>.Registry.TryGetValue(@this, out var SpriteAsset))
        {
            Log.MessageCaller($"replaced {@this} SpriteAsset");
            return SpriteAsset.Pointer;
        }

        return _instance.Original(@this, method);
    }
}

