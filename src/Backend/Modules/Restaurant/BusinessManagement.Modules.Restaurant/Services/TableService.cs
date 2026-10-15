using BusinessManagement.Modules.Restaurant.DTOs;
using BusinessManagement.Modules.Restaurant.Entities;
using BusinessManagement.Modules.Restaurant.Persistence;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Restaurant.Services;

public class TableService : ITableService
{
    private readonly RestaurantDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public TableService(RestaurantDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    public async Task<List<DiningTableDto>> GetTablesAsync(string? section = null, TableStatus? status = null, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.DiningTables.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(section))
        {
            query = query.Where(t => t.SectionName == section);
        }

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        var tables = await query.OrderBy(t => t.SectionName).ThenBy(t => t.TableNumber).ToListAsync(cancellationToken);
        return tables.Select(MapToDto).ToList();
    }

    public async Task<DiningTableDto> GetTableByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var table = await _dbContext.DiningTables.FindAsync(new object[] { id }, cancellationToken)
            ?? throw new NotFoundException($"Dining table with ID {id} was not found.");

        return MapToDto(table);
    }

    public async Task<DiningTableDto> CreateTableAsync(CreateTableRequest request, CancellationToken cancellationToken = default)
    {
        var table = new DiningTable(
            Guid.NewGuid(),
            _tenantContext.TenantId,
            request.SectionName,
            request.TableNumber,
            request.SeatingCapacity,
            request.PositionX,
            request.PositionY,
            request.Notes
        );

        _dbContext.DiningTables.Add(table);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(table);
    }

    public async Task<DiningTableDto> UpdateTableAsync(Guid id, UpdateTableRequest request, CancellationToken cancellationToken = default)
    {
        var table = await _dbContext.DiningTables.FindAsync(new object[] { id }, cancellationToken)
            ?? throw new NotFoundException($"Dining table with ID {id} was not found.");

        table.UpdateDetails(request.SectionName, request.TableNumber, request.SeatingCapacity, request.Notes);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(table);
    }

    public async Task<DiningTableDto> UpdateTablePositionAsync(Guid id, int x, int y, CancellationToken cancellationToken = default)
    {
        var table = await _dbContext.DiningTables.FindAsync(new object[] { id }, cancellationToken)
            ?? throw new NotFoundException($"Dining table with ID {id} was not found.");

        table.UpdatePosition(x, y);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(table);
    }

    public async Task<DiningTableDto> OccupyTableAsync(Guid id, Guid orderId, CancellationToken cancellationToken = default)
    {
        var table = await _dbContext.DiningTables.FindAsync(new object[] { id }, cancellationToken)
            ?? throw new NotFoundException($"Dining table with ID {id} was not found.");

        table.Occupy(orderId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(table);
    }

    public async Task<DiningTableDto> TransferTableAsync(Guid currentTableId, Guid targetTableId, CancellationToken cancellationToken = default)
    {
        var currentTable = await _dbContext.DiningTables.FindAsync(new object[] { currentTableId }, cancellationToken)
            ?? throw new NotFoundException($"Source table with ID {currentTableId} was not found.");

        var targetTable = await _dbContext.DiningTables.FindAsync(new object[] { targetTableId }, cancellationToken)
            ?? throw new NotFoundException($"Target table with ID {targetTableId} was not found.");

        if (currentTable.CurrentOrderId == null)
        {
            throw new InvalidOperationException("Source table does not have an active order to transfer.");
        }

        var orderId = currentTable.CurrentOrderId.Value;
        var order = await _dbContext.RestaurantOrders.FindAsync(new object[] { orderId }, cancellationToken);
        if (order != null)
        {
            order.ChangeTable(targetTable.Id, targetTable.TableNumber);
        }

        targetTable.Occupy(orderId);
        currentTable.Vacate();

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(targetTable);
    }

    public async Task<DiningTableDto> VacateTableAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var table = await _dbContext.DiningTables.FindAsync(new object[] { id }, cancellationToken)
            ?? throw new NotFoundException($"Dining table with ID {id} was not found.");

        table.MarkNeedsCleaning();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(table);
    }

    public async Task<DiningTableDto> MarkCleaningDoneAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var table = await _dbContext.DiningTables.FindAsync(new object[] { id }, cancellationToken)
            ?? throw new NotFoundException($"Dining table with ID {id} was not found.");

        table.Vacate();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(table);
    }

    private static DiningTableDto MapToDto(DiningTable table)
    {
        return new DiningTableDto(
            table.Id,
            table.SectionName,
            table.TableNumber,
            table.SeatingCapacity,
            table.Status,
            table.CurrentOrderId,
            table.PositionX,
            table.PositionY,
            table.Notes
        );
    }
}
