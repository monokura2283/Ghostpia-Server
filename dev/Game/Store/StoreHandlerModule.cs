using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using dev.Server.StorageTable;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using UhoLumin.Core.Shared.FluentExtension.CSharp;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.Store
{
    public class StoreHandlerModule : BaseAzureModule
    {
        #region Trigger

        [FunctionName(AFunctions.GetAllStoresMethod)]
        public static async Task<dynamic> GetAllStoresTrigger(
            [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
            HttpRequest req, ILogger log)
        {
            var context =
                JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(await req.ReadAsStringAsync());
            var request = context.GetRequest<AzfGetStoresRequest>();
            var profileId = request.ProfileId;
            var storeResult = await GetStoresAsync(profileId, log);
            if (storeResult.Error != null)
            {
                return ErrorHandler.ThrowError(storeResult.Error);
            }

            return storeResult.Result;
        }

        #endregion

        public static async Task<AzfExecuteResult<GhsStoresResult>> GetStoresAsync(string profileId, ILogger log)
        {
            var profileResult = await TableProfileHelper.GetProfileDetailAsync(profileId, log);
            if (profileResult.Error != null)
            {
                return ErrorHandler.ThrowError<GhsStoresResult>(profileResult.Error);
            }

            var profileDetail = profileResult.Result;
            // get stores
            var storeDatas = ConfigHandler.Tables.TbStore.DataList;
            var storeIDs = storeDatas.Select(x => x.StoreId).ToList();

            var taskList = new List<Task<AzfExecuteResult<StoreObject>>>();
            var stores = new List<StoreObject>();
            // generate store data with user profile limits
            foreach (var id in storeIDs)
            {
                var storeTask = GetStoreWithProfileLimitsAsync(profileDetail, id, log);
                taskList.Add(storeTask);
            }

            if (taskList.Count > 0)
            {
                var storeResult = await Task.WhenAll(taskList);
                stores = storeResult.Where(x => x.Error == null).Select(x => x.Result).ToList();
            }

            return new AzfExecuteResult<GhsStoresResult>()
            {
                Result = new GhsStoresResult
                {
                    Stores = stores
                }
            };
        }

        private static async Task<AzfExecuteResult<StoreObject>> GetStoreWithProfileLimitsAsync(
            GhsProfileObject profileDetail,
            int storeId, ILogger log)
        {
            var profileId = profileDetail.ProfileId;
            var requestDate = ServerTimeUtc;
            // get store data -> also check if store enabled under conditions
            var storeBaseInfo = await GetStoreTitleWithProfileLimitsAsync(profileDetail, storeId, requestDate);
            if (storeBaseInfo.Error != null)
            {
                return ErrorHandler.ThrowError<StoreObject>(storeBaseInfo.Error);
            }

            var ghsStore = storeBaseInfo.Result;

            return new AzfExecuteResult<StoreObject>()
            {
                Result = ghsStore
            };
        }

        private static async Task<AzfExecuteResult<StoreObject>> GetStoreTitleWithProfileLimitsAsync(
            GhsProfileObject profileDetail, int storeId, DateTime requestDate)
        {
            var storeItemTable = ConfigHandler.Tables.TbStoreItem;
            var storeTable = ConfigHandler.Tables.TbStore;
            if (!storeTable.DataMap.ContainsKey(storeId))
            {
                return ErrorHandler.StoreNotFound<StoreObject>();
            }

            var store = storeTable[storeId];
            var storeTitle = store.StoreType == 0 ? "Normal" : "Special";

            // check if the store is enabled

            // check if has the level limits


            // 2. if valid -> assign store items
            var storeItemObjects = new List<StoreItemObject>();
            for (int i = 0; i < store.Items.Count; i++)
            {
                var item = store.Items[i];
                if (item.IsNullOrEmpty()) continue;
                var itemId = int.Parse(item);
                // if get store item data 
                if (storeItemTable.DataMap.TryGetValue(itemId, out var storeItemData))
                {
                    var newObject = StoreItemObject.Build(storeItemData);
                    if (newObject != null)
                    {
                        newObject.StoreId = storeId.ToString();
                        storeItemObjects.Add(newObject);
                    }
                }
            }

            return new AzfExecuteResult<StoreObject>()
            {
                Result = new StoreObject()
                {
                    StoreTableId = storeId.ToString(),
                    StoreType = store.StoreType,
                    Items = storeItemObjects
                }
            };
        }
    }
}