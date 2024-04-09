using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.Entity;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.ServerModels;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
using Uholumin.Ghostmon.House;
using Uholumin.Ghostmon.Pet;
using Uholumin.Ghostmon.Reward;
using Uholumin.Ghostmon.Travel;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;
using EntityKey = PlayFab.ProfilesModels.EntityKey;

namespace Uholumin.Ghostmon
{
    /// <summary>
    ///  Authorization Module 
    /// </summary>
    public class AuthorizationModule : BaseAzureModule
    {
        [FunctionName(AFunctions.TryClaimPostcardMethod)]
        public static async Task<dynamic> PostCardTrigger(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req,
            ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                    await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfClaimTravelPostcardsRequest>();

            log.LogInformation("Claiming postcards...");
            var postcards = await PostcardHandler.ClaimPostcardsAsync(request.ProfileId, log);
            if (postcards.Error != null)
            {
                return ErrorHandler.ThrowError<AzfClaimPostcardsResult>(postcards.Error.NetworkErrorCode,
                    postcards.Error.Message);
            }

            return new AzfClaimPostcardsResult()
            {
                Postcards = postcards.Result
            };
        }


        [FunctionName(AFunctions.PostAuthMethod)]
        public static async Task<dynamic> PostLoginInitialize(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req,
            ILogger log)
        {
            #region request process

            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                    await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfPostLoginRequest>();
            var displayName = string.Empty;


            // The profile of the entity specified in the 'ExecuteEntityCloudScript' request.
            // Defaults to the authenticated entity in the X-EntityToken header.
            var entityProfile = context.CallerEntityProfile;
            var entityToken = context.TitleAuthenticationContext.EntityToken;
            var entityKey = entityProfile.Entity;
            var titleId = context.TitleAuthenticationContext.Id;

            log.LogInformation($"{entityKey.Id} - {entityKey.Type} - {entityToken}");

            #endregion

            #region read account info

            var accountInfo = await PFabServerApi.GetUserAccountInfoAsync(new GetUserAccountInfoRequest
            {
                PlayFabId = request.ProfileId
            });

            // if the account info is not null, get the display name
            if (accountInfo.Error == null)
            {
                var titleInfo = accountInfo.Result.UserInfo.TitleInfo;
                displayName = titleInfo.DisplayName;
            }

            #endregion

            #region new account info

            // create new profile data  
            if (request.NewlyCreated || displayName.IsNullOrEmpty())
            {
                await CreateNewProfileDataAsync(entityProfile.Entity, request.ProfileId);
            }

            // if display name is empty, set a random name
            if (displayName.IsNullOrEmpty())
            {
                var randomNick = ProfileNameHelper.GenerateNickname();
                var nameResult =
                    await Profile.UpdateUserTitleDisplayNameAsync(request.ProfileId, $"device-{randomNick}");
                if (nameResult.Error != null)
                {
                    return ErrorHandler.ThrowError(nameResult.Error);
                }

                displayName = nameResult.Result.DisplayName;
            }

            #endregion

            #region currency

            // get currency of the user
            var currencyResult =
                await EconomicHandler.GetCurrencyPacks(
                    PlayFabHelper.SwitchNameSpace<EntityKey, PlayFab.EconomyModels.EntityKey>(entityKey));

            if (currencyResult.Error != null)
            {
                return ErrorHandler.ThrowError(currencyResult.Error);
            }

            #endregion

            #region pet

            // pet data
            var petResult = await PetModule.GetAllPetsEntityObjectsAsync(entityProfile.Entity, log);

            if (petResult.Error != null)
            {
                return ErrorHandler.ThrowError(petResult.Error);
            }

            #endregion

            #region house

            // house data
            var houseResult = await HouseModule.GetHouseClientDataAsync(entityProfile.Entity, request.ProfileId);

            if (houseResult.Error != null)
            {
                return ErrorHandler.ThrowError(houseResult.Error);
            }

            #endregion

            #region reward

            var res = await RewardHandler.GrantLoginRewardAsync(request.ProfileId, entityKey);

            #endregion

            #region team

            // team data
            var teamResult = await TravelTeamModule.GetTeamDataAsync(entityProfile.Entity);

            if (teamResult.Error != null)
            {
                return ErrorHandler.ThrowError(teamResult.Error);
            }

            #endregion

            #region inventory item

            var inventoryResult =
                await EconomicHandler.GetAllUserInventoryItemAsync(entityProfile.Entity.Type, entityProfile.Entity.Id);

            if (inventoryResult.Error != null)
            {
                return ErrorHandler.ThrowError(inventoryResult.Error);
            }

            #endregion
           

            var result = new AzfPostLoginResult()
            {
                ProfileId = request.ProfileId,
                DisplayName = displayName,
                CurrencyPacks = currencyResult.Result,
                Pets = petResult.Result,
                HouseData = houseResult.Result,
                TravelTeamEntityObject = teamResult.Result,
                RewardData = res.Error == null ? res.Result : null,
                InventoryItems = inventoryResult.Result,
            };

            return result;
        }

        #region server side

        // [FunctionName(AFunctions.LoginAuthMethod)]
        // public static async Task<dynamic> LoginWithDevice(
        //     [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        //     HttpRequest req,
        //     ILogger log)
        // {
        //     var context =
        //         JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
        //             await req.ReadAsStringAsync());
        //     var request = context.Get<AzFLoginWithDeviceRequest>();
        //
        //     var loginResult = await PFabServerApi.LoginWithServerCustomIdAsync(new LoginWithServerCustomIdRequest()
        //     {
        //         CreateAccount = request.CreateAccount,
        //         ServerCustomId = request.CustomId,
        //         InfoRequestParameters = new GetPlayerCombinedInfoRequestParams()
        //         {
        //             GetPlayerProfile = true,
        //             GetCharacterInventories = true,
        //             GetUserInventory = true
        //         }
        //     });
        //
//     if (loginResult.Error != null)
        //     {
        //         return ErrorHandler.ThrowError<AzFErrorResult>(loginResult.Error);
        //     }
        //
        //     // The EntityKey is used to make any kind of calls to the API and is what links every request and response to the user logged in.
        //     var entityKey = loginResult.Result.EntityToken.Entity;
        //     string displayName;
        //     // a new created account
        //     if (loginResult.Result.NewlyCreated || loginResult.Result.InfoResultPayload.PlayerProfile == null)
        //     {
        //         var generatedName = ProfileNameHelper.GenerateNickname();
        //         var nameResult =
        //             await ProfileModule.UpdateUserTitleDisplayNameAsync(request.ProfileId, $"dev-t-{generatedName}");
        //
        //         if (nameResult.Error != null)
        //         {
        //             return ErrorHandler.ThrowError(nameResult.Error);
        //         }
        //
        //         displayName = nameResult.Result.DisplayName;
        //         
        //         // grant the user some items
        //         
        //         var pets = DevHandler.FakeSetPetDataAsync( )
        //         
        //     }
        //     else
        //     {
        //         displayName = loginResult.Result.InfoResultPayload.PlayerProfile.DisplayName;
        //     }
        //
        //     var result = new AzFPostLoginResult()
        //     {
        //         ProfileID = request.ProfileId,
        //         DisplayName = displayName,
        //     };
        //
        //     return result;
        // }

        #endregion

        #region create new account

        /// <summary>
        ///  Create new profile data
        /// </summary>
        /// <param name="entityKey"></param>
        /// <param name="profileId"></param>
        /// <returns></returns>
        private static async Task<dynamic> CreateNewProfileDataAsync(EntityKey entityKey, string profileId)
        {
            // writes currencies
            await CurrencyHandler.AddCurrencyAsync(profileId, entityKey, ECurrencyType.GoldCoin, 100);
            await CurrencyHandler.AddCurrencyAsync(profileId, entityKey, ECurrencyType.SpiritualPower, 1);

            // write pets data
            var petDataTableRows = ConfigHandler.Tables.TbPet.DataList;
            var pets = ConfigHandler.Tables.TbPet.DataList.Select(tbPet => new PetServerEntity()
            {
                PetGameId = tbPet.PetId, PetTableId = tbPet.PetId, Exp = 0,
            }).ToList();
            await PetModule.SetPetDataAsync(entityKey, new PetEntityData() { Pets = pets });

            // write house data
            var houseData = HouseServerEntity.CreateDefault();
            var result = await PlayerDataHandler.SetHouseDataAsync(profileId, houseData);

            if (result.Error != null)
            {
                return ErrorHandler.ThrowError<AzfGetHouseDataResult>(result.Error.NetworkErrorCode,
                    result.Error.Message);
            }

            //new a profile data
            var profileData = ProfileServerEntityData.Build();

            // TODO Replace MID Data
            for (var i = 0; i < pets.Count; i++)
            {
                var pet = pets[i];
                var travelPlayer = new TravelPlayerEntityObject()
                {
                    PetGameId = pet.PetGameId,
                    PetDataTableId = pet.PetTableId,
                    TeamSlotIndex = (uint)i
                };
                profileData.Team.TeamPlayers.Add(travelPlayer);
            }

            // write profile data
            var profileResult =
                await Profile.SetEntityObjectData(entityKey, EntityDataType.ProfileTeamDataKey, profileData);

            return new OkResult();
        }

        #endregion
    }
}