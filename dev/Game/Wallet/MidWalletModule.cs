using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Pet;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Wallet
{
    public class MidWalletModule : MidWalletHandler
    {
        #region trigger

        [FunctionName(AFunctions.SyncWalletPets)]
        public static async Task<dynamic> GetAllWalletTrigger(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req,
            ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                    await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfProfileIdRequest>();

            var entityProfile = context.CallerEntityProfile;
            var entityToken = context.TitleAuthenticationContext.EntityToken;
            var entityKey = entityProfile.Entity;
            var titleId = context.TitleAuthenticationContext.Id;


            // log.LogInformation($"objResult Data Object is null: {objResult.DataObject == null}");
            // log.LogInformation($"objResult Data string is null: {objResult.EscapedDataObject}");
            // log.LogInformation($"profileEntity Data string is null: {profileEntity == null}");

            // write pets data
            var getResult = await PetModule.GetAllPetsFromUser(request.ProfileId, log);

            if (getResult.Error != null)
            {
                return ErrorHandler.ThrowError<AzfWalletPetsResult>(getResult.Error);
            }

            var cachedSyncPets = getResult.Result?.Pets;
            var lookup = new Dictionary<string, PetServerEntity>();
            cachedSyncPets?.ForEach(pet => { lookup[pet.PetTableId] = pet; });


            var petDataTableRows = ConfigHandler.Tables.TbPet.DataList;
            var walletPets = petDataTableRows.Select(tbPet => new PetServerEntity()
            {
                // guid id
                PetGameId = ProfileNameHelper.GenerateNewGuid(),
                PetTableId = tbPet.PetId,
                Exp = 0,
            }).ToList();

            for (var i = 0; i < walletPets.Count; i++)
            {
                if (lookup.ContainsKey(walletPets[i].PetTableId))
                {
                    walletPets[i] = lookup[walletPets[i].PetTableId];
                }
            }


            var executeResult = await PetModule.SetPetPlayerDataAsync(request.ProfileId,
                dataInfoObject: new PetPlayerDataInfo
                {
                    Pets = walletPets
                });

            if (executeResult.Error != null)
            {
                return ErrorHandler.ThrowError<AzfWalletPetsResult>(executeResult.Error);
            }


            log.LogInformation($" Received wallet pets: {walletPets?.Count}");

            var petEntityObjects = new List<PetEntityObject>();

            walletPets?.ForEach(pet => { petEntityObjects.Add(pet.ToClientObject()); });

            var result = new AzfWalletPetsResult()
            {
                ProfileId = request.ProfileId,
                Pets = petEntityObjects
            };
            return result;
        }

        [FunctionName(AFunctions.LookWalletPetToGame)]
        public static async Task<dynamic> LockWalletPetTrigger(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req,
            ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                    await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfLockWalletPetRequest>();

            var entityProfile = context.CallerEntityProfile;
            var entityToken = context.TitleAuthenticationContext.EntityToken;
            var entityKey = entityProfile.Entity;
            var titleId = context.TitleAuthenticationContext.Id;
            
            
        }
    }

    #endregion
}