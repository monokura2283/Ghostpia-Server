using System.Collections.Generic;
using System.Linq;
using cfg.Pet;
using cfg.Travel;
using dev.Entity.TeamBuff;
using dev.Utils;

namespace Uholumin.Ghostmon.Travel;

public class TeamBuffHandler
{
    private static Dictionary<string, List<EPetElementType>> _ruleDictionary = new();

    private static Dictionary<string, List<EPetElementType>> RuleDictionary
    {
        get
        {
            _ruleDictionary ??= LoadTeamBuffRule();
            return _ruleDictionary;
        }
    }

    private static Dictionary<string, List<EPetElementType>> LoadTeamBuffRule()
    {
        var ruleTable = ConfigHandler.Tables.TbTeamBuffRule;

        var ruleDictionary = new Dictionary<string, List<EPetElementType>>();

        foreach (var rule in ruleTable.DataList)
        {
            ruleDictionary[rule.TeamTypeBuffId] = rule.RequiedTypeList;
        }

        return ruleDictionary;
    }


    public static List<PetTeamBuff> GetTeamBuffs(List<EPetElementType> elements)
    {
        var ruleTable = ConfigHandler.Tables.TbTeamBuffRule;
        var buffTable = ConfigHandler.Tables.TbTeamBuff;
        var teamBuffs = new List<PetTeamBuff>();
        var ruleId = FindMatchingKey(elements, RuleDictionary); //todo update dictionary data

        if (ruleId.IsNullOrEmpty()) return new List<PetTeamBuff>();
        var rule = ruleTable.GetOrDefault(ruleId);
        if (rule == null) return new List<PetTeamBuff>();

        foreach (var buffId in rule.TeamBuffType)
        {
            var buff = buffTable.GetOrDefault(buffId);
            if (buff == null) continue;
            teamBuffs.Add(new ElementBuff
            {
                ElementBuffType = buff.TeamBuffType,
                BuffValue = buff.BuffValue,
                EPetDeBuffType = buff.DebuffElement
            });
        }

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