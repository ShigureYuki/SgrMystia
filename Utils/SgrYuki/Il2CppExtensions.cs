using System;

namespace SgrYuki.Utils;

public static class Il2CppExtensions
{
    public static Il2CppSystem.Action ToIl2cppAction(this Action action)
    {
        return Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(action);
    }
    public static Il2CppSystem.Action<T> ToIl2cppAction<T>(this Action<T> action)
    {
        return Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Il2CppSystem.Action<T>>(action);
    }
    public static Il2CppSystem.Type ToIl2cppType(this Type T)
    {
        return Il2CppInterop.Runtime.Il2CppType.From(T);
    }
    public static unsafe string Il2CppStringToManaged(this IntPtr ptr)
    {
        if (ptr == IntPtr.Zero)
            return null;

        int length = *(int*)(ptr + (IntPtr.Size * 2));
        char* chars = (char*)(ptr + (IntPtr.Size * 2) + sizeof(int));

        return new string(chars, 0, length);
    }
}
