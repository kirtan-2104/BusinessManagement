using Microsoft.AspNetCore.Authorization;

namespace BusinessManagement.Api.Authorization;

public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        // Check if user has the specific permission claim (case-insensitive)
        var hasPermission = context.User.FindAll("permission")
            .Any(c => string.Equals(c.Value, requirement.Permission, StringComparison.OrdinalIgnoreCase));

        // Fallback: TenantAdmin / SuperAdmin role bypass
        if (!hasPermission)
        {
            hasPermission = context.User.FindAll("role")
                .Concat(context.User.FindAll(System.Security.Claims.ClaimTypes.Role))
                .Any(c => string.Equals(c.Value, "TenantAdmin", StringComparison.OrdinalIgnoreCase)
                       || string.Equals(c.Value, "SuperAdmin", StringComparison.OrdinalIgnoreCase));
        }

        if (hasPermission)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
