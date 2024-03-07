using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Uholumin.Ghostmon.Utils;
using Uholumin.Models;

namespace Uholumin.Ghostmon;

public static class StatisticModule
{
    // [FunctionName(AFunctions.GetProfileStatistic)]
    // public static async Task<dynamic> GetProfileStatistic(FunctionExecutionContext<dynamic> context)
    // {
    //     var request = context.Get<GetProfileStatisticRequest>();
    //     var result = new GetProfileStatisticResult();
    //     var profile = await ProfileModule.GetProfile(request.ProfileID);
    //     if (profile == null)
    //     {
    //         result.Error = new UlmError
    //         {
    //             Code = "ProfileNotFound",
    //             Message = "Profile not found"
    //         };
    //         return result;
    //     }
    //     result.ProfileID = profile.ProfileID;
    //     result.Statistic = profile.Statistic;
    //     return result;
    // }
}