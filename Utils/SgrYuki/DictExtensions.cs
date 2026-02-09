using System;

namespace SgrYuki.Utils;

public static class DictExtensions
{
    extension<KeyT, ValueT>(Il2CppSystem.Collections.Generic.Dictionary<KeyT, ValueT> dict)
    {
        public System.Collections.Generic.List<KeyT> FilterKey(Predicate<ValueT> condition)
        {
            var result = new System.Collections.Generic.List<KeyT>();
            foreach (var kv in dict)
            {
                if (condition(kv.Value)) result.Add(kv.Key);
            }
            return result;
        }

        public System.Collections.Generic.List<KeyT> GetKeys()
        {
            var result = new System.Collections.Generic.List<KeyT>();
            foreach (var kv in dict)
            {
                result.Add(kv.Key);
            }
            return result;
        }

        public System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<KeyT, ValueT>> ToList()
        {
            var result = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<KeyT, ValueT>>();
            foreach (var kv in dict)
            {
                result.Add(new System.Collections.Generic.KeyValuePair<KeyT, ValueT>(kv.Key, kv.Value));
            }
            return result;
        }
    }

    extension<KeyT, ValueT>(Il2CppSystem.Collections.Generic.Dictionary<KeyT, ValueT> dict)
        where KeyT : Il2CppSystem.Object
        where ValueT : Il2CppSystem.Object
    {
        public void AddOrUpdateItem(KeyT key, ValueT value)
        {
            dict.System_Collections_IDictionary_set_Item(key, value);
        }

        public void RemoveItem(KeyT key)
        {
            dict.System_Collections_IDictionary_Remove(key);
        }
    }

    extension<TKey, TValue>(System.Collections.Generic.Dictionary<TKey, TValue> dict)
    {
        public Il2CppSystem.Collections.Generic.Dictionary<TKey, TValue> ToIl2CppDictionary()
        {
            if (dict == null) return null;
            var result = new Il2CppSystem.Collections.Generic.Dictionary<TKey, TValue>();
            foreach (var kvp in dict)
            {
                result.Add(kvp.Key, kvp.Value);
            }
            return result;
        }
    }

}
