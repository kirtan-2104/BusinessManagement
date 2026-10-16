using BusinessManagement.Modules.Trade.DTOs;
using BusinessManagement.Modules.Trade.Entities;
using BusinessManagement.Modules.Trade.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Modules.Trade.Services;

public class CustomsClearanceService : ICustomsClearanceService
{
    private readonly TradeDbContext _context;

    public CustomsClearanceService(TradeDbContext context)
    {
        _context = context;
    }

    public async Task<List<CustomsDeclarationDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _context.CustomsDeclarations
            .OrderByDescending(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToDto).ToList();
    }

    public async Task<CustomsDeclarationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.CustomsDeclarations
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return entity is null ? null : MapToDto(entity);
    }

    public async Task<CustomsDeclarationDto> CreateAsync(CreateCustomsDeclarationRequest request, CancellationToken cancellationToken = default)
    {
        var entity = new CustomsDeclaration
        {
            TenantId = _context.CurrentTenantId,
            DeclarationNumber = request.DeclarationNumber,
            DeclarationType = request.DeclarationType,
            FilingDate = request.FilingDate,
            PortOfClearance = request.PortOfClearance,
            HSCode = request.HSCode,
            GoodsDescription = request.GoodsDescription,
            Currency = request.Currency,
            AssessableValueForeignCurrency = Math.Round(request.AssessableValueForeignCurrency, 2, MidpointRounding.AwayFromZero),
            ExchangeRate = request.ExchangeRate,
            BasicCustomsDutyRate = request.BasicCustomsDutyRate,
            SocialWelfareSurchargeRate = request.SocialWelfareSurchargeRate,
            IGSTRate = request.IGSTRate,
            AntiDumpingDutyAmount = Math.Round(request.AntiDumpingDutyAmount, 2, MidpointRounding.AwayFromZero),
            ConsignmentId = request.ConsignmentId,
            Status = CustomsClearanceStatus.PendingFiling,
            CreatedUtc = DateTime.UtcNow
        };

        entity.CalculateDuty();

        _context.CustomsDeclarations.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<CustomsDeclarationDto> PayDutyAsync(Guid id, PayDutyRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.CustomsDeclarations
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Customs declaration {id} not found");

        entity.PayDuty(request.PaymentReference, request.PaidDate);
        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<CustomsDeclarationDto> GrantClearanceAsync(Guid id, GrantCustomsClearanceRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.CustomsDeclarations
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Customs declaration {id} not found");

        entity.GrantClearance(request.InspectorRemarks, request.ClearedDate);

        // If linked to a consignment, update consignment status to CustomsCleared
        if (entity.ConsignmentId.HasValue)
        {
            var consignment = await _context.ShippingConsignments
                .FirstOrDefaultAsync(c => c.Id == entity.ConsignmentId.Value, cancellationToken);
            if (consignment != null)
            {
                consignment.MarkCustomsCleared();
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    private static CustomsDeclarationDto MapToDto(CustomsDeclaration d)
    {
        return new CustomsDeclarationDto(
            d.Id,
            d.DeclarationNumber,
            d.DeclarationType,
            d.FilingDate,
            d.PortOfClearance,
            d.HSCode,
            d.GoodsDescription,
            d.Currency,
            d.AssessableValueForeignCurrency,
            d.ExchangeRate,
            d.AssessableValueLocalCurrency,
            d.BasicCustomsDutyRate,
            d.BasicCustomsDutyAmount,
            d.SocialWelfareSurchargeRate,
            d.SocialWelfareSurchargeAmount,
            d.IGSTRate,
            d.IGSTAmount,
            d.AntiDumpingDutyAmount,
            d.TotalDutyPayable,
            d.DutyPaymentReference,
            d.DutyPaidDate,
            d.ClearedDate,
            d.Status,
            d.InspectorRemarks,
            d.ConsignmentId,
            d.CreatedUtc);
    }
}
