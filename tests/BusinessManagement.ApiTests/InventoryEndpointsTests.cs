using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace BusinessManagement.ApiTests;

public class InventoryEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public InventoryEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Theory]
    [InlineData("/api/v1/inventory/stock")]
    [InlineData("/api/v1/inventory/movements")]
    [InlineData("/api/v1/inventory/ledger?warehouseId=00000000-0000-0000-0000-000000000001&productId=00000000-0000-0000-0000-000000000002")]
    [InlineData("/api/v1/inventory/reconciliation")]
    [InlineData("/api/v1/inventory/transfers")]
    [InlineData("/api/v1/inventory/adjustments")]
    public async Task InventoryEndpoints_WithoutAuthToken_Return401Unauthorized(string endpoint)
    {
        var response = await _client.GetAsync(endpoint);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
