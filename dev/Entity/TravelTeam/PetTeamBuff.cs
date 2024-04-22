using System.Collections.Generic;
using Uholumin.Models;

namespace dev.Entity.TeamBuff;

public class PetTeamBuff
{
    public ETeamBuffType Type;
    public float BuffValue;
}

public class ElementBuff : PetTeamBuff
{
    public ETeamBuffType ETeamBuffType;
}


public class BuffDataWorker
{
    public Dictionary<ETeamBuffType, float> BuffParameters { get; } = new();
    
    public static BuffDataWorker Create(List<PetTeamBuff> buffs)
    {
        var worker = new BuffDataWorker();

        foreach (var buff in buffs)
        {
            worker.BuffParameters[buff.Type] += buff.BuffValue;
        }

        return worker;
    }

    public float GetBuffValue(ETeamBuffType type)
    {
        return BuffParameters.TryGetValue(type, out var value) ? value : 0;
    }
}