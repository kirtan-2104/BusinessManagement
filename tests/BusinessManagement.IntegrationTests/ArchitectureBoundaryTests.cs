using System.Reflection;
using BusinessManagement.SharedKernel.Domain;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.IntegrationTests;

public class ArchitectureBoundaryTests
{
    private static readonly Assembly SharedKernelAssembly = typeof(Entity<>).Assembly;

    [Fact]
    public void SharedKernel_ShouldNotReferenceAnyOtherBusinessAssemblies()
    {
        // Act
        var referencedAssemblies = SharedKernelAssembly.GetReferencedAssemblies();

        // Assert: SharedKernel must not depend on any application, infrastructure, API, or module projects
        var businessReferences = referencedAssemblies
            .Where(a => a.Name != null && a.Name.StartsWith("BusinessManagement", StringComparison.OrdinalIgnoreCase))
            .ToList();

        businessReferences.Should().BeEmpty(
            "SharedKernel must be completely isolated and not reference any other BusinessManagement project.");
    }

    [Fact]
    public void ValueObjects_InSharedKernel_ShouldInheritFromValueObjectBase()
    {
        // Arrange
        var domainTypes = SharedKernelAssembly.GetTypes()
            .Where(t => t.Namespace != null && t.Namespace.Contains("Domain") && t.IsClass && !t.IsAbstract)
            .ToList();

        // Act & Assert
        var moneyType = domainTypes.FirstOrDefault(t => t.Name == "Money");
        var quantityType = domainTypes.FirstOrDefault(t => t.Name == "Quantity");

        moneyType.Should().NotBeNull();
        typeof(ValueObject).IsAssignableFrom(moneyType).Should().BeTrue();

        quantityType.Should().NotBeNull();
        typeof(ValueObject).IsAssignableFrom(quantityType).Should().BeTrue();
    }

    [Fact]
    public void DomainEvents_InSharedKernel_ShouldInheritFromDomainEventBase()
    {
        // Act
        var domainEventTypes = SharedKernelAssembly.GetTypes()
            .Where(t => t.Namespace != null && t.Namespace.Contains("Domain") && t.Name.EndsWith("DomainEvent"))
            .ToList();

        // Assert
        foreach (var eventType in domainEventTypes)
        {
            typeof(DomainEvent).IsAssignableFrom(eventType).Should().BeTrue();
        }
    }
}
