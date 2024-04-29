using System.Collections.Generic;
using System.Linq;
using cfg;
using cfg.Pet;
using cfg.Travel;
using dev.Game.Pet;
using dev.Utils;
using Microsoft.Extensions.Logging;
using Uholumin.Ghostmon;
using Uholumin.Ghostmon.Travel;
using Uholumin.Models;
using ETerrainType = Uholumin.Models.ETerrainType;

namespace dev.Entity.TeamBuff
{
    public class TravelDataInfo
    {
        #region Suitcase
      
        /// <summary>
        ///  get the suitcase speed modifiers lookup
        /// </summary>
        /// <returns></returns>
        public Dictionary<ETerrainType, float> SuitcaseSpeedModifier = new();

        /// <summary>
        ///  key - travel item table id, value - amount
        /// </summary>
        public Dictionary<string, int> SuitcaseItemAmount = new();

        public float TotalSuitcaseAddedStamina;

        public List<string> MapItems;
        public List<string> SpecialPhotoItems;

        #endregion

        #region Team Pets

        public float TeamPetTotalStamina;

        public float TeamPetTotalOutsideBondModifier { get; set; }

        public List<PetTeamBuff> PetTeamBuffs = new();

        public Dictionary<string, List<CfgPetAbility>> PetTeamAbilities = new();

        public Dictionary<cfg.Travel.ETerrainType, float> PetTeamCoinModifiers = new();

        #endregion

        #region progressive properties
        
        public float CurrentStamina;
        
        public float CurrentPassedTime;

        #endregion
        
        #region worker

        private BuffDataWorker _buffDataWorker = null;

        #endregion

        #region DEV


        public async void SaveToPlayerDataDevLog(string playerFabId)
        {
            await PlayerDataHandler.UpdateUserInternalDataAsync(playerFabId, new Dictionary<string, object>()
            {
                { PlayerDataConstants.DevLogTravelTeamDataKey, this }
            });
        }

        #endregion


        public TravelDataInfo Build(List<TravelItemObject> travelItems, ILogger logger)
        {
            if (travelItems == null) return this;

            logger?.LogInformation($"TravelDataInfo.Build: travelItems count: {travelItems.Count}");
            for (int i = 0; i < travelItems.Count; i++)
            {
                var item = travelItems[i];
                var tableId = EconomicUtil.GetTableId(item.FriendlyId);
                var tableData = ConfigHandler.Tables.TbTravelItem.GetOrDefault(tableId);
                if (tableData == null) continue;
                // get suitcase item amount
                SuitcaseItemAmount.TryAdd(tableData.TravelItemId, 0);
                SuitcaseItemAmount[tableData.TravelItemId] += item.Amount;

                
                // process map item
                if (tableId.StartsWith(DataTableConstants.MAP_TRAVEL_ITEM_PREFIX))
                {
                    MapItems ??= new List<string>();
                    MapItems.Add(tableId);
                }
                
                // process postcard item
                if (tableId.StartsWith(DataTableConstants.SSR_POSTCARD_PREFIX))
                {
                    SpecialPhotoItems ??= new List<string>();
                    SpecialPhotoItems.Add(tableId);
                }
                
                //
                // logger?.LogInformation(
                //     $"TravelDataInfo.Build: SuitcaseItemAmount: {SuitcaseItemAmount[tableData.TravelItemId]}");

                // get speed data
                var speedBaseModifiers = tableData.GetSpeedModifier();
                foreach (var speedBaseModifier in speedBaseModifiers)
                {
                    var key = speedBaseModifier.Key;
                    var totalValue = speedBaseModifier.Value * item.Amount;
                    SuitcaseSpeedModifier.TryAdd(key, 0);
                    SuitcaseSpeedModifier[key] += totalValue;
                }

                logger?.LogInformation($"TravelDataInfo.Build: SuitcaseSpeedModifier: {SuitcaseSpeedModifier.Count}");

                // get stamina data
                TotalSuitcaseAddedStamina += tableData.StaminaModifier * item.Amount;

            }

            return this;
        }

        public TravelDataInfo Build(List<TravelPlayerEntityObject> teamPets, ILogger logger)
        {
            if (teamPets == null) return this;

            var petElements = teamPets.Select(pet => pet.NullablePetData.ElementType).ToList();
            logger?.LogInformation($"TravelDataInfo.Build: petElements count: {petElements.Count}");

            // get team buffs
            PetTeamBuffs = TeamBuffHandler.GetTeamBuffs(petElements);
            logger?.LogInformation($"TravelDataInfo.Build: PetTeamBuffs count: {PetTeamBuffs.Count}");

            teamPets.ForEach(pet =>
            {
                var ability = PetAbilityHandler.GetPetCurrentAbilities(pet.NullablePetData, pet.BondLevel, logger);
                logger.LogInformation($"TravelDataInfo.Build: pet.PetGameId: {pet.PetGameId}");
                if (ability == null) return;
                PetTeamAbilities[pet.PetGameId] = ability.Values.Where(v => v != null).ToList();
                logger.LogInformation($"Finish adding to teamAbiDict: {ability.Count}");
            });

            logger?.LogInformation($"TravelDataInfo.Build: PetTeamAbilities count: {PetTeamAbilities.Count}");

            // build team pet total stamina 
            TeamPetTotalStamina = teamPets.Sum(player =>
            {
                var stamina = 0;
                player.NullablePetData?.UnlockStaminaList?.TryGetValue(player.BondLevel, out stamina);
                return stamina;
            });

            logger?.LogInformation($"TravelDataInfo.Build: TeamPetTotalStamina: {TeamPetTotalStamina}");

            // build team pet total outside bond modifier
            TeamPetTotalOutsideBondModifier = PetTeamAbilities.Sum(petAbilities =>
            {
                var outsideBondModifier = 0f;

                outsideBondModifier = petAbilities.Value.Sum(data => data.OutsideBondModifier);

                return outsideBondModifier;
            });

            logger?.LogInformation(
                $"TravelDataInfo.Build: TeamPetTotalOutsideBondModifier: {TeamPetTotalOutsideBondModifier}");

            // build team pet coin modifiers


            foreach (var ability in PetTeamAbilities)
            {
                foreach (var data in ability.Value)
                {
                    foreach (var coinModifier in data.TeamCoinModifier)
                    {
                        if (coinModifier.Value > 0)
                        {
                            PetTeamCoinModifiers.TryAdd(coinModifier.Key, 0);
                            PetTeamCoinModifiers[coinModifier.Key] += coinModifier.Value;
                        }
                    }
                }
            }

            logger?.LogInformation($"Start Create Buff Data Worker -->");

            // data worker
            _buffDataWorker = BuffDataWorker.Create(PetTeamBuffs);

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
            var totalStaminaModifier = PetTeamBuffs.Where(buff => buff.ElementBuffType == ETeamBuffType.StaminaBoost)
                .Sum(buff => buff.BuffValue);
            // 队伍体力 =（队伍成员的体力总 + 道具增加的体力）x 队伍属性Buff所影响的体力加成倍数
            return (TeamPetTotalStamina + TotalSuitcaseAddedStamina) * (1 + totalStaminaModifier);
        }

        #endregion

        public float GetTravelOutsideBondModifier()
        {
            return TeamPetTotalOutsideBondModifier;
        }

        /// <summary>
        ///  Get coin modifiers ( 1 + coinModifier value)
        /// </summary>
        /// <param name="eTerrainType"></param>
        /// <returns></returns>
        public float GetTravelTotalCoinModifiers(cfg.Travel.ETerrainType eTerrainType)
        {
            if (PetTeamCoinModifiers.TryGetValue(eTerrainType, out var coinModifier))
            {
                return coinModifier;
            }

            return 0;
        }
    }
}