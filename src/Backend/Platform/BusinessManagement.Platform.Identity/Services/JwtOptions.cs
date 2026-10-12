namespace BusinessManagement.Platform.Identity.Services;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string SecretKey { get; set; } = "YourSuperSecretKeyWithAtLeast32BytesLengthForSecurity123!";
    public string Issuer { get; set; } = "BusinessManagementSaaS";
    public string Audience { get; set; } = "BusinessManagementClients";
    public int AccessTokenExpirationMinutes { get; set; } = 60;
    public int RefreshTokenExpirationDays { get; set; } = 7;
}
