using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.ServerModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using PlayFab;
using PlayFab.DataModels;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Pet;

public class PetModule : BaseFunctionModule
{
    private static readonly string ProfileEntityKey = "ProfileEntityKey";

    [FunctionName(AFunctions.GetAllUsersPets)]
    public static async Task<dynamic> PostLoginInitialize(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var request = context.Get<AzFuncRequest>();


        var entityProfile = context.CallerEntityProfile;
        var entityToken = context.TitleAuthenticationContext.EntityToken;
        var entityKey = entityProfile.Entity;
        var titleId = context.TitleAuthenticationContext.Id;

        var api = await GetFabDataAPIAsync();
        var getRequest = new GetObjectsRequest { Entity = new EntityKey { Id = entityKey.Id, Type = entityKey.Type } };
        var objects = await api.GetObjectsAsync(getRequest);

        if (objects.Error != null)
        {
            return ErrorHandler.ThrowError<AzfAllUserPetsResult>(objects.Error);
        }

        var dataObjects = objects.Result.Objects;
        ObjectResult objResult = null;
        dataObjects.TryGetValue(ProfileEntityKey, out objResult);
        log.LogInformation($"objResult is null: {objResult == null}");
        if (objResult == null)
        {
            var apiResult = await api.SetObjectsAsync(
                new SetObjectsRequest
                {
                    Entity = new EntityKey
                    {
                        Id = entityProfile.Entity.Id,
                        Type = entityProfile.Entity.Type
                    },
                    Objects = new List<SetObject>
                    {
                        new SetObject
                        {
                            ObjectName = ProfileEntityKey,
                            DataObject = new ProfileEntity()
                            {
                                Pets = new List<PetEntity>()
                                {
                                    new PetEntity
                                    {
                                        PetGameId = "1",
                                        PetTableId = "PET10001",
                                        CurrentStamina = 100,
                                        Abilities = new List<string> { "1", "2" },
                                        WalletAddress = "0x123",
                                        MaxStamina = 100
                                    },
                                    new PetEntity()
                                    {
                                        PetGameId = "2",
                                        PetTableId = "PET10002",
                                        CurrentStamina = 100,
                                        Abilities = new List<string> { "1", "2" },
                                        WalletAddress = "0x123",
                                        MaxStamina = 100
                                    }
                                }
                            }
                        }
                    }
                });

            objects = await api.GetObjectsAsync(getRequest);
            objects.Result.Objects.TryGetValue(ProfileEntityKey, out objResult);
        }

        log.LogInformation($"objResult Data Object is null: {objResult.DataObject == null}");
        log.LogInformation($"objResult Data string is null: {objResult.EscapedDataObject}");
        var profileEntity = JsonConvert.DeserializeObject<ProfileEntity>(objResult.DataObject.ToString());
        log.LogInformation($"profileEntity Data string is null: {profileEntity == null}");
        var entityResults = profileEntity.Pets.ConvertAll(a => new AzfPetEntityResult()
        {
            PetGameId = a.PetGameId,
            PetTableId = a.PetTableId,
            CurrentStamina = a.CurrentStamina,
            Abilities = a.Abilities
        }).ToList();

        var result = new AzfAllUserPetsResult()
        {
            Pets = entityResults
        };
        return result;
    }


// public static async Task<PetEntity> GetPetsFromUser(string profileId)
// {
//     var entity = await Task.FromResult(new AzFExecuteResult<PetEntity>
//     {
//         Result = new PetEntity
//         {
//             PetGameId = "1",
//             PetTableId = "PET10001",
//             CurrentStamina = 100,
//             Abilities = new List<string> { "1", "2" },
//             WalletAddress = "0x123",
//             MaxStamina = 100
//         }
//     });
//
//     return entity;
// }
}