using BusinessManagement.Modules.RealEstate.DTOs;
using BusinessManagement.Modules.RealEstate.Entities;
using BusinessManagement.Modules.RealEstate.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.RealEstate.Services;

public class PropertyService : IPropertyService
{
    private readonly RealEstateDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public PropertyService(RealEstateDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<List<PropertyDto>> GetPropertiesAsync(PropertyType? type = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Properties
            .Include(p => p.Units)
            .AsNoTracking();

        if (type.HasValue)
        {
            query = query.Where(p => p.Type == type.Value);
        }

        var properties = await query.OrderBy(p => p.Name).ToListAsync(cancellationToken);
        return properties.Select(MapToDto).ToList();
    }

    public async Task<PropertyDto> GetPropertyByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var property = await _dbContext.Properties
            .Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Property with ID {id} was not found.");

        return MapToDto(property);
    }

    public async Task<PropertyDto> CreatePropertyAsync(CreatePropertyRequest request, CancellationToken cancellationToken = default)
    {
        var property = new Property(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.PropertyCode,
            request.Name,
            request.Type,
            request.Address,
            request.City,
            request.State,
            request.PostalCode,
            request.Country,
            request.TotalAreaSqFt,
            request.Notes
        );

        if (request.Units != null && request.Units.Any())
        {
            foreach (var u in request.Units)
            {
                var unit = property.AddUnit(
                    u.UnitNumber,
                    u.FloorNumber,
                    u.UnitType,
                    u.AreaSqFt,
                    u.BaseRentAmount,
                    u.Notes
                );
                _dbContext.PropertyUnits.Add(unit);
            }
        }

        _dbContext.Properties.Add(property);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(property);
    }

    public async Task<PropertyDto> UpdatePropertyAsync(Guid id, UpdatePropertyRequest request, CancellationToken cancellationToken = default)
    {
        var property = await _dbContext.Properties
            .Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Property with ID {id} was not found.");

        property.UpdateDetails(
            request.Name,
            request.Type,
            request.Address,
            request.City,
            request.State,
            request.PostalCode,
            request.Country,
            request.TotalAreaSqFt,
            request.Notes
        );

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapToDto(property);
    }

    public async Task<PropertyUnitDto> AddUnitAsync(Guid propertyId, CreatePropertyUnitRequest request, CancellationToken cancellationToken = default)
    {
        var property = await _dbContext.Properties
            .Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == propertyId, cancellationToken)
            ?? throw new NotFoundException($"Property with ID {propertyId} was not found.");

        var unit = property.AddUnit(
            request.UnitNumber,
            request.FloorNumber,
            request.UnitType,
            request.AreaSqFt,
            request.BaseRentAmount,
            request.Notes
        );

        _dbContext.PropertyUnits.Add(unit);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapUnitToDto(unit);
    }

    public async Task<PropertyUnitDto> UpdateUnitAsync(Guid propertyId, Guid unitId, UpdatePropertyUnitRequest request, CancellationToken cancellationToken = default)
    {
        var unit = await _dbContext.PropertyUnits.FirstOrDefaultAsync(u => u.Id == unitId && u.PropertyId == propertyId, cancellationToken)
            ?? throw new NotFoundException($"Unit with ID {unitId} was not found in property {propertyId}.");

        unit.UpdateDetails(
            request.UnitNumber,
            request.FloorNumber,
            request.UnitType,
            request.AreaSqFt,
            request.BaseRentAmount,
            request.Notes
        );

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapUnitToDto(unit);
    }

    public async Task DeleteUnitAsync(Guid propertyId, Guid unitId, CancellationToken cancellationToken = default)
    {
        var property = await _dbContext.Properties
            .Include(p => p.Units)
            .FirstOrDefaultAsync(p => p.Id == propertyId, cancellationToken)
            ?? throw new NotFoundException($"Property with ID {propertyId} was not found.");

        var unit = property.Units.FirstOrDefault(u => u.Id == unitId);
        if (unit != null)
        {
            if (unit.Status == UnitStatus.Occupied)
            {
                throw new InvalidOperationException("Cannot delete an occupied unit with active lease.");
            }
            property.RemoveUnit(unitId);
            _dbContext.PropertyUnits.Remove(unit);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static PropertyDto MapToDto(Property p)
    {
        return new PropertyDto(
            p.Id,
            p.PropertyCode,
            p.Name,
            p.Type,
            p.Address,
            p.City,
            p.State,
            p.PostalCode,
            p.Country,
            p.TotalAreaSqFt,
            p.TotalUnits,
            p.OccupiedUnits,
            p.OccupancyRatePercentage,
            p.Notes,
            p.Units.Select(MapUnitToDto).ToList()
        );
    }

    private static PropertyUnitDto MapUnitToDto(PropertyUnit u)
    {
        return new PropertyUnitDto(
            u.Id,
            u.PropertyId,
            u.UnitNumber,
            u.FloorNumber,
            u.UnitType,
            u.AreaSqFt,
            u.BaseRentAmount,
            u.Status,
            u.CurrentTenantPartyId,
            u.CurrentTenantName,
            u.CurrentLeaseId,
            u.Notes
        );
    }
}
