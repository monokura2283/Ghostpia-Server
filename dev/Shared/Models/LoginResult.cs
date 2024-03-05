

namespace Uholumin.Models
{
    public class LoginResult : BaseAuthResult
    {
        public bool IsNewUser;
        public PlayFab.ClientModels.LoginResult Result;
        // public BaseCredential Credential;
        // public GetCatalogItemsResult ItemsResult;
        // public Dictionary<string, string> ItemsCategoryData;
    }
}