using System;
using System.Linq;
using Il2CppSystem.Linq;

namespace SgrYuki.Utils;

public static class Il2CppArrayExtensions
{
    public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T> ToIl2CppReferenceArray<T>
        (this Il2CppSystem.Collections.Generic.IEnumerable<T> enumerable)
        where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
    {
        return enumerable.ToArray().ToIl2CppReferenceArray();
    }
    public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T> ToIl2CppReferenceArray<T>
        (this System.Collections.Generic.IEnumerable<T> source)
        where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
    {
        return new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T>(source.ToArray());
    }

    extension<T>(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T> array) where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
    {
        public void AddLast(T value, out Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T> newArray)
        {
            newArray = array.Append(value).ToIl2CppReferenceArray();
        }

        public void AddFirst(T value, out Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T> newArray)
        {
            newArray = array.Prepend(value).ToIl2CppReferenceArray();
        }

        public void RemoveLast(out Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T> newArray)
        {
            newArray = array.SkipLast(1).ToIl2CppReferenceArray();
        }

        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T> Copy()
        {
            if (array == null) return null;
            var newArray = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T>(array.Length);
            for (int i = 0; i < array.Length; i++)
            {
                newArray[i] = array[i];
            }
            return newArray;
        }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T> SortByToString()
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));

            int length = array.Length;
            if (length <= 1)
                return array; // 0/1 个元素无需排序

            // 拷贝到托管数组
            T[] managed = new T[length];
            for (int i = 0; i < length; i++)
            {
                managed[i] = array[i];
            }

            // 排序（注意 null 处理）
            Array.Sort(managed, (a, b) =>
            {
                if (ReferenceEquals(a, b)) return 0;
                if (a is null) return -1;
                if (b is null) return 1;

                string sa = a.ToString();
                string sb = b.ToString();

                return string.Compare(
                    sa, sb,
                    StringComparison.Ordinal
                );
            });

            // 构造新的 Il2CppReferenceArray
            var result = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T>(length);
            for (int i = 0; i < length; i++)
            {
                result[i] = managed[i];
            }

            return result;
        }

        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T> Shuffle()
        {
            return array.ToList().Shuffle().ToIl2CppReferenceArray();
        }

        /// <summary>
        /// Return -1 if item not found
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="arr"></param>
        /// <param name="item"></param>
        /// <returns></returns>
        public int IndexAtByToString(T item)
        {
            var itemString = item.ToString();
            for (int i = 0; i < array.Length; i++)
            {
                if (itemString.Equals(array[i].ToString()))
                {
                    return i;
                }
            }
            return -1;
        }

        public string DumpElements(Func<T, string> toStringFunc = null, string separator = ", ") => ContainerExtensions.DumpElements(array, toStringFunc, separator);
    }

}
