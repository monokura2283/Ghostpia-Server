using System.Collections.Generic;
using System.Linq;
using cfg.Pet;
using cfg.Travel;
using dev.Entity.TeamBuff;
using dev.Utils;
using Microsoft.Extensions.Logging;

namespace Uholumin.Ghostmon.Travel;

public class TeamBuffHandler
{
    #region property

    private static Dictionary<string, string> _buffRuleQuickSearch = new();

    public static Dictionary<string, string> BuffRuleQuickSearch
    {
        get
        {
            LoadTeamBuffRule();
            return _buffRuleQuickSearch;
        }
    }

    private static Dictionary<string, List<EPetElementType>> _ruleDictionary = new();

    private static Dictionary<string, List<EPetElementType>> RuleDictionary
    {
        get
        {
            LoadTeamBuffRule();
            return _ruleDictionary;
        }
    }

    #endregion


    private static void LoadTeamBuffRule()
    {
        var ruleTable = ConfigHandler.Tables.TbTeamBuffRule;

        _ruleDictionary = new Dictionary<string, List<EPetElementType>>();
        _buffRuleQuickSearch = new Dictionary<string, string>();

        foreach (var rule in ruleTable.DataList)
        {
            _ruleDictionary[rule.TeamTypeBuffId] = rule.RequiedTypeList;
            var elements = rule.RequiedTypeList;
            elements.Sort();
            _buffRuleQuickSearch[string.Join(",", elements)] = rule.TeamTypeBuffId ;
        }
    }

    public static List<PetTeamBuff> GetTeamBuffs(List<EPetElementType> elements, ILogger logger)
    {
        var ruleTable = ConfigHandler.Tables.TbTeamBuffRule;
        var buffTable = ConfigHandler.Tables.TbTeamBuff;
        var teamBuffs = new List<PetTeamBuff>();
    
        elements.Sort();
        var ruleId = BuffRuleQuickSearch.TryGetValue( string.Join(",", elements), out var id) ? id : string.Empty;
        logger?.LogInformation( $"GetTeamBuffs - ruleId: {ruleId} - elements: {string.Join(",", elements)}");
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
}