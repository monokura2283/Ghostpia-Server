using System;
using System.Collections.Generic;
using Azure.Data.Tables;
using dev.Server.StorageTable;
using Newtonsoft.Json;

namespace Uholumin.Models;

public partial class GhsProfileObject
{
    public string ProfileId;
    public string DisplayName;
    public PostcardInfo PostcardInfo;
    public InventoryInfo InventoryInfo;

    /// <summary>
    /// Convert TableEntity to GhsProfileObject 
    /// </summary>
    /// <param name="entity"></param>
    /// <returns></returns>
    public static GhsProfileObject FromTableEntity(TableEntity entity)
    {
        if (entity == null)
        {
            return new GhsProfileObject();
        }

        var profileId = entity.RowKey;
        var displayName = entity.GetString(TableProfileHelper.DisplayNameKey);

        var postRawData = entity.GetString(TableProfileHelper.PostcardDataKey);
        postRawData = string.IsNullOrEmpty(postRawData) ? "{}" : postRawData;
        var postcardInfo = JsonConvert.DeserializeObject<PostcardInfo>(postRawData);

        var profileObject = new GhsProfileObject
        {
            ProfileId = profileId,
            DisplayName = displayName,
            PostcardInfo = postcardInfo
        };

        return profileObject;
    }
}

public class PostcardInfo
{
    public Dictionary<string, PostcardEntityObject> UserPostcards;

    public PostcardInfo()
    {
        UserPostcards = new Dictionary<string, PostcardEntityObject>();
    }

    public PostcardInfo(Dictionary<string, PostcardEntityObject> cards)
    {
        UserPostcards = cards;
    }
}


public class InventoryInfo
{
    public Dictionary<string, InventoryItemObject> UserInventory;

    public InventoryInfo()
    {
        UserInventory = new Dictionary<string, InventoryItemObject>();
    }

    public InventoryInfo(Dictionary<string, InventoryItemObject> items)
    {
        UserInventory = items;
    }
} 