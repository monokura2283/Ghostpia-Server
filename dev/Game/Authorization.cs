using System.Collections.Generic;
using System.Threading.Tasks;
using cfg;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.ServerModels;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
using Uholumin.Ghostmon.Dev;
using Uholumin.Ghostmon.Economic;
using Uholumin.Ghostmon.House;
using Uholumin.Ghostmon.Pet;
using Uholumin.Ghostmon.Travel;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon
{
    /// <summary>
    ///  Authorization Module 
    /// </summary>
    public class AuthorizationModule : BaseFunctionModule
    {
        [FunctionName(AFunctions.PostAuthMethod)]
        public static async Task<dynamic> PostLoginInitialize(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req,
            ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                    await req.ReadAsStringAsync());
            var request = context.Get<AzfPostLoginRequest>();
            var displayName = string.Empty;


            // The profile of the entity specified in the 'ExecuteEntityCloudScript' request.
            // Defaults to the authenticated entity in the X-EntityToken header.
            var entityProfile = context.CallerEntityProfile;
            var entityToken = context.TitleAuthenticationContext.EntityToken;
            var entityKey = entityProfile.Entity;
            var titleId = context.TitleAuthenticationContext.Id;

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

            // get currency of the user
            var currencyResult = await CurrencyHandler.GetCurrencyAsync(entityKey);

            if (currencyResult.Error != null)
            {
                return ErrorHandler.ThrowError(currencyResult.Error);
            }

            #region pet

            // pet data
            var petResult = await PetModule.GetAllPetsEntityObjectsAsync(entityProfile.Entity, log);

            if (petResult.Error != null)
            {
                return ErrorHandler.ThrowError(petResult.Error);
            }

            if (petResult.Result.Count == 0)
            {
                petResult.Result = new List<PetEntityObject>();
                var petDataTableRows = ConfigHandler.Tables.TbPet.DataList;
                for (int i = 0; i < ConfigHandler.Tables.TbPet.DataList.Count; i++)
                {
                    var tbPet = ConfigHandler.Tables.TbPet.DataList[i];
                    petResult.Result.Add(new PetEntityObject()
                    {
                        PetGameId = tbPet.PetId,
                        PetTableId = tbPet.PetId,
                        PetExp = 0,
                    });
                }
            }

            #endregion

            #region house

            // house data
            var houseResult = await HouseModule.GetHouseClientDataAsync(entityProfile.Entity);

            if (houseResult.Error != null)
            {
                return ErrorHandler.ThrowError(houseResult.Error);
            }

            #endregion


            #region team

            // team data
            var teamResult = await TravelTeamModule.GetTeamClientDataAsync(entityProfile.Entity);

            if (teamResult.Error != null)
            {
                return ErrorHandler.ThrowError(teamResult.Error);
            }

            #endregion

            var result = new AzfPostLoginResult()
            {
                ProfileId = request.ProfileId,
                DisplayName = displayName,
                SpiritualPower = currencyResult.Result[InventoryConstants.CURRENCY_TYPE_SPOWER].Amount,
                GoldCoin = currencyResult.Result[InventoryConstants.CURRENCY_TYPE_GOLD].Amount,
                Pets = petResult.Result,
                HouseData = houseResult.Result,
                TravelTeamEntityObject = teamResult.Result
            };

            return result;
        }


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
    }
}