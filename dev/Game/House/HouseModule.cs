using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Entity;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab.ServerModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.House
{
    public class HouseModule : BaseAzureModule
    {
        #region trigger

        [FunctionName(AFunctions.GetHouseDataMethod)]
        public static async Task<dynamic> GetHouseDataTrigger(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req,
            ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                    await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfBaseRequest>();
            var entityProfile = context.CallerEntityProfile;

            var executeResult = await GetHouseClientDataAsync(entityProfile.Entity,request.ProfileId);

            if (executeResult.Error != null)
            {
                return ErrorHandler.ThrowError<AzfGetHouseDataResult>(executeResult.Error.NetworkErrorCode,
                    executeResult.Error.Message);
            }

            var result = new AzfGetHouseDataResult()
            {
                ProfileId = request.ProfileId,
                House = executeResult.Result
            };

            return result;
        }


        [FunctionName(AFunctions.UpdateHouseDataMethod)]
        public static async Task<dynamic> UpdateHouseDataTrigger(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req,
            ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                    await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfUpdateHouseDataRequest>();
            var newHouseData = request.NewHouseEntityObject;
            var entityProfile = context.CallerEntityProfile;

            var toWrite = new HouseServerEntity()
            {
                Floors = newHouseData.Floors
            };
            var result = await PlayerDataHandler.SetHouseDataAsync(request.ProfileId, toWrite);

            if (result.Error != null)
            {
                return ErrorHandler.ThrowError<AzfGetHouseDataResult>(result.Error.NetworkErrorCode,
                    result.Error.Message);
            }

            return result;
        }

        #endregion


        /// <summary>
        ///   Get House Data - client entity object
        /// </summary>
        /// <param name="entityKey"></param>
        /// <param name="playfabId"></param>
        /// <returns></returns>
        public static async Task<AzfExecuteResult<HouseEntityObject>> GetHouseClientDataAsync(
            PlayFab.ProfilesModels.EntityKey entityKey, string playfabId)
        {
            var result = await PFabServerApi.GetUserReadOnlyDataAsync(new GetUserDataRequest()
            {
                PlayFabId = playfabId,
                Keys = new List<string>() { PlayerDataHandler.HouseDataKey }
            });
            HouseEntityObject houseEntityObject = null;

            var severRecords = result.Result?.Data;
            if (severRecords == null || !severRecords.ContainsKey(PlayerDataHandler.HouseDataKey))
            {
                return new AzfExecuteResult<HouseEntityObject>()
                {
                    Result = new HouseEntityObject()
                };
            }

            var houseData =
                JsonConvert.DeserializeObject<HouseServerEntity>(severRecords[PlayerDataHandler.HouseDataKey].Value);

            if (houseData is { Floors: not null })
            {
                houseEntityObject = new HouseEntityObject()
                {
                    Floors = houseData.Floors
                };
            }

            return new AzfExecuteResult<HouseEntityObject>()
            {
                Result = houseEntityObject
            };
        }
    }
}