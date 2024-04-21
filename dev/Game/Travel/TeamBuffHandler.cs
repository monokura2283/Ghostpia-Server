using System.Collections.Generic;
using System.Linq;
using dev.Entity.TeamBuff;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Travel;

public class TeamBuffHandler
{
    public static List<TravelTeamBuff> GetTeamBuffs(List<EPetElementType> elements)
    {
        var teamBuffs = new List<TravelTeamBuff>();
        var buffId = FindMatchingKey(elements, null); //todo update dictionary data
        return teamBuffs;
    }


    public static string FindMatchingKey(List<EPetElementType> elements,
                                         Dictionary<string, List<EPetElementType>> ruleDictionary)
    {
        if (ruleDictionary == null)
            return null;

        foreach (var kvp in ruleDictionary)
        {
            if (AreListsEquivalent(kvp.Value, elements))
            {
                return kvp.Key;
            }
        }

        return null; // 如果找不到匹配的键，则返回 null
    }

    private static bool AreListsEquivalent(List<EPetElementType> list1, List<EPetElementType> list2)
    {
        if (list1.Count != list2.Count)
            return false;

        var dict1 = new Dictionary<EPetElementType, int>();
        var dict2 = new Dictionary<EPetElementType, int>();

        foreach (var element in list1)
        {
            if (!dict1.ContainsKey(element))
                dict1[element] = 0;
            dict1[element]++;
        }

        foreach (var element in list2)
        {
            if (!dict2.ContainsKey(element))
                dict2[element] = 0;
            dict2[element]++;
        }

        return dict1.OrderBy(x => x.Key).SequenceEqual(dict2.OrderBy(x => x.Key));
    }
}