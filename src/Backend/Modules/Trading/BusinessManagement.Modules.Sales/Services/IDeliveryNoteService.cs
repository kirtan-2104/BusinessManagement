using BusinessManagement.Modules.Sales.DTOs;
using BusinessManagement.Modules.Sales.Entities;

namespace BusinessManagement.Modules.Sales.Services;

public interface IDeliveryNoteService
{
    Task<DeliveryNoteDto> CreateDeliveryNoteAsync(CreateDeliveryNoteDto dto, CancellationToken ct = default);
    Task<DeliveryNoteDto> DispatchDeliveryNoteAsync(Guid id, CancellationToken ct = default);
    Task<DeliveryNoteDto> CancelDeliveryNoteAsync(Guid id, CancellationToken ct = default);
    Task<DeliveryNoteDto> GetDeliveryNoteByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<DeliveryNoteDto>> GetDeliveryNotesAsync(Guid? customerId = null, Guid? warehouseId = null, DeliveryStatus? status = null, CancellationToken ct = default);
}
