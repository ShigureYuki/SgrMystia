using System;

namespace SgrYuki.Utils;

public static class ContainerExtensions
{
    extension<T>(System.Collections.Generic.IEnumerable<T> source)
    {
        public T GetRandomOne()
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            // 如果是 IReadOnlyList / List / Array，走 O(1)
            if (source is System.Collections.Generic.IReadOnlyList<T> list)
            {
                if (list.Count == 0)
                    throw new InvalidOperationException("Collection is empty.");

                return list[UnityEngine.Random.Range(0, list.Count)];
            }

            // 否则用水塘抽样
            T result = default;
            int count = 0;

            foreach (var item in source)
            {
                count++;
                if (UnityEngine.Random.Range(0, count) == 0)
                    result = item;
            }

            if (count == 0)
                throw new InvalidOperationException("Collection is empty.");

            return result;
        }

        public string DumpElements(Func<T, string> toStringFunc = null, string separator = ", ")
        {
            if (source == null) return "";

            var sb = new System.Text.StringBuilder(1024);
            if (source is System.Collections.Generic.IReadOnlyList<T> list)
            {
                sb.Append($"{source.GetType().Name}<{typeof(T).Name}>[{list.Count}] {{");
            }
            else
            {
                sb.Append($"{source.GetType().Name}<{typeof(T).Name}> {{");
            }
            foreach (var item in source)
            {
                try
                {
                    if (item == null)
                    {
                        sb.Append("null");
                    }
                    else if (toStringFunc != null)
                    {
                        sb.Append(toStringFunc(item));
                    }
                    else if (item is UnityEngine.Object uItem)
                    {
                        sb.Append(uItem.ToString());
                    }
                    else
                    {
                        sb.Append(item.ToString());
                    }
                    sb.Append(separator);
                }
                catch (Exception ex)
                {
                    sb.Append($"<ToString threw {ex.GetType().Name}>");
                }
            }
            sb.Append(" }");
            return sb.ToString();
        }

    }

    extension<T>(System.Collections.Generic.List<T> array)
    {
        public System.Collections.Generic.List<T> Shuffle(Random rng = null)
        {
            if (array == null)
                throw new ArgumentNullException(nameof(array));

            rng ??= Random.Shared;

            for (int i = array.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (array[i], array[j]) = (array[j], array[i]);
            }
            return array;
        }

        public Il2CppSystem.Collections.Generic.List<T> ToIl2CppList()
        {
            if (array == null) return null;

            var result = new Il2CppSystem.Collections.Generic.List<T>(array.Count);
            for (int i = 0; i < array.Count; i++)
            {
                result.Add(array[i]);
            }

            return result;
        }
    }
}


