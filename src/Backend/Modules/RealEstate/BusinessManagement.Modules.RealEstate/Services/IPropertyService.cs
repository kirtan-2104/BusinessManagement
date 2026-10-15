using BusinessManagement.Modules.RealEstate.DTOs;
using BusinessManagement.Modules.RealEstate.Entities;

namespace BusinessManagement.Modules.RealEstate.Services;

public interface IPropertyService
{
    Task<List<PropertyDto>> GetPropertiesAsync(PropertyType? type = null, CancellationToken cancellationToken = default);
    Task<PropertyDto> GetPropertyByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PropertyDto> CreatePropertyAsync(CreatePropertyRequest request, CancellationToken cancellationToken = default);
    Task<PropertyDto> UpdatePropertyAsync(Guid id, UpdatePropertyRequest request, CancellationToken cancellationToken = default);
    Task<PropertyUnitDto> AddUnitAsync(Guid propertyId, CreatePropertyUnitRequest request, CancellationToken cancellationToken = default);
    Task<PropertyUnitDto> UpdateUnitAsync(Guid propertyId, Guid unitId, UpdatePropertyUnitRequest request, CancellationToken cancellationToken = default);
    Task DeleteUnitAsync(Guid propertyId, Guid unitId, CancellationToken cancellationToken = default);
}
