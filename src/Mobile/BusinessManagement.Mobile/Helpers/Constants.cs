namespace BusinessManagement.Mobile.Helpers;

public static class Constants
{
#if ANDROID
    public const string DefaultBaseApiUrl = "http://10.0.2.2:5000";
#else
    public const string DefaultBaseApiUrl = "http://localhost:5000";
#endif

    public const string AccessTokenKey = "auth_access_token";
    public const string RefreshTokenKey = "auth_refresh_token";
    public const string UserProfileKey = "auth_user_profile";
    public const string ApiUrlKey = "app_api_url";
    public const string ActiveBranchIdKey = "app_active_branch_id";
}
