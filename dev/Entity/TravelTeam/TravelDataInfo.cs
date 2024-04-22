using System.Collections.Generic;
using System.Linq;
using dev.Utils;
using Uholumin.Ghostmon;
using Uholumin.Ghostmon.Travel;
using Uholumin.Models;

namespace dev.Entity.TeamBuff
{
    public class TravelDataInfo
    {
        #region Suitcase

        public Dictionary<ETerrainType, float> SuitcaseSpeedModifier = new();

        /// <summary>
        ///  key - travel item table id, value - amount
        /// </summary>
        public Dictionary<string, int> SuitcaseItemAmount = new();

        public float TotalSuitcaseAddedStamina;

        /// <summary>
        ///  get the suitcase speed modifiers lookup
        /// </summary>
        /// <returns></returns>

        #endregion

        #region Team Pets

        public float TeamPetTotalStamina;

        public List<PetTeamBuff> PetTeamBuffs = new();

        #endregion

        public TravelDataInfo Build(List<TravelItemObject> travelItems)
        {
            for (int i = 0; i < travelItems.Count; i++)
            {
                var item = travelItems[i];
                var tableData = ConfigHandler.Tables.TbTravelItem.GetOrDefault(item.TableId);
                if (tableData == null) continue;

                // get suitcase item amount
                SuitcaseItemAmount.TryAdd(tableData.TravelItemId, 0);
                SuitcaseItemAmount[tableData.TravelItemId] += item.Amount;

                // get speed data
                var speedBaseModifiers = tableData.GetSpeedModifier();
                foreach (var speedBaseModifier in speedBaseModifiers)
                {
                    var key = speedBaseModifier.Key;
                    var totalValue = speedBaseModifier.Value * item.Amount;
                    SuitcaseSpeedModifier.TryAdd(key, 0);
                    SuitcaseSpeedModifier[key] += totalValue;
                }

                // get stamina data
                TotalSuitcaseAddedStamina += tableData.StaminaModifier * item.Amount;
            }

            return this;
        }

        public TravelDataInfo Build(List<TravelPlayerEntityObject> teamPets)
        {
            var elements = new List<EPetElementType>()
                { EPetElementType.Fire, EPetElementType.Fire, EPetElementType.Fire };

            PetTeamBuffs = TeamBuffHandler.GetTeamBuffs(elements);
            TeamPetTotalStamina = teamPets.Sum(player => player.PetData?.Stamina ?? 0);

            return this;
        }

        #region travel api

        /// <summary>
        ///  队伍体力 =（队伍成员的体力总 + 道具增加的体力）x 队伍属性Buff所影响的体力加成倍数
        /// </summary>
        /// <returns></returns>
        public float GetTravelTotalStamina()
        {
            // 计算队伍属性Buff所影响的体力加成倍数
            var totalStaminaModifier = PetTeamBuffs.Where(buff => buff.Type == ETeamBuffType.StaminaBoost)
                .Sum(buff => buff.BuffValue);
            // 队伍体力 =（队伍成员的体力总 + 道具增加的体力）x 队伍属性Buff所影响的体力加成倍数
            return (TeamPetTotalStamina + TotalSuitcaseAddedStamina) * totalStaminaModifier;
        }

        #endregion
    }
}