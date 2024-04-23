using System.Collections.Generic;
using cfg.Travel;

namespace dev.Entity.TeamBuff;

public class BuffDataWorker
{
    public Dictionary<ETeamBuffType, float> BuffParameters { get; } = new();

    public static BuffDataWorker Create(List<PetTeamBuff> buffs)
    {
        var worker = new BuffDataWorker();
        if (buffs == null) return worker;
        foreach (var buff in buffs)
        {
            worker.BuffParameters[buff.ElementBuffType] += buff.BuffValue;
        }

        return worker;
    }

    public float GetBuffValue(ETeamBuffType type)
    {
        return BuffParameters.TryGetValue(type, out var value) ? value : 0;
    }
}