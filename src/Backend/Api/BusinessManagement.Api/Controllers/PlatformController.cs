using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Route("api/v1/[controller]")]
public class PlatformController : ApiController
{
    private readonly IHostEnvironment _env;

    public PlatformController(IHostEnvironment env)
    {
        _env = env;
    }

    /// <summary>
    /// Returns platform metadata, runtime environment, and supported business types.
    /// </summary>
    [HttpGet("info")]
    public ActionResult<ApiResponse<PlatformInfoResponse>> GetInfo()
    {
        var supportedBusinessTypes = Enum.GetValues<BusinessType>()
            .Select(bt => new BusinessTypeDto((int)bt, bt.ToString()))
            .ToList();

        var response = new PlatformInfoResponse(
            PlatformName: "Business Management SaaS Platform",
            Version: "1.0.0-phase1",
            Environment: _env.EnvironmentName,
            SupportedBusinessTypes: supportedBusinessTypes
        );

        return OkResponse(response);
    }
}

public record PlatformInfoResponse(
    string PlatformName,
    string Version,
    string Environment,
    IReadOnlyList<BusinessTypeDto> SupportedBusinessTypes
);

public record BusinessTypeDto(int Id, string Name);
