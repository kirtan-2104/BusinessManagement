using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace BusinessManagement.ApiTests;

public class SecurityHeadersEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public SecurityHeadersEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetEndpoint_ReturnsModernSecurityHeaders()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Should().Contain(h => h.Key == "X-Content-Type-Options" && h.Value.Contains("nosniff"));
        response.Headers.Should().Contain(h => h.Key == "X-Frame-Options" && h.Value.Contains("DENY"));
        response.Headers.Should().Contain(h => h.Key == "X-XSS-Protection" && h.Value.Contains("1; mode=block"));
        response.Headers.Should().Contain(h => h.Key == "Referrer-Policy" && h.Value.Contains("strict-origin-when-cross-origin"));
        response.Headers.Should().Contain(h => h.Key == "Content-Security-Policy" && h.Value.Any(v => v.Contains("default-src 'self'")));
    }

    [Theory]
    [InlineData("/api/v1/sales-orders")]
    [InlineData("/api/v1/sales-invoices")]
    [InlineData("/api/v1/purchase-orders")]
    [InlineData("/api/v1/purchase-bills")]
    [InlineData("/api/v1/audit")]
    [InlineData("/api/v1/notifications")]
    [InlineData("/api/v1/finance/accounts")]
    [InlineData("/api/v1/tax/rates")]
    public async Task ProtectedEndpoints_WhenUnauthenticated_Return401Unauthorized(string endpoint)
    {
        // Act
        var response = await _client.GetAsync(endpoint);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
