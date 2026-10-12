using BusinessManagement.Platform.Identity.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BusinessManagement.Platform.Identity;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityPlatform(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        var jwtOptions = new JwtOptions
        {
            SecretKey = jwtSection["SecretKey"] ?? "YourSuperSecretKeyWithAtLeast32BytesLengthForSecurity123!",
            Issuer = jwtSection["Issuer"] ?? "BusinessManagementSaaS",
            Audience = jwtSection["Audience"] ?? "BusinessManagementClients",
            AccessTokenExpirationMinutes = int.TryParse(jwtSection["AccessTokenExpirationMinutes"], out var exp) ? exp : 60,
            RefreshTokenExpirationDays = int.TryParse(jwtSection["RefreshTokenExpirationDays"], out var refExp) ? refExp : 7
        };
        services.AddSingleton(jwtOptions);

        services.AddScoped<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserManagementService, UserManagementService>();
        services.AddScoped<IRoleManagementService, RoleManagementService>();
        services.AddScoped<ITenantOnboardingService, TenantOnboardingService>();

        return services;
    }
}
