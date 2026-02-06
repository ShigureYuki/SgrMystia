
using System;
using System.Runtime.InteropServices;

namespace MetaMystia;

public abstract class MinHookBase<TDelegate> where TDelegate : Delegate
{
    protected readonly HookManager hookManager = new();

    private TDelegate _hookDelegate;
    private TDelegate _originalDelegate;

    protected abstract IntPtr HookTargetPtr { get; }
    protected abstract IntPtr HookImplPtr { get; }

    protected TDelegate Original => _originalDelegate;

    protected virtual CallingConvention CallingConvention
        => CallingConvention.Cdecl;

    public bool Install()
    {
        if (_hookDelegate != null) return false;
        Plugin.Instance.Log.LogInfo($"installing {GetType().Name}");
        _hookDelegate = Marshal.GetDelegateForFunctionPointer<TDelegate>(HookImplPtr);

        var res = hookManager.InstallHookByAddress(
            HookTargetPtr,
            HookImplPtr,
            out IntPtr originalPtr);

        _originalDelegate = Marshal.GetDelegateForFunctionPointer<TDelegate>(originalPtr);

        return res;
    }

    public void Uninstall()
    {
        hookManager.UninstallHook();
        _hookDelegate = null;
        _originalDelegate = null;
    }
}
