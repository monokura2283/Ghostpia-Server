using System.Collections.Generic;
using System.Linq;
using Uholumin.Ghostmon;
using Uholumin.Ghostmon.Map;

namespace Uholumin.Models
{
    public partial class TravelTeamEntityObject
    {
        /// <summary>
        /// https://hh4d016s6v.larksuite.com/wiki/LPJSw2PK6i4FhKk3jN3uKjBqsqj#QhjedGSrVohbuoxx0h2umhC9sih
        /// </summary>
        /// <returns></returns>
        public float GetTotalStamina()
        {
            // 队伍体力 =（队伍成员的体力总 + 道具增加的体力）x 队伍属性Buff所影响的体力加成倍数
            return (GetPetTotalStamina() + GetTravelItemStamina()) * GetTeamBuffModifier();
        }

        public float GetPetTotalStamina()
        {
            return TeamPlayers.Sum(player => player.PetData?.Stamina ?? 0);
        }

        // todo implement this method
        public float GetTravelItemStamina()
        {
            return 0;
        }

        public float GetTeamBuffModifier()
        {
            return 1;
        }


        /// <summary>
        ///  get the suitcase speed modifiers lookup
        /// </summary>
        /// <returns></returns>
        public SuitcaseLookUp GetSuitcaseTravelLookups()
        {
            var suitcaseLookUp = new SuitcaseLookUp();

            for (int i = 0; i < TravelItems.Count; i++)
            {
                var item = TravelItems[i];
                var tableData = ConfigHandler.Tables.TbTravelItem.GetOrDefault(item.TableId);
                if (tableData == null) continue;

                // get suitcase item amount
                suitcaseLookUp.SuitcaseItemAmount.TryAdd(tableData.TravelItemId, 0);
                suitcaseLookUp.SuitcaseItemAmount[tableData.TravelItemId] += item.Amount;

                // get speed data
                var speedBaseModifiers = GetSpeedModifier(tableData);
                foreach (var speedBaseModifier in speedBaseModifiers)
                {
                    var key = speedBaseModifier.Key;
                    var totalValue = speedBaseModifier.Value * item.Amount;
                    suitcaseLookUp.SpeedModifier.TryAdd(key, 0);
                    suitcaseLookUp.SpeedModifier[key] += totalValue;
                }
            }

            return suitcaseLookUp;
        }

        public Dictionary<ETerrainType, float> GetSpeedModifier(cfg.CfgTravelItem data)
        {
            var lookup = new Dictionary<ETerrainType, float>();

            if (data.Plain > 0)
            {
                lookup.Add(ETerrainType.Plain, data.Plain);
            }

            if (data.Lake > 0)
            {
                lookup.Add(ETerrainType.Lake, data.Lake);
            }

            if (data.Mountain > 0)
            {
                lookup.Add(ETerrainType.Mountain, data.Mountain);
            }

            if (data.Cave > 0)
            {
                lookup.Add(ETerrainType.Cave, data.Cave);
            }

            if (data.Forest > 0)
            {
                lookup.Add(ETerrainType.Forest, data.Forest);
            }

            if (data.Desert > 0)
            {
                lookup.Add(ETerrainType.Desert, data.Desert);
            }

            if (data.City > 0)
            {
                lookup.Add(ETerrainType.City, data.City);
            }

            if (data.Ruin > 0)
            {
                lookup.Add(ETerrainType.Ruin, data.Ruin);
            }

            if (data.Snowfield > 0)
            {
                lookup.Add(ETerrainType.Snowfield, data.Snowfield);
            }

            if (data.BusLane > 0)
            {
                lookup.Add(ETerrainType.BusLane, data.BusLane);
            }

            return lookup;
        }
    }

    public class SuitcaseLookUp
    {
        public Dictionary<ETerrainType, float> SpeedModifier = new();
        public Dictionary<string, int> SuitcaseItemAmount = new();
    }
}