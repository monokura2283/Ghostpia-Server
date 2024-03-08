using System.Linq;
using System.Threading.Tasks;
using PlayFab.ServerModels;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public partial class ProfileModule
{
    public static async Task<AzFExecuteResult<GetUserDataResult>> GetProfileDataAsync(string profileId, string[] keys)
    {
        var request = new GetUserDataRequest
        {
            PlayFabId = profileId,
            Keys = keys.ToList()
        };
        var getResult = await InternalTitleServer.PFabServerApi.GetUserDataAsync(request);
        if (getResult.Error != null)
        {
            return ErrorHandler.ThrowError<GetUserDataResult>(getResult.Error);
        }

        return new AzFExecuteResult<GetUserDataResult>
        {
            Result = getResult.Result
        };
    }
}