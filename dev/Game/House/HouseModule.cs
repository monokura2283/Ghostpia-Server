using System.Threading.Tasks;
using dev.Entity;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.House
{
    public class HouseModule : BaseFunctionModule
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
            var request = context.Get<AzfuncRequest>();
            var entityProfile = context.CallerEntityProfile;

            var executeResult = await GetHouseClientDataAsync(entityProfile.Entity);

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
            var request = context.Get<AzfUpdateHouseDataRequest>();
            var newHouseData = request.NewHouseEntity;
            var entityProfile = context.CallerEntityProfile;

            var profileEntityData =
                await Profile.GetProfileEntityData<ProfileServerEntityData>(entityProfile.Entity,
                    EntityDataType.ProfileEntityDataKey);

            if (profileEntityData.Error != null)
            {
                return ErrorHandler.ThrowError<AzfGetHouseDataResult>(profileEntityData.Error.NetworkErrorCode,
                    profileEntityData.Error.Message);
            }


            profileEntityData.Result ??= new ProfileServerEntityData();

            profileEntityData.Result.House = new HouseServerEntity()
            {
                Floors = newHouseData.Floors
            };
            var result = await Profile.SetEntityObjectData(entityProfile.Entity,
                EntityDataType.ProfileEntityDataKey, profileEntityData.Result);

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
        /// <returns></returns>
        public static async Task<AzFExecuteResult<HouseEntity>> GetHouseClientDataAsync(
            PlayFab.ProfilesModels.EntityKey entityKey)
        {
            var profileEntityData =
                await Profile.GetProfileEntityData<ProfileServerEntityData>(entityKey,
                    EntityDataType.ProfileEntityDataKey);
            if (profileEntityData.Error != null)
            {
                return ErrorHandler.ThrowError<HouseEntity>(profileEntityData.Error.NetworkErrorCode,
                    profileEntityData.Error.Message);
            }

            HouseEntity houseEntityObject = null;
            var houseData = profileEntityData.Result?.House;
            if (houseData is { Floors: not null })
            {
                houseEntityObject = new HouseEntity()
                {
                    Floors = houseData.Floors
                };
            }

            return new AzFExecuteResult<HouseEntity>()
            {
                Result = houseEntityObject
            };
        }
    }
}