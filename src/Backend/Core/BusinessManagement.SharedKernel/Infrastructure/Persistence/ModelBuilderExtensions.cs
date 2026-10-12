using System.Linq.Expressions;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace BusinessManagement.SharedKernel.Infrastructure.Persistence;

/// <summary>
/// ModelBuilder extensions to configure multi-tenant global query filters,
/// soft-delete query filters, decimal precisions, and tenant-aware indexes automatically.
/// </summary>
public static class ModelBuilderExtensions
{
    /// <summary>
    /// Applies global query filters for multi-tenancy and soft delete.
    /// Safely combines filters if an entity implements both interfaces.
    /// </summary>
    public static void ApplyGlobalFilters(this ModelBuilder modelBuilder, ITenantContext tenantContext)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (entityType.BaseType != null)
            {
                // Filters are inherited from base types
                continue;
            }

            var clrType = entityType.ClrType;
            var isTenantScoped = typeof(ITenantScopedEntity).IsAssignableFrom(clrType);
            var isSoftDeletable = typeof(ISoftDeletable).IsAssignableFrom(clrType);

            if (!isTenantScoped && !isSoftDeletable)
            {
                continue;
            }

            var parameter = Expression.Parameter(clrType, "e");
            Expression? filterExpression = null;

            if (isTenantScoped)
            {
                // e.TenantId == tenantContext.TenantId
                var tenantIdProperty = Expression.Property(parameter, nameof(ITenantScopedEntity.TenantId));
                var tenantContextExpression = Expression.Constant(tenantContext);
                var currentTenantId = Expression.Property(tenantContextExpression, nameof(ITenantContext.TenantId));
                var tenantFilter = Expression.Equal(tenantIdProperty, currentTenantId);

                filterExpression = tenantFilter;
            }

            if (isSoftDeletable)
            {
                // !e.IsDeleted (or e.IsDeleted == false)
                var isDeletedProperty = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
                var softDeleteFilter = Expression.Equal(isDeletedProperty, Expression.Constant(false));

                filterExpression = filterExpression == null
                    ? softDeleteFilter
                    : Expression.AndAlso(filterExpression, softDeleteFilter);
            }

            if (filterExpression != null)
            {
                var lambda = Expression.Lambda(filterExpression, parameter);
                modelBuilder.Entity(clrType).HasQueryFilter(lambda);
            }
        }
    }

    /// <summary>
    /// Applies default precision standards:
    /// - decimal(18,2) for Money/Currency/Price/Balance amounts
    /// - decimal(18,4) for Quantity/Weight/Rate values
    /// </summary>
    public static void ApplyStandardPrecision(this ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var decimalProperties = entityType.GetProperties()
                .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?));

            foreach (var property in decimalProperties)
            {
                var name = property.Name.ToLowerInvariant();

                if (name.Contains("quantity") || name.Contains("weight") || name.Contains("conversion"))
                {
                    property.SetPrecision(18);
                    property.SetScale(4);
                }
                else
                {
                    // Default monetary precision
                    property.SetPrecision(18);
                    property.SetScale(2);
                }
            }
        }
    }
}
