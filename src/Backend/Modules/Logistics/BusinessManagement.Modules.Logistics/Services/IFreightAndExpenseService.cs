using BusinessManagement.Modules.Logistics.DTOs;

namespace BusinessManagement.Modules.Logistics.Services;

public interface IFreightAndExpenseService
{
    // Freight Invoices
    Task<List<FreightInvoiceDto>> GetFreightInvoicesAsync(Guid? tripId = null, CancellationToken cancellationToken = default);
    Task<FreightInvoiceDto> CreateFreightInvoiceAsync(CreateFreightInvoiceRequest request, CancellationToken cancellationToken = default);

    // Fuel Logs
    Task<List<FuelLogDto>> GetFuelLogsAsync(Guid? vehicleId = null, Guid? tripId = null, CancellationToken cancellationToken = default);
    Task<FuelLogDto> LogFuelAsync(LogFuelRequest request, CancellationToken cancellationToken = default);

    // Fleet Maintenance
    Task<List<FleetMaintenanceRecordDto>> GetMaintenanceRecordsAsync(Guid? vehicleId = null, CancellationToken cancellationToken = default);
    Task<FleetMaintenanceRecordDto> LogFleetMaintenanceAsync(LogFleetMaintenanceRequest request, CancellationToken cancellationToken = default);
}
