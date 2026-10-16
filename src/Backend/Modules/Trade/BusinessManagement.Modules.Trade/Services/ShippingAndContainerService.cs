using BusinessManagement.Modules.Trade.DTOs;
using BusinessManagement.Modules.Trade.Entities;
using BusinessManagement.Modules.Trade.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Trade.Services;

public class ShippingAndContainerService : IShippingAndContainerService
{
    private readonly TradeDbContext _context;

    public ShippingAndContainerService(TradeDbContext context)
    {
        _context = context;
    }

    public async Task<List<ShippingConsignmentDto>> GetAllConsignmentsAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _context.ShippingConsignments
            .Include(c => c.Containers)
            .OrderByDescending(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToDto).ToList();
    }

    public async Task<ShippingConsignmentDto?> GetConsignmentByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ShippingConsignments
            .Include(c => c.Containers)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity is null ? null : MapToDto(entity);
    }

    public async Task<ShippingConsignmentDto> CreateConsignmentAsync(CreateShippingConsignmentRequest request, CancellationToken cancellationToken = default)
    {
        var entity = new ShippingConsignment
        {
            TenantId = _context.CurrentTenantId,
            ConsignmentNumber = request.ConsignmentNumber,
            Direction = request.Direction,
            BillOfLadingOrAWB = request.BillOfLadingOrAWB,
            CarrierName = request.CarrierName,
            VesselOrFlightNumber = request.VesselOrFlightNumber,
            PortOfLoading = request.PortOfLoading,
            PortOfDischarge = request.PortOfDischarge,
            EstimatedDepartureDate = request.EstimatedDepartureDate,
            EstimatedArrivalDate = request.EstimatedArrivalDate,
            Incoterm = request.Incoterm,
            GrossWeightKg = Math.Round(request.GrossWeightKg, 2, MidpointRounding.AwayFromZero),
            VolumeCbm = Math.Round(request.VolumeCbm, 2, MidpointRounding.AwayFromZero),
            LetterOfCreditId = request.LetterOfCreditId,
            CustomsDeclarationId = request.CustomsDeclarationId,
            Status = ConsignmentStatus.Booked,
            CreatedUtc = DateTime.UtcNow
        };

        _context.ShippingConsignments.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<ShippingConsignmentDto> MarkDepartedAsync(Guid id, UpdateConsignmentDepartureRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ShippingConsignments
            .Include(c => c.Containers)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Shipping consignment {id} not found");

        entity.MarkDeparted(request.ActualDepartureDate);

        // Also update all linked containers to LoadedOnVessel / InTransit
        foreach (var container in entity.Containers)
        {
            container.UpdateStatus(ContainerStatus.InTransit, $"En route to {entity.PortOfDischarge} via {entity.VesselOrFlightNumber}");
        }

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<ShippingConsignmentDto> MarkArrivedAsync(Guid id, UpdateConsignmentArrivalRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ShippingConsignments
            .Include(c => c.Containers)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Shipping consignment {id} not found");

        entity.MarkArrivedAtPort(request.ActualArrivalDate);

        // Update linked containers to DischargedAtPort
        foreach (var container in entity.Containers)
        {
            container.UpdateStatus(ContainerStatus.DischargedAtPort, $"Discharged at {entity.PortOfDischarge}");
        }

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<ShippingConsignmentDto> MarkDeliveredAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ShippingConsignments
            .Include(c => c.Containers)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Shipping consignment {id} not found");

        entity.MarkDelivered();

        foreach (var container in entity.Containers)
        {
            container.UpdateStatus(ContainerStatus.GateOutDelivered, "Delivered to consignee warehouse");
        }

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<ShippingContainerDto> AddContainerAsync(Guid consignmentId, AddContainerRequest request, CancellationToken cancellationToken = default)
    {
        var consignment = await _context.ShippingConsignments
            .FirstOrDefaultAsync(x => x.Id == consignmentId, cancellationToken)
            ?? throw new KeyNotFoundException($"Shipping consignment {consignmentId} not found");

        var container = new ShippingContainer
        {
            TenantId = _context.CurrentTenantId,
            ShippingConsignmentId = consignmentId,
            ContainerNumber = request.ContainerNumber,
            Type = request.Type,
            SealNumber = request.SealNumber,
            PayloadWeightKg = Math.Round(request.PayloadWeightKg, 2, MidpointRounding.AwayFromZero),
            TareWeightKg = Math.Round(request.TareWeightKg, 2, MidpointRounding.AwayFromZero),
            Status = ContainerStatus.GateIn,
            CurrentLocation = request.InitialLocation,
            LastStatusUpdateUtc = DateTime.UtcNow
        };

        _context.ShippingContainers.Add(container);
        await _context.SaveChangesAsync(cancellationToken);

        return MapContainerDto(container);
    }

    public async Task<ShippingContainerDto> UpdateContainerStatusAsync(Guid containerId, UpdateContainerStatusRequest request, CancellationToken cancellationToken = default)
    {
        var container = await _context.ShippingContainers
            .FirstOrDefaultAsync(x => x.Id == containerId, cancellationToken)
            ?? throw new KeyNotFoundException($"Shipping container {containerId} not found");

        container.UpdateStatus(request.Status, request.CurrentLocation, request.Notes);
        await _context.SaveChangesAsync(cancellationToken);

        return MapContainerDto(container);
    }

    private static ShippingConsignmentDto MapToDto(ShippingConsignment c)
    {
        return new ShippingConsignmentDto(
            c.Id,
            c.ConsignmentNumber,
            c.Direction,
            c.BillOfLadingOrAWB,
            c.CarrierName,
            c.VesselOrFlightNumber,
            c.PortOfLoading,
            c.PortOfDischarge,
            c.EstimatedDepartureDate,
            c.ActualDepartureDate,
            c.EstimatedArrivalDate,
            c.ActualArrivalDate,
            c.Incoterm,
            c.GrossWeightKg,
            c.VolumeCbm,
            c.LetterOfCreditId,
            c.CustomsDeclarationId,
            c.Status,
            c.CreatedUtc,
            c.Containers.Select(MapContainerDto).ToList());
    }

    private static ShippingContainerDto MapContainerDto(ShippingContainer cont)
    {
        return new ShippingContainerDto(
            cont.Id,
            cont.ShippingConsignmentId,
            cont.ContainerNumber,
            cont.Type,
            cont.SealNumber,
            cont.PayloadWeightKg,
            cont.TareWeightKg,
            cont.Status,
            cont.CurrentLocation,
            cont.LastStatusUpdateUtc,
            cont.StatusNotes);
    }
}
