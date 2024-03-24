namespace dev.Utils;

public static class Constants
{
    // setting configuration keys
    public const string PLAYFAB_DEV_SECRET_KEY = "PLAYFAB_DEV_SECRET_KEY";
    public const string PLAYFAB_TITLE_ID = "PLAYFAB_TITLE_ID";
    public const string PLAYFAB_CLOUD_NAME = "PLAYFAB_CLOUD_NAME";
    public const string GAME_CURRENT_STATE_KEY = "PLAYER_CURRENT_GAME_STATE";
    public const string GAME_STATE_KEY = "PLAYER_GAME_STATE";
    public const string GAMES_PLAYED_KEY = "PLAYER_GAMES_PLAYED";
    
    public const string StorageConnectionKey = "AzureWebJobsStorage";
    public const string CosmosTableConnectionKey = "TABLE_CONNECTION_STRING";
    public const string ProfileEntityKey = "title_player_account";
    public const string GroupEntityKey = "group";
    public const string LineageProfileAccountKey = "master_player_account";
    
    public static class TitleKeys
    {
        public const string ProfileTasksTitleKey = "CBSProfileTasks";
        public const string NotificationsDataKey = "CBSNotifications";
        
        public const string FunctionMasterKey = "CBSFunctionsMasterKey";
        public const string FunctionURLKey = "CBSFunctionsURLKey";
        public const string FunctionStorageConnectionStringKey = "CBSStorageConnectionString";
    }
}

