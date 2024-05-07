using System.Collections.Generic;
using System.Threading.Tasks;
using dev.Entity;
using dev.Utils;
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
            log?.LogInformation($"GetHouseDataTrigger: {entityProfile.Entity.Id} - {entityProfile.Entity.Type}");
            var executeResult = await GetHouseClientDataAsync(entityProfile.Entity, request.ProfileId);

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

            var toWrite = new HouseServerDataInfo()
            {
                Floors = newHouseData.Floors
            };
            var result = await SetHouseDataAsync(request.ProfileId, toWrite);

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
            var result =
                await PlayerDataHandler.GetUserInternalDataByKey<HouseServerDataInfo>(playfabId,
                    PlayerDataConstants.HouseInternalDataKey);

            if (result.Error != null)
            {
                return new AzfExecuteResult<HouseEntityObject>()
                {
                    Result = new HouseEntityObject()
                };
            }

            HouseEntityObject houseEntityObject = null;

            var houseData = result.Result;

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


        /// <summary>
        ///  set house data in player data container 
        /// </summary>
        /// <param name="playFabId"></param>
        /// <param name="data"></param>
        /// <param name="permission"></param>
        /// <returns></returns>
        public static async Task<AzfExecuteResult<UpdateUserDataResult>> SetHouseDataAsync(string playFabId,
            HouseServerDataInfo data,
            UserDataPermission permission = UserDataPermission.Public)
        {
            var taskResult = await PlayerDataHandler.UpdateUserInternalDataAsync(playFabId,
                PlayerDataUtil.CreatePlayerDataObject(PlayerDataConstants.HouseInternalDataKey, data));

            return taskResult.Error != null
                ? ErrorHandler.ThrowError<UpdateUserDataResult>(taskResult.Error)
                : new AzfExecuteResult<UpdateUserDataResult>()
                {
                    Result = taskResult.Result
                };
        }
    }
}