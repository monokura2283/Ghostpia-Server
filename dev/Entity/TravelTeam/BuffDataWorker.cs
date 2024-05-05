using System.Collections.Generic;
using cfg.Travel;
using Microsoft.Extensions.Logging;

namespace dev.Entity.TeamBuff;

public class BuffDataWorker
{
    public Dictionary<ETeamBuffType, float> BuffParameters  = new();

    public static BuffDataWorker Create(List<PetTeamBuff> buffs, ILogger logger)
    {
        var worker = new BuffDataWorker();
        if (buffs == null) return worker;
      
        foreach (var buff in buffs)
        {
            logger?.LogInformation( $"BuffDataWorker.Create: {buff.ElementBuffType} {buff.BuffValue}");
            // use the buff type as the key build buff parameters dictionary, if exist add the value
            if (worker.BuffParameters.ContainsKey(buff.ElementBuffType))
            {
                worker.BuffParameters[buff.ElementBuffType] += buff.BuffValue;
            }
            else
            {
                worker.BuffParameters[buff.ElementBuffType] = buff.BuffValue;
            }
         
        }

        return worker;
    }

    public float GetBuffValue(ETeamBuffType type)
    {
        return BuffParameters.TryGetValue(type, out var value) ? value : 0;
    }
}