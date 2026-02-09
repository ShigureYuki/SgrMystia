using System;
using System.Linq;
using Il2CppSystem.Linq;

namespace SgrYuki.Utils;

public static class Il2CppGenericIEnumerableExtensions
{
    extension<T>(Il2CppSystem.Collections.Generic.IEnumerable<T> enumerable)
    {
        public Il2CppSystem.Collections.Generic.List<T> ToIl2CppList()
        {
            return new Il2CppSystem.Collections.Generic.List<T>(enumerable);
        }

        public T GetRandomOne()
        {
            return enumerable.ToArray().GetRandomOne();
        }

        public string DumpElements(Func<T, string> toStringFunc = null, string separator = ", ") => ContainerExtensions.DumpElements(enumerable.ToArray(), toStringFunc, separator);
    }

    extension<T>(Il2CppSystem.Collections.Generic.List<Il2CppSystem.Collections.Generic.IEnumerable<T>> source)
    {
        public System.Collections.Generic.List<T> Flatten()
        {
            var result = new System.Collections.Generic.List<T>();

            if (source == null) return result;

            foreach (var list in source)
            {
                foreach (var item in list.ToList())
                {
                    result.Add(item);
                }
            }
            return result;
        }
    }

    extension<T>(Il2CppSystem.Collections.Generic.List<T> il2cppList)
    {
        public System.Collections.Generic.List<T> ToManagedList()
        {
            if (il2cppList == null)
                return null;

            var result = new System.Collections.Generic.List<T>(il2cppList.Count);
            for (int i = 0; i < il2cppList.Count; i++)
            {
                result.Add(il2cppList[i]);
            }

            return result;
        }

        public Il2CppSystem.Collections.Generic.IEnumerable<T> ToIEnumerable()
        {
            return new Il2CppSystem.Collections.Generic.IEnumerable<T>(il2cppList.Pointer);
        }

        public Il2CppSystem.Collections.Generic.List<T> Shuffle(Random rng = null)
        {
            if (il2cppList == null)
                throw new ArgumentNullException(nameof(il2cppList));

            rng ??= Random.Shared;

            for (int i = il2cppList.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                il2cppList.Swap(i, j);
                // (il2cppList[i], il2cppList[j]) = (il2cppList[j], il2cppList[i]);
            }
            return il2cppList;
        }

        public void Swap(int i, int j)
        {
            var iItem = il2cppList.System_Collections_IList_get_Item(i);
            var jItem = il2cppList.System_Collections_IList_get_Item(j);
            il2cppList.System_Collections_IList_set_Item(j, iItem);
            il2cppList.System_Collections_IList_set_Item(i, jItem);
        }
    }
    public static void Swap<T>(ref Il2CppSystem.Collections.Generic.List<T> a, ref Il2CppSystem.Collections.Generic.List<T> b)
    {
        var (aCount, bCount) = (a.Count, b.Count);
        var minCount = Math.Min(aCount, bCount);

        for (int i = 0; i < minCount; i++)
        {
            var aItem = a.System_Collections_IList_get_Item(i);
            var bItem = b.System_Collections_IList_get_Item(i);
            a.System_Collections_IList_set_Item(i, bItem);
            b.System_Collections_IList_set_Item(i, aItem);
        }
        if (aCount < bCount)
        {
            for (int i = minCount; i < bCount; i++)
            {
                a.System_Collections_IList_Add(b.System_Collections_IList_get_Item(i));
            }
            for (int i = minCount; i < bCount; i++)
            {
                b.System_Collections_IList_Remove(a.System_Collections_IList_get_Item(i));
            }
        }
        else if (aCount > bCount)
        {
            for (int i = minCount; i < aCount; i++)
            {
                b.System_Collections_IList_Add(a.System_Collections_IList_get_Item(i));
            }
            for (int i = minCount; i < aCount; i++)
            {
                a.System_Collections_IList_Remove(b.System_Collections_IList_get_Item(i));
            }
        }
    }

}
