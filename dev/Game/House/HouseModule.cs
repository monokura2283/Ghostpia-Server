using System.Threading.Tasks;
using dev.Entity;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon.House
{
    public class HouseModule : BaseFunctionModule
    {
        #region trigger

        [FunctionName(AFunctions.GetHouseDataMethod)]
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
            var profileEntityData = await Profile.GetProfileEntityData<ProfileServerEntityData>(entityProfile.Entity,
                ProfileConstants.EntityDataType.ProfileEntityDataKey);
            if (profileEntityData.Error != null)
            {
                return ErrorHandler.ThrowError<AzfAllUserPetsResult>(profileEntityData.Error.NetworkErrorCode,
                    profileEntityData.Error.Message);
            }

            var houseData = profileEntityData.Result.House;


            var result = new AzfGetHouseDataResult()
            {
                ProfileId = request.ProfileId,
                House = new HouseEntity()
                {
                    Floors = houseData?.Floors
                }
            };

            return result;
        }

        #endregion
    }
}