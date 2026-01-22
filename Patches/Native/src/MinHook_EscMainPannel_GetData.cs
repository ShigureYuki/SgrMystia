// using System;
// using System.Runtime.InteropServices;
// using Common.UI.EscapeUtility;
// using DEYU.AdpUISystem.LogicalCollection;
// using DEYU.AdpUISystem.PanelCollection;
// namespace MetaMystia;

// [AutoLog]
// public static partial class MinHook_EscMainPannel_GetData
// {
//     public const string GameAssembly = "GameAssembly.dll";
//     static HookManager hookManager = new();
//     static Delegate _hook;
//     static Delegate _original;
//     public static Il2CppSystem.Collections.Generic.IEnumerable<Il2CppSystem.ValueTuple<EscMainPannel.GoToSpecificType, UIButtonToggle, UISubPanel<EscMainPannel>>> cvt;

//     // Il2CppSystem.Collections.Generic.IEnumerable<Il2CppSystem.ValueTuple<EscMainPannel.GoToSpecificType, UIButtonToggle, UISubPanel<EscMainPannel>>> EscMainPannel.GetData 
//     [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
//     public delegate IntPtr Delegate(
//         IntPtr @this,
//         IntPtr method
//     );
    
//     public static void InstallHook()
//     {
//         _hook = Hook;

//         hookManager.InstallHookByOffset(
//             GameAssembly,
//             0x8AA790,
//             _hook
//         );

//         _original = Marshal.GetDelegateForFunctionPointer<Delegate>(hookManager.OriginalFunction);
//     }

//     static IntPtr Hook(
//         IntPtr @this,
//         IntPtr method)
//     {
//         Log.Message("Hook called");
//         var res = _original(@this, method);
//         cvt = new Il2CppSystem.Collections.Generic.IEnumerable<Il2CppSystem.ValueTuple<EscMainPannel.GoToSpecificType, UIButtonToggle, UISubPanel<EscMainPannel>>>(res);
//         return res;
//     }
// }

