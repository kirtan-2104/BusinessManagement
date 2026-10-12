using System.Net;
using System.Text.Json;
using BusinessManagement.Api.Controllers;
using BusinessManagement.SharedKernel.Application;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace BusinessManagement.ApiTests;

public class PlatformInfoEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public PlatformInfoEndpointTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetPlatformInfo_WhenCalled_ShouldReturn200AndEnvelopeWithNineBusinessTypes()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/platform/info");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync();
        var json = JsonSerializer.Deserialize<ApiResponse<PlatformInfoResponse>>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        json.Should().NotBeNull();
        json!.Success.Should().BeTrue();
        json.Data.Should().NotBeNull();
        json.Data!.PlatformName.Should().Be("Business Management SaaS Platform");
        json.Data.SupportedBusinessTypes.Should().HaveCount(9);
        json.Data.SupportedBusinessTypes.Select(b => b.Name).Should().Contain(new[]
        {
            "Trading", "Retail", "Manufacturing", "Services", "Restaurant",
            "RealEstate", "Logistics", "Agriculture", "ImportExport"
        });
    }
}
