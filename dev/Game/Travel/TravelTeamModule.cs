using System.Threading.Tasks;
using dev.Entity;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Travel;

public class TravelTeamModule : BaseFunctionModule
{
    #region trigger

    [FunctionName(AFunctions.GetTravelTeamDataMethod)]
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
        var profileEntityData =
            await Profile.GetProfileEntityData<ProfileServerEntityData>(entityProfile.Entity,
                EntityDataType.ProfileEntityDataKey);
        if (profileEntityData.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetTravelTeamResult>(profileEntityData.Error.NetworkErrorCode,
                profileEntityData.Error.Message);
        }

        var travelTeam = profileEntityData.Result.Team;

        var result = new AzfGetTravelTeamResult()
        {
            ProfileId = request.ProfileId,
            TravelTeam = travelTeam
        };

        return result;
    }


    public static async Task<dynamic> UpdateTravelDataTrigger(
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

        profileEntityData.Result.House = new HouseServerEntity()
        {
            Floors = newHouseData.Floors
        };
        var result = await Profile.SetEntityObjectData(entityProfile.Entity,
            EntityDataType.ProfileEntityDataKey, profileEntityData);

        if (result.Error != null)
        {
            return ErrorHandler.ThrowError<AzfGetHouseDataResult>(result.Error.NetworkErrorCode,
                result.Error.Message);
        }

        return result;
    }

    #endregion
}