using System;
using System.Collections.Generic;

namespace AudioMix
{
    internal static class Extensions
    {
        public static void InsertSorted<T>(this IList<T> list, T item, Comparison<T> compare)
        {
            int index = 0;
            while (index < list.Count && compare(list[index], item) < 0)
            {
                index++;
            }
            list.Insert(index, item);
        }
    }
}
