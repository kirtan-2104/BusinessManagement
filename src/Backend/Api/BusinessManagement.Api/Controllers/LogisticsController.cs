using BusinessManagement.Modules.Logistics.DTOs;
using BusinessManagement.Modules.Logistics.Entities;
using BusinessManagement.Modules.Logistics.Services;
using BusinessManagement.SharedKernel.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusinessManagement.Api.Controllers;

[Authorize]
public class LogisticsController : ApiController
{
    private readonly IVehicleAndDriverService _vehicleAndDriverService;
    private readonly ITripAndConsignmentService _tripService;
    private readonly IFreightAndExpenseService _freightService;

    public LogisticsController(
        IVehicleAndDriverService vehicleAndDriverService,
        ITripAndConsignmentService tripService,
        IFreightAndExpenseService freightService)
    {
        _vehicleAndDriverService = vehicleAndDriverService;
        _tripService = tripService;
        _freightService = freightService;
    }

    // --- Vehicles ---
    [HttpGet("vehicles")]
    public async Task<ActionResult<ApiResponse<List<VehicleDto>>>> GetVehicles(
        [FromQuery] VehicleStatus? status,
        [FromQuery] VehicleType? type,
        CancellationToken ct)
    {
        var vehicles = await _vehicleAndDriverService.GetVehiclesAsync(status, type, ct);
        return OkResponse(vehicles);
    }

    [HttpGet("vehicles/{id}")]
    public async Task<ActionResult<ApiResponse<VehicleDto>>> GetVehicle(Guid id, CancellationToken ct)
    {
        var vehicle = await _vehicleAndDriverService.GetVehicleByIdAsync(id, ct);
        return OkResponse(vehicle);
    }

    [HttpPost("vehicles")]
    public async Task<ActionResult<ApiResponse<VehicleDto>>> CreateVehicle(
        [FromBody] CreateVehicleRequest request,
        CancellationToken ct)
    {
        var vehicle = await _vehicleAndDriverService.CreateVehicleAsync(request, ct);
        return OkResponse(vehicle);
    }

    [HttpPut("vehicles/{id}")]
    public async Task<ActionResult<ApiResponse<VehicleDto>>> UpdateVehicle(
        Guid id,
        [FromBody] UpdateVehicleRequest request,
        CancellationToken ct)
    {
        var vehicle = await _vehicleAndDriverService.UpdateVehicleAsync(id, request, ct);
        return OkResponse(vehicle);
    }

    [HttpPost("vehicles/{id}/status")]
    public async Task<ActionResult<ApiResponse<VehicleDto>>> SetVehicleStatus(
        Guid id,
        [FromQuery] VehicleStatus status,
        CancellationToken ct)
    {
        var vehicle = await _vehicleAndDriverService.SetVehicleStatusAsync(id, status, ct);
        return OkResponse(vehicle);
    }

    // --- Drivers ---
    [HttpGet("drivers")]
    public async Task<ActionResult<ApiResponse<List<DriverDto>>>> GetDrivers(
        [FromQuery] DriverStatus? status,
        CancellationToken ct)
    {
        var drivers = await _vehicleAndDriverService.GetDriversAsync(status, ct);
        return OkResponse(drivers);
    }

    [HttpGet("drivers/{id}")]
    public async Task<ActionResult<ApiResponse<DriverDto>>> GetDriver(Guid id, CancellationToken ct)
    {
        var driver = await _vehicleAndDriverService.GetDriverByIdAsync(id, ct);
        return OkResponse(driver);
    }

    [HttpPost("drivers")]
    public async Task<ActionResult<ApiResponse<DriverDto>>> CreateDriver(
        [FromBody] CreateDriverRequest request,
        CancellationToken ct)
    {
        var driver = await _vehicleAndDriverService.CreateDriverAsync(request, ct);
        return OkResponse(driver);
    }

    [HttpPut("drivers/{id}")]
    public async Task<ActionResult<ApiResponse<DriverDto>>> UpdateDriver(
        Guid id,
        [FromBody] UpdateDriverRequest request,
        CancellationToken ct)
    {
        var driver = await _vehicleAndDriverService.UpdateDriverAsync(id, request, ct);
        return OkResponse(driver);
    }

    [HttpPost("drivers/{id}/status")]
    public async Task<ActionResult<ApiResponse<DriverDto>>> SetDriverStatus(
        Guid id,
        [FromQuery] DriverStatus status,
        CancellationToken ct)
    {
        var driver = await _vehicleAndDriverService.SetDriverStatusAsync(id, status, ct);
        return OkResponse(driver);
    }

    // --- Consignments ---
    [HttpGet("consignments")]
    public async Task<ActionResult<ApiResponse<List<ConsignmentDto>>>> GetConsignments(
        [FromQuery] bool? deliveredOnly,
        CancellationToken ct)
    {
        var consignments = await _tripService.GetConsignmentsAsync(deliveredOnly, ct);
        return OkResponse(consignments);
    }

    [HttpPost("consignments")]
    public async Task<ActionResult<ApiResponse<ConsignmentDto>>> CreateConsignment(
        [FromBody] CreateConsignmentRequest request,
        CancellationToken ct)
    {
        var consignment = await _tripService.CreateConsignmentAsync(request, ct);
        return OkResponse(consignment);
    }

    // --- Trips ---
    [HttpGet("trips")]
    public async Task<ActionResult<ApiResponse<List<TripDto>>>> GetTrips(
        [FromQuery] TripStatus? status,
        [FromQuery] Guid? vehicleId,
        [FromQuery] Guid? driverId,
        CancellationToken ct)
    {
        var trips = await _tripService.GetTripsAsync(status, vehicleId, driverId, ct);
        return OkResponse(trips);
    }

    [HttpGet("trips/{id}")]
    public async Task<ActionResult<ApiResponse<TripDto>>> GetTrip(Guid id, CancellationToken ct)
    {
        var trip = await _tripService.GetTripByIdAsync(id, ct);
        return OkResponse(trip);
    }

    [HttpPost("trips")]
    public async Task<ActionResult<ApiResponse<TripDto>>> CreateTrip(
        [FromBody] CreateTripRequest request,
        CancellationToken ct)
    {
        var trip = await _tripService.CreateTripAsync(request, ct);
        return OkResponse(trip);
    }

    [HttpPost("trips/{id}/stops")]
    public async Task<ActionResult<ApiResponse<TripStopDto>>> AddTripStop(
        Guid id,
        [FromBody] CreateTripStopRequest request,
        CancellationToken ct)
    {
        var stop = await _tripService.AddTripStopAsync(id, request, ct);
        return OkResponse(stop);
    }

    [HttpPost("trips/{id}/dispatch")]
    public async Task<ActionResult<ApiResponse<TripDto>>> DispatchTrip(
        Guid id,
        [FromBody] DispatchTripRequest request,
        CancellationToken ct)
    {
        var trip = await _tripService.DispatchTripAsync(id, request, ct);
        return OkResponse(trip);
    }

    [HttpPost("trips/{id}/pod")]
    public async Task<ActionResult<ApiResponse<TripDto>>> RecordProofOfDelivery(
        Guid id,
        [FromBody] RecordProofOfDeliveryRequest request,
        CancellationToken ct)
    {
        var trip = await _tripService.RecordPodAsync(id, request, ct);
        return OkResponse(trip);
    }

    [HttpPost("trips/{id}/complete")]
    public async Task<ActionResult<ApiResponse<TripDto>>> CompleteTrip(
        Guid id,
        [FromBody] CompleteTripRequest request,
        CancellationToken ct)
    {
        var trip = await _tripService.CompleteTripAsync(id, request, ct);
        return OkResponse(trip);
    }

    [HttpPost("trips/{id}/cancel")]
    public async Task<ActionResult<ApiResponse<TripDto>>> CancelTrip(
        Guid id,
        [FromQuery] string reason,
        CancellationToken ct)
    {
        var trip = await _tripService.CancelTripAsync(id, reason, ct);
        return OkResponse(trip);
    }

    // --- Freight Billing ---
    [HttpGet("freight-invoices")]
    public async Task<ActionResult<ApiResponse<List<FreightInvoiceDto>>>> GetFreightInvoices(
        [FromQuery] Guid? tripId,
        CancellationToken ct)
    {
        var invoices = await _freightService.GetFreightInvoicesAsync(tripId, ct);
        return OkResponse(invoices);
    }

    [HttpPost("freight-invoices")]
    public async Task<ActionResult<ApiResponse<FreightInvoiceDto>>> CreateFreightInvoice(
        [FromBody] CreateFreightInvoiceRequest request,
        CancellationToken ct)
    {
        var invoice = await _freightService.CreateFreightInvoiceAsync(request, ct);
        return OkResponse(invoice);
    }

    // --- Fuel Logs ---
    [HttpGet("fuel-logs")]
    public async Task<ActionResult<ApiResponse<List<FuelLogDto>>>> GetFuelLogs(
        [FromQuery] Guid? vehicleId,
        [FromQuery] Guid? tripId,
        CancellationToken ct)
    {
        var logs = await _freightService.GetFuelLogsAsync(vehicleId, tripId, ct);
        return OkResponse(logs);
    }

    [HttpPost("fuel-logs")]
    public async Task<ActionResult<ApiResponse<FuelLogDto>>> LogFuel(
        [FromBody] LogFuelRequest request,
        CancellationToken ct)
    {
        var log = await _freightService.LogFuelAsync(request, ct);
        return OkResponse(log);
    }

    // --- Fleet Maintenance ---
    [HttpGet("maintenance-records")]
    public async Task<ActionResult<ApiResponse<List<FleetMaintenanceRecordDto>>>> GetMaintenanceRecords(
        [FromQuery] Guid? vehicleId,
        CancellationToken ct)
    {
        var records = await _freightService.GetMaintenanceRecordsAsync(vehicleId, ct);
        return OkResponse(records);
    }

    [HttpPost("maintenance-records")]
    public async Task<ActionResult<ApiResponse<FleetMaintenanceRecordDto>>> LogFleetMaintenance(
        [FromBody] LogFleetMaintenanceRequest request,
        CancellationToken ct)
    {
        var record = await _freightService.LogFleetMaintenanceAsync(request, ct);
        return OkResponse(record);
    }
}
