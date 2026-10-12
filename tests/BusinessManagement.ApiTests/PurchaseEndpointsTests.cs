using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace BusinessManagement.ApiTests;

public class PurchaseEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public PurchaseEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Theory]
    [InlineData("/api/v1/purchase-orders")]
    [InlineData("/api/v1/goods-receipts")]
    [InlineData("/api/v1/purchase-bills")]
    [InlineData("/api/v1/supplier-payments")]
    public async Task PurchaseEndpoints_WithoutAuthToken_Return401Unauthorized(string endpoint)
    {
        var response = await _client.GetAsync(endpoint);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
