using System.Reflection;
using BusinessManagement.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace BusinessManagement.IntegrationTests.Security;

public class SecurityAndAuthorizationAuditTests
{
    private static readonly Assembly ApiAssembly = typeof(ApiController).Assembly;

    [Fact]
    public void AllBusinessControllers_MustBeDecoratedWithAuthorizeAttribute()
    {
        // Controllers that are intentionally anonymous or public
        var exemptControllers = new HashSet<string>
        {
            nameof(AuthController),
            nameof(PlatformController)
        };

        var controllerTypes = ApiAssembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .ToList();

        controllerTypes.Should().NotBeEmpty("There must be controllers in the API assembly.");

        var unauthenticatedControllers = controllerTypes
            .Where(t => !exemptControllers.Contains(t.Name))
            .Where(t => !t.IsDefined(typeof(AuthorizeAttribute), inherit: true))
            .Select(t => t.Name)
            .ToList();

        unauthenticatedControllers.Should().BeEmpty(
            "Every business controller must be decorated with [Authorize] to guarantee authentication at the gate.");
    }

    [Fact]
    public void ControllerActions_MustNeverAcceptTenantIdParameterFromClient()
    {
        // Anti-pattern rule: Never allow client to supply TenantId in URL or body.
        var controllerTypes = ApiAssembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .ToList();

        var violatingActions = new List<string>();

        foreach (var controller in controllerTypes)
        {
            var actions = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName && m.IsPublic);

            foreach (var action in actions)
            {
                var parameters = action.GetParameters();
                var hasTenantParam = parameters.Any(p =>
                    string.Equals(p.Name, "tenantId", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(p.Name, "tenant_id", StringComparison.OrdinalIgnoreCase));

                if (hasTenantParam)
                {
                    violatingActions.Add($"{controller.Name}.{action.Name}");
                }
            }
        }

        violatingActions.Should().BeEmpty(
            "No API endpoint may accept a TenantId parameter from the client. Multi-tenancy must be resolved from authenticated claims.");
    }

    [Fact]
    public void Controllers_MustInheritFromApiControllerOrControllerBase()
    {
        var controllerTypes = ApiAssembly.GetTypes()
            .Where(t => t.Name.EndsWith("Controller") && !t.IsAbstract)
            .ToList();

        foreach (var c in controllerTypes)
        {
            typeof(ControllerBase).IsAssignableFrom(c).Should().BeTrue(
                $"{c.Name} should inherit from ControllerBase or ApiController.");
        }
    }
}
