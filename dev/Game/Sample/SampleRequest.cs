namespace Uholumin.Ghostmon
{
    public class SampleRequest
    {
        // [FunctionName(AFunctions.LoginAuthMethod)]
        // public static async Task<dynamic> LoginWithDevice(
        //     [HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)]
        //     HttpRequest req,
        //     ILogger log)
        // {
        //     var context =
        //         JsonConvert.DeserializeObject<FunctionExecutionContext<dynamic>>(
        //             await req.ReadAsStringAsync());
        //     var request = context.Get<AzFLoginWithDeviceRequest>();
        //
        //     var loginResult = await PFabServerApi.LoginWithServerCustomIdAsync(new LoginWithServerCustomIdRequest()
        //     {
        //         CreateAccount = request.CreateAccount,
        //         ServerCustomId = request.CustomId,
        //         InfoRequestParameters = new GetPlayerCombinedInfoRequestParams()
        //         {
        //             GetPlayerProfile = true,
        //             GetCharacterInventories = true,
        //             GetUserInventory = true
        //         }
        //     });
        //
//     if (loginResult.Error != null)
        //     {
        //         return ErrorHandler.ThrowError<AzFErrorResult>(loginResult.Error);
        //     }
        //
        //     // The EntityKey is used to make any kind of calls to the API and is what links every request and response to the user logged in.
        //     var entityKey = loginResult.Result.EntityToken.Entity;
        //     string displayName;
        //     // a new created account
        //     if (loginResult.Result.NewlyCreated || loginResult.Result.InfoResultPayload.PlayerProfile == null)
        //     {
        //         var generatedName = ProfileNameHelper.GenerateNickname();
        //         var nameResult =
        //             await ProfileModule.UpdateUserTitleDisplayNameAsync(request.ProfileId, $"dev-t-{generatedName}");
        //
        //         if (nameResult.Error != null)
        //         {
        //             return ErrorHandler.ThrowError(nameResult.Error);
        //         }
        //
        //         displayName = nameResult.Result.DisplayName;
        //         
        //         // grant the user some items
        //         
        //         var pets = DevHandler.FakeSetPetDataAsync( )
        //         
        //     }
        //     else
        //     {
        //         displayName = loginResult.Result.InfoResultPayload.PlayerProfile.DisplayName;
        //     }
        //
        //     var result = new AzFPostLoginResult()
        //     {
        //         ProfileID = request.ProfileId,
        //         DisplayName = displayName,
        //     };
        //
        //     return result;
        // }
    }
}