using System;
using System.Runtime.CompilerServices;

namespace SgrYuki.Utils;

#pragma warning disable CS8500 // 这会获取托管类型的地址、获取其大小或声明指向它的指针
#pragma warning disable CS0649 // 从未对字段赋值，字段将一直保持其默认值

public static unsafe class NullableReader
{
    /// <summary>
    /// 可用于读取 Il2CppSystem.Nullable<T> 中的值，读取前必须先确保对象有值，对象并非临时对象（未被il2cpp回收），对象并非某个对象的字段（因为可能是临时对象）。
    /// 可能最有用的场合是读自己刚 new 出来的值？
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="ptr"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public static T ReadValueFromPtr<T>(void* ptr) where T : new()
    {
        byte* basePtr = (byte*)ptr;

        bool hasValue = *basePtr != 0;
        if (!hasValue)
            throw new InvalidOperationException();

        int offset = AlignUp(1, AlignOf<T>());
        return Unsafe.Read<T>(basePtr + offset);
    }

    /// <summary>
    /// 可用于读取 Il2CppSystem.Nullable<T> 中的值，读取前必须先确保对象有值，对象并非临时对象（未被il2cpp回收），对象并非某个对象的字段（因为可能是临时对象）。
    /// 可能最有用的场合是读自己刚 new 出来的值？
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="n"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public static T ReadValue<T>(ref Il2CppSystem.Nullable<T> n) where T : new()
    {
        // 1. 读取 HasValue（偏移 0）
        byte* basePtr = (byte*)Unsafe.AsPointer(ref n);

        bool hasValue = *basePtr != 0;
        if (!hasValue)
            throw new InvalidOperationException("Nullable has no value");

        // 2. 计算 value 的对齐偏移
        int align = AlignOf<T>();
        int offset = AlignUp(1, align);

        // 3. 读取 T
        return Unsafe.Read<T>(basePtr + offset);
    }

    private static int AlignOf<T>() where T : new()
    {
        // 利用结构体 trick 获取对齐
        return sizeof(AlignHelper<T>) - sizeof(T);
    }

    private static int AlignUp(int value, int align)
    {
        return (value + align - 1) & ~(align - 1);
    }

    private struct AlignHelper<T> where T : new()
    {
        public byte _;
        public T value;
    }
}

#pragma warning restore CS8500 // 这会获取托管类型的地址、获取其大小或声明指向它的指针
#pragma warning restore CS0649 // 从未对字段赋值，字段将一直保持其默认值
