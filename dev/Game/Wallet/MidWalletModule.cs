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

            #region simulation wallet data

            // ---- simulation wallet data

            var petDataTableRows = ConfigHandler.Tables.TbPet.DataList;
            var walletPets = petDataTableRows.Select(tbPet => new WalletPetEntity()
            {
                // guid id
                PetWalletId = tbPet.PetId,
                PetTableId = tbPet.PetId,
                IsLockedInGame = false
            }).ToList();
            
            #endregion

            var getResult = await PetModule.GetWalletPetsDataFromUser(request.ProfileId, log);

            if (getResult.Error != null)
            {
                return ErrorHandler.ThrowError<AzfWalletPetsResult>(getResult.Error);
            }

            var cachedSyncPets = getResult.Result?.WalletPets;
            var lookup = cachedSyncPets?.ToDictionary(k => k.PetWalletId, v => v);

            if (lookup is { Count: > 0 })
            {
                for (var i = 0; i < walletPets.Count; i++)
                {
                    if (lookup.ContainsKey(walletPets[i].PetWalletId))
                    {
                        walletPets[i] = lookup[walletPets[i].PetWalletId];
                    }
                }
            }

            getResult.Result ??= new WalletPetDataInfo();
            getResult.Result.WalletPets = walletPets;

            // cache data
            var executeResult =
                await PetModule.SetWalletPetsAsync(request.ProfileId, new WalletPetDataInfo(walletPets), log);

            if (executeResult.Error != null)
            {
                return ErrorHandler.ThrowError<AzfWalletPetsResult>(executeResult.Error);
            }

            log.LogInformation($" Received wallet pets: {walletPets?.Count}");


            var result = new AzfWalletPetsResult()
            {
                ProfileId = request.ProfileId,
                WalletPetDataInfo = getResult.Result
            };

            return result;
        }

    }

    #endregion
}