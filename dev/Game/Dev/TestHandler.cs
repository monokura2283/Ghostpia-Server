using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using dev.Game.Notification;
using dev.Server.StorageTable;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Map;
using Uholumin.Ghostmon.Pet;
using Uholumin.Ghostmon.Travel;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Dev;

public class TestHandler
{
    private const string TestFunctionName = "TestTable";
    private const string TestMapDataLoader = "TestMapLoader";
    private const string TestLoadPets = "TestLoadPets";
    private const string SendGlobalMail = "SendGlobalMail";

    #region Send Global Mail Trigger

    [FunctionName(SendGlobalMail)]
    public static async Task<dynamic> SendGlobalMailTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log, ExecutionContext executionContext)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        await NotificationModule.SendNotificationAsync(new GhsNotificationObject()
        {
            Id = Guid.NewGuid().ToString(),
            Title = "Welcome to Ghostmon!",
            Message = $"Welcome message {DateTime.UtcNow}",
            Rewards = new BundledRewardDataObject()
            {
                CurrencyPacks = new List<CurrencyPackObject>()
                {
                    new CurrencyPackObject()
                    {
                        CurrencyType = EGameFabResType.GhostCoin,
                        Amount = 100
                    }
                }
            },
            ContainsReward = false
        }, string.Empty);


        return new OkResult();
    }

    #endregion


    [FunctionName(TestMapDataLoader)]
    public static async Task<dynamic> TestLoadMapTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log, ExecutionContext executionContext)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());
        var definedSubRoute = MapLoader.GetDefinedSubRoute("100014", log);
        return definedSubRoute.PathsList.Count;
    }

    [FunctionName(TestLoadPets)]
    public static async Task<dynamic> TestTestLoadPetsTrigger(
        [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        HttpRequest req,
        ILogger log, ExecutionContext executionContext)
    {
        var context =
            JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
                await req.ReadAsStringAsync());


        // PetModule.LockWalletPetsAsync()

        return new OkResult();
    }


    #region old

    // var request = context.GetRequest<AzfProfileIdRequest>();
    // var playFabId = request.ProfileId;
    // // var request = context.GetRequest<AzfProfileIdRequest>();
    // var profileId = request.ProfileId;
    // await NotificationModule.SendNotificationAsync(new GhsNotificationObject()
    // {
    //     Id = Guid.NewGuid().ToString(),
    //     Title = "This is only a test notification",
    //     Message = $"Test message{DateTime.UtcNow}",
    //     Rewards = null,
    //     ContainsReward = false
    // }, profileId);
    // // var tables = new cfg.Tables(ConfigHandler.LoadJson);
    // // log.LogInformation($"Tables Item Data- {tables.TbItem[1].Name}");
    // // read json data file from [ConfigTable/item_tbItem.json]
    // // var path = Path.Combine(executionContext.FunctionAppDirectory, "ConfigTable/item_tbItem.json");
    // // log.LogInformation($"Path - {path}");
    // // // var itemData = await File.ReadAllTextAsync("ConfigTable/item_tbItem.json");
    // // var strData = ReadAndDisplayFilesAsync(path, executionContext);
    // //
    // // log.LogInformation($"{strData.Result}");
    // // var data = await File.ReadAllTextAsync(path);
    // // log.LogInformation($"{data}");
    // // return $"Tables Item Data- {tables.TbItem[1].Name}";
    // var cachedList = new List<PostcardEntityObject>();
    // var allCachedPostcards =
    //     await PlayerDataHandler.GetUserInternalDataByKeys(playFabId, new List<string> { "ToClaimPostcardData" });
    // allCachedPostcards.TryGetValue("ToClaimPostcardData", out var cachedPostcards);
    // log.LogInformation($"Cached Storage {cachedPostcards.Value}");
    // if (cachedPostcards != null)
    // {
    //     cachedList = JsonConvert.DeserializeObject<List<PostcardEntityObject>>(cachedPostcards.Value);
    // }
    //
    // log.LogInformation($"Try write data to table storage {cachedList.Count}");
    // var result = await TableProfileHelper.UpdateProfileDataAsync(request.ProfileId, cachedList, log);
    // return result.Result.Status;

    #endregion

    public static async Task<dynamic> ReadAndDisplayFilesAsync(string fileName,
                                                               Microsoft.Azure.WebJobs.ExecutionContext context)
    {
        char[] buffer;

        using (var sr = new StreamReader(fileName))
        {
            buffer = new Char[(int) sr.BaseStream.Length];
            await sr.ReadAsync(buffer, 0, (int) sr.BaseStream.Length);
        }

        var bufferAsString = new string(buffer);
        return bufferAsString;
        // dynamic bufferAsStringJson = JsonConvert.DeserializeObject(bufferAsString);
        // return bufferAsStringJson;
    }
}