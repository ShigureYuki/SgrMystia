using System;

namespace SgrYuki.Utils;

public static class Il2CppIEnumerableExtensions
{
    extension(Il2CppSystem.Collections.IEnumerable source)
    {
        /// <summary>
        /// 是否至少存在一个元素
        /// </summary>
        public bool Any()
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var enumerator = source.GetEnumerator();
            return enumerator.MoveNext();
        }

        /// <summary>
        /// 是否存在满足条件的元素
        /// </summary>
        public bool Any(
            Func<object, bool> predicate)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (predicate == null)
                throw new ArgumentNullException(nameof(predicate));

            var enumerator = source.GetEnumerator();
            while (enumerator.MoveNext())
            {
                if (predicate(enumerator.Current))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 是否所有元素都满足条件
        /// （空集合返回 true，符合 LINQ 语义）
        /// </summary>
        public bool All(
            Func<object, bool> predicate)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (predicate == null)
                throw new ArgumentNullException(nameof(predicate));

            var enumerator = source.GetEnumerator();
            while (enumerator.MoveNext())
            {
                if (!predicate(enumerator.Current))
                    return false;
            }

            return true;
        }
    }
}
