using System.Threading.Tasks;
using dev.Entity;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.DataModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Dev;

public class DevHandler
{
    #region dev triggers

    [FunctionName(AFunctions.GmGrantPetMethod)]
    public static async Task<dynamic> SetPetDataTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.Get<AzfGmSetPetDataRequest>();
        var entityProfile = context.CallerEntityProfile;
        if (request.PetEntityObjects == null)
        {
            return ErrorHandler.ThrowError<GameNetworkError>(NetworkErrorCode.RequestDataInValid);
        }

        var serverEntities = request.PetEntityObjects.ConvertAll(a => a.ToServerEntity());
        var petEntityData = new PetEntityData()
        {
            Pets = serverEntities
        };

        await FakeSetPetDataAsync(entityProfile.Entity, petEntityData);
        return new AzfEmptyResult();
    }
    
    
    

    #endregion

    public static async Task<AzFExecuteResult<PlayFabResult<SetObjectsResponse>>> FakeSetPetDataAsync(
        PlayFab.ProfilesModels.EntityKey entityKey, PetEntityData dataObject)
    {
        var executeRes = await Profile.SetEntityObjectData(entityKey, EntityDataType.PetEntityDataKey,
            dataObject);
        return executeRes;
    }
}