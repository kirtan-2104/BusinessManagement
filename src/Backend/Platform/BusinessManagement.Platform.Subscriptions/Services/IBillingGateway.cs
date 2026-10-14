using BusinessManagement.Platform.Subscriptions.DTOs;
using BusinessManagement.Platform.Subscriptions.Entities;
using BusinessManagement.SharedKernel.Domain;

namespace BusinessManagement.Platform.Subscriptions.Services;

public interface IBillingGateway
{
    Task<Result<string>> CreateCustomerSessionAsync(Guid tenantId, string email, string name, CancellationToken cancellationToken = default);
    Task<Result<string>> ProcessSubscriptionChargeAsync(TenantSubscription subscription, decimal amount, string currency, CancellationToken cancellationToken = default);
}

public class SimulatedBillingGateway : IBillingGateway
{
    public Task<Result<string>> CreateCustomerSessionAsync(Guid tenantId, string email, string name, CancellationToken cancellationToken = default)
    {
        var customerId = $"cus_sim_{tenantId.ToString("N")[..12]}";
        return Task.FromResult(Result<string>.Success(customerId));
    }

    public Task<Result<string>> ProcessSubscriptionChargeAsync(TenantSubscription subscription, decimal amount, string currency, CancellationToken cancellationToken = default)
    {
        var chargeId = $"ch_sim_{Guid.NewGuid().ToString("N")[..16]}";
        return Task.FromResult(Result<string>.Success(chargeId));
    }
}
