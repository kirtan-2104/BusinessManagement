using BusinessManagement.Modules.Restaurant.DTOs;
using BusinessManagement.Modules.Restaurant.Entities;

namespace BusinessManagement.Modules.Restaurant.Services;

public interface ITableService
{
    Task<List<DiningTableDto>> GetTablesAsync(string? section = null, TableStatus? status = null, CancellationToken cancellationToken = default);
    Task<DiningTableDto> GetTableByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DiningTableDto> CreateTableAsync(CreateTableRequest request, CancellationToken cancellationToken = default);
    Task<DiningTableDto> UpdateTableAsync(Guid id, UpdateTableRequest request, CancellationToken cancellationToken = default);
    Task<DiningTableDto> UpdateTablePositionAsync(Guid id, int x, int y, CancellationToken cancellationToken = default);
    Task<DiningTableDto> OccupyTableAsync(Guid id, Guid orderId, CancellationToken cancellationToken = default);
    Task<DiningTableDto> TransferTableAsync(Guid currentTableId, Guid targetTableId, CancellationToken cancellationToken = default);
    Task<DiningTableDto> VacateTableAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DiningTableDto> MarkCleaningDoneAsync(Guid id, CancellationToken cancellationToken = default);
}
