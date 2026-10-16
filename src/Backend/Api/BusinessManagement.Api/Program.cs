using System.Text;
using System.Text.Json;
using BusinessManagement.Api.Authorization;
using BusinessManagement.Api.Infrastructure;
using BusinessManagement.Api.Middleware;
using BusinessManagement.Finance.Core;
using BusinessManagement.Finance.Core.Persistence;
using BusinessManagement.Finance.Tax;
using BusinessManagement.Finance.Tax.Persistence;
using BusinessManagement.Modules.Inventory;
using BusinessManagement.Modules.Inventory.Persistence;
using BusinessManagement.Modules.MasterData;
using BusinessManagement.Modules.MasterData.Persistence;
using BusinessManagement.Modules.Payment;
using BusinessManagement.Modules.Payment.Persistence;
using BusinessManagement.Modules.Purchase;
using BusinessManagement.Modules.Purchase.Persistence;
using BusinessManagement.Modules.Sales;
using BusinessManagement.Modules.Sales.Persistence;
using BusinessManagement.Modules.Retail;
using BusinessManagement.Modules.Retail.Persistence;
using BusinessManagement.Modules.Manufacturing;
using BusinessManagement.Modules.Manufacturing.Persistence;
using BusinessManagement.Modules.Services;
using BusinessManagement.Modules.Services.Persistence;
using BusinessManagement.Modules.Restaurant;
using BusinessManagement.Modules.Restaurant.Persistence;
using BusinessManagement.Modules.RealEstate;
using BusinessManagement.Modules.RealEstate.Persistence;
using BusinessManagement.Modules.Logistics;
using BusinessManagement.Modules.Logistics.Persistence;
using BusinessManagement.Modules.Agriculture;
using BusinessManagement.Modules.Agriculture.Persistence;
using BusinessManagement.Modules.Trade;
using BusinessManagement.Modules.Trade.Persistence;
using BusinessManagement.Modules.Payroll;
using BusinessManagement.Modules.Payroll.Persistence;
using BusinessManagement.Modules.AssetManagement;
using BusinessManagement.Modules.AssetManagement.Persistence;
using BusinessManagement.Platform.Audit;
using BusinessManagement.Platform.Audit.Persistence;
using BusinessManagement.Platform.Customization;
using BusinessManagement.Platform.Customization.Persistence;
using BusinessManagement.Platform.Documents;
using BusinessManagement.Platform.Documents.Persistence;
using BusinessManagement.Platform.Identity;
using BusinessManagement.Platform.Identity.Persistence;
using BusinessManagement.Platform.Identity.Services;
using BusinessManagement.Platform.Notifications;
using BusinessManagement.Platform.Notifications.Persistence;
using BusinessManagement.Platform.Ai;
using BusinessManagement.Platform.Subscriptions;
using BusinessManagement.Platform.Subscriptions.Persistence;
using BusinessManagement.Platform.Tenancy;
using BusinessManagement.Platform.Tenancy.Persistence;
using BusinessManagement.Reporting;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Core Context Services
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();

// Database Contexts
var defaultConnectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Server=(localdb)\\mssqllocaldb;Database=BusinessManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=true";

builder.Services.AddDbContext<TenancyDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<AuditDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<MasterDataDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<PurchaseDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<SalesDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<PaymentDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<FinanceDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<TaxDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<CustomizationDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<SubscriptionDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<RetailDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<ManufacturingDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<ServicesDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<RestaurantDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<RealEstateDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<LogisticsDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<AgricultureDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<TradeDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<PayrollDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));
builder.Services.AddDbContext<AssetManagementDbContext>(options =>
    options.UseSqlServer(defaultConnectionString));

// Module & Platform Services
builder.Services.AddIdentityPlatform(builder.Configuration);
builder.Services.AddTenancyPlatform();
builder.Services.AddAuditPlatform(builder.Configuration);
builder.Services.AddCustomizationPlatform();
builder.Services.AddSubscriptionPlatform();
builder.Services.AddAiPlatform();
builder.Services.AddDocumentsPlatform(builder.Configuration);
builder.Services.AddNotificationsPlatform(builder.Configuration);
builder.Services.AddMasterDataServices();
builder.Services.AddTaxServices();
builder.Services.AddInventoryServices();
builder.Services.AddPurchaseServices();
builder.Services.AddSalesServices();
builder.Services.AddPaymentServices();
builder.Services.AddFinanceCore();
builder.Services.AddReportingServices();
builder.Services.AddRetailServices();
builder.Services.AddManufacturingServices();
builder.Services.AddProfessionalServices();
builder.Services.AddRestaurantModule();
builder.Services.AddRealEstateModule();
builder.Services.AddLogisticsModule();
builder.Services.AddAgricultureModule();
builder.Services.AddTradeModule();
builder.Services.AddPayrollModule();
builder.Services.AddAssetManagementModule();

// JWT Authentication Configuration
var jwtOptions = new JwtOptions();
builder.Configuration.GetSection(JwtOptions.SectionName).Bind(jwtOptions);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidateAudience = true,
        ValidAudience = jwtOptions.Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1)
    };
});

// Permission-Based Authorization
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionAuthorizationPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

// Controllers & JSON configuration
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });

// Health Checks
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
    .AddCheck("ready", () => HealthCheckResult.Healthy(), tags: ["ready"]);

// OpenAPI Documentation
builder.Services.AddOpenApi();

// CORS configuration for local development and Web/Mobile clients
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy.WithOrigins(
                "http://localhost:4200", // Angular web default
                "https://localhost:4200",
                "http://localhost:5000",
                "https://localhost:5001"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithExposedHeaders(CorrelationIdMiddleware.CorrelationIdHeader);
    });
});

var app = builder.Build();

// 1. Correlation ID
app.UseMiddleware<CorrelationIdMiddleware>();

// 2. Security Headers (HSTS, CSP, Frame Options, Sniffing prevention)
app.UseMiddleware<SecurityHeadersMiddleware>();

// 3. Global Exception Handling
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

// 3. OpenAPI / Swagger Documentation
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("CorsPolicy");

// 4. Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// 4. Health Checks
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("live"),
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            check = "liveness",
            timestamp = DateTime.UtcNow
        });
        await context.Response.WriteAsync(result);
    }
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            check = "readiness",
            timestamp = DateTime.UtcNow,
            entries = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                duration = e.Value.Duration.TotalMilliseconds
            })
        });
        await context.Response.WriteAsync(result);
    }
});

// 5. Route Controllers
app.MapControllers();

// 6. Automatic Database Migration & Seeding (if enabled in Staging/Production)
if (app.Configuration.GetValue<bool>("Database:AutoMigrate", false))
{
    await DatabaseInitializer.InitializeDatabaseAsync(app.Services, app.Logger);
}

app.Run();

// Required for WebApplicationFactory in integration/API tests
public partial class Program { }
