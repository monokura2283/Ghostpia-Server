using System;
using System.Collections.Generic;
using System.Linq;

namespace dev.Utils;

public static class ListExtensions
{
    private static Random _random;

    static ListExtensions()
    {
        _random = new Random();
    }

    #region add element

    public static bool AddUnique<T>(this List<T> self, T item)
    {
        if (self.Contains(item)) return false;
        self.Add(item);
        return true;
    }

    #endregion

    #region random and shuffle

    /// <summary>
    ///     shuffle a list
    /// </summary>
    /// <param name="list"></param>
    /// <typeparam name="T"></typeparam>
    public static void Shuffle<T>(this IList<T> list)
    {
        if (list == null) return;
        Random rand = new Random();
        var n = list.Count;
        while (n > 1)
        {
            n--;
            var index = rand.Next(0, n + 1);
            (list[index], list[n]) =
                (list[n], list[index]); // Swaps 2 elements at the specified index positions in place.
        }
    }

    /// <summary>
    ///     Return a random item from the list.
    ///     Sampling with replacement.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="list"></param>
    /// <returns></returns>
    public static T GetRandomItem<T>(this IList<T> list)
    {
        if (list.Count == 0) throw new IndexOutOfRangeException("Cannot select a random item from an empty list");
        return list[_random.Next(0, list.Count)];
    }

    /// <summary>
    ///     Removes a random item from the list, returning that item.
    ///     Sampling without replacement.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="list"></param>
    /// <returns></returns>
    public static T RemoveRandom<T>(this IList<T> list)
    {
        if (list.Count == 0) throw new IndexOutOfRangeException("Cannot remove a random item from an empty list");
        var index = _random.Next(0, list.Count);
        var item = list[index];
        list.RemoveAt(index);
        return item;
    }

    #endregion

    #region pop elements

    /// <summary>
    ///     Pops element by <paramref name="index" />.
    /// </summary>
    /// <typeparam name="T">Source type.</typeparam>
    /// <param name="list">List with elements.</param>
    /// <param name="index">Index of element to pop.</param>
    /// <returns>The popped element.</returns>
    public static T Pop<T>(this IList<T> list, int index)
    {
        var element = list[index];
        list.RemoveAt(index);
        return element;
    }

    /// <summary>
    ///     Pops random element from <paramref name="list" />.
    /// </summary>
    /// <typeparam name="T">Source type.</typeparam>
    /// <param name="list">List with elements.</param>
    /// <returns>The popped element.</returns>
    public static T PopRandom<T>(this IList<T> list)
    {
        return Pop(list, _random.Next());
    }

    #endregion

    #region foreach action

    /// <summary>
    ///     foreach List (can get index)
    /// </summary>
    /// <param name="list"></param>
    /// <param name="action"></param>
    /// <typeparam name="T"></typeparam>
    public static void ForEach<T>(this List<T> list, Action<int, T> action)
    {
        for (var i = 0; i < list.Count; i++) action(i, list[i]);
    }

    /// <summary>
    ///     foreach list reverse
    /// </summary>
    /// <param name="selfList"></param>
    /// <param name="action"></param>
    /// <typeparam name="T"></typeparam>
    /// <returns></returns>
    public static List<T> ForEachReverse<T>(this List<T> selfList, Action<T> action)
    {
        for (var i = selfList.Count - 1; i >= 0; --i)
            action(selfList[i]);

        return selfList;
    }

    #endregion
    
    #region IsNullOrEmpty and NotNullOrEmpty

    /// <summary>
    /// Is array null or empty
    /// </summary>
    public static bool IsNullOrEmpty<T>(this T[] collection) => collection == null || collection.Length == 0;

    /// <summary>
    /// Is list null or empty
    /// </summary>
    public static bool IsNullOrEmpty<T>(this IList<T> collection) => collection == null || collection.Count == 0;

    /// <summary>
    /// Is collection null or empty. IEnumerable is relatively slow. Use Array or List implementation if possible
    /// </summary>
    public static bool IsNullOrEmpty<T>(this IEnumerable<T> collection) => collection == null || !collection.Any();

    /// <summary>
    /// Collection is not null or empty
    /// </summary>
    public static bool NotNullOrEmpty<T>(this T[] collection) => !collection.IsNullOrEmpty();

    /// <summary>
    /// Collection is not null or empty
    /// </summary>
    public static bool NotNullOrEmpty<T>(this IList<T> collection) => !collection.IsNullOrEmpty();

    /// <summary>
    /// Collection is not null or empty
    /// </summary>
    public static bool NotNullOrEmpty<T>(this IEnumerable<T> collection) => !collection.IsNullOrEmpty();

    #endregion
    
    /// <summary>
    ///   Find the index of the first element that is greater than or equal to the target value.
    /// </summary>
    /// <param name="sortedList"></param>
    /// <param name="target">if not in [min,max],  return -1 </param>
    /// <returns></returns>
    public static int FindRangeStartIndex(this List<int> sortedList, int target)
    {
        int start = -1;

        // 寻找起始索引
        for (int i = 0; i < sortedList.Count; i++)
        {
            if (target <= sortedList[i])
            {
                start = i;
                break;
            }
        }

        return start;
    }
}