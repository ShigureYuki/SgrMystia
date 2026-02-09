using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;

namespace MetaMystia;

public class HookManager
{
    public const string GameAssembly = "GameAssembly.dll";

    private static bool initialized;

    // 原始函数的指针
    private IntPtr OriginalFunction = IntPtr.Zero;

    // 当前钩子的目标函数地址
    private IntPtr _targetFunction = IntPtr.Zero;

    private static MinHook.MH_STATUS Initialize()
    {
        if (!initialized)
        {
            var status = MinHook.MH_Initialize();
            if (status != MinHook.MH_STATUS.MH_OK)
            {
                Console.WriteLine($"MH_Initialize failed: {status}");
                return status;
            }
            initialized = true;
            return status;
        }
        return MinHook.MH_STATUS.MH_OK;
    }

    public void InstallHook(string moduleName, string functionName, Delegate detourFunc)
    {
        // 1. 初始化 MinHook
        var status = Initialize();
        if (status != MinHook.MH_STATUS.MH_OK)
        {
            Console.WriteLine($"MH_Initialize failed: {status}");
            return;
        }

        // 2. 获取目标函数的地址
        _targetFunction = MinHook.GetProcAddress(MinHook.GetModuleHandle(moduleName), functionName);
        if (_targetFunction == IntPtr.Zero)
        {
            Console.WriteLine($"Failed to get {functionName} address");
            return;
        }

        // 3. 创建钩子
        var detourPtr = Marshal.GetFunctionPointerForDelegate(detourFunc);
        status = MinHook.MH_CreateHook(_targetFunction, detourPtr, out OriginalFunction);

        if (status != MinHook.MH_STATUS.MH_OK)
        {
            Console.WriteLine($"MH_CreateHook failed: {status}");
            return;
        }

        // 4. 启用钩子
        status = MinHook.MH_EnableHook(_targetFunction);
        if (status != MinHook.MH_STATUS.MH_OK)
        {
            Console.WriteLine($"MH_EnableHook failed: {status}");
            return;
        }

        Console.WriteLine($"{functionName} hook installed successfully");
    }

    public void InstallHookByOffset(
        string moduleName,
        long functionOffset,
        Delegate detourFunc)
    {
        var status = Initialize();
        if (status != MinHook.MH_STATUS.MH_OK)
        {
            Console.WriteLine($"MH_Initialize failed: {status}");
            return;
        }

        // 2. 获取模块基址（GameAssembly.dll）
        IntPtr moduleBase = MinHook.GetModuleHandle(moduleName);
        if (moduleBase == IntPtr.Zero)
        {
            Console.WriteLine($"Failed to get module base: {moduleName}");
            return;
        }

        // 3. 计算目标函数地址
        _targetFunction = (IntPtr)((long)moduleBase + functionOffset);

        Console.WriteLine(
            $"Hook target at {moduleName}+0x{functionOffset:X} = 0x{_targetFunction:X}"
        );

        // 4. 创建钩子
        var detourPtr = Marshal.GetFunctionPointerForDelegate(detourFunc);
        status = MinHook.MH_CreateHook(
            _targetFunction,
            detourPtr,
            out OriginalFunction
        );

        if (status != MinHook.MH_STATUS.MH_OK)
        {
            Console.WriteLine($"MH_CreateHook failed: {status}");
            return;
        }

        // 5. 启用钩子
        status = MinHook.MH_EnableHook(_targetFunction);
        if (status != MinHook.MH_STATUS.MH_OK)
        {
            Console.WriteLine($"MH_EnableHook failed: {status}");
            return;
        }

        Console.WriteLine(
            $"Hook installed at {moduleName}:0x{moduleBase:X}+0x{functionOffset:X} = 0x{_targetFunction:X}"
        );
    }

    public bool InstallHookByAddress(
        IntPtr targetFunction,
        IntPtr detourFunc,
        out IntPtr originalFunction)
    {
        originalFunction = IntPtr.Zero;
        var status = Initialize();
        if (status != MinHook.MH_STATUS.MH_OK)
        {
            Console.WriteLine($"MH_Initialize failed: {status}");
            return false;
        }

        _targetFunction = targetFunction;

        // var detourPtr = Marshal.GetFunctionPointerForDelegate(detourFunc);

        status = MinHook.MH_CreateHook(
            _targetFunction,
            detourFunc,
            out OriginalFunction
        );

        if (status != MinHook.MH_STATUS.MH_OK)
        {
            Console.WriteLine($"MH_CreateHook failed: {status}");
            return false;
        }

        status = MinHook.MH_EnableHook(_targetFunction);
        if (status != MinHook.MH_STATUS.MH_OK)
        {
            Console.WriteLine($"MH_EnableHook failed: {status}");
            return false;
        }

        Console.WriteLine(
            $"Hook installed at 0x{_targetFunction.ToInt64():X}"
        );
        originalFunction = OriginalFunction;
        return true;
    }


    public static IntPtr GetMethodPtr<ClassType>(string functionName, int functionArgsCount)
    {
        var classPtr = IL2CPP.il2cpp_class_from_il2cpp_type(Il2CppClassPointerStore<ClassType>.NativeClassPtr);
        var ptr = IL2CPP.il2cpp_class_get_method_from_name(classPtr, functionName, functionArgsCount);
        return GetRealMethodPtr(ptr);
    }

    public static IntPtr GetMethodPtr(Type classType, string functionName, int functionArgsCount)
    {
        var il2cppType = Il2CppType.From(classType);
        var classPtr = IL2CPP.il2cpp_class_from_il2cpp_type(il2cppType.TypeHandle.Value);
        var ptr = IL2CPP.il2cpp_class_get_method_from_name(classPtr, functionName, functionArgsCount);
        return GetRealMethodPtr(ptr);
    }

    public static IntPtr GetMethodPtr(Type classType, string functionName, Il2CppSystem.Type[] argTypes)
    {
        var il2cppType = Il2CppType.From(classType);
        var il2cppMethod = il2cppType.GetMethod(functionName, argTypes);
        var ptr = IL2CPP.il2cpp_method_get_from_reflection(il2cppMethod.Pointer);
        // var ptr = il2cppMethod.MethodHandle.Value      also ok
        return GetRealMethodPtr(ptr);
    }

    public static IntPtr GetPropertyGetterPtr(Type classType, string propertyName)
    {
        var il2cppType = Il2CppType.From(classType);
        var il2cppProperty = il2cppType.GetProperty(propertyName);
        var il2cppMethod = il2cppProperty.GetGetMethod();
        var ptr = IL2CPP.il2cpp_method_get_from_reflection(il2cppMethod.Pointer);
        return GetRealMethodPtr(ptr);
    }

    public static IntPtr GetGenericClassInstanceVirtualPropertyGetterPtr<ClassType>(string propertyName, string returnTypeName, Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase instance)
    {
        var classPtr = Il2CppClassPointerStore<ClassType>.NativeClassPtr;
        var il2cppMethod = IL2CPP.GetIl2CppMethod(classPtr, true, $"get_{propertyName}", returnTypeName);
        var il2cppVirtualMethod = IL2CPP.il2cpp_object_get_virtual_method(IL2CPP.Il2CppObjectBaseToPtr(instance), il2cppMethod);
        return GetRealVirtualMethodPtr(il2cppVirtualMethod);
    }

    public static IntPtr GetGenericClassInstanceVirtualPropertySetterPtr<ClassType>(string propertyName, string returnTypeName, Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase instance)
    {
        var classPtr = Il2CppClassPointerStore<ClassType>.NativeClassPtr;
        var il2cppMethod = IL2CPP.GetIl2CppMethod(classPtr, true, $"set_{propertyName}", returnTypeName);
        var il2cppVirtualMethod = IL2CPP.il2cpp_object_get_virtual_method(IL2CPP.Il2CppObjectBaseToPtr(instance), il2cppMethod);
        return GetRealVirtualMethodPtr(il2cppVirtualMethod);
    }

    public static IntPtr GetGenericClassInstancePropertyGetterPtr<ClassType>(string propertyName, string returnTypeName)
    {
        var classPtr = Il2CppClassPointerStore<ClassType>.NativeClassPtr;
        var il2cppMethod = IL2CPP.GetIl2CppMethod(classPtr, true, $"get_{propertyName}", returnTypeName);
        return GetRealMethodPtr(il2cppMethod);
    }

    public static IntPtr GetRealMethodPtr(IntPtr methodInfoPtr)
    {
        unsafe
        {
            IntPtr methodPointer = *(IntPtr*)(methodInfoPtr + 0x0);
            return methodPointer;
        }
    }

    private static IntPtr GetRealVirtualMethodPtr(IntPtr methodInfoPtr)
    {
        unsafe
        {
            IntPtr methodPointer = *(IntPtr*)(methodInfoPtr + IntPtr.Size);
            return methodPointer;
        }
    }

    public void UninstallHook()
    {
        if (_targetFunction == IntPtr.Zero)
        {
            Console.WriteLine("No active hook to uninstall");
            return;
        }

        // 1. 禁用钩子
        var status = MinHook.MH_DisableHook(_targetFunction);
        if (status != MinHook.MH_STATUS.MH_OK)
        {
            Console.WriteLine($"MH_DisableHook failed: {status}");
        }

        // 2. 移除钩子
        status = MinHook.MH_RemoveHook(_targetFunction);
        if (status != MinHook.MH_STATUS.MH_OK)
        {
            Console.WriteLine($"MH_RemoveHook failed: {status}");
        }

        // // 3. 卸载 MinHook
        // status = MinHook.MH_Uninitialize();
        // if (status != MinHook.MH_STATUS.MH_OK)
        // {
        //     Console.WriteLine($"MH_Uninitialize failed: {status}");
        // }

        _targetFunction = IntPtr.Zero;
        OriginalFunction = IntPtr.Zero;

        Console.WriteLine("Hook uninstalled successfully");
    }
}

