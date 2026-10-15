using BusinessManagement.Modules.Logistics.DTOs;
using BusinessManagement.Modules.Logistics.Entities;

namespace BusinessManagement.Modules.Logistics.Services;

public interface ITripAndConsignmentService
{
    // Consignments
    Task<List<ConsignmentDto>> GetConsignmentsAsync(bool? deliveredOnly = null, CancellationToken cancellationToken = default);
    Task<ConsignmentDto> CreateConsignmentAsync(CreateConsignmentRequest request, CancellationToken cancellationToken = default);

    // Trips
    Task<List<TripDto>> GetTripsAsync(TripStatus? status = null, Guid? vehicleId = null, Guid? driverId = null, CancellationToken cancellationToken = default);
    Task<TripDto> GetTripByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TripDto> CreateTripAsync(CreateTripRequest request, CancellationToken cancellationToken = default);
    Task<TripStopDto> AddTripStopAsync(Guid tripId, CreateTripStopRequest request, CancellationToken cancellationToken = default);
    Task<TripDto> DispatchTripAsync(Guid id, DispatchTripRequest request, CancellationToken cancellationToken = default);
    Task<TripDto> RecordPodAsync(Guid id, RecordProofOfDeliveryRequest request, CancellationToken cancellationToken = default);
    Task<TripDto> CompleteTripAsync(Guid id, CompleteTripRequest request, CancellationToken cancellationToken = default);
    Task<TripDto> CancelTripAsync(Guid id, string reason, CancellationToken cancellationToken = default);
}
