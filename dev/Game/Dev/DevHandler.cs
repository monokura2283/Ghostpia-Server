using System.Collections.Generic;
using System.Threading.Tasks;
using dev.ServerModel;
using PlayFab;
using PlayFab.DataModels;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Dev;

public class DevHandler
{
    public static async Task<AzFExecuteResult<PlayFabResult<SetObjectsResponse>>> FakeSetPetDataAsync(
        PlayFab.ProfilesModels.EntityKey entityKey)
    {
        var dataObject = new ProfileEntity()
        {
            Pets = new List<PetEntity>()
            {
                new()
                {
                    PetGameId = "1",
                    PetTableId = "PET10001",
                    CurrentStamina = 100,
                    Abilities = new List<string> { "1", "2" },
                    WalletAddress = "0x123",
                    MaxStamina = 100
                },
                new()
                {
                    PetGameId = "2",
                    PetTableId = "PET10002",
                    CurrentStamina = 100,
                    Abilities = new List<string> { "1", "2" },
                    WalletAddress = "0x123",
                    MaxStamina = 100
                }
            }
        };

        var executeRes = await ProfileModule.SetEntityObjectData(entityKey,
            ProfileConstants.EntityDataType.PetEntityDataKey,
            dataObject);
        return executeRes;
    }
}