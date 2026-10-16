using BusinessManagement.Modules.Trade.DTOs;

namespace BusinessManagement.Modules.Trade.Services;

public interface IShippingAndContainerService
{
    Task<List<ShippingConsignmentDto>> GetAllConsignmentsAsync(CancellationToken cancellationToken = default);
    Task<ShippingConsignmentDto?> GetConsignmentByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ShippingConsignmentDto> CreateConsignmentAsync(CreateShippingConsignmentRequest request, CancellationToken cancellationToken = default);
    Task<ShippingConsignmentDto> MarkDepartedAsync(Guid id, UpdateConsignmentDepartureRequest request, CancellationToken cancellationToken = default);
    Task<ShippingConsignmentDto> MarkArrivedAsync(Guid id, UpdateConsignmentArrivalRequest request, CancellationToken cancellationToken = default);
    Task<ShippingConsignmentDto> MarkDeliveredAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ShippingContainerDto> AddContainerAsync(Guid consignmentId, AddContainerRequest request, CancellationToken cancellationToken = default);
    Task<ShippingContainerDto> UpdateContainerStatusAsync(Guid containerId, UpdateContainerStatusRequest request, CancellationToken cancellationToken = default);
}
