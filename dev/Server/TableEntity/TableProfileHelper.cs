using System.Collections.Generic;
using System.Threading.Tasks;
using Azure.Data.Tables;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon;
using Uholumin.Models;

namespace dev.Server.StorageTable;

public class TableProfileHelper
{
    // table info
    private static readonly string ProfileTableID = "GhostmonProfileTable";

    private static readonly string ProfilePartitionKey = "GHMProfile";

    // profile keys
    public static readonly string DisplayNameKey = "DisplayName";
    private static readonly string RowKey = "RowKey";

    private static readonly string LevelKey = "CurrentLevel";
    private static readonly string ExpirienceKey = "Experience";
    private static readonly string AvatarUrlKey = "AvatarUrl";
    private static readonly string AvatarIDKey = "AvatarID";
    private static readonly string LastOnlineKey = "LastOnline";
    private static readonly string ProfileDataKey = "ProfileData";

    // postcard
    public static readonly string PostcardDataKey = "PostcardData";


    public static async Task<AzfExecuteResult<GhsProfileObject>> GetProfileDetailAsync(string profileId, ILogger logger)
    {
        logger.LogInformation($" to get profile detail: {profileId}");
        var entityResult = await CosmosTable.GetEntityAsync(ProfileTableID, ProfilePartitionKey, profileId, GetKeys());
        if (entityResult.Error != null)
        {
            return ErrorHandler.ThrowError<GhsProfileObject>(entityResult.Error);
        }

        var entity = entityResult.Result;
        var ghsProfileObject = GhsProfileObject.FromTableEntity(entity);

        // var loadClan = constraints.LoadClan;
        // if (loadClan)
        // {
        //     var clanID = profileEntity.ClanID;
        //     if (!string.IsNullOrEmpty(clanID))
        //     {
        //         var clanEntityResult = await TableClanAssistant.GetClanDetailAsync(clanID, CBSClanConstraints.Full());
        //         if (clanEntityResult.Error != null)
        //         {
        //             return ErrorHandler.ThrowError<GhsProfileObject>(clanEntityResult.Error);
        //         }
        //
        //         var clanEntity = clanEntityResult.Result;
        //         profileEntity.ClanEntity = clanEntity;
        //     }
        // }

        return new AzfExecuteResult<GhsProfileObject>
        {
            Result = ghsProfileObject
        };
    }

    public static async Task<AzfExecuteResult<Azure.Response>> UpdateProfileDataAsync(string profileId,
        List<PostcardEntityObject> cards, ILogger log)
    {
        var profileObject = await GetProfileDetailAsync(profileId, log);
        if (profileObject.Error != null)
        {
            profileObject.Result = new GhsProfileObject();
            profileObject.Result.PostcardInfo = new PostcardInfo();
        }

        // update postcards data
        var profile = profileObject.Result;
        var postcards = profile.PostcardInfo.UserPostcards;
        postcards ??= new Dictionary<string, PostcardEntityObject>();
        // insert new postcards
        for (int i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            postcards[card.PostcardGameId] = card;
        }

        log.LogInformation($"to write postcard count: {postcards.Count} ");
        // convert to raw data - new
        var postcardInfo = new PostcardInfo(postcards);
        var dataRaw = JsonConvert.SerializeObject(postcardInfo);
        // write data to profile table
        var profileEntity = CreateTableEntity(profileId);
        profileEntity[PostcardDataKey] = dataRaw;
        // insert to table
        var updateResult = await CosmosTable.UpsertEntityAsync(ProfileTableID, profileEntity);
        if (updateResult.Error != null)
        {
            return ErrorHandler.ThrowError<Azure.Response>(updateResult.Error);
        }

        return new AzfExecuteResult<Azure.Response>
        {
            Result = updateResult.Result
        };
    }

    /// <summary>
    ///  new profile entity
    /// </summary>
    /// <param name="profileId"></param>
    /// <returns></returns>
    private static TableEntity CreateTableEntity(string profileId)
    {
        var entity = new TableEntity
        {
            RowKey = profileId,
            PartitionKey = ProfilePartitionKey
        };
        return entity;
    }

    private static string[] GetKeys()
    {
        return new[]
        {
            DisplayNameKey,
            RowKey,
            PostcardDataKey
        };
    }
}