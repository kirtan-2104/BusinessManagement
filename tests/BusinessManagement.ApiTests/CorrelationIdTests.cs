using System.Net;
using BusinessManagement.Api.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace BusinessManagement.ApiTests;

public class CorrelationIdTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public CorrelationIdTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Request_WhenNoCorrelationIdSupplied_ShouldGenerateAndReturnCorrelationIdHeader()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains(CorrelationIdMiddleware.CorrelationIdHeader).Should().BeTrue();
        var headerValue = response.Headers.GetValues(CorrelationIdMiddleware.CorrelationIdHeader).FirstOrDefault();
        headerValue.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Request_WhenCorrelationIdSupplied_ShouldEchoSameCorrelationIdHeader()
    {
        // Arrange
        const string customId = "test-correlation-123456";
        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add(CorrelationIdMiddleware.CorrelationIdHeader, customId);

        // Act
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains(CorrelationIdMiddleware.CorrelationIdHeader).Should().BeTrue();
        var headerValue = response.Headers.GetValues(CorrelationIdMiddleware.CorrelationIdHeader).FirstOrDefault();
        headerValue.Should().Be(customId);
    }
}
